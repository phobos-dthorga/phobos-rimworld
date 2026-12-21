using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// Which tile of the planet a point lies in, for a picture painted point by point (Radio 0.184.0 in the mail's map; in the UI kit since Framework 0.844.0, LC40 in docs/development/launch-control.md). It keeps the
/// tile the last point was in with those around it, as the next point is nearly always in one of them, and walks to any other by way of nearer ones. On trial until launch control uses it (docs/modding/stability.md).
/// </summary>
public sealed class KitNearestTile(PlanetLayer layer)
{
    readonly List<PlanetTile> around = new();
    readonly Globe3[] aroundAt = new Globe3[8];
    int count;

    /// <summary>The tile, by its number; -1 before the first point.</summary>
    public int Tile { get; private set; } = -1;
    /// <summary>The middle of the tile, as a direction from the planet's own.</summary>
    public Globe3 At { get; private set; }
    /// <summary>Radians from its middle to its neighbours' on average.</summary>
    public double Spacing { get; private set; }
    /// <summary>The cosine of the last point's distance from the tile's middle.</summary>
    public double Own { get; private set; }
    /// <summary>The cosine of the last point's distance from the middle of the nearest neighbour.</summary>
    public double Next { get; private set; }

    /// <summary>A tile's middle, as a direction from the planet's own.</summary>
    public static Globe3 AtOf(PlanetTile tile)
    {
        Vector3 centre = Find.WorldGrid.GetTileCenter(tile);
        return new Globe3(centre.x, centre.y, centre.z).Unit;
    }

    /// <summary>Goes to the tile a point lies in; false where there is none: a world made in part ends somewhere.</summary>
    public bool Reach(Globe3 at)
    {
        if (Tile < 0) Enter(StartTile());
        Own = at.Dot(At);
        // The planet has no corner to be caught in.
        for (int steps = 0; ; steps++)
        {
            int nearest = -1;
            Next = -2;
            for (int i = 0; i < count; i++)
            {
                double dot = at.Dot(aroundAt[i]);
                if (dot <= Next) continue;
                Next = dot;
                nearest = i;
            }
            if (nearest < 0 || Next <= Own || steps > 4000) break;
            Enter(around[nearest].tileId);
            Own = at.Dot(At);
        }
        return System.Math.Acos(System.Math.Min(1, Own)) <= Spacing * 0.75;
    }

    int StartTile()
    {
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && map.Tile.Valid && map.Tile.Layer == layer) return map.Tile.tileId;
        return 0;
    }

    void Enter(int into)
    {
        Tile = into;
        At = AtOf(new PlanetTile(into, layer));
        layer.GetTileNeighbors(into, around);
        count = Mathf.Min(around.Count, aroundAt.Length);
        Spacing = 0;
        for (int i = 0; i < count; i++)
        {
            aroundAt[i] = AtOf(around[i]);
            Spacing += System.Math.Acos(System.Math.Min(1, At.Dot(aroundAt[i]))) / count;
        }
        if (Spacing <= 0) Spacing = layer.AverageTileSize / layer.Radius;
    }
}
