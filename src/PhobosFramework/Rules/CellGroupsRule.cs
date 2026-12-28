using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A cell of the ground.</summary>
public readonly record struct PipeCell(int X, int Z)
{
    public PipeCell Beside(int side) => side switch { 0 => new(X, Z + 1), 1 => new(X + 1, Z), 2 => new(X, Z - 1), _ => new(X - 1, Z) };
}

/// <summary>
/// Which cells of a set are joined side by side (Framework 0.637.0; docs/development/computers-kit.md, CK19): the one walk every laid network of ours
/// makes, written once. The gas pipes (the plants part's PipeNetRule) and the data cable (<see cref="Computing.DataNetRule"/>) both stand on it. Game-free.
/// </summary>
public static class CellGroupsRule
{
    /// <summary>The cells in groups, each group the cells joined to one another, with the group each cell is in.</summary>
    /// <param name="open">Whether two cells side by side can be joined at all; null for always.</param>
    public static (List<List<PipeCell>> groups, Dictionary<PipeCell, int> groupOf) Groups(HashSet<PipeCell> cells, Func<PipeCell, PipeCell, bool>? open = null)
    {
        var groups = new List<List<PipeCell>>();
        var of = new Dictionary<PipeCell, int>();
        var waiting = new Stack<PipeCell>();
        foreach (PipeCell start in cells)
        {
            if (of.ContainsKey(start)) continue;
            var group = new List<PipeCell>();
            int index = groups.Count;
            groups.Add(group);
            of[start] = index;
            waiting.Push(start);
            while (waiting.Count > 0)
            {
                PipeCell cell = waiting.Pop();
                group.Add(cell);
                for (int side = 0; side < 4; side++)
                {
                    PipeCell next = cell.Beside(side);
                    if (of.ContainsKey(next) || !cells.Contains(next) || open?.Invoke(cell, next) == false) continue;
                    of[next] = index;
                    waiting.Push(next);
                }
            }
        }
        return (groups, of);
    }
}
