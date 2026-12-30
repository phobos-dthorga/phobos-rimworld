using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>One line of a layout: which part, its centre and size in cells from the building's centre (x east, z north), its turn in degrees
/// anticlockwise, its order (higher drawn over lower), and how many of it stand in a row, each a step on from the last.</summary>
public readonly record struct LayoutPiece(string Part, double X, double Z, double Width, double Height, double AngleDegrees = 0, int Order = 0,
    int Count = 1, double StepX = 0, double StepZ = 0);

/// <summary>A box in cells from the building's centre.</summary>
public readonly record struct LayoutBox(double Left, double Low, double Right, double High)
{
    /// <summary>How far two boxes may run into each other and still only touch, in cells.</summary>
    const double Touching = 1e-6;

    public bool Overlaps(LayoutBox other) =>
        Left < other.Right - Touching && other.Left < Right - Touching && Low < other.High - Touching && other.Low < High - Touching;

    public LayoutBox With(LayoutBox other) =>
        new(Math.Min(Left, other.Left), Math.Min(Low, other.Low), Math.Max(Right, other.Right), Math.Max(High, other.High));
}

/// <summary>One picture to print: the line of the layout it comes from, where it goes, and its level: how many pictures lie under it.</summary>
public readonly record struct PlacedPiece(int Piece, double X, double Z, double Width, double Height, double AngleDegrees, int Level)
{
    /// <summary>The box round it as it is turned.</summary>
    public LayoutBox Box
    {
        get
        {
            double turn = AngleDegrees * Math.PI / 180, cos = Math.Abs(Math.Cos(turn)), sin = Math.Abs(Math.Sin(turn));
            double w = (Width * cos + Height * sin) / 2, h = (Width * sin + Height * cos) / 2;
            return new LayoutBox(X - w, Z - h, X + w, Z + h);
        }
    }
}

/// <summary>A part's place on its sheet as the game wants it: shares of the sheet, from its lower left corner.</summary>
public readonly record struct SheetShare(double Left, double Low, double Right, double High);

/// <summary>
/// Where the parts of a building's picture go (Framework 0.1015.0; docs/development/machines-and-chemistry/huge-pictures.md, HM82 to HM85), after the
/// wire dipole's layout. Game-free, so it is tested: the game prints what comes out into the map's mesh.
/// <para>Height: the game's printer lifts the top edge of every picture a little (0.01), so that a thing further south is drawn over what it reaches
/// up in front of. Pictures laid out one by one would each have a slope of their own, and a tall part would come through a part laid over it. So a layout
/// lies on one slope from its lowest edge to its highest, as one great picture would, and each piece only a level above those it covers.</para>
/// </summary>
public static class PictureLayoutRule
{
    /// <summary>How far the layout's top edge lies above its bottom edge, and how far its levels may rise over that: together a little under the lowest
    /// thing our mods lay over a building's picture (a works' heaps, 0.012). In the game's units of height, authored.</summary>
    public const double Slope = 0.008, LevelsRise = 0.0035;
    /// <summary>The highest any piece of a layout lies over its building's own height.</summary>
    public const double Top = Slope + LevelsRise;
    /// <summary>The most one level rises over the last, where there are few.</summary>
    const double MostStep = 0.0005;
    /// <summary>The most levels a layout may have: beyond this they lie too close for the graphics card to tell apart (authored, from a 24-bit depth buffer
    /// over the camera's hundred units, about 0.000006, and room to spare).</summary>
    public const int MostLevels = 120;

    /// <summary>Every picture to print, lowest first: by order, then as they are written, a row from its first. <paramref name="quarterTurns"/> turns the
    /// whole layout clockwise, for a building whose picture turns with it.</summary>
    public static List<PlacedPiece> Place(IReadOnlyList<LayoutPiece> pieces, int quarterTurns = 0)
    {
        var placed = new List<PlacedPiece>();
        var boxes = new List<LayoutBox>();
        foreach (int i in Enumerable.Range(0, pieces.Count).OrderBy(i => pieces[i].Order))
        {
            LayoutPiece piece = pieces[i];
            for (int copy = 0; copy < Math.Max(1, piece.Count); copy++)
            {
                var (x, z) = Turned(piece.X + copy * piece.StepX, piece.Z + copy * piece.StepZ, quarterTurns);
                var here = new PlacedPiece(i, x, z, piece.Width, piece.Height, piece.AngleDegrees - 90.0 * quarterTurns, 0);
                LayoutBox box = here.Box;
                int level = 0;
                for (int under = 0; under < placed.Count; under++)
                    if (placed[under].Level >= level && boxes[under].Overlaps(box)) level = placed[under].Level + 1;
                placed.Add(here with { Level = level });
                boxes.Add(box);
            }
        }
        return placed;
    }

    /// <summary>A place turned clockwise about the building's centre by so many quarters, exactly.</summary>
    static (double x, double z) Turned(double x, double z, int quarters)
    {
        for (int i = ((quarters % 4) + 4) % 4; i > 0; i--) (x, z) = (z, -x);
        return (x, z);
    }

    /// <summary>The box round the whole layout.</summary>
    public static LayoutBox Box(IReadOnlyList<PlacedPiece> placed)
    {
        if (placed.Count == 0) return default;
        LayoutBox box = placed[0].Box;
        for (int i = 1; i < placed.Count; i++) box = box.With(placed[i].Box);
        return box;
    }

    /// <summary>How many levels it has.</summary>
    public static int Levels(IReadOnlyList<PlacedPiece> placed) => placed.Count == 0 ? 0 : placed.Max(static piece => piece.Level) + 1;

    /// <summary>How far above the building's own height a point of a piece lies, <paramref name="z"/> cells north of the building's centre.</summary>
    public static double Height(LayoutBox whole, int levels, int level, double z)
    {
        double tall = whole.High - whole.Low;
        double slope = tall <= 0 ? 0 : Slope * Math.Clamp((z - whole.Low) / tall, 0, 1);
        return slope + (levels <= 1 ? 0 : level * Math.Min(MostStep, LevelsRise / (levels - 1)));
    }

    /// <summary>A region measured in the sheet's own pixels from its upper left corner, as a paint program shows it, as the game's shares.</summary>
    public static SheetShare Region(double x, double y, double width, double height, double sheetWidth, double sheetHeight) =>
        new(x / sheetWidth, 1 - (y + height) / sheetHeight, (x + width) / sheetWidth, 1 - y / sheetHeight);

    /// <summary>Whether a region lies on its sheet, and has a size.</summary>
    public static bool OnSheet(double x, double y, double width, double height, double sheetWidth, double sheetHeight) =>
        width > 0 && height > 0 && x >= 0 && y >= 0 && x + width <= sheetWidth && y + height <= sheetHeight;

    /// <summary>Whether the layout keeps inside the size its building says it is drawn at, to a cell: the game stops drawing a part of the map once that size is
    /// out of view, so what reaches further would vanish while it could still be seen.</summary>
    public static bool Within(LayoutBox box, double drawWidth, double drawHeight, double spare = 1) =>
        box.Left >= -drawWidth / 2 - spare && box.Right <= drawWidth / 2 + spare && box.Low >= -drawHeight / 2 - spare && box.High <= drawHeight / 2 + spare;
}
