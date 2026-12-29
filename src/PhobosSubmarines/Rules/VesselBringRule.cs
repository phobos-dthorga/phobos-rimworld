using System;

namespace Phobos.Submarines.Rules;

/// <summary>Where a boat that her seller's crew brings home is on her voyage.</summary>
public enum BringStage
{
    /// <summary>Nobody is bringing her: she lies at her seller's town, or is still being built.</summary>
    None,
    /// <summary>At sea, on her way to the buyer's harbour.</summary>
    Coming,
    /// <summary>Off the harbour, which cannot take her now.</summary>
    LyingOff,
    /// <summary>On the harbour's map, on her way to the mooring.</summary>
    SailingIn,
    /// <summary>At sea, on her way back to her seller's town.</summary>
    GoingBack,
}

/// <summary>What the crew that brings her does next.</summary>
public enum BringStep
{
    /// <summary>Goes on as it is.</summary>
    Wait,
    /// <summary>Lies off: she is there, and the harbour cannot take her.</summary>
    LieOff,
    /// <summary>Sails her in.</summary>
    ComeIn,
    /// <summary>Turns back: her seller and the buyer have become enemies, and she is held once more.</summary>
    TurnBack,
    /// <summary>Takes her back: the harbour could not take her for all the days the crew would wait.</summary>
    GiveUp,
    /// <summary>Is home again with her: she lies at her seller's town, as before.</summary>
    BackAtTown,
}

/// <summary>Why she cannot be brought now, the first that holds; <see cref="None"/> when she can.</summary>
public enum BringRefusal
{
    None,
    /// <summary>Not hers to be sent: still being built, already on her way, or the buyer's at the quay.</summary>
    NotWaiting,
    /// <summary>Her seller holds her: the two are enemies.</summary>
    Held,
    /// <summary>No harbour of the buyer's can take her as it stands.</summary>
    NoHarbour,
    /// <summary>No way by sea from her seller's town to that harbour.</summary>
    NoSeaWay,
    /// <summary>The silver for it is not there.</summary>
    Silver,
}

/// <summary>
/// A bought boat sailed home by her seller's crew (D'thorga Submarines 0.45.0; docs/development/strategic-submarine-order.md, SO15, slice sub-so-s3): where she
/// is on the voyage, what her crew does next, what is still to pay for it, and how long the way back takes. Every time is in the game's ticks. Game-free.
/// </summary>
public static class VesselBringRule
{
    /// <summary>Where she is, from what is kept of the voyage.</summary>
    /// <param name="arrives">The tick she is due where she is bound for; below 0 while nobody brings her.</param>
    /// <param name="lyingSince">The tick she began to lie off the harbour; below 0 while she does not.</param>
    public static BringStage Stage(int arrives, int lyingSince, bool goingBack, bool onTheMap) =>
        onTheMap ? BringStage.SailingIn
        : arrives < 0 ? BringStage.None
        : goingBack ? BringStage.GoingBack
        : lyingSince >= 0 ? BringStage.LyingOff
        : BringStage.Coming;

    /// <summary>
    /// What her crew does next. Enemies turn it back wherever she is at sea; a harbour that takes her brings her in, at once or after any wait; one that does
    /// not has the crew lie off, and once its days are out it takes her back, while its own town still stands to go back to.
    /// </summary>
    /// <param name="harbourTakesHer">A free mooring that holds her, a way in to it, and no fighting there.</param>
    /// <param name="hasTownToGoTo">Her seller still has the town she came from, or any other she could lie at.</param>
    public static BringStep Next(BringStage stage, int now, int arrives, int lyingSince, int waitTicks, bool enemies, bool harbourTakesHer, bool hasTownToGoTo)
    {
        switch (stage)
        {
            case BringStage.GoingBack:
                return now >= arrives ? BringStep.BackAtTown : BringStep.Wait;
            case BringStage.Coming:
                if (enemies) return BringStep.TurnBack;
                if (now < arrives) return BringStep.Wait;
                return harbourTakesHer ? BringStep.ComeIn : BringStep.LieOff;
            case BringStage.LyingOff:
                if (enemies) return BringStep.TurnBack;
                if (harbourTakesHer) return BringStep.ComeIn;
                return hasTownToGoTo && (long)now - lyingSince >= waitTicks ? BringStep.GiveUp : BringStep.Wait;
            default:
                return BringStep.Wait;
        }
    }

    /// <summary>The first reason she cannot be brought, in the order a buyer can do something about it.</summary>
    public static BringRefusal Refusal(bool waiting, bool held, bool harbour, bool seaWay, bool silver) =>
        !waiting ? BringRefusal.NotWaiting
        : held ? BringRefusal.Held
        : !harbour ? BringRefusal.NoHarbour
        : !seaWay ? BringRefusal.NoSeaWay
        : !silver ? BringRefusal.Silver
        : BringRefusal.None;

    /// <summary>What is still to pay for the voyage: its price, less what was paid for one that enemies turned back.</summary>
    public static int Owed(int fee, int paid) => Math.Max(0, fee - Math.Max(0, paid));

    /// <summary>How long the way back takes from where she is now: as long as she has sailed, and never less than an hour.</summary>
    public static int WayBack(int voyageTicks, int arrives, int now, int hour)
    {
        long left = Math.Max(0L, (long)arrives - now);
        long sailed = Math.Max(0L, voyageTicks) - left;
        return (int)Math.Max(hour, Math.Min(Math.Max(0L, voyageTicks), sailed));
    }

    /// <summary>A length of time in whole days, rounded up, and never less than one: how a voyage is said before it is paid for.</summary>
    public static int Days(int ticks, int ticksPerDay) => ticksPerDay <= 0 ? 1 : (int)Math.Max(1L, ((long)Math.Max(0, ticks) + ticksPerDay - 1) / ticksPerDay);
}
