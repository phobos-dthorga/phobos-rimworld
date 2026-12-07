using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How a raid beaten back weakens the town it came from, and how the town gets over it (Framework 0.477.0; docs/development/location-matters-lessons.md,
/// LM3, the idea from Location Matters by Black Phoenix). A town's losses are its raiders the game counts as lost violently (downed, killed or taken
/// prisoner). They fade evenly over <see cref="RecoverDays"/> from the last loss. While they last the town has fewer defenders, by its losses against
/// the fighters a town of its size has, never below <see cref="LeastDefenderShare"/> of its usual. Every figure is the agent's (owner's go, 6 Dec
/// 2026: "Go with your leans"). Game-free.
/// </summary>
public static class TownLossRule
{
    /// <summary>Days a town takes to be back at full strength after its last loss.</summary>
    public const double RecoverDays = 30.0;
    /// <summary>Days after a raid arrives that its people still count against their town: a siege or a long fight, not a raider met a season later.</summary>
    public const double WatchDays = 5.0;
    /// <summary>The share of a town's people who fight for it.</summary>
    public const double FighterShare = 0.3;
    /// <summary>The fewest fighters any town has, so a small town is not emptied by a handful of losses.</summary>
    public const int LeastFighters = 10;
    /// <summary>The least a town's defenders shrink to, as a share of its usual: it is weakened, never left open.</summary>
    public const double LeastDefenderShare = 0.5;

    /// <summary>Losses still felt <paramref name="daysSince"/> days after the last of them: an even fade to none at <see cref="RecoverDays"/>.</summary>
    public static double Remaining(double losses, double daysSince)
    {
        if (losses <= 0.0 || double.IsNaN(daysSince) || daysSince >= RecoverDays) return 0.0;
        return losses * (1.0 - Math.Max(0.0, daysSince) / RecoverDays);
    }

    /// <summary>What a town feels after <paramref name="more"/> new losses: what is left of the old ones, and the new ones whole.</summary>
    public static double Added(double losses, double daysSince, int more) => Remaining(losses, daysSince) + Math.Max(0, more);

    /// <summary>What a town feels when <paramref name="back"/> of those it lost come home alive (Framework 0.546.0): what is left of its losses, less them, never below none.</summary>
    public static double Returned(double losses, double daysSince, int back) => Math.Max(0.0, Remaining(losses, daysSince) - Math.Max(0, back));

    /// <summary>How many of a town's people fight for it.</summary>
    public static int Fighters(int people) => Math.Max(LeastFighters, (int)Math.Round(Math.Max(0, people) * FighterShare));

    /// <summary>The share of its usual defenders a town has, 1 with no losses felt.</summary>
    public static double DefenderShare(double remaining, int people) =>
        remaining <= 0.0 ? 1.0 : Math.Max(LeastDefenderShare, 1.0 - remaining / Fighters(people));

    /// <summary>Whole days until a town is back at full strength, 0 when it is.</summary>
    public static int DaysToFull(double daysSince) => daysSince >= RecoverDays ? 0 : (int)Math.Ceiling(RecoverDays - Math.Max(0.0, daysSince));

    /// <summary>Whether a raider still counts against its town, <paramref name="daysSince"/> days after the raid arrived.</summary>
    public static bool StillCounts(double daysSince) => daysSince >= 0.0 && daysSince <= WatchDays;
}
