using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>Where one bay stands: its shelf from the top, its first column, how many columns it takes and how many rows of slots it has.</summary>
public readonly record struct BayPlace(int Shelf, int Column, int Columns, int Rows);

/// <summary>
/// Sets bays of slots side by side on shelves (Framework 0.910.0, the parts window): a machine that takes one processor, one graphics card and
/// one network card shows the three on one shelf instead of three nearly empty lines. Each bay keeps its slots together, on the first shelf
/// with room for it; one that needs the whole width, or more than one row, has a shelf of its own. Game-free, with tests.
/// </summary>
public static class BayPackRule
{
    /// <summary>The places of bays with these many <paramref name="slots"/> (a bay with none gets no room), and how many shelves they take.</summary>
    public static (IReadOnlyList<BayPlace> Places, int Shelves) Pack(IReadOnlyList<int> slots, int columns)
    {
        columns = Math.Max(1, columns);
        var places = new List<BayPlace>(slots.Count);
        // How many columns of each shelf are taken.
        var used = new List<int>();
        foreach (int count in slots)
        {
            if (count <= 0)
            {
                places.Add(new BayPlace(-1, 0, 0, 0));
                continue;
            }
            int wide = Math.Min(columns, count);
            int shelf = used.FindIndex(taken => columns - taken >= wide);
            if (shelf < 0)
            {
                shelf = used.Count;
                used.Add(0);
            }
            places.Add(new BayPlace(shelf, used[shelf], wide, (count + columns - 1) / columns));
            used[shelf] += wide;
        }
        return (places, used.Count);
    }
}
