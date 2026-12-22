using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>How busy actors are at starting work of their own, as a player chose it (world industry IN2, slice 3 piece 2). Saved in settings by name.</summary>
public enum InitiativePaceKind
{
    /// <summary>Nobody starts anything new; work afoot goes on.</summary>
    Off,
    /// <summary>At most one start every four years for each actor.</summary>
    Slow,
    /// <summary>At most one start every two years for each actor (the owner's choice, 17 Dec 2026).</summary>
    Ordinary,
    /// <summary>At most one start every year for each actor.</summary>
    Busy,
}

/// <summary>
/// The sums of the initiative kit (Framework 0.820.0; IN1 to IN4 in docs/development/world-industry.md, piece 2 of
/// docs/development/world-industry-slice-3.md): game-free, with tests, and no dice (IN3). An actor scores each choice it may take against that
/// choice's line; the highest above its line wins, and a tie falls by a seed from the world and the actor, so the same world always chooses the
/// same. One piece of work at a time (IN4), and a fixed least gap between one actor's starts, by the pace a player chose. A choice's stages run by
/// <see cref="PlanLifeRule"/>, as the attack planner's do.
/// </summary>
public static class InitiativeRule
{
    /// <summary>How many days a quadrum has: each actor looks on one of them, so a day's pass looks at about one in this many.</summary>
    public const int DaysPerQuadrum = 15;

    /// <summary>A salt for the tie's seed, so it does not repeat another rule's choice from the same town's seed.</summary>
    public const int TieSalt = 7741;

    /// <summary>The day of the quadrum, 0 to <see cref="DaysPerQuadrum"/> - 1, an actor looks at its choices on: from its ID, so it never moves.</summary>
    public static int DayOf(int actorId) => (int)((uint)actorId % DaysPerQuadrum);

    /// <summary>Whether a choice's score may start it: a number, and at or above its line.</summary>
    public static bool Clears(double score, double line) => !double.IsNaN(score) && !double.IsInfinity(score) && score >= line;

    /// <summary>
    /// Which choice starts: the place in <paramref name="scores"/> of the highest that clears its line in <paramref name="lines"/>, or -1 when
    /// none does. Choices scored the same fall by <paramref name="seed"/>, through <see cref="SeededPickRule"/>, never by chance.
    /// </summary>
    public static int Pick(IReadOnlyList<double> scores, IReadOnlyList<double> lines, int seed)
    {
        double best = double.NegativeInfinity;
        int first = -1, tied = 0;
        for (int i = 0; i < scores.Count && i < lines.Count; i++)
        {
            if (!Clears(scores[i], lines[i])) continue;
            if (scores[i] > best)
            {
                best = scores[i];
                first = i;
                tied = 1;
            }
            else if (scores[i] == best) tied++;
        }
        if (tied <= 1) return first;
        var weights = new double[Math.Min(scores.Count, lines.Count)];
        for (int i = 0; i < weights.Length; i++)
            weights[i] = Clears(scores[i], lines[i]) && scores[i] == best ? 1 : 0;
        List<int> chosen = SeededPickRule.Weighted(seed ^ TieSalt, weights, 1);
        return chosen.Count > 0 ? chosen[0] : first;
    }

    /// <summary>The least ticks between one actor's starts at a pace, from the ticks of a year; -1 for <see cref="InitiativePaceKind.Off"/> (never).</summary>
    public static int LeastGapTicks(InitiativePaceKind pace, int ticksPerYear) => pace switch
    {
        InitiativePaceKind.Busy => ticksPerYear,
        InitiativePaceKind.Ordinary => 2 * ticksPerYear,
        InitiativePaceKind.Slow => 4 * ticksPerYear,
        _ => -1,
    };

    /// <summary>
    /// Whether an actor may start a piece of work now: none afoot (one at a time), the pace not off, and at least the least gap since it last
    /// started one (<paramref name="lastStart"/> -1 when it never has).
    /// </summary>
    public static bool MayStart(bool workAfoot, int lastStart, int now, int leastGap)
    {
        if (workAfoot || leastGap < 0) return false;
        return lastStart < 0 || (long)now - lastStart >= leastGap;
    }

    /// <summary>A salt for an actor's first start, apart from the tie's.</summary>
    public const int FirstSalt = 9203;

    /// <summary>
    /// The first tick an actor that never started anything may (Framework 0.860.0): somewhere within one least gap of <paramref name="began"/>, when the
    /// kit first looked at this world, by the actor's own <paramref name="seed"/>. So a mod added to a world of hundreds of towns does not have them all
    /// build in the same season.
    /// </summary>
    public static int FirstStart(int seed, int began, int leastGap) =>
        leastGap <= 0 ? began : began + (int)((long)leastGap * SeededPickRule.One(seed, FirstSalt, 1000) / 1000);

    /// <summary>A stage's ticks for work of a level: its days, and more days for each level above the first, never less than none.</summary>
    public static int StageTicks(float days, float daysPerLevel, int level, int ticksPerDay)
    {
        double all = days + daysPerLevel * Math.Max(0, level);
        if (double.IsNaN(all) || all <= 0) return 0;
        double ticks = all * ticksPerDay;
        return ticks >= PlanLifeRule.Forever ? PlanLifeRule.Forever - 1 : (int)ticks;
    }
}
