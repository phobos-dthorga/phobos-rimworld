using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.VehicleSystems;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// A builder's service to a building's machine (Framework 0.629.0; docs/development/machine-systems.md, MS4 and MS9): once a reading has gone
/// past its service's level, a builder with the skill brings what it takes and sets it right, by the same builders' jobs as an upgrade or a
/// plant's mending (<see cref="IBuildingWork"/>). One service at a time, the first wanted in the order the Defs list them. Since Framework 0.812.0
/// (slice 4) it is mended as a plant's part is: the work and materials are <see cref="MendWork"/>'s, and which service comes next and what it takes
/// are <see cref="MendRule"/>'s, a service being authored as the whole job, so it takes all its cost and work, as before.
/// </summary>
public sealed class MachineService : MendWork, IExposable
{
    readonly CompPhobosMachine comp;
    /// <summary>The service at work: its system's defName and its index there; none while empty.</summary>
    string system = "";
    int index = -1;

    public MachineService(CompPhobosMachine comp) => this.comp = comp;

    /// <summary>A service is the whole job: its materials as its Def lists them (<see cref="MendRule.Needs"/>, changed whole).</summary>
    static int Needs(ThingDefCountClass line) => MendRule.Needs(line.count, 0, whole: true);

    /// <summary>Its work, all of it (<see cref="MendRule.Work"/>, changed whole), less what a fitted upgrade saves of it.</summary>
    float WorkOf(MachineServiceSpec spec)
    {
        float whole = (float)MendRule.Work(spec.work, 0, whole: true);
        return spec.savedByFigure == "" || comp.Upgrades is not { } upgrades ? whole : whole * (1f - Mathf.Clamp(upgrades.Figure(spec.savedByFigure, 0f), 0f, MostSaved));
    }

    /// <summary>The most of a repair's work that upgrades can save: somebody must still do it.</summary>
    const float MostSaved = 0.9f;

    /// <summary>The service at work, and the state it serves.</summary>
    (MachineServiceSpec spec, MachineSystemState state, int quantity)? Current
    {
        get
        {
            if (index < 0) return null;
            foreach (MachineSystemState state in comp.States)
            {
                if (state.Spec.defName != system || state.Spec is not PhobosBuildingSystemDef def || index >= def.services.Count) continue;
                MachineServiceSpec spec = def.services[index];
                int quantity = def.QuantityIndex(spec.quantity);
                if (quantity >= 0) return (spec, state, quantity);
            }
            return null;
        }
    }

    /// <summary>Whether a builder is wanted now.</summary>
    public bool Wanted => Current != null;

    /// <summary>Whether the work at hand is a large repair done inside the machine (WR9): its Def says so, and the machine has an inside.</summary>
    public bool Inside => Current is { } current && current.spec.inside && comp.WalkIn != null;

    /// <summary>A large repair inside is wanted and everything for it is brought: a team may go in and do it.</summary>
    public bool InsideReady => Inside && AllBrought && comp.WalkIn!.MayWork;

    /// <summary>Everything is brought for a large repair inside, but it waits for the player to switch the machine off (card wi-inside-while-running).</summary>
    bool WaitsForSwitchOff => Inside && comp.WalkIn is { MayWork: false };

    /// <summary>What the large repair at hand is called ("replace the main bearings"), or null.</summary>
    public string? WorkLabel => Current?.spec.label;

    /// <summary>Whether a reading wants its service: past the level, the way the reading wears.</summary>
    static bool Wants(MachineServiceSpec spec, MachineSystemState state, int quantity) =>
        !float.IsNaN(spec.below) ? state.values[quantity] < spec.below
        : state.Spec.quantities[quantity].wears == QuantityWear.Fades ? state.values[quantity] < spec.above : state.values[quantity] > spec.above;

    /// <summary>Once a look: keeps the service at work while it is still wanted, or takes up the first that is.</summary>
    public void Look()
    {
        if (!comp.parent.Spawned) return;
        if (Current is { } current)
        {
            if (!Wants(current.spec, current.state, current.quantity)) StopWork(comp.parent.Map);
            else if (WaitsForSwitchOff && AllBrought && Seen.Wants("walk-in.waits-for-switch", comp.parent)) Seen.Note("walk-in.waits-for-switch", comp.parent, current.spec.label);
            return;
        }
        foreach (MachineSystemState state in comp.States)
        {
            if (state.Spec is not PhobosBuildingSystemDef def) continue;
            int first = MendRule.First(def.services.Count, i => def.QuantityIndex(def.services[i].quantity) is >= 0 and var quantity && Wants(def.services[i], state, quantity));
            if (first < 0) continue;
            system = def.defName;
            index = first;
            workDone = 0f;
            return;
        }
    }

