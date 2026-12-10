using System;
using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// The water a boat needs beyond her berth (working boats, WB16; docs/development/working-boats.md): a basin to turn in, and a way out to the
/// map's edge. Game-free, on a grid of open cells (water with nothing built on it), row by row. Never saved; worked out only while a mooring post
/// is placed or selected.
/// <para>A cell's <b>clearance</b> is how far it is from the nearest closed cell, counting a step to any of the eight cells round it, so a cell
/// of clearance d has a clear square of side 2d - 1 centred on it. Beyond the map's edge is open water: a boat sails off it. A hull of beam B
/// passes a cell with a clear square at least B wide, and turns where the square is at least her length.</para>
/// </summary>
public static class WaterwayRule
{
    /// <summary>Clearance for an open cell with nothing closed anywhere on the map.</summary>
    public const int Unbounded = int.MaxValue / 2;

    /// <summary>The clearance a cell needs for a width of this many cells: the clear square of side 2d - 1 must be at least that wide.</summary>
    public static int Needed(int width) => Math.Max(1, (width + 2) / 2);

    /// <summary>Each cell's clearance: 0 for a closed cell, else the steps to the nearest closed one (a multi-source search from every closed cell).</summary>
    public static int[] Clearance(bool[] open, int width, int height)
    {
        var clearance = new int[open.Length];
        var queue = new Queue<int>();
        for (int i = 0; i < open.Length; i++)
        {
            if (open[i]) clearance[i] = Unbounded;
            else
            {
                clearance[i] = 0;
                queue.Enqueue(i);
            }
        }
        while (queue.Count > 0)
        {
            int at = queue.Dequeue(), x = at % width, z = at / width, next = clearance[at] + 1;
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, nz = z + dz;
                    if ((dx == 0 && dz == 0) || nx < 0 || nz < 0 || nx >= width || nz >= height) continue;
                    int n = nz * width + nx;
                    if (clearance[n] <= next) continue;
                    clearance[n] = next;
                    queue.Enqueue(n);
                }
            }
        }
        return clearance;
    }

    /// <summary>
    /// The shortest way from any start cell to the map's edge through cells with at least this clearance, start to edge, or null when there is none.
    /// Steps go to the four cells beside, so the way drawn is a line a player can follow.
    /// </summary>
    public static List<int>? WayOut(int[] clearance, int width, int height, IEnumerable<int> starts, int need) =>
        Search(clearance, width, height, starts, need, at => OnEdge(at, width, height));

    /// <summary>The nearest cell, from the start cells through cells with the passing clearance, with room to turn; -1 when there is none.</summary>
    public static int Basin(int[] clearance, int width, int height, IEnumerable<int> starts, int passNeed, int turnNeed)
    {
        List<int>? way = Search(clearance, width, height, starts, passNeed, at => clearance[at] >= turnNeed);
        return way == null ? -1 : way[way.Count - 1];
    }

    static bool OnEdge(int at, int width, int height)
    {
        int x = at % width, z = at / width;
        return x == 0 || z == 0 || x == width - 1 || z == height - 1;
    }

    static List<int>? Search(int[] clearance, int width, int height, IEnumerable<int> starts, int need, Func<int, bool> goal)
    {
        var from = new Dictionary<int, int>();
        var queue = new Queue<int>();
        foreach (int start in starts)
        {
            if (start < 0 || start >= clearance.Length || clearance[start] < need || from.ContainsKey(start)) continue;
            from[start] = -1;
            queue.Enqueue(start);
        }
        while (queue.Count > 0)
        {
            int at = queue.Dequeue();
            if (goal(at))
            {
                var way = new List<int>();
                for (int c = at; c != -1; c = from[c]) way.Add(c);
                way.Reverse();
                return way;
            }
            int x = at % width, z = at / width;
            Step(x + 1, z);
            Step(x - 1, z);
            Step(x, z + 1);
            Step(x, z - 1);

            void Step(int nx, int nz)
            {
                if (nx < 0 || nz < 0 || nx >= width || nz >= height) return;
                int n = nz * width + nx;
                if (clearance[n] < need || from.ContainsKey(n)) return;
                from[n] = at;
                queue.Enqueue(n);
            }
        }
        return null;
    }
}
