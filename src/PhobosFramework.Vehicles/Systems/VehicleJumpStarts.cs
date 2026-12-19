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
/// Jump-starting: what a flat system needs to start, who may give it, and starting it from another vehicle, a pack, a lead or a town's
/// help. Split out of <see cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.1, the owner's card rv-systems-file); the comp
/// holds one and forwards what other code reads.
/// </summary>
internal sealed class VehicleJumpStarts
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleJumpStarts(CompPhobosVehicleSystems comp) => this.comp = comp;

    // ---- Jump-starting ----

    static int JumpQuantity(SystemState state) => state.Def.jumpStart == null ? -1 : state.Def.QuantityIndex(state.Def.jumpStart.quantity);

    /// <summary>The first system whose jump-start quantity is below the level a jump-start raises it to, or null.</summary>
    public SystemState? JumpStartNeed()
    {
        if (!comp.Usable) return null;
        comp.UpdateNow();
        if (comp.states == null) return null;
        foreach (SystemState state in comp.states)
        {
            int index = JumpQuantity(state);
            if (index >= 0 && comp.Enabled(state) && state.values[index] < state.Def.jumpStart!.raiseTo) return state;
        }
        return null;
    }

    /// <summary>Whether this vehicle can give a jump-start for that system: it has it, and enough charge or a running engine.</summary>
    public bool CanDonate(PhobosVehicleSystemDef def)
    {
        if (!comp.Usable) return false;
        comp.UpdateNow();
        SystemState? state = comp.states?.FirstOrDefault(s => s.Def == def && comp.Enabled(s));
        if (state == null) return false;
        int index = JumpQuantity(state);
        return index >= 0 && (comp.EngineRunning || state.values[index] >= def.jumpStart!.donorMinimum);
    }

    /// <summary>
    /// Raises this vehicle's quantity to the jump-start level from the donor's, which loses the same ampere-hours unless its engine
    /// runs; with no donor, from a crafted booster pack (which spends a start) or, when the player assumes every vehicle carries one,
    /// from nowhere. Says so. Returns false when the vehicle, the donor or the pack can no longer take part.
    /// </summary>
    public bool ReceiveJumpStart(CompPhobosVehicleSystems? donor, Pawn helper, Thing? pack = null)
    {
        SystemState? need = JumpStartNeed();
        JumpStartSpec? spec = need?.Def.jumpStart;
        if (need == null || spec == null) return false;
        CompPhobosCharges? charges = donor == null ? pack?.TryGetComp<CompPhobosCharges>() : null;
        if (donor == null && charges == null && !VehicleSystemsMod.Settings.FlagOn("assumeBoosterPack")) return false;
        if (donor != null && !donor.CanDonate(need.Def)) return false;
        if (charges != null && !charges.TryUse()) return false;
        SystemState? donorState = donor?.states!.First(s => s.Def == need.Def);
        double missing = RaiseForStart(need, spec);
        if (donor != null && donorState != null)
        {
            double capacity = comp.ReadingContext(need).Parameter(spec.capacityParameter);
            double donorCapacity = donor.ReadingContext(donorState).Parameter(spec.capacityParameter);
            if (!donor.EngineRunning && donorCapacity > 0) donor.AddToQuantity(spec.quantity, -(float)(missing * capacity / donorCapacity));
            donor.EvaluateStages(donorState, 0f);
        }
        AfterStart(need);
        if (comp.Vehicle.Faction == Faction.OfPlayer)
        {
            NamedArgument vehicle = comp.Vehicle.LabelShort.Named("VEHICLE");
            NamedArgument who = helper.LabelShort.Named("HELPER");
            Messages.Message(donor != null
                ? "PhobosVehicleSystems_JumpStarted".Translate(who, vehicle, donor.Vehicle.LabelShort.Named("DONOR"))
                : charges != null
                    ? "PhobosVehicleSystems_JumpStartedPack".Translate(who, vehicle, charges.WholeUses.Named("COUNT"))
                    : "PhobosVehicleSystems_JumpStartedBooster".Translate(who, vehicle), comp.Vehicle, MessageTypeDefOf.TaskCompletion);
        }
        return true;
    }

    /// <summary>
    /// A start from a generator set's service lead (Framework 0.101.0): the set is the charger, so no donor loses charge and no kit or pack is
    /// spent. The same raise as any jump-start. False when nothing needs a start.
    /// </summary>
    public bool ReceiveLeadStart(VehiclePawn source)
    {
        if (!ReceiveTownStart()) return false;
        // Seen in play (Framework 0.295.0, row 58): a start from a generator set's service lead.
        Seen.Note("vehicles.service-lead-start", comp.Vehicle, source.LabelShort);
        if (comp.Vehicle.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosVehicleSystems_LeadStarted".Translate(source.LabelShort.Named("SOURCE"), comp.Vehicle.LabelShort.Named("VEHICLE")),
                new LookTargets(comp.Vehicle, source), MessageTypeDefOf.TaskCompletion);
        }
        return true;
    }

    /// <summary>A start from a charger that loses nothing to it: a friendly town's (Framework 0.404.0), or a service lead. The caller says so. False
    /// when nothing needs a start.</summary>
    public bool ReceiveTownStart()
    {
        SystemState? need = JumpStartNeed();
        JumpStartSpec? spec = need?.Def.jumpStart;
        if (need == null || spec == null) return false;
        RaiseForStart(need, spec);
        AfterStart(need);
        return true;
    }

    /// <summary>Raises the quantity to the jump-start level; returns how much it was short, for a donor's loss.</summary>
    double RaiseForStart(SystemState need, JumpStartSpec spec)
    {
        int index = JumpQuantity(need);
        double missing = spec.raiseTo - need.values[index];
        need.values[index] = SystemIntegrator.Clamp(spec.raiseTo, need.min[index], need.max[index]);
        need.Def.Worker.UpdateDerived(comp.ReadingContext(need));
        return missing;
    }

    void AfterStart(SystemState need)
    {
        comp.EvaluateStages(need, 0f);
        comp.RecordEvent(VehicleEventKind.JumpStart, need.Def.defName);
        comp.Factors.RecacheStatFactors();
        comp.MoveRefusal = comp.FirstRefusal(draft: false);
        comp.WorkTripRefusal = comp.FirstWorkTripRefusal();
    }

    /// <summary>Whether this vehicle has a battery a service lead can charge: any system with a jump-start quantity.</summary>
    public bool HasLeadBattery()
    {
        if (!comp.Usable) return false;
        comp.UpdateNow();
        return comp.states?.Any(s => JumpQuantity(s) >= 0 && comp.Enabled(s)) == true;
    }
}