    protected override void Cleared()
    {
        system = "";
        index = -1;
    }

    /// <summary>The machine's line about it: what is wanted, and what it still waits for.</summary>
    public string? Line()
    {
        if (Current is not { } current) return null;
        List<(ThingDef what, int count)> missing = Missing();
        if (missing.Count == 0 && WaitsForSwitchOff) return "PhobosFramework_MachineServiceWaitsOff".Translate(current.spec.label.Named("WORK")).Resolve();
        if (missing.Count == 0 && Inside) return "PhobosFramework_MachineServiceInside".Translate(current.spec.label.Named("WORK")).Resolve();
        if (missing.Count == 0) return "PhobosFramework_MachineServiceWanted".Translate(current.spec.label.Named("WORK")).Resolve();
        var parts = new List<string>();
        foreach ((ThingDef what, int count) in missing) parts.Add(count + " " + what.label);
        return "PhobosFramework_MachineServiceWaits".Translate(current.spec.label.Named("WORK"), string.Join(", ", parts).Named("MATERIALS")).Resolve();
    }

    // ---- As the builders' jobs see it ----

    public override ThingWithComps Building => comp.parent;

    public override int SkillNeeded => Current?.spec.constructionSkill ?? 0;

    public override float Progress => Current is { } current ? BuildingUpgradeRule.Progress(workDone, WorkOf(current.spec)) : 0f;

    /// <summary>Ready for the builders at the hatch: a large repair done inside (<see cref="Inside"/>) never is, as its work is the team's inside.</summary>
    public override bool ReadyForWork => Current != null && !Inside && AllBrought;

    /// <summary>
    /// Whether everything for the work at hand is brought: <see cref="Missing"/> with nothing missing, without making its lists (fault-read
    /// 16 Dec 2026, A14), since the work givers and the repair job ask on every pass and every tick.
    /// </summary>
    public bool AllBrought
    {
        get
        {
            if (Current is not { } current) return true;
            List<ThingDefCountClass> cost = current.spec.costList;
            for (int i = 0; i < cost.Count; i++)
                if (Delivered(cost[i].thingDef) < Needs(cost[i])) return false;
            return true;
        }
    }

    public override List<(ThingDef what, int count)> Missing()
    {
        if (Current is not { } current) return new List<(ThingDef, int)>();
        var cost = new List<(ThingDef, int)>();
        foreach (ThingDefCountClass line in current.spec.costList) cost.Add((line.thingDef, Needs(line)));
        return MissingOf(cost);
    }

    public override bool Work(Pawn pawn, float amount) => ReadyForWork && Add(amount, false);

    /// <summary>
    /// A colonist's work on a large repair, from inside the machine (WR9, WR10): everyone inside adds to the same figure, the service's own,
    /// saved on the machine, so a team of four finishes in a quarter of the time. True when it is done.
    /// </summary>
    public bool WorkInside(Pawn pawn, float amount) => InsideReady && Add(amount, true);

    bool Add(float amount, bool inside)
    {
        if (Current is not { } current) return false;
        workDone += amount;
        if (workDone < WorkOf(current.spec)) return false;
        if (Seen.Wants("machines.serviced", comp.parent)) Seen.Note("machines.serviced", comp.parent, current.spec.quantity + " from " + ((float)current.state.values[current.quantity]).ToStringPercent());
        if (inside && Seen.Wants("walk-in.repaired", comp.parent, current.spec.quantity))
            Seen.Note("walk-in.repaired", comp.parent, current.spec.label, current.spec.quantity, new[] { new KeyValuePair<string, double>("work", WorkOf(current.spec)) });
        Finished();
        comp.Serviced(current.state, current.quantity, current.spec.value);
        // Framework 0.784.0: what else the service puts right (new hoses come filled).
        foreach (MachineRestore also in current.spec.alsoRestores)
        {
            int other = current.state.Spec.QuantityIndex(also.quantity);
            if (other >= 0) comp.Serviced(current.state, other, also.value);
        }
        return true;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref system, "system", "");
        Scribe_Values.Look(ref index, "index", -1);
        ExposeWork("workDone", "delivered");
    }
}
