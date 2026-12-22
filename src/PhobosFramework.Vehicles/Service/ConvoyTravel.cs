using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld.Planet;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Tells the Framework's caravan rules about convoys (Framework 0.455.0): who rides in the vehicles, whether they drive, and how they are sent on, as Vehicle Framework moves them by a pather
/// of its own. Filled once, at start-up.
/// </summary>
[StaticConstructorOnStartup]
public static class ConvoyTravel
{
    static ConvoyTravel()
    {
        CaravanTravel.Aboard = static caravan => caravan is VehicleCaravan convoy ? convoy.VehiclesListForReading.SelectMany(static vehicle => vehicle.AllPawnsAboard) : Enumerable.Empty<Pawn>();
        CaravanTravel.ConvoyMoving = static caravan => caravan is VehicleCaravan ? VehicleMotion.Moving(caravan) : null;
        CaravanTravel.ConvoyUnderWay = static caravan => caravan is VehicleCaravan convoy ? convoy.vehiclePather is { Moving: true } : null;
        CaravanTravel.ConvoyStuck = static caravan => caravan is VehicleCaravan convoy ? LineMachines.WhyStill(convoy) : null;
        // Its own check of whether it can get there comes first: the pather, asked for the impossible, also stops what it was doing.
        CaravanTravel.SendConvoy = static (caravan, tile) => caravan is VehicleCaravan convoy
            ? WorldVehiclePathGrid.Instance.reachability.CanReach(convoy, tile) && convoy.vehiclePather.StartPath(tile, null, repathImmediately: true) : null;
    }
}
