using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What trips a running machine aboard a ship, and what a ramming does to a full tank, game-free (Framework 0.994.0;
/// docs/development/secured-aboard.md, SA11 and SA13). Every figure is authored; no dice.
/// </summary>
public static class MachineTripRule
{
    /// <summary>The share of a machine's full hit points that one blow must take to trip it.</summary>
    public const double BlowShare = 0.1;
    /// <summary>How hard a ramming must be where the machine stands to trip it, in g. A tank feels one from the same figure on.</summary>
    public const double RammingG = 5;
    /// <summary>What a brim-full tank loses of its full hit points for each g over <see cref="RammingG"/>.</summary>
    public const double TankSharePerG = 0.02;
    /// <summary>How long a tripped machine stays off with nobody to reset it, in hours, and how long a reset takes.</summary>
    public const double OffHours = 24, ResetHours = 0.25;

    /// <summary>Whether one blow of this much damage trips a machine with this many hit points when whole.</summary>
    public static bool ByBlow(double damage, double fullHitPoints) => fullHitPoints > 0 && damage >= fullHitPoints * BlowShare;

    /// <summary>Whether a ramming this hard where it stands trips a machine.</summary>
    public static bool ByRamming(double g) => g >= RammingG;

    /// <summary>
    /// The share of its full hit points a ramming takes from a tank, by how full it is (0 to 1): an empty one rides it out, and a full one is pushed by what
    /// is in it.
    /// </summary>
    public static double TankShare(double g, double full) =>
        Math.Max(0, Math.Min(1, Math.Max(0, g - RammingG) * TankSharePerG * Math.Max(0, Math.Min(1, full))));
}
