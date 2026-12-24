using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>One crew of aircraft on its way by air. Saved while it flies.</summary>
public sealed class LineFlight : IExposable
{
    public VehicleCaravan? convoy;
    public PlanetTile to = PlanetTile.Invalid;
    /// <summary>The ticks left to the next tile.</summary>
    public float left;
    /// <summary>Why it stands, or null while it flies; worked out at each step, not saved.</summary>
    public string? held;

    public void ExposeData()
    {
        Scribe_References.Look(ref convoy, "PhobosFlightConvoy");
        Scribe_Values.Look(ref to, "PhobosFlightTo", PlanetTile.Invalid);
        Scribe_Values.Look(ref left, "PhobosFlightLeft");
    }
}

/// <summary>
/// A crew that is all in aircraft flies along a line (Framework 0.896.0; docs/development/world-lines.md, WL19; the owner's card of 22 Dec 2026): from tile to tile at the aircraft's own speed between
/// places, over whatever lies below, for the fuel it burns in flight. Vehicle Framework moves a caravan over the ground only, and flies one aircraft at a time from place to place, so this keeps the
/// way itself. With a truck or anybody on foot along, nothing here applies. It costs nothing while nobody flies.
/// </summary>
public sealed class WorldComponent_PhobosLineFlights : WorldComponent
{
    const int Step = 15;

    List<LineFlight> flights = new();

    public WorldComponent_PhobosLineFlights(World world) : base(world) { }

    static readonly KeptWorldPart<WorldComponent_PhobosLineFlights> kept = new();

    static WorldComponent_PhobosLineFlights? Current => kept.Get();

    public static LineFlight? Of(VehicleCaravan convoy) => Current is { flights: { Count: > 0 } all } ? all.FirstOrDefault(flight => flight.convoy == convoy) : null;

    /// <summary>
    /// Sends a crew by air. False for one that is not all in aircraft that can, and for one that would come down in the sea for want of fuel; over land it may set off and say that it runs low.
    /// </summary>
    public static bool Send(VehicleCaravan convoy, PlanetTile to)
    {
        if (Current is not { } flying || !WorldPlaces.OnSurface(to) || to.Layer != convoy.Tile.Layer || !LineMachines.Flies(convoy)) return false;
        List<PlanetTile> way = Way(convoy.Tile, to);
        if (way.Count == 0 || way[way.Count - 1] != to) return false;
        if (way.Any(WorldLineRoutes.Water) && !convoy.VehiclesListForReading.TrueForAll(vehicle => LineMachines.HasFuelFor(vehicle, way.Count, TicksPerTile(convoy)))) return false;
        convoy.vehiclePather.StopDead();
        flying.flights.RemoveAll(flight => flight.convoy == convoy);
        flying.flights.Add(new LineFlight { convoy = convoy, to = to, left = TicksPerTile(convoy) });
        return true;
    }

    /// <summary>The slowest sets the pace.</summary>
    static float TicksPerTile(VehicleCaravan convoy) =>
        convoy.VehiclesListForReading.Max(static vehicle => (float)AirHopRule.TicksPerTile(vehicle.CompVehicleLauncher?.FlightSpeed ?? 0f));

    static readonly List<PlanetTile> around = new();

    /// <summary>The neighbour that lies nearest to where it goes.</summary>
    static PlanetTile Next(PlanetTile from, PlanetTile to)
    {
        WorldGrid grid = Find.WorldGrid;
        Vector3 end = grid.GetTileCenter(to);
        around.Clear();
        grid.GetTileNeighbors(from, around);
        (PlanetTile best, float nearest) = (PlanetTile.Invalid, (grid.GetTileCenter(from) - end).sqrMagnitude);
        foreach (PlanetTile tile in around)
        {
            float far = (grid.GetTileCenter(tile) - end).sqrMagnitude;
            if (far < nearest) (best, nearest) = (tile, far);
        }
        return best;
    }

    static List<PlanetTile> Way(PlanetTile from, PlanetTile to)
    {
        var way = new List<PlanetTile>();
        for (PlanetTile at = Next(from, to); at.Valid; at = Next(at, to)) way.Add(at);
        return way;
    }

    public override void WorldComponentTick()
    {
        if (flights.Count == 0 || Find.TickManager.TicksGame % Step != 0) return;
        for (int i = flights.Count - 1; i >= 0; i--)
            if (!Advance(flights[i])) flights.RemoveAt(i);
    }

    /// <summary>One step. False once it has arrived, or has been given something else to do.</summary>
    static bool Advance(LineFlight flight)
    {
        if (flight.convoy is not { Destroyed: false } convoy || convoy.vehiclePather.Moving || convoy.Tile == flight.to || !LineMachines.AllAircraft(convoy)) return false;
        // Nobody stops for the night, or for a tank that runs low, over the sea.
        bool atSea = WorldLineRoutes.Water(convoy.Tile);
        flight.held = atSea ? null : LineMachines.WhyGrounded(convoy);
        if (flight.held != null || !atSea && convoy.NightResting) return true;
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading) LineMachines.BurnInFlight(vehicle, Step);
        flight.left -= Step;
        if (flight.left > 0f) return true;
        PlanetTile next = Next(convoy.Tile, flight.to);
        if (!next.Valid) return false;
        convoy.Tile = next;
        // Its own way of travelling must not go on from the tile it stood on before.
        convoy.vehiclePather.StopDead();
        if (next != flight.to)
        {
            flight.left += TicksPerTile(convoy);
            return true;
        }
        if (Seen.Wants("vehicles.line-flight", convoy.LeadVehicle)) Seen.Note("vehicles.line-flight", convoy.LeadVehicle, WorldPlaces.Describe(next));
        return false;
    }

    public override void ExposeData()
    {
        // Nothing is written while nobody flies.
        if (Scribe.mode != LoadSaveMode.Saving || flights.Count > 0) Scribe_Collections.Look(ref flights, "PhobosLineFlights", LookMode.Deep);
        flights ??= new List<LineFlight>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) flights.RemoveAll(static flight => flight?.convoy == null || !flight.to.Valid);
    }
}
