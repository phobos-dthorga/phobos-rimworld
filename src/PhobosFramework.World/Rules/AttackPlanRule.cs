using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A plan's stage (Framework 0.710.0; FA1, FA4 in docs/development/faction-attacks.md). Saved by name: never rename one.</summary>
public enum PlanStage
{
    /// <summary>They look at the target: what they know of it, and what more they can learn.</summary>
    Look,
    /// <summary>They gather what the attack needs at the sending town.</summary>
    Gather,
    /// <summary>Ready, waiting for the storyteller to send a raid by them against the target.</summary>
    Ripe,
    /// <summary>It became the storyteller's raid.</summary>
    Struck,
    /// <summary>It ended without striking: the reason, the sender or the target was gone, or it waited too long.</summary>
    StoodDown,
}

/// <summary>
/// What the colony has learned of a plan (Framework 0.714.0; FA32 in docs/development/faction-attacks.md): each sensor tells only what it could. A
/// gather seen tells who gathers and where; a net overheard tells what they go for; a prisoner or a codebook (later) the cause. Kept in a fact's
/// detail as a number: never renumber one.
/// </summary>
[Flags]
public enum PlanTold
{
    None = 0,
    /// <summary>Who plans it, and the town they gather at.</summary>
    Sender = 1,
    /// <summary>Which of the colony's places it is aimed at.</summary>
    Target = 2,
    /// <summary>Why they come.</summary>
    Cause = 4,
}

/// <summary>How long each stage lasts, in ticks [A, authored: for the replay (FA123) to set]. Gathering takes longer the farther the target is.</summary>
public readonly record struct PlanTimes(int LookTicks, int GatherTicks, int GatherTicksPerHundredTiles, int RipeTicks);

/// <summary>
/// The sums of a plan's life (Framework 0.710.0; FA1 to FA9, FA107 in docs/development/faction-attacks.md): game-free, with tests, and no dice.
/// A plan moves on by its dates alone; whether it may go on (its reason held, its sender and target standing) is the caller's to ask at each step
/// (FA5), as only the game knows it. Its stages' dates are <see cref="PlanLifeRule"/>'s sums (Framework 0.815.0, IN1), shared with the initiative
/// kit: look, gather and ripe are its timed stages, and a ripe plan past its time stands down.
/// </summary>
public static class AttackPlanRule
{
    /// <summary>How many of <see cref="PlanStage"/>'s stages are timed, from the first: look, gather and ripe. Past them a plan has ended.</summary>
    const int TimedStages = (int)PlanStage.Ripe + 1;

    /// <summary>Whether a plan of this stage is still afoot: not yet struck or stood down.</summary>
    public static bool Afoot(PlanStage stage) => PlanLifeRule.Afoot((int)stage, TimedStages);

    /// <summary>How long gathering takes for a target this many tiles away: the base, and more per hundred tiles. Never less than the base.</summary>
    public static int GatherTicks(PlanTimes times, float tiles)
    {
        if (tiles <= 0f || float.IsInfinity(tiles) || float.IsNaN(tiles)) return times.GatherTicks;
        return times.GatherTicks + (int)(times.GatherTicksPerHundredTiles * tiles / 100f);
    }

    /// <summary>
    /// The stage a plan is in now, from the stage it was in since <paramref name="since"/>: look, then gather, then ripe; a ripe plan nobody
    /// calls on stands down once it has waited <see cref="PlanTimes.RipeTicks"/> (FA8). Struck and stood down never change.
    /// </summary>
    public static PlanStage Next(PlanStage stage, int since, int now, PlanTimes times, float tiles)
    {
        if (!Afoot(stage)) return stage;
        ReadOnlySpan<int> durations = stackalloc int[TimedStages]
        {
            times.LookTicks,
            GatherTicks(times, tiles),
            times.RipeTicks >= 0 ? times.RipeTicks : PlanLifeRule.Forever,
        };
        int next = PlanLifeRule.Next((int)stage, since, now, durations);
        return next >= TimedStages ? PlanStage.StoodDown : (PlanStage)next;
    }

    /// <summary>
    /// The stage a plan was in at <paramref name="tick"/>, from its stages reached (by name) and their ticks, the first first (Framework 0.714.0): a picture
    /// taken then shows what stood then (FA23). Null before its first stage, or for a name no stage has.
    /// </summary>
    public static PlanStage? StageAt(IReadOnlyList<string> stages, IReadOnlyList<int> ticks, int tick)
    {
        int at = PlanLifeRule.ReachedAt(ticks, stages.Count, tick);
        return at >= 0 && Enum.TryParse(stages[at], out PlanStage stage) ? stage : null;
    }

    /// <summary>Whether the colony may be told that a plan it knew of has ended without striking (FA84): it stood down, and the colony had learned of it
    /// before then. A plan that struck is told by its raid's letter instead.</summary>
    public static bool ToldEnded(PlanStage stage, int learnedFirst, int endedAt) => PlanLifeRule.ToldEnded(stage == PlanStage.StoodDown, learnedFirst, endedAt);

    /// <summary>
    /// The share of a plan's gathered means its town still has (Framework 0.802.0; FA29 in docs/development/faction-attacks.md, slice fa-s4): the
    /// smaller of its fighters' share and its vehicles' share, each counted only when it gathered some; 1 when it gathered none of either. Never
    /// above 1: means come back to what was gathered, not beyond it.
    /// </summary>
    public static double MeansLeft(double gatheredFighters, double fightersNow, int gatheredVehicles, int vehiclesNow)
    {
        double left = 1.0;
        if (gatheredFighters > 0) left = Math.Min(left, Math.Max(0.0, fightersNow) / gatheredFighters);
        if (gatheredVehicles > 0) left = Math.Min(left, Math.Max(0, vehiclesNow) / (double)gatheredVehicles);
        return Math.Max(0.0, Math.Min(1.0, left));
    }

    /// <summary>How many ticks a plan slips for a share of its means lost (FA29): that share of its gathering. 0 for none or a gain.</summary>
    public static int Slip(double shareLost, int gatherTicks) =>
        shareLost <= 0 || gatherTicks <= 0 || double.IsNaN(shareLost) ? 0 : (int)(Math.Min(1.0, shareLost) * gatherTicks);

    /// <summary>
    /// When a plan's stage now began, once it slips by <paramref name="slip"/> ticks (FA29): a gathering plan's start moves on by that much, never past
    /// now; a ripe plan goes back to gathering with only that much left of it. The stage it is in after is <paramref name="stage"/> for a gathering
    /// plan and Gather for a ripe one.
    /// </summary>
    public static int SlippedSince(PlanStage stage, int since, int now, int slip, int gatherTicks)
    {
        if (slip <= 0) return since;
        if (stage == PlanStage.Ripe) return now - Math.Max(0, gatherTicks - slip);
        return Math.Min(now, since + slip);
    }

    /// <summary>Whether a plan's town is too weak to go on (FA29): less than <paramref name="below"/> of its gathered means left.</summary>
    public static bool TooWeak(double meansLeft, double below) => meansLeft < below;

    /// <summary>Whether a new plan may be made: none afoot by this faction (FA7: one at a time), and fewer than the world's cap afoot in all.</summary>
    public static bool MayMake(int afootByFaction, int afootInWorld, int worldCap) => PlanLifeRule.MayMake(afootByFaction, afootInWorld, worldCap);
}
