using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How many lumps of an ore of ours a new map gets (Framework 0.1053.0; docs/development/machines-and-chemistry/blast-furnace.md, HM193): by the world's seed where the
/// tile has a ground sheet, and by its hills where nothing works one out. Every figure is authored.
/// </summary>
public static class SeedOreRule
{
    /// <summary>The share of the ground's ore its metal must be before any lies there: under it, this is no iron country.</summary>
    public const double LeastShare = 0.45;

    /// <summary>The lumps of ours for each lump the game would lay there, at a share of one.</summary>
    public const double ForEach = 0.35;

    /// <summary>The same with no ground sheet to go by, and the lumps the game lays from which a tile counts as hilly: large hills are 11, mountains 15.</summary>
    public const double WithoutSheet = 0.12, HillyFrom = 11;

    /// <summary>The lumps for every 10,000 cells of a map, from the ground's lumps and the metal's share of them.</summary>
    public static double Lumps(double groundLumps, double share) => share < LeastShare ? 0 : Math.Max(0, groundLumps) * Math.Min(1, share) * ForEach;

    /// <summary>The same where nobody knows what lies there: a little on hilly and mountainous land, none elsewhere.</summary>
    public static double LumpsByHills(double gameLumps) => gameLumps < HillyFrom ? 0 : gameLumps * WithoutSheet;
}
