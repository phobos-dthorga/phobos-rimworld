using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>One stretch between two places: its tiles in order, and how long it is, in tiles.</summary>
readonly struct FlightStretch
{
    public readonly IReadOnlyList<PlanetTile> Tiles;
    public readonly float Length;

    public FlightStretch(IReadOnlyList<PlanetTile> tiles, float length)
    {
        Tiles = tiles;
        Length = length;
    }
}

/// <summary>
/// The way an aircraft still has to fly, stretch by stretch, and the fuel it takes flown at the heights <see cref="CruiseHeight"/> gives it (Framework
/// 0.989.0, from <see cref="ColdFuel"/>): what a crew works out before it flies lower, turns for land or takes up a journey.
/// </summary>
static class FlightWay
{
    /// <summary>The stretches from the tile beneath it to the end of its way; null where one cannot be walked.</summary>
    public static List<FlightStretch>? Of(AerialVehicleInFlight flight, PlanetTile under)
    {
        var tiles = new List<PlanetTile>(flight.flightPath.Path.Count);
        foreach (FlightNode node in flight.flightPath.Path) tiles.Add(node.Tile);
        return Of(flight, under, tiles);
    }

    /// <summary>The same by way of these places instead of its own.</summary>
    public static List<FlightStretch>? Of(AerialVehicleInFlight flight, PlanetTile under, IReadOnlyList<PlanetTile> places)
    {
        var way = new List<FlightStretch>();
        PlanetTile from = under;
        Vector3 at = flight.DrawPos;
        foreach (PlanetTile place in places)
        {
            Vector3 there = Find.WorldGrid.GetTileCenter(place);
            // The first starts somewhere new at every look, so it is walked and not kept.
            IReadOnlyList<PlanetTile>? tiles = way.Count == 0 ? Walked(from, place) : TileAir.KeptLeg(from, place);
            if (tiles == null) return null;
            way.Add(new FlightStretch(tiles, WorldGlide.TilesBetween(at, there)));
            from = place;
            at = there;
        }
        return way.Count == 0 ? null : way;
    }

    public static List<PlanetTile>? Walked(PlanetTile from, PlanetTile to)
    {
        var tiles = new List<PlanetTile>();
        return TileAir.WalkLeg(from, to, tiles) ? tiles : null;
    }

    /// <summary>The fuel a way takes flown so, units; not a number where a stretch of it cannot be flown. One whose cruising height is not worked out takes what
    /// its author made it take.</summary>
    public static double FuelFor(VehiclePawn vehicle, IReadOnlyList<FlightStretch> way, ColdFlight? cold)
    {
        double units = 0;
        foreach (FlightStretch stretch in way)
        {
            CruiseLeg? leg = CruiseHeight.LegOver(vehicle, stretch.Tiles, cold, relighting: false);
            if (leg is { Flyable: false }) return double.NaN;
            units += CruiseHeight.PlainFuel(vehicle, stretch.Length) * (leg?.FuelPerDistance ?? 1);
        }
        return units;
    }

    /// <summary>The fuel it can burn before it lands, units: the tank's, and what it carries aboard where it may set down and pour it in.</summary>
    public static double FuelToBurn(VehiclePawn vehicle, CompPhobosVehicleSystems comp) =>
        (vehicle.CompFueledTravel?.Fuel ?? 0f) + (comp.RefuelFromCargo ? CargoRefuel.CarriedAboard(vehicle) : 0);
}
