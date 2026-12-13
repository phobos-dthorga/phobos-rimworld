using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The figures of wars of ours between two factions (Framework 0.664.0; docs/development/client-states-wars-diplomacy.md, slice 6, WA1 to WA13).
/// <b>Every figure here is the agent's [A]</b>, tried on the owner's world (PG22, 13 Dec 2026) and for the owner to tune in play. They live on the
/// radio's rules Def, so a pack of Defs can change them.
/// </summary>
public sealed class WarFigures
{
    // Tension (WA1): five parts, weighed. The weights add up to 1, so a pair with every part full is at 1.
    /// <summary>The border's weight: how many of the two factions' towns face each other.</summary>
    public float borderWeight = 0.3f;
    /// <summary>Hunger beside plenty's weight: one side's facing towns in hard times beside the other's not.</summary>
    public float hungerWeight = 0.2f;
    /// <summary>Old losses' weight: towns each has taken from the other, fading.</summary>
    public float lossWeight = 0.3f;
    /// <summary>Faiths at odds' weight: two different faiths, one of them a faith of conquest.</summary>
    public float faithWeight = 0.1f;
    /// <summary>Goodwill's weight: hostile adds, allied takes away.</summary>
    public float goodwillWeight = 0.1f;
    /// <summary>
    /// Facing towns (of both sides together) at which the border part is full. Tried on PG22: a share of all a pair's towns scored a large faction's
    /// long border at most 0.09 of 0.3, so a count it is.
    /// </summary>
    public int borderFull = 12;
    /// <summary>Old losses, faded, at which the loss part is full.</summary>
    public float lossFull = 4f;
    /// <summary>Days over which a town lost fades from memory: three years.</summary>
    public int lossFadeDays = 180;
    /// <summary>Tension past which the pair's goodwill falls each quadrum, and the radio and the gazette tell of the quarrel.</summary>
    public float pastHalf = 0.5f;
    /// <summary>How much goodwill a pair past half loses each quadrum: a little, so trade and the game's own relations feel it first.</summary>
    public int goodwillFall = 5;
}

/// <summary>What a pair's tension is made of (WA1), each part already weighed, so they add up to the whole.</summary>
public readonly record struct TensionParts(double Border, double Hunger, double Losses, double Faith, double Goodwill)
{
    /// <summary>The pair's tension: the parts added, from 0 to 1 (allied goodwill may take a little away).</summary>
    public double Total => Math.Clamp(Border + Hunger + Losses + Faith + Goodwill, 0.0, 1.0);

    /// <summary>The largest part: what a war between them would be over (WA3).</summary>
    public TensionCause Cause
    {
        get
        {
            TensionCause cause = TensionCause.Border;
            double most = Border;
            if (Losses > most) (cause, most) = (TensionCause.Losses, Losses);
            if (Hunger > most) (cause, most) = (TensionCause.Hunger, Hunger);
            if (Faith > most) (cause, most) = (TensionCause.Faith, Faith);
            if (Goodwill > most) cause = TensionCause.Goodwill;
            return cause;
        }
    }
}

/// <summary>What a war between two factions would be over: the largest part of their tension (WA3). Saved by name, never shown as it is.</summary>
public enum TensionCause
{
    Border,
    Losses,
    Hunger,
    Faith,
    Goodwill,
}

/// <summary>
/// The game-free rules of tension between neighbours (Framework 0.664.0; WA1, WA2): worked out from facts each game supplies (towns facing, their
/// economy, towns lost, faiths, goodwill), never rolled.
/// </summary>
public static class WarTensionRule
{
    /// <summary>The border's share, before its weight: facing towns of both sides, full at <see cref="WarFigures.borderFull"/>.</summary>
    public static double Border(int facing, WarFigures f) => f.borderFull <= 0 ? 0.0 : Math.Min(1.0, Math.Max(0, facing) / (double)f.borderFull);

    /// <summary>
    /// Hunger beside plenty's share, before its weight: one side's facing towns in hard times beside the other's not, the hungrier way round. Each
    /// share is of that side's own facing towns.
    /// </summary>
    public static double Hunger(double hardShareA, double hardShareB)
    {
        double a = Math.Clamp(hardShareA, 0.0, 1.0), b = Math.Clamp(hardShareB, 0.0, 1.0);
        return Math.Max(a * (1.0 - b), b * (1.0 - a));
    }

    /// <summary>What one town lost so many ticks ago still counts for (WA2): all of it at once, fading evenly to none at <see cref="WarFigures.lossFadeDays"/>.</summary>
    public static double LossLeft(int ageTicks, int ticksPerDay, WarFigures f)
    {
        double fade = (double)f.lossFadeDays * ticksPerDay;
        return fade <= 0 ? 0.0 : Math.Clamp(1.0 - Math.Max(0, ageTicks) / fade, 0.0, 1.0);
    }

    /// <summary>Whether a loss so old is forgotten, and may be dropped from the ledger.</summary>
    public static bool LossForgotten(int ageTicks, int ticksPerDay, WarFigures f) => LossLeft(ageTicks, ticksPerDay, f) <= 0.0;

    /// <summary>Old losses' share, before its weight: the losses between the pair, faded, full at <see cref="WarFigures.lossFull"/>.</summary>
    public static double Losses(double fadedLosses, WarFigures f) => f.lossFull <= 0f ? 0.0 : Math.Min(1.0, Math.Max(0.0, fadedLosses) / f.lossFull);

    /// <summary>Faiths at odds' share, before its weight: two different faiths, one of them a faith of conquest (Supremacist or Raider in RimWorld).</summary>
    public static double Faith(bool differentFaiths, bool eitherConquers) => differentFaiths && eitherConquers ? 1.0 : 0.0;

    /// <summary>Goodwill's share, before its weight: -1 fully allied to 1 fully hostile, from the game's goodwill of -100 to 100.</summary>
    public static double Goodwill(int goodwill) => Math.Clamp(-goodwill / 100.0, -1.0, 1.0);

    /// <summary>A pair's tension by its parts (WA1), each share weighed.</summary>
    public static TensionParts Parts(int facing, double hardShareA, double hardShareB, double fadedLosses, bool differentFaiths, bool eitherConquers,
        int goodwill, WarFigures f) => new(
        f.borderWeight * Border(facing, f),
        f.hungerWeight * Hunger(hardShareA, hardShareB),
        f.lossWeight * Losses(fadedLosses, f),
        f.faithWeight * Faith(differentFaiths, eitherConquers),
        f.goodwillWeight * Goodwill(goodwill));

    /// <summary>Whether a pair's tension is past half (<see cref="WarFigures.pastHalf"/>): its goodwill falls each quadrum, and its quarrel is news.</summary>
    public static bool PastHalf(double tension, WarFigures f) => tension >= f.pastHalf;
}
