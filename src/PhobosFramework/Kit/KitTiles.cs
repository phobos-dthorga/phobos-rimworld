using System.Collections.Generic;
using UnityEngine;

namespace Phobos.Framework.Kit;

/// <summary>One figure in a grid of tiles: its label, its value, the value's colour and an optional tooltip.</summary>
public readonly record struct KitTile(string Label, string Value, Color Colour, string? Tip = null)
{
    /// <summary>What the value would become by something not done yet, or null: the tile then shows both, in the planned colour (Framework 0.910.0).
    /// Promised from Framework 0.910.0.</summary>
    public string? Next { get; init; }
}

/// <summary>
/// A grid of figure tiles (Framework 0.475.0; the census found seven local wrappers, with gaps of 6 or 8): the kit's tiles
/// (<see cref="KitRows.Tile"/>) in columns, one gap between them.
/// </summary>
public static class KitTiles
{
    /// <summary>The gap between two tiles, across and down.</summary>
    public const float Gap = 6f;
    /// <summary>How tall a tile is unless the caller says otherwise.</summary>
    public const float Height = 44f;

    /// <summary>The rect of the tile at <paramref name="index"/> in a grid of <paramref name="columns"/> filling <paramref name="area"/>'s width.</summary>
    public static Rect Cell(Rect area, int index, int columns, float height = Height)
    {
        columns = Mathf.Max(1, columns);
        float width = (area.width - Gap * (columns - 1)) / columns;
        return new Rect(area.x + index % columns * (width + Gap), area.y + index / columns * (height + Gap), width, height);
    }

    /// <summary>Draws the tiles in a grid from <paramref name="area"/>'s top. Returns the height used.</summary>
    public static float Grid(Rect area, IReadOnlyList<KitTile> tiles, int columns, float height = Height)
    {
        for (int i = 0; i < tiles.Count; i++)
        {
            KitTile tile = tiles[i];
            Rect cell = Cell(area, i, columns, height);
            if (tile.Next != null) KitRows.Tile(cell, tile.Label, tile.Value, tile.Next, tile.Colour, tile.Tip);
            else KitRows.Tile(cell, tile.Label, tile.Value, tile.Colour, tile.Tip);
        }
        return HeightOf(tiles.Count, columns, height);
    }

    /// <summary>The height a grid of <paramref name="count"/> tiles takes.</summary>
    public static float HeightOf(int count, int columns, float height = Height)
    {
        int rows = (count + Mathf.Max(1, columns) - 1) / Mathf.Max(1, columns);
        return rows <= 0 ? 0f : rows * height + (rows - 1) * Gap;
    }
}
