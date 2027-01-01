using System;

namespace Phobos.Industry.Rules;

/// <summary>
/// What survey sheets hold and cost (D'thorga Industry 0.23.0; PR12 in docs/development/world/prospecting.md). Game-free, with tests, and with no chance in them. Every figure is
/// authored [A], for the owner to revise.
/// </summary>
public static class SheetRule
{
    /// <summary>What a tile costs on a town's sheet, and what a town gives for one on the colony's, in silver.</summary>
    public const int BuyTile = 12, SellTile = 6;

    /// <summary>The most tiles one sheet holds, and the fewest worth drawing up.</summary>
    public const int MostTiles = 60, LeastTiles = 3;

    /// <summary>How far from a town its own sheet reaches, over the land its people hold; and how far off it still cares what the ground holds, over land they do not. In tiles.</summary>
    public const int OwnReach = 12, CaresReach = 20;

    /// <summary>How far round a town the land counts as its people's where nobody keeps who holds what.</summary>
    public const int PlainReach = 6;

    /// <summary>How far from a home of the colony's a town still trades sheets with it, in tiles, and how many towns the desk lists, the nearest first.</summary>
    public const int TownReach = 60, MostTowns = 12;

    /// <summary>How large a sheet is on the air, and how long the town takes over it, in hours.</summary>
    public const float KilobytesATile = 0.5f, Hours = 4f;

    /// <param name="times">How many times the usual it is, for one drawn up small or in full (D'thorga Industry 0.25.0; docs/development/mail-and-data/files-and-sizes.md, DF6).</param>
    public static float Kilobytes(int tiles, float times = 1f) => 1f + tiles * KilobytesATile * times;

    /// <summary>What so many tiles cost or bring, in silver, where each is worth so many times the usual.</summary>
    public static int Silver(int tiles, int each, float worth = 1f) => (int)Math.Floor(tiles * each * (double)worth + 1e-3);

    /// <summary>How many of a sheet's tiles a town pays for with the silver it has.</summary>
    public static int PaidFor(int tiles, int silver, float worth = 1f) => Math.Clamp((int)Math.Floor(silver / (SellTile * (double)Math.Max(0.01f, worth)) + 1e-6), 0, Math.Max(0, tiles));
}
