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

    // A war begins (WA3, WA13): the line is the player's choice, "How warlike the world is".
    /// <summary>
    /// The tension a pair must reach for a war to begin, by the setting's three choices: Quiet, Grudges and hard borders (the default, the owner's
    /// 0.5 of 13 Dec 2026), and Restless. Tried on PG22 at 0.6, 0.5 and 0.4: 2, 7 and 10 pairs of other factions past the line.
    /// </summary>
    public float quietLine = 0.6f, grudgesLine = 0.5f, restlessLine = 0.4f;
    /// <summary>
    /// Hope: how many times the other's strength along their shared front the side that would begin a war must have. A quarter more, so a war is begun
    /// by the side that expects to win it, never by an even match.
    /// </summary>
    public float hopeMargin = 1.25f;
    /// <summary>A faction that has lost this share of what it began a war with is losing it, and starts no other (WA3).</summary>
    public float losingShare = 0.25f;
    /// <summary>Goodwill set between two factions when a war of ours begins between them: as a World War sets it across its blocs (WW8).</summary>
    public int warGoodwill = -100;

    // Fought by fronts (WA4).
    /// <summary>Quadrums in a row a town must hold while pressed or cut off before it is besieged: two, a half year.</summary>
    public int siegeQuadrums = 2;
    /// <summary>What a besieged town's own strength counts for: three quarters, so it falls the sooner.</summary>
    public float siegeStrength = 0.75f;
}

/// <summary>How warlike the world is (WA13): the player's choice of the line a pair's tension must pass for a war to begin. Saved by name.</summary>
public enum Warlike
{
    /// <summary>Wars almost only where towns were taken from each other.</summary>
    Quiet,
    /// <summary>Old losses, and long hostile borders where a faith of conquest presses: the default.</summary>
    Grudges,
    /// <summary>Any pressing border.</summary>
    Restless,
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

    /// <summary>The line a pair's tension must reach for a war to begin (WA3), by the player's choice (WA13).</summary>
    public static double Line(Warlike warlike, WarFigures f) => warlike switch
    {
        Warlike.Quiet => f.quietLine,
        Warlike.Restless => f.restlessLine,
        _ => f.grudgesLine,
    };

    /// <summary>Whether a pair's tension has reached the line for a war to begin.</summary>
    public static bool PastLine(double tension, Warlike warlike, WarFigures f) => tension >= Line(warlike, f);

    /// <summary>
    /// Whether the side that would begin a war has hope (WA3): along their shared front it is at least <see cref="WarFigures.hopeMargin"/> times as
    /// strong as the other, no truce holds between them, and it is losing no war of its own.
    /// </summary>
    public static bool Hope(double own, double other, bool truce, bool losing, WarFigures f) =>
        !truce && !losing && own > 0.0 && own >= Math.Max(0.0, other) * f.hopeMargin;

    /// <summary>Whether a faction that has lost so much of what it began a war with is losing it (WA3): a quarter or more.</summary>
    public static bool Losing(double lostShare, WarFigures f) => lostShare >= f.losingShare;

    /// <summary>
    /// Which side of a pair would begin their war (WA3): the one stronger along their shared front, 1 for the first and 2 for the second, or 0 when
    /// neither has hope. Only the stronger can have hope, since hope is being a quarter stronger.
    /// </summary>
    public static int Starter(double strengthA, double strengthB, bool truce, bool losingA, bool losingB, WarFigures f) =>
        strengthA >= strengthB
            ? Hope(strengthA, strengthB, truce, losingA, f) ? 1 : 0
            : Hope(strengthB, strengthA, truce, losingB, f) ? 2 : 0;

    /// <summary>What a war begun from a pair's tension is over, as the war list keeps it: the largest part's name.</summary>
    public static string CauseWord(TensionCause cause) => cause switch
    {
        TensionCause.Losses => "losses",
        TensionCause.Hunger => "hunger",
        TensionCause.Faith => "faith",
        TensionCause.Goodwill => "goodwill",
        _ => "border",
    };

    /// <summary>
    /// The share of a faction's strength one of its wars has (WA4): the towns of its that face that war's enemy, out of the towns facing every
    /// enemy of all its wars together, a town facing two wars counted in each. All of it where it faces no enemy at all.
    /// </summary>
    public static double Share(int facingThisWar, int facingAllWars) =>
        facingAllWars <= 0 ? 1.0 : Math.Clamp(Math.Max(0, facingThisWar) / (double)facingAllWars, 0.0, 1.0);

    /// <summary>Whether a town that held is pressed (WA4): attacked by at least its defence, though short of what takes it.</summary>
    public static bool Pressed(double attack, double defence) => attack > 0 && attack >= defence;

    /// <summary>A town's quadrums in a row pressed or cut off, after one more quadrum: one more while it is, none once it is not.</summary>
    public static int SiegeRunAfter(int run, bool pressedOrCut) => pressedOrCut ? Math.Max(0, run) + 1 : 0;

    /// <summary>Whether a town is besieged (WA4): it has held, pressed or cut off, for <see cref="WarFigures.siegeQuadrums"/> in a row.</summary>
    public static bool Besieged(int run, WarFigures f) => run >= f.siegeQuadrums;

    /// <summary>What a town's own strength counts for at a front: less while it is besieged.</summary>
    public static double SiegeStrength(bool besieged, WarFigures f) => besieged ? f.siegeStrength : 1.0;

    /// <summary>The cause a war list's word names, or null for a war not begun from tension (one carried across, or a truce kept).</summary>
    public static TensionCause? CauseOf(string word) => word switch
    {
        "border" => TensionCause.Border,
        "losses" => TensionCause.Losses,
        "hunger" => TensionCause.Hunger,
        "faith" => TensionCause.Faith,
        "goodwill" => TensionCause.Goodwill,
        _ => null,
    };
}
