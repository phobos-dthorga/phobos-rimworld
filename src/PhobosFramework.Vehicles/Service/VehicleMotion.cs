using RimWorld.Planet;
using Vehicles;
using Vehicles.World;

namespace Phobos.VehicleSystems;

/// <summary>Whether a vehicle is under way, on a map or in a caravan on the world map. The one place this is asked, so every system agrees on it.</summary>
public static class VehicleMotion
{
    public static bool Moving(VehiclePawn vehicle) =>
        vehicle.GetVehicleCaravan() is { } caravan ? caravan.vehiclePather is { MovingNow: true } : vehicle.vehiclePather is { Moving: true };

    /// <summary>Whether a caravan is travelling now: a convoy by Vehicle Framework's own pather, a caravan on foot by the game's (Framework
    /// 0.353.0, moved here from RoadWork in 0.399.0). Paused for the night or a halt is not travelling.</summary>
    public static bool Moving(Caravan caravan) =>
        caravan is VehicleCaravan vehicles ? vehicles.vehiclePather?.MovingNow == true : caravan.pather?.MovingNow == true;

    /// <summary>
    /// Whether a vehicle is at rest, for every "not while it is moving" refusal (Framework 0.399.0; the owner's card of 1 Dec 2026, "yes,
    /// everywhere"): not under way and not in the air. Being drafted is not part of it: a feature that also refuses a drafted vehicle (visits,
    /// service work, bunks) says so itself.
    /// </summary>
    public static bool AtRest(VehiclePawn vehicle) => !Moving(vehicle) && !OnMapFlight.Airborne(vehicle);
}
