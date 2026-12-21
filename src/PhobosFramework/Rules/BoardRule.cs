using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>Which way the player moves across a board.</summary>
public enum BoardStep { Left, Right, Up, Down }

/// <summary>A tile's place on a board: its group, and where it is in it. A group below 0 is no tile.</summary>
public readonly record struct BoardPlace(int Group, int Index)
{
    public static readonly BoardPlace None = new(-1, -1);
    public bool Any => Group >= 0;
}

/// <summary>
/// The sums of a board of tiles laid in groups (LC32, Framework 0.843.0): how many columns fit, which rows are in view, and where the keys take
/// the selection. <c>counts</c> is how many tiles each group has. Game-free, with tests.
/// </summary>
public static class BoardRule
{
    /// <summary>How many columns at least <paramref name="least"/> wide fit in <paramref name="width"/>; never fewer than one.</summary>
    public static int Columns(float width, float least, float gap) => Math.Max(1, (int)Math.Floor((width + gap) / (least + gap)));

    public static int Rows(int count, int columns) => (count + columns - 1) / columns;

    /// <summary>The rows of a grid starting at <paramref name="top"/> that show between <paramref name="viewTop"/> and <paramref name="viewBottom"/>: the first, and the one after the last.</summary>
    public static (int First, int End) RowsInView(float top, float pitch, int rows, float viewTop, float viewBottom)
    {
        int first = Math.Clamp((int)Math.Floor((viewTop - top) / pitch), 0, rows);
        int end = Math.Clamp((int)Math.Ceiling((viewBottom - top) / pitch), first, rows);
        return (first, end);
    }

    /// <summary>Whether <paramref name="place"/> is a tile that is there.</summary>
    public static bool Has(IReadOnlyList<int> counts, BoardPlace place) =>
        place.Group >= 0 && place.Group < counts.Count && place.Index >= 0 && place.Index < counts[place.Group];

    /// <summary>The tile numbered <paramref name="number"/> (0 first) through every group in order, or none.</summary>
    public static BoardPlace Numbered(IReadOnlyList<int> counts, int number)
    {
        if (number < 0) return BoardPlace.None;
        for (int group = 0; group < counts.Count; group++)
        {
            if (number < counts[group]) return new BoardPlace(group, number);
            number -= counts[group];
        }
        return BoardPlace.None;
    }

    /// <summary>
    /// Where a step takes the selection: left and right through the tiles in order, up and down a row in the same column, each going on into
    /// the next group with any tiles. At the board's end it stays; with nothing selected it is the first tile.
    /// </summary>
    public static BoardPlace Move(IReadOnlyList<int> counts, int columns, BoardPlace at, BoardStep step)
    {
        if (!Has(counts, at)) return Numbered(counts, 0);
        int count = counts[at.Group];
        int column = at.Index % columns;
        switch (step)
        {
            case BoardStep.Left:
                if (at.Index > 0) return at with { Index = at.Index - 1 };
                int before = Next(counts, at.Group, -1);
                return before < 0 ? at : new BoardPlace(before, counts[before] - 1);
            case BoardStep.Right:
                if (at.Index + 1 < count) return at with { Index = at.Index + 1 };
                int after = Next(counts, at.Group, 1);
                return after < 0 ? at : new BoardPlace(after, 0);
            case BoardStep.Up:
                if (at.Index >= columns) return at with { Index = at.Index - columns };
                int above = Next(counts, at.Group, -1);
                if (above < 0) return at;
                return new BoardPlace(above, Math.Min(counts[above] - 1, (Rows(counts[above], columns) - 1) * columns + column));
            default:
                // A short last row still takes the step: its last tile stands in for the column it lacks.
                if (at.Index / columns < Rows(count, columns) - 1) return at with { Index = Math.Min(count - 1, at.Index + columns) };
                int below = Next(counts, at.Group, 1);
                return below < 0 ? at : new BoardPlace(below, Math.Min(counts[below] - 1, column));
        }
    }

    /// <summary>Where to scroll so a row at <paramref name="top"/> shows whole, moving no more than it must.</summary>
    public static float ScrollTo(float top, float height, float scroll, float view) =>
        top < scroll || height > view ? top : top + height > scroll + view ? top + height - view : scroll;

    static int Next(IReadOnlyList<int> counts, int group, int way)
    {
        for (int i = group + way; i >= 0 && i < counts.Count; i += way)
            if (counts[i] > 0) return i;
        return -1;
    }
}
