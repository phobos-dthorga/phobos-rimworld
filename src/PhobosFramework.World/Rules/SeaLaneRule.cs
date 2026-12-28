using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a sea lane costs to sail, tile by tile (Framework 0.612.0; docs/development/living-region.md, LR40): open water costs one, a tile beside the
/// shore costs more for every side of it that is land, and shallow water costs more again, so a lane keeps to open sea and comes in at the port.
/// Every figure is authored [A], for a feel, not a chart: real coasters do hug coasts, but a lane that kept to the shallows would look wrong on
/// the world map. Game-free: the world map's side asks with the tile's land sides and depth.
/// </summary>
public static class SeaLaneRule
{
    /// <summary>What a tile of open water costs to sail into.</summary>
    public const double OpenWaterCost = 1.0;

    /// <summary>What each side of land beside a water tile adds [A].</summary>
    public const double ShoreCost = 0.5;

    /// <summary>Water shallower than this, in metres below the sea's level, is shallow [A].</summary>
    public const double ShallowMetres = 100.0;

    /// <summary>What shallow water adds [A].</summary>
    public const double ShallowCost = 1.0;

    /// <summary>A lane longer than this, in water tiles, is too long for a coaster: those two ports have none between them [A].</summary>
    public const int MostWaterTiles = 60;

    /// <summary>The most water tiles a search for one lane looks at before it gives up [A]: bounds its cost on a wide ocean.</summary>
    public const int MostLooked = 4000;

    /// <summary>What a water tile costs to sail into, with this many sides of land beside it and this depth in metres (positive, below the sea's level).</summary>
    public static double EnterCost(int landBeside, double depthMetres) =>
        OpenWaterCost + ShoreCost * Math.Max(0, landBeside) + (depthMetres < ShallowMetres ? ShallowCost : 0.0);

    /// <summary>Whether a lane of this many water tiles is short enough for a coaster.</summary>
    public static bool Sailable(int waterTiles) => waterTiles >= 1 && waterTiles <= MostWaterTiles;
}
