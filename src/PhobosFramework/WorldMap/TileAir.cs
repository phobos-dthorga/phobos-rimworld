using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// How high a world tile stands, for anything the air's thinness matters to (D'thorga Framework 0.132.0; the rules are AirRule's). The
/// game gives every surface tile an elevation in metres above the sea (docs/development/world-elevation-and-descents.md); a local map
/// has no height of its own, so a map is as high as its tile. Only the planet's surface counts: in orbit a tile's "elevation" is the
/// layer's radius, and water reads as the sea.
/// </summary>
public static class TileAir
{
    /// <summary>The tile's height above the sea in metres: 0 for water, for a tile off the planet's surface and for no tile at all.</summary>
    public static float ElevationMetres(PlanetTile tile)
    {
        if (!tile.Valid || Find.WorldGrid == null || tile.LayerDef == null || tile.LayerDef.isSpace) return 0f;
        return Find.WorldGrid[tile] is SurfaceTile surface && surface.elevation > 0f ? surface.elevation : 0f;
    }

    /// <summary>The height of the tile a map stands on (a cave or other pocket map reads its parent's).</summary>
    public static float ElevationMetres(Map? map) => map == null ? 0f : ElevationMetres(map.Tile);

    /// <summary>The most tiles a leg's walk takes before it gives up: further than any flight in the game (authored).</summary>
    public const int MaxWalkTiles = 2000;

    static readonly List<PlanetTile> neighbours = new();
    static readonly List<PlanetTile> walked = new();

    /// <summary>The most legs <see cref="KeptLeg"/> keeps before it starts afresh (authored): a few hundred links' worth, a few hundred kB.</summary>
    public const int MostLegsKept = 4096;

    static readonly Dictionary<(PlanetTile From, PlanetTile To), PlanetTile[]?> keptLegs = new();
    static readonly List<PlanetTile> keptScratch = new();
    static Game? legsKeptFor;

    /// <summary>
    /// <see cref="WalkLeg"/>'s tiles, kept for the game once walked (Framework 0.617.1, the owner's recording of 10 Dec 2026: the radio's links
    /// between world tiles walked the same legs again at every look, 0.26 ms a tick). Only the path is kept: the tiles' centres never move in a
    /// game, while what stands on a tile is read afresh by the caller. Null where the walk is false. Never change the array returned.
    /// <para>Cost: one dictionary look once walked; the walk itself the first time.</para>
    /// </summary>
    public static PlanetTile[]? KeptLeg(PlanetTile from, PlanetTile to)
    {
        if (!ReferenceEquals(legsKeptFor, Current.Game))
        {
            keptLegs.Clear();
            legsKeptFor = Current.Game;
        }
        if (keptLegs.TryGetValue((from, to), out PlanetTile[]? kept)) return kept;
        if (Find.WorldGrid == null) return null;
        PlanetTile[]? leg = WalkLeg(from, to, keptScratch) ? keptScratch.ToArray() : null;
        if (keptLegs.Count >= MostLegsKept) keptLegs.Clear();
        keptLegs[(from, to)] = leg;
        return leg;
    }

    /// <summary>
    /// The highest ground on a straight leg between two surface tiles (D'thorga Framework 0.141.0, the cruising height between tiles): its
    /// highest tile of any kind and its highest mountainous one (NaN for none), both ends included. False, and nothing read, for a tile off
    /// the planet's surface or a walk that does not arrive.
    /// </summary>
    public static bool HighestOnLeg(PlanetTile from, PlanetTile to, out float highestMetres, out float highestMountainousMetres)
    {
        highestMetres = 0f;
        highestMountainousMetres = float.NaN;
        if (!WalkLeg(from, to, walked)) return false;
        Highest(walked, 0, walked.Count - 1, out highestMetres, out highestMountainousMetres);
        return true;
    }

    /// <summary>
    /// The tiles of a straight leg between two surface tiles, in order, both ends included (Framework 0.142.0, so a leg can be split where an
    /// aircraft is on it). The walk steps each time to the neighbour whose centre is nearest the far end, which follows the great circle a
    /// flight draws. False, and the list empty, for a tile off the planet's surface or a walk that does not arrive.
    /// </summary>
    public static bool WalkLeg(PlanetTile from, PlanetTile to, List<PlanetTile> tiles)
    {
        tiles.Clear();
        WorldGrid? grid = Find.WorldGrid;
        if (grid == null || !WorldPlaces.OnSurface(from) || !WorldPlaces.SameLayer(from, to)) return false;
        Vector3 target = grid.GetTileCenter(to);
        PlanetTile here = from;
        for (int step = 0; step <= MaxWalkTiles; step++)
        {
            tiles.Add(here);
            if (here == to) return true;
            PlanetTile next = StepToward(grid, here, target, neighbours);
            if (next == here) break;
            here = next;
        }
        tiles.Clear();
        return false;
    }

    /// <summary>
    /// One step of a leg's walk (Framework 0.352.0, so a picture that follows many legs to one place takes the very steps
    /// <see cref="WalkLeg"/> does): the neighbour of <paramref name="here"/> whose centre is nearest <paramref name="target"/>, a tile's
    /// centre, or <paramref name="here"/> itself when none is nearer. <paramref name="scratch"/> is filled with the tile's neighbours.
    /// </summary>
    public static PlanetTile StepToward(WorldGrid grid, PlanetTile here, Vector3 target, List<PlanetTile> scratch)
    {
        grid.GetTileNeighbors(here, scratch);
        PlanetTile next = here;
        float best = (grid.GetTileCenter(here) - target).sqrMagnitude;
        foreach (PlanetTile neighbour in scratch)
        {
            float distance = (grid.GetTileCenter(neighbour) - target).sqrMagnitude;
            if (distance < best)
            {
                best = distance;
                next = neighbour;
            }
        }
        return next;
    }

    /// <summary>The surface tile beneath a direction from the planet's middle (Framework 0.458.0), walked to from a surface tile near it or on the way there: the game's own search measures
    /// every tile of the planet.</summary>
    public static PlanetTile Beneath(PlanetTile from, Vector3 direction)
    {
        WorldGrid grid = Find.WorldGrid;
        Vector3 ground = direction.normalized * grid.Surface.Radius;
        for (int step = 0; step < MaxWalkTiles; step++)
        {
            PlanetTile next = StepToward(grid, from, ground, neighbours);
            if (next == from) break;
            from = next;
        }
        return from;
    }

    /// <summary>The highest ground among tiles <paramref name="first"/> to <paramref name="last"/> of a walk, both included: of any kind, and
    /// mountainous (NaN for none).</summary>
    public static void Highest(IReadOnlyList<PlanetTile> tiles, int first, int last, out float highestMetres, out float highestMountainousMetres)
    {
        highestMetres = 0f;
        highestMountainousMetres = float.NaN;
        for (int i = System.Math.Max(0, first); i <= last && i < tiles.Count; i++) Note(tiles[i], ref highestMetres, ref highestMountainousMetres);
    }

    static void Note(PlanetTile tile, ref float highest, ref float highestMountainous)
    {
        if (Find.WorldGrid[tile] is not SurfaceTile surface) return;
        float metres = surface.elevation > 0f ? surface.elevation : 0f;
        if (metres > highest) highest = metres;
        if (surface.hilliness >= Hilliness.Mountainous && (float.IsNaN(highestMountainous) || metres > highestMountainous)) highestMountainous = metres;
    }
}
