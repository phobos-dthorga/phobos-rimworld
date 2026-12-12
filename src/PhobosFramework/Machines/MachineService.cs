using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.VehicleSystems;
using RimWorld;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// A builder's service to a building's machine (Framework 0.629.0; docs/development/machine-systems.md, MS4 and MS9): once a reading has gone
/// past its service's level, a builder with the skill brings what it takes and sets it right, by the same builders' jobs as an upgrade or a
/// plant's mending (<see cref="IBuildingWork"/>). One service at a time, the first wanted in the order the Defs list them.
/// </summary>
public sealed class MachineService : IBuildingWork, IExposable
{
    readonly CompPhobosMachine comp;
    /// <summary>The service at work: its system's defName and its index there; none while empty.</summary>
    string system = "";
    int index = -1;
    float workDone;
    Dictionary<ThingDef, int> delivered = new();

    public MachineService(CompPhobosMachine comp) => this.comp = comp;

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

    /// <summary>Whether a reading wants its service: past the level, the way the reading wears.</summary>
    static bool Wants(MachineServiceSpec spec, MachineSystemState state, int quantity) =>
        state.Spec.quantities[quantity].wears == QuantityWear.Fades ? state.values[quantity] < spec.above : state.values[quantity] > spec.above;

    /// <summary>Once a look: keeps the service at work while it is still wanted, or takes up the first that is.</summary>
    public void Look()
    {
        if (!comp.parent.Spawned) return;
        if (Current is { } current)
        {
            if (!Wants(current.spec, current.state, current.quantity)) StopWork(comp.parent.Map);
            return;
        }
        foreach (MachineSystemState state in comp.States)
        {
            if (state.Spec is not PhobosBuildingSystemDef def) continue;
            for (int i = 0; i < def.services.Count; i++)
            {
                int quantity = def.QuantityIndex(def.services[i].quantity);
                if (quantity < 0 || !Wants(def.services[i], state, quantity)) continue;
                system = def.defName;
                index = i;
                workDone = 0f;
                return;
            }
        }
    }

    /// <summary>Ends the work at hand and puts down what was brought for it.</summary>
    public void StopWork(Map? map)
    {
        Dictionary<ThingDef, int> brought = delivered;
        delivered = new Dictionary<ThingDef, int>();
        system = "";
        index = -1;
        workDone = 0f;
        if (map != null && brought.Count > 0) BuildingWorks.PutDown(brought, comp.parent.Position, map);
    }

    /// <summary>The machine's line about it: what is wanted, and what it still waits for.</summary>
    public string? Line()
    {
        if (Current is not { } current) return null;
        List<(ThingDef what, int count)> missing = Missing();
        if (missing.Count == 0) return "PhobosFramework_MachineServiceWanted".Translate(current.spec.label.Named("WORK")).Resolve();
        var parts = new List<string>();
        foreach ((ThingDef what, int count) in missing) parts.Add(count + " " + what.label);
        return "PhobosFramework_MachineServiceWaits".Translate(current.spec.label.Named("WORK"), string.Join(", ", parts).Named("MATERIALS")).Resolve();
    }

    // ---- As the builders' jobs see it ----

    ThingWithComps IBuildingWork.Building => comp.parent;

    public int SkillNeeded => Current?.spec.constructionSkill ?? 0;

    public float Progress => Current is { } current ? BuildingUpgradeRule.Progress(workDone, current.spec.work) : 0f;

    public bool ReadyForWork => Current != null && Missing().Count == 0;

    public List<(ThingDef what, int count)> Missing()
    {
        if (Current is not { } current) return new List<(ThingDef, int)>();
        var cost = new List<(ThingDef, int)>();
        foreach (ThingDefCountClass line in current.spec.costList) cost.Add((line.thingDef, line.count));
        return BuildingUpgradeRule.Missing(cost, what => delivered.TryGetValue(what, out int count) ? count : 0);
    }

    void IBuildingWork.Brought(ThingDef what, int count) => delivered[what] = (delivered.TryGetValue(what, out int had) ? had : 0) + count;

    bool IBuildingWork.Work(Pawn pawn, float amount)
    {
        if (!ReadyForWork || Current is not { } current) return false;
        workDone += amount;
        if (workDone < current.spec.work) return false;
        if (Seen.Wants("machines.serviced", comp.parent)) Seen.Note("machines.serviced", comp.parent, current.spec.quantity + " from " + ((float)current.state.values[current.quantity]).ToStringPercent());
        delivered.Clear();
        system = "";
        index = -1;
        workDone = 0f;
        comp.Serviced(current.state, current.quantity, current.spec.value);
        return true;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref system, "system", "");
        Scribe_Values.Look(ref index, "index", -1);
        Scribe_Values.Look(ref workDone, "workDone");
        Scribe_Collections.Look(ref delivered, "delivered", LookMode.Def, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) delivered ??= new Dictionary<ThingDef, int>();
    }
}
