using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using RimWorld.Planet;
using UnityEngine;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The world tile beneath an aircraft in flight (Framework 0.403.1). The flight's own Tile is the last waypoint it reached, and Vehicle
/// Framework's nearest-tile look measures every tile of the planet until one is near enough. This walks there from where the aircraft was last
/// asked about, or from its last waypoint the first time.
/// <para>Cost: the neighbours of each tile crossed since the last ask, and of the tile it is over. Nothing is saved.</para>
/// </summary>
public static class FlightPlace
{
    /// <summary>The most flights remembered before the list starts afresh (authored: far more than are ever in the air at once).</summary>
    const int MostKept = 64;

    static readonly Dictionary<AerialVehicleInFlight, PlanetTile> last = new();
    static readonly List<PlanetTile> neighbours = new();

    /// <summary>The tile an aircraft is over now; invalid when there is none.</summary>
    public static PlanetTile TileUnder(AerialVehicleInFlight flight)
    {
        WorldGrid grid = Find.WorldGrid;
        Vector3 over = flight.DrawPos;
        if (!last.TryGetValue(flight, out PlanetTile here)) here = flight.Tile;
        if (!WorldPlaces.OnSurface(here)) return WorldHelper.GetNearestTile(over);
        Vector3 ground = over.normalized * grid.Surface.Radius;
        for (int step = 0; step < TileAir.MaxWalkTiles; step++)
        {
            PlanetTile next = TileAir.StepToward(grid, here, ground, neighbours);
            if (next == here) break;
            here = next;
        }
        if (last.Count >= MostKept && !last.ContainsKey(flight)) last.Clear();
        last[flight] = here;
        return here;
    }
}
