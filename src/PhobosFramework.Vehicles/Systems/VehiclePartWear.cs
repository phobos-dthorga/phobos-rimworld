using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Debug;
using Phobos.Framework.Defs;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The vehicle's bound parts and their health: which parts play a role, how well and how whole they are, wear by running hours and by
/// landing, sudden breaks, a part replaced, the saved healths given back after a load, and the watchdog that stands mechanics down when
/// Vehicle Framework's free repair gets nowhere. Split out of <see cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.4, the
/// owner's card rv-systems-file); the comp holds one and forwards what other code reads.
/// </summary>
internal sealed class VehiclePartWear
{
    readonly CompPhobosVehicleSystems comp;

    internal VehiclePartWear(CompPhobosVehicleSystems comp) => this.comp = comp;

    /// <summary>
    /// Gives the appended parts back the healths saved by key, since Vehicle Framework loads them by place in the list: a part new since
    /// the save starts whole, and none is left above its maximum (PartHealthRule; Framework 0.83.1).
    /// </summary>
    internal void RestorePartHealths()
    {
        if (comp.healthsRestored || comp.Vehicle?.statHandler == null) return;
        comp.healthsRestored = true;
        bool saveHeldParts = comp.savedPartHealth.Count > 0;
        foreach (string key in comp.Props.addedKeys)
        {
            VehicleComponent? part = comp.Vehicle.statHandler.GetComponent(key);
            if (part == null) continue;
            double? saved = comp.savedPartHealth.TryGetValue(key, out float value) ? value : null;
            // A part added one for each part of a role to an older save took the worn health of the one it replaces as it was made
            // (PartsOnLoad, Framework 0.273.3): it keeps that, rather than starting whole (fault-read 25 Nov 2026, E1).
            if (saved == null && EachPart.HealthFrom(comp.Vehicle.VehicleDef, key) != null) saved = part.Health;
            // A spall liner starts at nothing, "not fitted", unless the save holds its health or its upgrade is fitted (Framework 0.207.0):
            // Vehicle Framework makes every part whole, which would hand a new truck a liner nobody fitted.
            // The turbocharger likewise starts at nothing on an engine without one (Framework 0.320.0).
            float health = key == Spall.LinerKey
                ? Spall.StartingHealth(comp.Vehicle, part, saved.HasValue ? (float)saved.Value : null)
                : key == Turbochargers.Key ? Turbochargers.StartingHealth(comp, part, saved.HasValue ? (float)saved.Value : null)
                : (float)PartHealthRule.Restored(saved, saveHeldParts, part.Health, part.MaxHealth);
            if (Mathf.Abs(part.Health - health) > 0.01f) part.SetHealth(health);
            comp.PartWatch.RememberPartHealth(part);
        }
        comp.Vehicle.statHandler.MarkAllDirty();
    }

    /// <summary>
    /// A device's wear by running hours (GAT9, slice 10 of the 6 Dec 2026 round): each load with a <see cref="ElectricalLoadSpec.wearRole"/>
    /// that runs now wears that part by its share an hour, down to its floor. A load that is off, on standby, shed or without power costs
    /// nothing; the look over the loads reads no state for a load that wears nothing.
    /// </summary>
    internal void RunningWear(float hours)
    {
        IReadOnlyList<ElectricalLoadSpec> loads = comp.Loads;
        float pace = -1f;
        for (int i = 0; i < loads.Count; i++)
        {
            ElectricalLoadSpec load = loads[i];
            if (load.wearRole == null || load.wearSharePerHour <= 0f || comp.StateOf(load) != LoadState.Running) continue;
            // The wear setting (Framework 0.627.0): off, a running load wears nothing.
            if (pace < 0f) pace = (float)MachineWear.Factor;
            if (pace <= 0f) return;
            WearRole(load.wearRole, 0f, load.wearSharePerHour * hours * pace, load.wearFloorShare, shedsMetal: false);
        }
    }

    internal bool PartPlays(VehicleComponent part, string role) => comp.Props.roleKeys.TryGetValue(role, out List<string>? keys) && keys.Contains(part.props.key);

    readonly ProgressWatch freeRepairWatch = new();
    int repairsPausedUntil = -1;

    /// <summary>The watchdog has stood mechanics down from this vehicle for now. Derived, never saved: a load simply tries again.</summary>
    public bool RepairsPaused
    {
        get
        {
            if (repairsPausedUntil < 0) return false;
            int now = Find.TickManager.TicksGame;
            return now < repairsPausedUntil && repairsPausedUntil - now <= PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().repairPauseTicks;
        }
    }

