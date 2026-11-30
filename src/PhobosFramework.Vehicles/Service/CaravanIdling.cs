using System.Linq;
using RimWorld;
using Vehicles;
using Vehicles.World;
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

    /// <summary>The rare look: once the caravan moves, its engines run anyway, so the switch goes off and the player is told it set off.</summary>
    public static void Look(VehicleCaravan caravan)
    {
        if (!On(caravan) || caravan.vehiclePather is not { MovingNow: true }) return;
        Set(caravan, false);
        if (caravan.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosVehicleSystems_CaravanRunEnginesSetOff".Translate(caravan.LabelCap.Named("CARAVAN")).Resolve(), caravan,
                MessageTypeDefOf.PositiveEvent, historical: false);
        }
        if (Seen.Wants("vehicles.caravan-run-engines", caravan.VehiclesListForReading.FirstOrDefault(), "set-off"))
            Seen.Note("vehicles.caravan-run-engines", caravan.VehiclesListForReading.FirstOrDefault(), caravan.LabelCap, "set-off");
    }

    /// <summary>The caravan's "Run engines" switch, while it stands or while it is on. Presentation: it calls <see cref="Set"/>.</summary>
    public static Gizmo? Toggle(VehicleCaravan caravan)
    {
        bool on = On(caravan);
        if (!on && caravan.vehiclePather is { MovingNow: true }) return null;
        return new Command_Toggle
        {
            defaultLabel = "PhobosVehicleSystems_CaravanRunEngines".Translate(),
            defaultDesc = "PhobosVehicleSystems_CaravanRunEnginesDesc".Translate(),
            icon = SystemIcons.For("Phobos/VehicleSystems/Dash/EngineKey"),
            isActive = () => On(caravan),
            toggleAction = () => Set(caravan, !On(caravan)),
        };
    }
}
