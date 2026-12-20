using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// The sums of a plan's life, for every kit that plans (Framework 0.815.0; IN1 in docs/development/world-industry.md, piece 1 of
/// docs/development/world-industry-slice-3.md): game-free, with tests, and no dice. A plan runs through its timed stages in order, each for its
/// own number of ticks, by its dates alone; past its last timed stage it has ended. Whether it may go on (its reason held, its actor standing)
/// is the caller's to ask at each step, as only the game knows it. The attack planner (<see cref="AttackPlanRule"/>) and the initiative kit
/// both use it, so there is never a third planner; the code guard <c>plan-life</c> keeps a stage-by-date sum from being written anywhere else.
/// </summary>
public static class PlanLifeRule
{
    /// <summary>A stage that waits for ever: it never moves on by its dates, only when the caller ends it.</summary>
    public const int Forever = int.MaxValue;

    /// <summary>
    /// The timed stage a plan is in now, from the stage <paramref name="stage"/> it was in since <paramref name="since"/>: the next one once it has
    /// been held for that stage's ticks in <paramref name="durations"/>, and <c>durations.Length</c> once its last has passed (the plan has ended
    /// by its dates). One step at a time, as a day's pass looks: a stage reached today is held from today. A stage outside the list never changes.
    /// </summary>
    public static int Next(int stage, int since, int now, ReadOnlySpan<int> durations)
    {
        if (stage < 0 || stage >= durations.Length) return stage;
        int ticks = durations[stage];
        return ticks != Forever && now - since >= ticks ? stage + 1 : stage;
    }

    /// <summary>Whether a plan in this stage is still afoot: in one of its <paramref name="timedStages"/> timed stages, not past them.</summary>
    public static bool Afoot(int stage, int timedStages) => stage >= 0 && stage < timedStages;

    /// <summary>
    /// Which of a plan's stages reached was the one standing at <paramref name="tick"/>, from the ticks each was reached at, the first first: the
    /// index into the first <paramref name="count"/> of them, or -1 before the first. A picture taken then shows what stood then.
    /// </summary>
    public static int ReachedAt(IReadOnlyList<int> ticks, int count, int tick)
    {
        int at = -1;
        for (int i = 0; i < count && i < ticks.Count; i++)
        {
            if (ticks[i] > tick) break;
            at = i;
        }
        return at;
    }

    /// <summary>Whether someone who learned of a plan may be told it ended unfinished: it did, and they had learned of it by then (learned at -1 is never).</summary>
    public static bool ToldEnded(bool endedUnfinished, int learnedFirst, int endedAt) => endedUnfinished && learnedFirst >= 0 && learnedFirst <= endedAt;

    /// <summary>Whether a new plan may be made: none afoot by this actor (one at a time), and fewer than the world's cap afoot in all (0 or less: no cap).</summary>
    public static bool MayMake(int afootByActor, int afootInWorld, int worldCap) => afootByActor == 0 && (worldCap <= 0 || afootInWorld < worldCap);
}