    /// <summary>A step of Vehicle Framework's free repair finished: true when the steps have stopped raising the vehicle's health.</summary>
    public bool Notify_FreeRepairStep(Pawn mechanic)
    {
        PhobosVehicleRulesDef rules = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();
        float health = comp.Vehicle.statHandler.components.Sum(part => part.Health);
        if (!freeRepairWatch.Note(Find.TickManager.TicksGame, health, rules.repairStallTicks, rules.repairStepGapTicks)) return false;
        PauseRepairs(mechanic);
        return true;
    }

    /// <summary>Stands repairs to this vehicle down for a while and says so, instead of a mechanic working for ever at nothing.</summary>
    public void PauseRepairs(Pawn? mechanic)
    {
        // Framework 0.139.1: already stood down, it is not said again (six reports of one stall, 18 Nov 2026).
        if (RepairsPaused) return;
        repairsPausedUntil = Find.TickManager.TicksGame + PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().repairPauseTicks;
        freeRepairWatch.Reset();
        VehicleSystemsMod.Logger.Warn("Repairs to " + comp.Vehicle.LabelShort + " (" + comp.Vehicle.def.defName + ") got nowhere for " + (mechanic?.LabelShort ?? "a mechanic") + "; standing down for now.");
        if (comp.Vehicle.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosVehicleSystems_RepairStalled".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")), comp.Vehicle, MessageTypeDefOf.NegativeEvent);
        }
    }

    /// <summary>A destroyed part replaced: back to a share of its full health, from which the ordinary free repair continues.</summary>
    internal void RestorePart(VehicleComponent part, float healthShare)
    {
        part.SetHealth(Mathf.Max(1f, part.MaxHealth * healthShare));
        comp.PartWatch.RememberPartHealth(part);
        comp.Vehicle.statHandler.MarkAllDirty();
    }

    // ---- Parts ----

    internal IEnumerable<VehicleComponent> PartsOf(string role)
    {
        if (comp.Vehicle?.statHandler == null || !comp.Props.roleKeys.TryGetValue(role, out List<string>? keys)) yield break;
        foreach (string key in keys)
        {
            VehicleComponent? part = comp.Vehicle.statHandler.GetComponent(key);
            if (part != null) yield return part;
        }
    }

    /// <summary>The bound parts' efficiency, averaged; <paramref name="missing"/> when the role has no part.</summary>
    public float PartEfficiency(string role, float missing)
    {
        float sum = 0f;
        int count = 0;
        foreach (VehicleComponent part in PartsOf(role))
        {
            sum += part.Efficiency;
            count++;
        }
        return count == 0 ? missing : sum / count;
    }

    /// <summary>The efficiency of the worst part bound to any of these roles, for parts that work only together (a lift system's);
    /// <paramref name="missing"/> when none is bound.</summary>
    public float WeakestEfficiency(IReadOnlyList<string> roles, float missing)
    {
        float worst = float.NaN;
        for (int i = 0; i < roles.Count; i++)
        {
            foreach (VehicleComponent part in PartsOf(roles[i])) if (float.IsNaN(worst) || part.Efficiency < worst) worst = part.Efficiency;
        }
        return float.IsNaN(worst) ? missing : worst;
    }

    /// <summary>The average share of full health of the role's parts (how worn they are, where efficiency is what they still do),
    /// or <paramref name="missing"/> when the vehicle has none.</summary>
    public float PartHealthShare(string role, float missing)
    {
        float sum = 0f;
        int count = 0;
        foreach (VehicleComponent part in PartsOf(role))
        {
            sum += part.HealthPercent;
            count++;
        }
        return count == 0 ? missing : sum / count;
    }

    /// <summary>Slow damage to one living part of the role, without armour or reactions (wear, heat). With <paramref name="neverBelowShare"/>
    /// above 0 it never takes a part below that share of its full health, and leaves alone a part already at or under it: wear that
    /// stops short of putting the part out (the landing-surface rule's dust).</summary>
    /// <param name="shedsMetal">Whether the wear happens inside, shedding metal into an engine's or gearbox's oil for its chip detector
    /// (Framework 0.365.0): true for running wear, false for a fire, dust or grit eating at it from outside.</param>
    public void WearRole(string role, float amount, float shareOfHealth = 0f, float neverBelowShare = 0f, bool shedsMetal = true)
    {
        if (amount <= 0f && shareOfHealth <= 0f) return;
        VehicleComponent? part = PartsOf(role).Where(p => p.Health > Mathf.Max(0f, neverBelowShare) * p.MaxHealth).RandomElementWithFallback();
        if (part != null) Wear(part, role, amount, shareOfHealth, neverBelowShare, shedsMetal);
    }

    /// <summary>Wears every part of a role by a share of its full health, down to a floor (Framework 0.925.0): what a used machine's hours did before it was
    /// ours, so nothing is told of it and its oil shows no metal.</summary>
    internal void WearAll(string role, float shareOfHealth, float neverBelowShare)
    {
        if (shareOfHealth <= 0f) return;
        foreach (VehicleComponent part in PartsOf(role).ToList()) Wear(part, role, 0f, shareOfHealth, neverBelowShare, shedsMetal: false);
    }

    void Wear(VehicleComponent part, string role, float amount, float shareOfHealth, float neverBelowShare, bool shedsMetal)
    {
        float before = part.Health;
        // A forged part wears more slowly (Framework 0.1045.0).
        float health = part.Health - (amount + shareOfHealth * part.MaxHealth) * comp.Fittings.Forged.Wear(part.props.key);
        part.SetHealth(neverBelowShare > 0f ? Mathf.Max(neverBelowShare * part.MaxHealth, health) : health);
        if (shedsMetal && part.MaxHealth > 0f) comp.OilMetal.NoteWear(part, role, (before - part.Health) / part.MaxHealth);
        comp.PartWatch.RememberPartHealth(part);
        comp.Vehicle.statHandler.MarkAllDirty();
        comp.Repairs.NotifyRepairable();    // Vehicle Framework's list of vehicles to repair is fed only by real hits
    }

    /// <summary>Takes one part to nothing at once, outside any armour step, as wear does (Framework 0.245.0: a burst tyre, FR11).</summary>
    internal void BreakPart(VehicleComponent part)
    {
        part.SetHealth(0f);
        comp.PartWatch.RememberPartHealth(part);
        comp.Vehicle.statHandler.MarkAllDirty();
        comp.Repairs.NotifyRepairable();
    }

    /// <summary>A hard landing's wear (Framework 0.140.0, the rolling landing of LandingCheck): one landing-gear part loses a share of its
    /// full health, or, where the loadout binds none, one of the vehicle's outer parts, its airframe. Never below one health: wear, not
    /// a break.</summary>
    public void WearLanding(float shareOfHealth)
    {
        if (shareOfHealth <= 0f || comp.Vehicle?.statHandler == null) return;
        // A practised pilot puts it down more gently (Framework 0.190.0, EM11).
        shareOfHealth *= VehiclePractice.LandingFactor(comp.Vehicle);
        VehicleComponent? part = PartsOf(CompPhobosVehicleSystems.LandingGearRole).Where(p => p.Health > 1f).RandomElementWithFallback()
            ?? comp.Vehicle.statHandler.components.Where(p => p.props.depth == VehicleComponent.VehiclePartDepth.External && p.Health > 1f).RandomElementWithFallback();
        if (part == null) return;
        part.SetHealth(Mathf.Max(1f, part.Health - shareOfHealth * part.MaxHealth));
        comp.PartWatch.RememberPartHealth(part);
        comp.Vehicle.statHandler.MarkAllDirty();
        comp.Repairs.NotifyRepairable();
    }

    /// <summary>A sudden failure: one living part of the role loses a share of its full health. Returns the part, or null.</summary>
    public VehicleComponent? BreakRole(string role, float fraction)
    {
        VehicleComponent? part = PartsOf(role).Where(p => p.Health > 0f).RandomElementWithFallback();
        if (part == null) return null;
        BreakPart(part, fraction);
        return part;
    }

    /// <summary>Takes a share of a part's health at once, as a breakdown does.</summary>
    internal void BreakPart(VehicleComponent part, float fraction)
    {
        part.SetHealth(part.Health - fraction * part.MaxHealth);
        comp.PartWatch.RememberPartHealth(part);
        comp.Vehicle.statHandler.MarkAllDirty();
        comp.Repairs.NotifyRepairable();
    }

    /// <summary>The share of a role's parts below a health fraction (flat tyres, for rolling resistance).</summary>
    public float RoleShareBelow(string role, float fraction)
    {
        int below = 0, count = 0;
        foreach (VehicleComponent part in PartsOf(role))
        {
            count++;
            if (part.HealthPercent < fraction) below++;
        }
        return count == 0 ? 0f : below / (float)count;
    }

    /// <summary>The health of the engine's worst part as a share, or 1 if it has none.</summary>
    public float EngineHealthShare() => PartsOf("Engine").Select(p => p.HealthPercent).DefaultIfEmpty(1f).Min();
}
