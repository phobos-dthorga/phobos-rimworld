using Phobos.Framework.Emitters;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Where a device carried by a vehicle is (GAT9): on a map, its cell and its height over the ground there; over the world map, the tile it
/// is over and its height above that tile's plain. Derived each time it is asked, never saved.
/// </summary>
public readonly struct DevicePlace
{
    /// <summary>The map it is on, or null over the world map.</summary>
    public readonly Map? map;
    /// <summary>On a map: the cell it stands over.</summary>
    public readonly IntVec3 cell;
    /// <summary>The world tile it is on or over: the map's tile on a map.</summary>
    public readonly PlanetTile tile;
    /// <summary>Its height over the ground beneath it, in metres: its mount on a vehicle standing, a mast raised at a halt, or the height flown.</summary>
    public readonly double heightMetres;
    /// <summary>Whether its vehicle is in the air.</summary>
    public readonly bool airborne;

    public DevicePlace(Map? map, IntVec3 cell, PlanetTile tile, double heightMetres, bool airborne)
    {
        this.map = map;
        this.cell = cell;
        this.tile = tile;
        this.heightMetres = heightMetres;
        this.airborne = airborne;
    }

    /// <summary>Nowhere: the vehicle is neither on a map, in a convoy nor in flight (inside a shuttle's hold, a pod, a grave).</summary>
    public static readonly DevicePlace Nowhere = new(null, IntVec3.Invalid, PlanetTile.Invalid, 0.0, false);

    public bool OnMap => map != null;
    public bool Valid => map != null || tile.Valid;
}

/// <summary>
/// A device carried by a vehicle (GAT9 in docs/development/frameworks-to-gather-2026-12-06.md, slice 10 of the 6 Dec 2026 round): a radar, a
/// jammer, a radio, anything a fitting carries and that works where the vehicle is. Three things, kept once for every such device:
/// <list type="bullet">
/// <item><b>Where it is</b> (<see cref="PlaceOf"/>): its cell and height when the vehicle stands on a map; in flight on the world map, the
/// tile beneath (<see cref="FlightPlace.TileUnder"/>, or the centre of a station held) at the cruising height over that tile's plain
/// (<see cref="TileAir"/>); in a convoy, the convoy's tile at the mount's height, raised by a mast put up at a halt (<see cref="ConvoyRadio.Mast"/>).</item>
/// <item><b>Whether it works</b> (<see cref="Works"/>, <see cref="WhyNot"/>): its fitting on a standing part, and its feed met (its load
/// running), through <see cref="Feeds"/>.</item>
/// <item><b>What it costs</b>: its power is a switchable electrical load with real amps (<see cref="ElectricalLoadSpec"/>; its switch is the
/// on/standby switch), so the alternator's fuel with the engine running, and the battery with it off, come from the electrical model; and
/// its wear by running hours is the load's own <see cref="ElectricalLoadSpec.wearRole"/> and <see cref="ElectricalLoadSpec.wearSharePerHour"/>,
/// applied at each look of the vehicle's systems while the load runs. The owner's running costs (6 Dec 2026): "players will be discouraged
/// from running RADAR sets in their vehicles while parked because not only will it cause wear and tear for their vehicles, but likely
/// consume fuel and battery as well."</item>
/// </list>
/// <para>Cost: a device that is off or on standby costs nothing here (its load is not running, so nothing wears). Asking where one is reads
/// the vehicle's holder, and in flight one walk of the tiles crossed since the last ask; a device's own work runs at its colony twin's
/// intervals, decided by the device.</para>
/// </summary>
public static class VehicleDevices
{
    /// <summary>
    /// Where a device mounted <paramref name="mountMetres"/> above the ground on this vehicle is now. On a map an aircraft in the air there
    /// is taken at its cruising height (agent's default: Vehicle Framework draws it over the map with no height of its own); a convoy's
    /// mast adds to the mount.
    /// </summary>
    public static DevicePlace PlaceOf(VehiclePawn vehicle, float mountMetres)
    {
        if (vehicle.Spawned && vehicle.Map is { } map)
        {
            bool up = OnMapFlight.Airborne(vehicle);
            double height = up ? System.Math.Max(mountMetres, CruiseMetresOver(vehicle, map.Tile)) : mountMetres;
            return new DevicePlace(map, vehicle.Position, map.Tile, height, up);
        }
        if (FlightOf(vehicle) is { } flight)
        {
            PlanetTile tile = HoldStation.Holding(flight) && HoldStation.Of(flight) is { } hold ? hold.Centre : FlightPlace.TileUnder(flight);
            if (!tile.Valid) return DevicePlace.Nowhere;
            return new DevicePlace(null, IntVec3.Invalid, tile, System.Math.Max(0.0, CruiseMetresOver(vehicle, tile)), flight.Flying);
        }
        if (vehicle.GetVehicleCaravan() is { } convoy && convoy.Tile.Valid)
            return new DevicePlace(null, IntVec3.Invalid, convoy.Tile, mountMetres + ConvoyRadio.Mast(convoy), false);
        return DevicePlace.Nowhere;
    }

    /// <summary>The flight this aircraft is in on the world map, or null.</summary>
    public static AerialVehicleInFlight? FlightOf(VehiclePawn vehicle) => vehicle.ParentHolder switch
    {
        AerialVehicleInFlight flight => flight,
        ThingOwner { Owner: AerialVehicleInFlight flight } => flight,
        _ => null,
    };

    /// <summary>Its cruising height over a tile's plain, in metres.</summary>
    static double CruiseMetresOver(VehiclePawn vehicle, PlanetTile tile) =>
        AirCombat.TrackCruiseMetres(vehicle, AirCombat.Track(vehicle), out _) - TileAir.ElevationMetres(tile);

    /// <summary>Whether the fitting granting this device is on a standing part and its feed is met now (its load running, where it has one).</summary>
    public static bool Works(VehiclePawn vehicle, string grant) => Feeds.Works(vehicle, grant);

    /// <summary>Why the device the vehicle carries does not work now, in words for the player, or null when it works or none is carried.</summary>
    public static string? WhyNot(VehiclePawn vehicle, string grant, string what) => Feeds.WhyNot(vehicle, grant, what);

    /// <summary>
    /// The device as an emitter (GAT5) where it is now: on a map at its cell, over the world map at its tile and height. Its <c>on</c> is
    /// whether it works; a reader takes what concerns it.
    /// </summary>
    public static Emitter AsEmitter(VehiclePawn vehicle, DevicePlace place, EmitterUse use, float watts, System.Collections.Generic.IReadOnlyList<FloatRange>? mhz,
        float gainDbi, bool on, float jamRadius = 0f) =>
        new(place.OnMap ? place.cell.ToVector3Shifted() : Vector3.zero, place.OnMap ? PlanetTile.Invalid : place.tile, place.heightMetres, vehicle.Faction, vehicle, use, jamRadius, watts, mhz, gainDbi, on);
}
