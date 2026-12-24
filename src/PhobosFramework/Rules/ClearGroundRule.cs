using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A footprint's cells about the cell it stands on: how far it reaches each way, both ends included.</summary>
public readonly record struct Reach(int MinX, int MinZ, int MaxX, int MaxZ)
{
    /// <summary>The same footprint run on for so many cells in a direction: a strip.</summary>
    public Reach Run(int dx, int dz, int cells) => new(
        MinX + Math.Min(0, dx * cells), MinZ + Math.Min(0, dz * cells), MaxX + Math.Max(0, dx * cells), MaxZ + Math.Max(0, dz * cells));
}

/// <summary>
/// Which cells of a map are clear, counted once so that any rectangle is answered at once (Framework 0.891.0; docs/development/aircraft-orders.md,
/// AO2 and AO3): a summed table, built in one pass over the cells. Game-free.
/// </summary>
public sealed class ClearGround
{
    readonly int[] blocked;
    readonly int stride;

    public int Width { get; }
    public int Height { get; }

    public ClearGround(int width, int height, Func<int, int, bool> clear)
    {
        Width = width;
        Height = height;
        stride = width + 1;
        blocked = new int[stride * (height + 1)];
        for (int z = 0; z < height; z++)
        {
            int row = 0;
            for (int x = 0; x < width; x++)
            {
                if (!clear(x, z)) row++;
                blocked[(z + 1) * stride + x + 1] = blocked[z * stride + x + 1] + row;
            }
        }
    }

    /// <summary>Whether every cell of a footprint standing here is on the map and clear.</summary>
    public bool Clear(int x, int z, Reach reach)
    {
        int minX = x + reach.MinX, minZ = z + reach.MinZ, maxX = x + reach.MaxX, maxZ = z + reach.MaxZ;
        if (minX < 0 || minZ < 0 || maxX >= Width || maxZ >= Height) return false;
        return blocked[(maxZ + 1) * stride + maxX + 1] - blocked[minZ * stride + maxX + 1] - blocked[(maxZ + 1) * stride + minX] + blocked[minZ * stride + minX] == 0;
    }
}

/// <summary>A strip: the cell it starts at and the heading of four it runs (0 north, 1 east, 2 south, 3 west).</summary>
public readonly record struct StripPlace(int X, int Z, int Facing);

/// <summary>
/// Looks for the nearest clear strip to a place (Framework 0.891.0; docs/development/aircraft-orders.md, AO2 and AO5): ring by ring outwards, so the
/// nearest come first and a caller that takes the first it likes pays only for the rings it looked at. Game-free.
/// </summary>
public static class StripSearchRule
{
    static readonly int[] StepX = { 0, 1, 0, -1 };
    static readonly int[] StepZ = { 1, 0, -1, 0 };

    /// <summary>
    /// The clear strips of so many cells, nearest to (<paramref name="nearX"/>, <paramref name="nearZ"/>) first: by where they start, or with
    /// <paramref name="byEnd"/> by where they end (a landing that taxis on from there). <paramref name="body"/> is the aircraft's footprint for
    /// each heading, and <paramref name="firstFacing"/> the heading looked at first in each place.
    /// </summary>
    public static IEnumerable<StripPlace> Nearest(ClearGround ground, IReadOnlyList<Reach> body, int cells, int nearX, int nearZ, bool byEnd, int firstFacing = 0)
    {
        var strips = new Reach[4];
        for (int f = 0; f < 4; f++) strips[f] = body[f].Run(StepX[f], StepZ[f], cells);
        int most = Math.Max(Math.Max(nearX, ground.Width - 1 - nearX), Math.Max(nearZ, ground.Height - 1 - nearZ));
        for (int ring = 0; ring <= most; ring++)
        {
            for (int dz = -ring; dz <= ring; dz++)
            {
                // The whole row at the top and bottom of the ring, only its two ends between.
                int step = dz == -ring || dz == ring || ring == 0 ? 1 : 2 * ring;
                for (int dx = -ring; dx <= ring; dx += step)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        int f = (firstFacing + i) % 4;
                        int x = nearX + dx - (byEnd ? StepX[f] * cells : 0), z = nearZ + dz - (byEnd ? StepZ[f] * cells : 0);
                        if (ground.Clear(x, z, strips[f])) yield return new StripPlace(x, z, f);
                    }
                }
            }
        }
    }
}
