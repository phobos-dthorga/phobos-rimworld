using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

// Framework 0.848.0 (docs/development/vehicle-excavator.md, "4. Earthworks for defence", slice fossor-s4): the two pieces of the earthworks that are
// worked out rather than written in a Def. Whether a bund closes round a tank, so that what spills or burns stays inside it, and which cells a
// vehicle's firing position takes. Game-free, so a next game brings only its own grid and its own idea of a wall.

/// <summary>A cell of a grid, game-free: its column and its row.</summary>
public readonly record struct GridCell(int X, int Z);

/// <summary>The earthworks' rules, game-free (Framework 0.848.0, slice fossor-s4).</summary>
public static class EarthworkRule
{
    /// <summary>
    /// The most ground a bund may hold, in cells [A]: about a 30 by 30 square. A fill that runs further is no bund at all but open ground with a bank
    /// somewhere on it, and a look never searches the map for one.
    /// </summary>
    public const int MostCellsHeld = 900;

    /// <summary>
    /// Whether liquid let out on the cells <paramref name="from"/> is held: it runs from cell to cell side by side (never corner to corner, as the game's own
    /// rooms are joined), stopped only where <paramref name="holds"/> says a cell holds it (a bund, a bank, a wall), and is held if it can reach neither the
    /// grid's edge nor more than <paramref name="mostCells"/> cells. <paramref name="inside"/> is every cell it reached, the starting ones included, when it
    /// is held; empty when it is not. A starting cell that itself holds is passed over: the tank's own walls are not ground.
    /// </summary>
    public static bool Held(int width, int height, IEnumerable<GridCell> from, Func<GridCell, bool> holds, int mostCells, out List<GridCell> inside)
    {
        inside = new List<GridCell>();
        if (width <= 0 || height <= 0 || mostCells <= 0) return false;
        var seen = new HashSet<GridCell>();
        var open = new Queue<GridCell>();
        foreach (GridCell cell in from)
        {
            if (!Within(cell, width, height)) return Fail(inside);
            if (holds(cell) || !seen.Add(cell)) continue;
            open.Enqueue(cell);
        }
        while (open.Count > 0)
        {
            GridCell cell = open.Dequeue();
            inside.Add(cell);
            if (inside.Count > mostCells) return Fail(inside);
            if (OnEdge(cell, width, height)) return Fail(inside);
            foreach (GridCell next in Sides(cell))
            {
                if (holds(next) || !seen.Add(next)) continue;
                open.Enqueue(next);
            }
        }
        return inside.Count > 0;
    }

    static bool Fail(List<GridCell> inside)
    {
        inside.Clear();
        return false;
    }

    static bool Within(GridCell cell, int width, int height) => cell.X >= 0 && cell.Z >= 0 && cell.X < width && cell.Z < height;

    /// <summary>A cell on the grid's edge: liquid there runs off the map, so nothing that reaches it is held.</summary>
    static bool OnEdge(GridCell cell, int width, int height) => cell.X == 0 || cell.Z == 0 || cell.X == width - 1 || cell.Z == height - 1;

    static IEnumerable<GridCell> Sides(GridCell cell)
    {
        yield return new GridCell(cell.X + 1, cell.Z);
        yield return new GridCell(cell.X - 1, cell.Z);
        yield return new GridCell(cell.X, cell.Z + 1);
        yield return new GridCell(cell.X, cell.Z - 1);
    }

    /// <summary>
    /// A vehicle's firing position round the ground it stands on (<paramref name="minX"/> to <paramref name="maxX"/>, <paramref name="minZ"/> to
    /// <paramref name="maxZ"/>), facing <paramref name="facing"/> (0 north, 1 east, 2 south, 3 west, as the game turns things): the pit is the ground
    /// under it, and the bank runs along both its sides and across its front, corners included, one cell out. The back is left open, so it backs out
    /// of the pit and in again. A real vehicle's position is dug so: the hull below the ground, the spoil thrown up round it as a parapet, the
    /// turret clear above it ([C]; the design's "Firing position").
    /// </summary>
    public static void FiringPosition(int minX, int minZ, int maxX, int maxZ, int facing, out List<GridCell> pit, out List<GridCell> bank)
    {
        pit = new List<GridCell>();
        bank = new List<GridCell>();
        if (maxX < minX || maxZ < minZ) return;
        for (int x = minX; x <= maxX; x++)
        {
            for (int z = minZ; z <= maxZ; z++) pit.Add(new GridCell(x, z));
        }
        int f = ((facing % 4) + 4) % 4;
        // The ring one cell out, less the side behind it (and its two corners, which would close the back).
        for (int x = minX - 1; x <= maxX + 1; x++)
        {
            for (int z = minZ - 1; z <= maxZ + 1; z++)
            {
                bool ring = x == minX - 1 || x == maxX + 1 || z == minZ - 1 || z == maxZ + 1;
                if (!ring) continue;
                bool behind = f switch
                {
                    0 => z == minZ - 1,
                    1 => x == minX - 1,
                    2 => z == maxZ + 1,
                    _ => x == maxX + 1,
                };
                if (!behind) bank.Add(new GridCell(x, z));
            }
        }
    }
}
