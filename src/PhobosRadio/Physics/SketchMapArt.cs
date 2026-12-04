using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>What stands on a piece of ground, as somebody would sketch it.</summary>
public enum SketchGlyph { None, Hill, Mountain, Peak, Trees, Swamp, Dunes, Snow }

/// <summary>One of them in the picture, at its middle, counted in pixels from the top left.</summary>
public readonly record struct SketchMark(int X, int Y, SketchGlyph Glyph, int Seed);

/// <summary>
/// A sketch map in ink (Radio 0.191.0; docs/development/radio-mail.md, ML26): the shore as a line with ripples off it, as on an old chart, and a sign for the sort of country here and
/// there, never two on top of each other. Game-free: it is told where water is and what stands where, and gives back how much ink each pixel takes.
/// </summary>
public static class SketchMapArt
{
    /// <summary>The room a sign has to itself, in pixels: nothing else is drawn nearer.</summary>
    public const int Room = 17;
    const byte Shore = 210, Stroke = 165, Faint = 95;
    /// <summary>How far off the shore the ripples lie, in pixels, and how strong each is.</summary>
    static readonly (int Off, byte Ink)[] Ripples = { (4, 120), (9, 80), (15, 48) };

    /// <param name="water">Row by row from the top, whether a pixel is water.</param>
    /// <returns>The ink of each pixel, 0 to 255, in the same order.</returns>
    public static byte[] Draw(int wide, int high, bool[] water, IReadOnlyList<SketchMark> marks)
    {
        var ink = new byte[wide * high];
        int[] off = OffShore(wide, high, water);
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
            {
                int i = y * wide + x;
                if (!water[i])
                {
                    // The line is drawn on the land, where it meets the water.
                    if (x > 0 && water[i - 1] || x < wide - 1 && water[i + 1] || y > 0 && water[i - wide] || y < high - 1 && water[i + wide]) ink[i] = Shore;
                    continue;
                }
                foreach ((int at, byte strong) in Ripples)
                    if (off[i] == at * 3 || off[i] == at * 3 + 1 || off[i] == at * 3 + 2) ink[i] = strong;
            }
        foreach (SketchMark mark in Spaced(marks)) Sign(ink, wide, high, mark);
        return ink;
    }

    /// <summary>How far each water pixel is from land, in thirds of a pixel (the 3-4 chamfer distance); as far as can be where there is none.</summary>
    static int[] OffShore(int wide, int high, bool[] water)
    {
        const int Far = 1 << 20;
        var off = new int[wide * high];
        for (int i = 0; i < off.Length; i++) off[i] = water[i] ? Far : 0;
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
            {
                int i = y * wide + x;
                if (x > 0) off[i] = Math.Min(off[i], off[i - 1] + 3);
                if (y == 0) continue;
                off[i] = Math.Min(off[i], off[i - wide] + 3);
                if (x > 0) off[i] = Math.Min(off[i], off[i - wide - 1] + 4);
                if (x < wide - 1) off[i] = Math.Min(off[i], off[i - wide + 1] + 4);
            }
        for (int y = high - 1; y >= 0; y--)
            for (int x = wide - 1; x >= 0; x--)
            {
                int i = y * wide + x;
                if (x < wide - 1) off[i] = Math.Min(off[i], off[i + 1] + 3);
                if (y == high - 1) continue;
                off[i] = Math.Min(off[i], off[i + wide] + 3);
                if (x > 0) off[i] = Math.Min(off[i], off[i + wide - 1] + 4);
                if (x < wide - 1) off[i] = Math.Min(off[i], off[i + wide + 1] + 4);
            }
        return off;
    }

