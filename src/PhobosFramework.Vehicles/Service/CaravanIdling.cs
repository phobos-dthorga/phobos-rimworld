using System.Linq;
using RimWorld;
using Vehicles;
using Vehicles.World;
using Phobos.Framework.Vehicles.Rules;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A halted convoy running its engines on the world map (Framework 0.397.0; the owner's report of 1 Dec 2026: air brakes that had leaked
/// down could be pumped up again only by going into the map and driving, "which is just unacceptable"). While the switch is on and the
/// caravan stands, each vehicle that starts idles its engine: the air brakes' compressor fills, the hydraulic pump holds pressure, and fuel
/// burns at idle. Vehicle Framework keeps a halted caravan's route, so once nothing refuses any more it sets off by itself, and the switch
/// goes off as it moves. The switch is the caravan's (<see cref="WorldObjectComp_PhobosVehicleCaravan"/>); this decides.
/// </summary>
public static class CaravanIdling
{
    /// <summary>Whether this caravan is running its engines at a halt. Read by each vehicle's update; a list search, no allocation.</summary>
    public static bool On(VehicleCaravan? caravan) => caravan?.GetComponent<WorldObjectComp_PhobosVehicleCaravan>() is { RunEngines: true };

    /// <summary>Turns it on or off, and has every vehicle look again at once, so the engines start or stop now rather than at the next look.</summary>
    public static void Set(VehicleCaravan caravan, bool on)
    {
        if (caravan.GetComponent<WorldObjectComp_PhobosVehicleCaravan>() is not { } holder || holder.RunEngines == on) return;
        holder.RunEngines = on;
        foreach (VehiclePawn vehicle in caravan.VehiclesListForReading)
        {
            if (vehicle.GetComp<CompPhobosVehicleSystems>() is { Usable: true } comp) comp.UpdateNow();
        }
        // Seen in play (row 904): the engines run at a halt on the world map.
        if (on && Seen.Wants("vehicles.caravan-run-engines", caravan.VehiclesListForReading.FirstOrDefault(), "on"))
            Seen.Note("vehicles.caravan-run-engines", caravan.VehiclesListForReading.FirstOrDefault(), caravan.LabelCap, "on");
    }

    /// <summary>How long a crewless convoy runs its engines because something but its battery holds it back (its air brakes), at one halt:
    /// two game hours, far longer than a compressor takes; after that it is a fault running them cannot mend (the agent's figure).</summary>
    const int MostBlockedTicks = 2 * GenDate.TicksPerHour;

    /// <summary>
    /// A convoy with nobody aboard keeps itself ready while it stands (Framework 0.404.0; the owner's report of 3 Dec 2026, a crewless tanker left
    /// silent at a town with a flat battery): its engines run while a battery is low, by the route loops' own rule (their card of 25 Nov 2026), and
    /// for a while when its route waits on its brakes' air. The player's own switch is left alone.
    /// </summary>
    public static void KeepReady(VehicleCaravan caravan, WorldObjectComp_PhobosVehicleCaravan holder)
    {
        if (holder.RunEngines && !holder.RunBySelf) return;
        bool wants = false;
        if (caravan.vehiclePather is { MovingNow: false } pather && !caravan.VehiclesListForReading.Any(v => v.AllPawnsAboard.Count > 0))
        {
            PhobosRemoteControlRulesDef rules = PhobosRemoteControlRulesDef.Current;
            bool blocked = false;
            foreach (VehiclePawn vehicle in caravan.VehiclesListForReading)
            {
                if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { Usable: true, StartRefusal: null } comp) continue;
                double charge = comp.TryGetQuantity("charge", out var held) ? held : double.NaN;
                wants |= RouteRule.ChargesAtStop(holder.RunEngines, charge, rules.loopChargeStartBelow, rules.loopChargeStopAbove);
                blocked |= pather.Moving && comp.MoveRefusal != null;
            }
            if (blocked && holder.BlockedTicks < MostBlockedTicks)
            {
                holder.BlockedTicks += GenTicks.TickRareInterval;
                wants = true;
            }
        }
        else holder.BlockedTicks = 0;
        if (wants == holder.RunEngines) return;
        holder.RunBySelf = wants;
        Set(caravan, wants);
        if (wants && Seen.Wants("vehicles.caravan-run-engines", caravan.VehiclesListForReading.FirstOrDefault(), "by-itself"))
            Seen.Note("vehicles.caravan-run-engines", caravan.VehiclesListForReading.FirstOrDefault(), caravan.LabelCap, "by-itself");
    }

    /// <summary>The rare look: once the caravan moves, its engines run anyway, so the switch goes off and the player is told it set off.</summary>
    public static void Look(VehicleCaravan caravan)
    {
        if (!On(caravan) || caravan.vehiclePather is not { MovingNow: true }) return;
        if (caravan.GetComponent<WorldObjectComp_PhobosVehicleCaravan>() is { RunBySelf: true } holder)
        {
            // It ran them by itself: nothing to tell.
            holder.RunBySelf = false;
            Set(caravan, false);
            return;
        }
        Set(caravan, false);
        if (caravan.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosVehicleSystems_CaravanRunEnginesSetOff".Translate(caravan.LabelCap.Named("CARAVAN")).Resolve(), caravan,
                MessageTypeDefOf.PositiveEvent, historical: false);
        }
        if (Seen.Wants("vehicles.caravan-run-engines", caravan.VehiclesListForReading.FirstOrDefault(), "set-off"))
            Seen.Note("vehicles.caravan-run-engines", caravan.VehiclesListForReading.FirstOrDefault(), caravan.LabelCap, "set-off");
    }

    /// <summary>The player's switch: from now on it is theirs, not the convoy's own.</summary>
    static void SetByHand(VehicleCaravan caravan, bool on)
    {
        if (caravan.GetComponent<WorldObjectComp_PhobosVehicleCaravan>() is { } holder) holder.RunBySelf = false;
        Set(caravan, on);
    }

    /// <summary>The caravan's "Run engines" switch, while it stands or while it is on. Presentation: it calls <see cref="Set"/>.</summary>
    public static Gizmo? Toggle(VehicleCaravan caravan)
    {
        bool on = On(caravan);
        var toggle = new Command_Toggle
        {
            defaultLabel = "PhobosVehicleSystems_CaravanRunEngines".Translate(),
            defaultDesc = "PhobosVehicleSystems_CaravanRunEnginesDesc".Translate(),
            icon = SystemIcons.For("Phobos/VehicleSystems/Dash/EngineKey"),
            isActive = () => On(caravan),
            toggleAction = () => SetByHand(caravan, !On(caravan)),
        };
        // Framework 0.497.2: while it drives it stays, greyed out, saying why (phobos-modkit rules/designs.md, "What is possible stays in view").
        if (!on && caravan.vehiclePather is { MovingNow: true }) toggle.Disable("PhobosVehicleSystems_CaravanRunEnginesMoving".Translate().Resolve());
        return toggle;
    }
}
