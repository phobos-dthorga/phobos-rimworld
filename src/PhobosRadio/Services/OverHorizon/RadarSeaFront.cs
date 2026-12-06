using System.Collections.Generic;
using Phobos.Framework.Persistence;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Which way the sea lies from an over-the-horizon site (slice 36 of the 6 Dec 2026 round; GAT13 in docs/development/frameworks-to-gather-2026-12-06.md):
/// the headings of the ocean tiles beside it. A look whose bearing goes out within 45° of one of them has the sea in front, and that half gains by
/// <see cref="SeaFrontRule"/>. Both halves count, the sender and the receiver, each by its own coast.
/// <para>The record named the engine's <c>World.CoastDirectionAt</c>; it picks one of the ocean sides at random by the tile, so a site with sea on two
/// sides would gain on one only. This reads every ocean neighbour instead [A changed by the agent].</para>
/// <para>Cost: the neighbours of a site's tile, worked out once a day and kept; a few comparisons for each look, which run once an hour.</para>
/// </summary>
public static class RadarSeaFront
{
    /// <summary>Within how many degrees of the sea's heading a look counts as going out over it [A].</summary>
    public const float WithinDegrees = 45f;

    static readonly TickCache<int, List<float>> seaHeadings = new(GenDate.TicksPerDay, 64);
    static readonly List<PlanetTile> neighbours = new();

    /// <summary>Whether a look from this site on this bearing goes out over the sea.</summary>
    public static bool Faces(WorldObject_PhobosRadarSite site, float bearing) => Faces(seaHeadings.Get(site.ID, _ => SeaHeadings(site.Tile)), bearing);

    /// <summary>Whether a site at this tile, looking this way, faces the sea (for the founding window).</summary>
    public static bool Faces(PlanetTile tile, float bearing) => Faces(SeaHeadings(tile), bearing);

    static bool Faces(List<float> headings, float bearing)
    {
        foreach (float heading in headings)
            if (System.Math.Abs(OverHorizonRule.Off(bearing, heading)) <= WithinDegrees) return true;
        return false;
    }

    static List<float> SeaHeadings(PlanetTile tile)
    {
        var headings = new List<float>();
        if (!tile.Valid) return headings;
        WorldGrid grid = Find.WorldGrid;
        grid.GetTileNeighbors(tile, neighbours);
        foreach (PlanetTile next in neighbours)
            if (grid[next].PrimaryBiome == BiomeDefOf.Ocean) headings.Add(grid.GetHeadingFromTo(tile, next));
        return headings;
    }
}
