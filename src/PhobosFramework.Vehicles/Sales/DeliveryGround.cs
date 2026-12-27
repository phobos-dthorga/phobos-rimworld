using System.Linq;
using Phobos.Framework.Dispatches;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A place for an aircraft being delivered: where it lands, the way it faces, and whether that is one of the player's stands.</summary>
public readonly record struct DeliverySpot(IntVec3 Cell, Rot4 Rot, bool OnStand);

/// <summary>
/// Where an aircraft bought whole can be brought to at a home (D'thorga Framework; docs/development/vehicle-f35b.md, JK19: no pad or strip, no
/// delivery). One that can hover there sets down on a stand kept for nobody, first one whose floor takes its exhaust; that failing, and always for one
/// that cannot hover, it comes in along a clear strip. Every cell of the map may be looked at: for a window being opened or an hourly look, never for
/// each frame.
/// </summary>
public static class DeliveryGround
{
    /// <summary>The place for this aircraft on this map, which it need not be on yet; null for none.</summary>
    public static DeliverySpot? For(VehiclePawn vehicle, Map map)
    {
        if (vehicle.GetComp<CompPhobosFlight>() is not { } flight || DispatchPlace.IsSpace(map)) return null;
        bool hovers = !FlightRules.NeverHovers(vehicle) && LandingCheck.At(vehicle, map.Tile) != LandingCheck.Outcome.RunOn;
        if (hovers)
        {
            foreach (CompPhobosAircraftStand stand in AircraftStands.On(map).Where(static s => s.Assigned == null)
                .OrderBy(s => HotExhaust.WarningAt(vehicle, map, s.Cell, s.Facing) == null ? 0 : 1).ThenBy(static s => s.parent.thingIDNumber).ToList())
            {
                if (FlightRules.SpotRefusal(vehicle, stand.Cell, stand.Facing, forced: false, knowsGround: false, map) == null)
                    return new DeliverySpot(stand.Cell, stand.Facing, true);
            }
        }
        if (!hovers && !flight.CanRoll) return null;
        IntVec3 near = map.listerBuildings.allBuildingsColonist.FirstOrDefault(static b => b.def.IsCommsConsole)?.Position ?? map.Center;
        foreach ((IntVec3 start, Rot4 rot) in FlightRules.StripsNear(vehicle, near, flight.Props.LandingRollCells, flight.Props.needsBuiltFloor, byEnd: true, Rot4.North, map))
            return new DeliverySpot(start, rot, false);
        return null;
    }

    /// <summary>
    /// The place for one that is not made yet, and why there is none, as the order window and the hourly look ask. One is made for the question, with the
    /// fuel it would land with, and thrown away.
    /// </summary>
    public static (DeliverySpot? Spot, string? Refused) Look(PhobosAircraftSaleDef def, Map map)
    {
        if (DispatchPlace.IsSpace(map)) return (null, "PhobosSale_RefuseSpace".Translate(def.aircraft.LabelCap.Named("VEHICLE")).Resolve());
        VehiclePawn? sample = null;
        try
        {
            sample = VehicleSpawner.GenerateVehicle(def.aircraft, Faction.OfPlayer);
            if (sample != null)
            {
                AircraftSales.LightFuel(sample, def);
                if (For(sample, map) is { } spot) return (spot, null);
            }
        }
        finally
        {
            if (sample is { Destroyed: false }) sample.Destroy();
        }
        CompProperties_PhobosFlight props = def.Flight!;
        string key = props.canHover ? "PhobosSale_RefuseGround" : props.needsBuiltFloor ? "PhobosSale_RefuseRunway" : "PhobosSale_RefuseStrip";
        return (null, key.Translate(def.aircraft.LabelCap.Named("VEHICLE"), props.LandingRollCells.Named("CELLS")).Resolve());
    }

    /// <summary>Why there is no place for it now, or null.</summary>
    public static string? Refusal(PhobosAircraftSaleDef def, Map map) => Look(def, map).Refused;
}
