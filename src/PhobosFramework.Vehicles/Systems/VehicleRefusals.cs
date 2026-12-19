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
/// Why the vehicle will not start, move, take off or go on a work trip: the refusals cached at each update, the first refusing stage asked
/// fresh, the warnings at take-off, turning the key, and why its working gear cannot work. Split out of <see
/// cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.4, the owner's card rv-systems-file); the comp holds one and forwards
/// what other code reads.
/// </summary>
internal sealed class VehicleRefusals
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleRefusals(CompPhobosVehicleSystems comp) => this.comp = comp;

    /// <summary>Why its working gear cannot work now, or null: too little hydraulic fluid left, or oil too hot or a filter too blocked to work.</summary>
    public string? HydraulicRefusal()
    {
        if (comp.PowerToWork >= CompPhobosVehicleSystems.Rules.hydraulicWorkFloor) return null;
        return comp.HydraulicSupply < CompPhobosVehicleSystems.Rules.hydraulicWorkFloor
            ? "PhobosVehicleSystems_HydraulicsDry".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve()
            : "PhobosVehicleSystems_HydraulicsResting".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve();
    }

    /// <summary>Why the vehicle will not move now, cached on each update for the caravan's inspect text and Vehicle Framework's
    /// world-map checks; null when it may.</summary>
    public string? MoveRefusal { get; internal set; }

    /// <summary>Why the engine will not start now (a flat battery, a cold crank), cached beside <see cref="MoveRefusal"/> at each update
    /// (Framework 0.397.0): a halted convoy running its engines on the world map leaves such a vehicle's engine off. Null when it starts.</summary>
    public string? StartRefusal { get; internal set; }

    /// <summary>
    /// Why colonists should not take this vehicle out on their own now, or null: a stage carrying <see cref="Effect_KeepFromWorkTrips"/>
    /// (boiling over, nearly out of coolant, no oil pressure; Framework 0.183.0, VW8). The player's orders are never refused by it. Cached
    /// beside <see cref="MoveRefusal"/> at every update; derived, never saved.
    /// </summary>
    public string? WorkTripRefusal { get; internal set; }

    /// <summary>Why this aircraft may not take off now (Framework 0.106.0: Effect_RefuseLaunch, such as flight controls too damaged to
    /// fly), from the stages at the last update; null when it may. Only the player's aircraft are refused.</summary>
    public string? LaunchRefusal()
    {
        if (!comp.Usable || comp.states == null || comp.Vehicle.Faction != Faction.OfPlayer) return null;
        // Framework 0.252.0: the engines still lighting one after another.
        if (comp.StartSequence.Refusal() is { } starting) return starting;
        foreach ((SystemContext context, StageSpec stage, string _) in comp.StagesInForce())
        {
            foreach (MachineEffect shared in stage.effects)
            {
                // Framework 0.625.0: only a vehicle effect refuses or changes a vehicle's figures; a shared one gives the default here.
                if (shared is not VehicleSystemEffect effect) continue;
                if (!effect.Active(context)) continue;
                string? reason = effect.LaunchRefusal(context);
                if (reason != null) return reason;
            }
        }
        return null;
    }

    /// <summary>At take-off, the warnings of refusals the player set to warn only (Framework 0.110.0: blind flying), once each.</summary>
    internal void WarnAtLaunch()
    {
        if (!comp.Usable || comp.states == null || comp.Vehicle.Faction != Faction.OfPlayer) return;
        foreach ((SystemContext context, StageSpec stage, string _) in comp.StagesInForce())
        {
            foreach (MachineEffect shared in stage.effects)
            {
                // Framework 0.625.0: only a vehicle effect refuses or changes a vehicle's figures; a shared one gives the default here.
                if (shared is not VehicleSystemEffect effect) continue;
                if (effect.Active(context) && effect.LaunchWarning(context) is { } warning)
                {
                    Messages.Message(warning, comp.Vehicle, MessageTypeDefOf.CautionInput, historical: false);
                }
            }
        }
    }

    /// <summary>Starts or stops the engine, saying which, or why it would not start. The one switch Vehicle Framework has for this is the draft.</summary>
    public void SetIgnition(bool on)
    {
        if (on)
        {
            AcceptanceReport report = comp.Vehicle.CanDraft();
            if (!report.Accepted)
            {
                Effect_RefuseDraft? refusing = RefusingStart();
                VehicleSystemSounds.PlayOnce(comp, refusing == null ? null : VehicleSystemSounds.ForEngine(comp, refusing.sound, refusing.soundPetrol));
                // Framework 0.321.0: and seen, where the refusal names a cough (gelled fuel cranked through white).
                VehicleFx.Crank(comp.Vehicle, refusing);
                Messages.Message(report.Reason, comp.Vehicle, MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
        }
        comp.Vehicle.ignition.Drafted = on;
        Messages.Message((on ? "PhobosVehicleSystems_DashEngineStarted" : "PhobosVehicleSystems_DashEngineStopped").Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            comp.Vehicle, MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>What turning the key meets now: the first refusing stage's refusal that has a sound or a cough; null if none says.</summary>
    Effect_RefuseDraft? RefusingStart()
    {
        if (comp.states == null || comp.Vehicle.Faction != Faction.OfPlayer) return null;
        foreach ((SystemContext context, StageSpec stage, string _) in comp.StagesInForce())
        {
            foreach (MachineEffect effect in stage.effects)
            {
                if (effect is not Effect_RefuseDraft refusal || !refusal.Active(context) || refusal.DraftRefusal(context) == null) continue;
                if (VehicleSystemSounds.ForEngine(comp, refusal.sound, refusal.soundPetrol) != null || refusal.crankPuffs > 0) return refusal;
            }
        }
        return null;
    }

    internal string? FirstRefusal(bool draft)
    {
        // Only the player's vehicles refuse: another faction's raid or caravan must never be left stranded by a flat battery.
        if (comp.states == null || comp.Vehicle.Faction != Faction.OfPlayer) return null;
        foreach ((SystemContext context, StageSpec stage, string _) in comp.StagesInForce())
        {
            foreach (MachineEffect shared in stage.effects)
            {
                // Framework 0.625.0: only a vehicle effect refuses or changes a vehicle's figures; a shared one gives the default here.
                if (shared is not VehicleSystemEffect effect) continue;
                if (!effect.Active(context)) continue;
                string? reason = draft ? effect.DraftRefusal(context) : effect.MoveRefusal(context);
                if (reason != null) return reason;
            }
        }
        return null;
    }

    /// <summary>Every stage now in force that keeps the vehicle from starting, moving or, for an aircraft, taking off, with its reason (Framework 0.452.0: what a faction is asked to bring).</summary>
    internal IEnumerable<(string reason, SystemContext context, StageSpec stage)> RefusalsInForce()
    {
        if (comp.states == null || comp.Vehicle.Faction != Faction.OfPlayer) yield break;
        bool flies = comp.Vehicle.CompVehicleLauncher != null;
        foreach ((SystemContext context, StageSpec stage, string _) in comp.StagesInForce())
        {
            foreach (MachineEffect shared in stage.effects)
            {
                // Framework 0.625.0: only a vehicle effect refuses or changes a vehicle's figures; a shared one gives the default here.
                if (shared is not VehicleSystemEffect effect) continue;
                if (!effect.Active(context)) continue;
                string? reason = effect.DraftRefusal(context) ?? effect.MoveRefusal(context) ?? (flies ? (effect as Effect_RefuseLaunch)?.Standing(context) : null);
                if (reason != null) yield return (reason, context, stage);
            }
        }
    }

    internal string? FirstWorkTripRefusal()
    {
        // As FirstRefusal: only the player's vehicles, so another faction's are never held back.
        if (comp.states == null || comp.Vehicle.Faction != Faction.OfPlayer) return null;
        foreach ((SystemContext context, StageSpec stage, string _) in comp.StagesInForce())
        {
            foreach (MachineEffect effect in stage.effects)
            {
                if (effect is Effect_KeepFromWorkTrips keep && keep.Active(context)) return keep.WorkTripRefusal(context);
            }
        }
        return null;
    }
}
