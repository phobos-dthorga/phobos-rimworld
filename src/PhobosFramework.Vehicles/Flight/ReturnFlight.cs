using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;
using Phobos.Framework.Vehicles.Rules;

namespace Phobos.VehicleSystems;

/// <summary>
/// An aircraft's way home to the spot it took off from, after a job on a tile with no map (Framework 0.345.0, taken out of the airdrop so the
/// medevac shares it): the flight there, landing on the cell and facing it left, when home is another place it has the fuel for; else it
/// comes down as a caravan where it is.
/// </summary>
public static class ReturnFlight
{
    /// <summary>Fuel kept in hand over a leg's need: the airdrop's 15% (authored, Framework 0.288.0).</summary>
    public static readonly float FuelMargin = (float)BingoRule.Return.Margin;

    /// <summary>Whether the aircraft has the fuel for <paramref name="legs"/> legs between two tiles, with the margin.</summary>
    public static bool EnoughFuel(VehiclePawn vehicle, PlanetTile from, PlanetTile to, int legs = 1)
    {
        if (vehicle.CompFueledTravel is not { } fuel || vehicle.CompVehicleLauncher is not { } launcher) return true;
        return BingoRule.Return.Enough(fuel.Fuel, launcher.FuelNeededToLaunchAtDist(WorldPlaces.TilesApart(from, to)), legs);
    }

    /// <summary>The journey home and how it lands there, when home is another place it has the fuel for; else nothing (it stays).</summary>
    public static (List<FlightNode>?, IArrivalAction?) Home(VehiclePawn vehicle, MapParent? home, IntVec3 cell, Rot4 rot, PlanetTile from)
    {
        if (home is not { HasMap: true } || home.Tile == from || !EnoughFuel(vehicle, from, home.Tile)) return (null, null);
        return (new List<FlightNode> { new(new GlobalTargetInfo(home.Tile)) }, Landing(vehicle, home, cell, rot));
    }

    /// <summary>
    /// How it lands at home (Framework 0.891.0; docs/development/aircraft-orders.md, AO5): on its stand there when it has one, else on this cell,
    /// else where it last took off from there; as a caravan at that place when none is known.
    /// </summary>
    public static IArrivalAction Landing(VehiclePawn vehicle, MapParent home, IntVec3 cell, Rot4 rot)
    {
        // Every way home passes here (JT13): too heavy to come straight down at the end of it, the player is told as it turns for home.
        if (vehicle.GetComp<CompPhobosFlight>() is { } flight && From(vehicle) is { Valid: true } from)
            flight.LookAhead(home, CompPhobosFlight.WorldFuelBetween(vehicle, from, home.Tile));
        if (home.Map is { } map && AircraftHome.SpotOn(vehicle, map, cell, rot) is { } spot) return new ArrivalAction_PhobosComeHome(vehicle, home, spot.Cell, spot.Rot);
        return new ArrivalAction_LandToCaravan(vehicle);
    }

    /// <summary>Where it is now: its map's tile, or the tile it is over between places.</summary>
    static PlanetTile From(VehiclePawn vehicle) =>
        vehicle.Spawned ? vehicle.Map.Tile : vehicle.ParentHolder is AerialVehicleInFlight flight ? FlightPlace.TileUnder(flight) : PlanetTile.Invalid;

    /// <summary>After a job on a tile: on home, or down where it is as a caravan when it lacks the fuel (as the C-17 does).</summary>
    public static void FlyHome(VehiclePawn vehicle, AerialVehicleInFlight? flight, PlanetTile from, MapParent? home, IntVec3 cell, Rot4 rot)
    {
        if (flight == null) return;
        (List<FlightNode>? nodes, IArrivalAction? action) = Home(vehicle, home, cell, rot, from);
        if (nodes != null && action != null)
        {
            flight.OrderFlyToTiles(nodes, action);
            return;
        }
        Messages.Message("PhobosAirdrop_MsgNoFuelHome".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.NegativeEvent);
        flight.SwitchToCaravan();
    }
}
