using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How many colonists may work on one task at once, game-free (the owner's rule of 7 Dec 2026, "multiple pawns are to be given the
/// ability to work on any single given task at a time, where possible"; docs/development/many-hands.md). Room to work grows with the
/// thing worked on, so the number goes by its footprint; a setting may add or take away from it, never below one.
/// </summary>
public static class ManyHandsRule
{
    /// <summary>The largest footprint, in cells, counted as small (authored: a car or a 2 by 3 machine).</summary>
    public const int SmallMostCells = 6;
    /// <summary>The largest footprint counted as medium (authored: a truck or a 3 by 5 machine).</summary>
    public const int MediumMostCells = 15;
    /// <summary>Colonists at a small thing, a medium one and a large one (authored; the owner's card of 7 Dec 2026, "small 2, medium 3,
    /// large 4").</summary>
    public const int Small = 2, Medium = 3, Large = 4;

    /// <summary>The colonists one task on a thing of <paramref name="cells"/> cells takes at once, by its size alone.</summary>
    public static int BySize(int cells) => cells <= SmallMostCells ? Small : cells <= MediumMostCells ? Medium : Large;

    /// <summary>The colonists one task takes at once: by size, moved by the player's <paramref name="adjust"/>, and never fewer than one.</summary>
    public static int Workers(int cells, int adjust = 0) => Math.Max(1, BySize(cells) + adjust);

    /// <summary>
    /// The colonists at a long thing with room along both sides, such as a hull in a dry dock (YD7 of docs/development/strategic-submarine-yard.md,
    /// Framework 0.778.0): one for each <paramref name="cellsPerHand"/> cells of its length, no fewer than a large thing takes, and never more than
    /// <paramref name="most"/>, whatever that is (Framework 0.945.1: until then one below a large thing's was passed over). Her 45 cells at one for each four give 12, her design's most [A].
    /// </summary>
    public static int ByLength(int lengthCells, int cellsPerHand, int most)
    {
        int byLength = cellsPerHand <= 0 ? Large : (lengthCells + cellsPerHand - 1) / cellsPerHand;
        return Math.Max(1, Math.Min(most, Math.Max(Large, byLength)));
    }
}
