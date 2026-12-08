using System;

namespace Phobos.Radio.Physics;

/// <summary>How much flies over the colony's part of the world (a setting).</summary>
public enum SkyTraffic
{
    None,
    Few,
    Some,
    Many,
}

/// <summary>How many trading parties travel between the towns near the colony at once (a setting; Radio 0.350.0, living region LR32).</summary>
public enum GroundTrafficAmount
{
    None,
    Few,
    Some,
    Many,
}

/// <summary>How a flight's height goes with its way.</summary>
public enum SkyPath
{
    /// <summary>Up, along, and down again: an aircraft.</summary>
    Level,
    /// <summary>One high arc: a rocket.</summary>
    Arc,
    /// <summary>Up from the ground to where it meets something.</summary>
    Rise,
}

/// <summary>
/// Flights of other factions as two places and two times (Radio 0.213.0; docs/development/living-region.md, LR6 and LR9). Nothing moves them: where one is, and how high, is worked out when somebody
/// looks. Every figure is the agent's, authored [A], for the owner to revise; those of one kind of flight are in its Def. Game-free.
/// </summary>
public static class SkyTrafficRule
{
    /// <summary>The most that are in the air at once; a flight that would be one more does not set out.</summary>
    public const int MostAloft = 12;

    /// <summary>Of an aircraft's way, the share it climbs in, and comes down in.</summary>
    public const double ClimbShare = 0.1;

    /// <summary>How often a regular flight fails to come for no reason anybody hears of: weather, a pilot with a cold.</summary>
    public const double MissChance = 0.05;

    /// <summary>How often the colony must have seen a regular flight before its absence is worth a word.</summary>
    public const int KnownAfter = 3;

    /// <summary>How many regular flights there are over the region at a time.</summary>
    public static int Regulars(SkyTraffic traffic) => traffic switch
    {
        SkyTraffic.Few => 3,
        SkyTraffic.Some => 6,
        SkyTraffic.Many => 10,
        _ => 0,
    };

    /// <summary>How many single flights there are in a day, on average, beside those that come regularly.</summary>
    public static double SinglesADay(SkyTraffic traffic) => traffic switch
    {
        SkyTraffic.Few => 1.0,
        SkyTraffic.Some => 2.0,
        SkyTraffic.Many => 4.0,
        _ => 0.0,
    };

    /// <summary>The share of the way behind it, from 0 to 1.</summary>
    public static double Share(int now, int start, int end) => end <= start ? 1.0 : Math.Clamp((now - start) / (double)(end - start), 0.0, 1.0);

    /// <summary>How high it is there, for one that cruises (or tops out) at <paramref name="metres"/>.</summary>
    public static double Metres(double metres, double share, SkyPath path) => metres * path switch
    {
        SkyPath.Arc => Math.Sin(Math.PI * Math.Clamp(share, 0.0, 1.0)),
        SkyPath.Rise => Math.Clamp(share, 0.0, 1.0),
        _ => Math.Clamp(Math.Min(share, 1.0 - share) / ClimbShare, 0.0, 1.0),
    };

    /// <summary>How long a way takes, in ticks; never less than <paramref name="least"/>, so a short one can still be seen.</summary>
    public static int Ticks(double tiles, double ticksPerTile, int least) => Math.Max(least, (int)Math.Round(Math.Max(0.0, tiles) * ticksPerTile));

    /// <summary>When a regular flight is due next, after <paramref name="last"/>: every so many days, at its own minute, give or take the roll's share of an hour.</summary>
    public static int Next(int last, int everyDays, double roll, int ticksPerDay, int ticksPerHour) =>
        last + Math.Max(1, everyDays) * ticksPerDay + (int)((Math.Clamp(roll, 0.0, 1.0) - 0.5) * 0.5 * ticksPerHour);
}

/// <summary>
/// A small exchange between two who are at war (LR11): how many are sent, how many are met on the way, and what each side says of it. Authored [A]. Game-free.
/// </summary>
public static class SkyExchangeRule
{
    /// <summary>Where on its way a missile is met, as a share of it.</summary>
    public const double MetLeast = 0.78, MetMost = 0.93;

    /// <summary>The chance that a defender's missile stops one that comes, by the two sides' levels (4 for industrial, 5 for spacer, 6 and more beyond): even at the same level, a fifth for each one apart.</summary>
    public static double StopChance(int defender, int attacker) => defender < 4 ? 0.0 : Math.Clamp(0.45 + 0.2 * (defender - attacker), 0.1, 0.85);

    /// <summary>How many the attacker says got through: all it sent, or all but one where it lost the most of them.</summary>
    public static int AttackerSays(int sent, int hits) => hits == 0 && sent > 1 ? sent - 1 : sent;

    /// <summary>How many the defender says got through: never more than did, and one less where nobody can see the hole.</summary>
    public static int DefenderSays(int hits) => hits <= 1 ? 0 : hits - 1;
}