    /// <summary>The signs there is room for: the mountains first, as whoever sketches would draw those, and of each sort as they come.</summary>
    public static List<SketchMark> Spaced(IReadOnlyList<SketchMark> marks)
    {
        var kept = new List<SketchMark>();
        var taken = new Dictionary<(int, int), List<SketchMark>>();
        foreach (SketchGlyph glyph in First)
            foreach (SketchMark mark in marks)
            {
                if (mark.Glyph != glyph) continue;
                int cellX = Cell(mark.X), cellY = Cell(mark.Y);
                bool free = true;
                for (int dy = -1; dy <= 1 && free; dy++)
                    for (int dx = -1; dx <= 1 && free; dx++)
                        if (taken.TryGetValue((cellX + dx, cellY + dy), out List<SketchMark>? near))
                            foreach (SketchMark other in near)
                                if ((other.X - mark.X) * (other.X - mark.X) + (other.Y - mark.Y) * (other.Y - mark.Y) < Room * Room) free = false;
                if (!free) continue;
                kept.Add(mark);
                if (!taken.TryGetValue((cellX, cellY), out List<SketchMark>? here)) taken[(cellX, cellY)] = here = new List<SketchMark>();
                here.Add(mark);
            }
        return kept;
    }

    static int Cell(int at) => (int)Math.Floor(at / (double)Room);

    static readonly SketchGlyph[] First = { SketchGlyph.Peak, SketchGlyph.Mountain, SketchGlyph.Hill, SketchGlyph.Swamp, SketchGlyph.Trees, SketchGlyph.Dunes, SketchGlyph.Snow };

    static void Sign(byte[] ink, int wide, int high, SketchMark mark)
    {
        int x = mark.X, y = mark.Y, lean = (mark.Seed & 3) - 1;
        void To(int fromX, int fromY, int toX, int toY, byte strong) => Line(ink, wide, high, x + fromX, y + fromY, x + toX, y + toY, strong);
        switch (mark.Glyph)
        {
            case SketchGlyph.Peak:
                To(-7, 5, lean, -7, Stroke);
                To(lean, -7, 7, 5, Stroke);
                // The shaded side.
                To(lean + 1, -4, 3, 4, Faint);
                To(lean + 2, -2, 5, 4, Faint);
                break;
            case SketchGlyph.Mountain:
                To(-6, 4, lean, -5, Stroke);
                To(lean, -5, 6, 4, Stroke);
                To(lean + 1, -2, 3, 3, Faint);
                break;
            case SketchGlyph.Hill:
                To(-5, 2, -2, -2, Stroke);
                To(-2, -2, 2, -2, Stroke);
                To(2, -2, 5, 2, Stroke);
                break;
            case SketchGlyph.Trees:
                for (int tree = -1; tree <= 1; tree += 2)
                {
                    int at = tree * 3, up = tree == lean ? -1 : 0;
                    To(at, 4 + up, at, 1 + up, Stroke);
                    To(at - 2, 1 + up, at, -4 + up, Stroke);
                    To(at, -4 + up, at + 2, 1 + up, Stroke);
                    To(at - 2, 1 + up, at + 2, 1 + up, Stroke);
                }
                break;
            case SketchGlyph.Swamp:
                To(-5, 3, 5, 3, Faint);
                To(0, 3, 0, -2, Stroke);
                To(-1, 3, -3, -1, Stroke);
                To(1, 3, 3, -1, Stroke);
                break;
            case SketchGlyph.Dunes:
                To(-5, 1, -2, -1, Faint);
                To(-2, -1, 1, 1, Faint);
                To(1, 4, 4, 2, Faint);
                To(4, 2, 7, 4, Faint);
                break;
            case SketchGlyph.Snow:
                To(-2, 0, 2, 0, Faint);
                To(0, -2, 0, 2, Faint);
                break;
        }
    }

    /// <summary>A line one pixel wide, as Bresenham drew them; what falls outside the picture is left out.</summary>
    static void Line(byte[] ink, int wide, int high, int x, int y, int toX, int toY, byte strong)
    {
        int dx = Math.Abs(toX - x), dy = -Math.Abs(toY - y), stepX = x < toX ? 1 : -1, stepY = y < toY ? 1 : -1, error = dx + dy;
        while (true)
        {
            if (x >= 0 && x < wide && y >= 0 && y < high) ink[y * wide + x] = Math.Max(ink[y * wide + x], strong);
            if (x == toX && y == toY) return;
            int twice = 2 * error;
            if (twice >= dy) { error += dy; x += stepX; }
            if (twice <= dx) { error += dx; y += stepY; }
        }
    }
}
