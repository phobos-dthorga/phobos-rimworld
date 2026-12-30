using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a bay of a stockyard shows: the place of its good (-1: none), and how large a heap, 0 (none) to 5.</summary>
public readonly record struct BayHeap(int Good, int Size);

/// <summary>
/// Which heap each bay of a stockyard shows (HM252), and where that heap lies on its sheet. The sheets are drawn by scripts/art/draw_stockyard.py, which has the same
/// figures: tests/test_draw_stockyard.py holds the two to each other. Pictures only: what the yard holds is its own figures.
/// </summary>
public static class HeapPictureRule
{
    public const int Sizes = 5;
    /// <summary>One heap's place on the sheet of a yard facing north or south, the gap round it, and that sheet, in pixels. The other sheet is the same turned about its diagonal.</summary>
    public const int RegionWide = 336, RegionLong = 640, Gap = 16, SheetWide = 1792, SheetLong = 1536;
    public const float PixelsACell = 96f;
    /// <summary>The full heap's foot in cells, and each size's share of it.</summary>
    public const float FootWide = 3.1f, FootLong = 6.1f;
    public static readonly float[] Wide = { 0.42f, 0.62f, 0.80f, 0.93f, 1.0f }, Long = { 0.26f, 0.44f, 0.64f, 0.83f, 1.0f };
    /// <summary>Each bay's middle in cells from the yard's, facing north.</summary>
    public static readonly float[] BayEast = { -1.925f, 1.925f, -1.925f, 1.925f }, BayNorth = { 4.35f, 4.35f, -2.65f, -2.65f };

    /// <summary>From what share of a full bay each larger heap is shown, and how far below that it stays, so a stack in and out does not redraw it each time.</summary>
    static readonly double[] From = { 0.08, 0.28, 0.52, 0.80 };
    const double Settles = 0.03;

    /// <summary>The heap for a share of a full bay, given the one shown now.</summary>
    public static int Size(double share, int now)
    {
        if (share <= 0) return 0;
        int size = 1;
        foreach (double from in From)
        {
            if (share < from - (now > size ? Settles : 0)) break;
            size++;
        }
        return size;
    }

    /// <summary>Each good has the bay of its own place; what is over a full bay is shown in the bays nobody has, so a yard full of one good looks full.</summary>
    public static BayHeap[] Fill(IReadOnlyList<double> tonnes, double bayTonnes, IReadOnlyList<BayHeap>? now = null)
    {
        const int bays = HeapRule.Bays;
        var good = new int[bays];
        var held = new double[bays];
        for (int i = 0; i < bays; i++)
        {
            double has = i < tonnes.Count ? Math.Max(0, tonnes[i]) : 0;
            good[i] = has > 0 ? i : -1;
            held[i] = Math.Min(has, bayTonnes);
        }
        for (int i = 0; i < bays && i < tonnes.Count; i++)
        {
            double over = tonnes[i] - bayTonnes;
            for (int bay = 0; bay < bays && over > 0; bay++)
            {
                if (good[bay] >= 0) continue;
                good[bay] = i;
                held[bay] = Math.Min(over, bayTonnes);
                over -= held[bay];
            }
        }
        var heaps = new BayHeap[bays];
        for (int bay = 0; bay < bays; bay++)
        {
            int before = now != null && now[bay].Good == good[bay] ? now[bay].Size : 0;
            heaps[bay] = new BayHeap(good[bay], Size(held[bay] / bayTonnes, before));
        }
        return heaps;
    }

    /// <summary>Where a heap (size 1 to 5, grain 0 coarse or 1 fine) lies on its sheet, in shares of it from the lower left.</summary>
    public static (float Left, float Low, float Wide, float High) Region(int size, int grain, bool lying)
    {
        int across = Gap + (size - 1) * (RegionWide + Gap), down = Gap + grain * (RegionLong + Gap);
        (int left, int top, int wide, int tall, int sheetWide, int sheetTall) = lying
            ? (down, across, RegionLong, RegionWide, SheetLong, SheetWide)
            : (across, down, RegionWide, RegionLong, SheetWide, SheetLong);
        return ((float)left / sheetWide, 1f - (float)(top + tall) / sheetTall, (float)wide / sheetWide, (float)tall / sheetTall);
    }
}
