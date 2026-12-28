using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The arithmetic of a loan from a town's credit union, game-free (docs/development/mail-and-data-connections.md, MD18 slice D, from the
/// owner's cards of 9 Dec 2026): how much a town lends by trust from its own silver, daily simple interest, the wait between loans, and how a
/// missed loan is answered in measured steps. Every sum takes a <b>mood</b>, the economy's view of the town: 1 until the living economy is
/// designed, above 1 in hard times (dearer, less lent, sooner steps), below 1 in good ones. Every figure passed in is the agent's, for the owner
/// to revise.
/// </summary>
public static class LoanRule
{
    /// <summary>The terms a loan may be taken for, in days.</summary>
    public static readonly int[] Terms = { 15, 30, 60 };

    /// <summary>What a mood is held to, so no economy can make a loan free or impossible by a stray figure.</summary>
    public const float MoodLeast = 0.25f, MoodMost = 4f;

    static float Held(float mood) => Math.Clamp(float.IsNaN(mood) ? 1f : mood, MoodLeast, MoodMost);

    /// <summary>The most a town lends: its trust share of its own silver, less in hard times, rounded down, never more than it holds; nothing to a stranger.</summary>
    public static int Limit(int vault, float trustShare, float mood) =>
        vault <= 0 || trustShare <= 0f ? 0 : Math.Min(vault, (int)MathF.Floor(vault * Math.Clamp(trustShare, 0f, 1f) / Held(mood)));

    /// <summary>One day's interest on what is owed: simple, a sixtieth of the yearly rate, never compounding on itself. A fraction, carried by the caller.</summary>
    public static float DailyInterest(int owed, float yearlyRate, float mood) =>
        owed <= 0 || yearlyRate <= 0f ? 0f : owed * yearlyRate * Held(mood) / LedgerRule.DaysPerYear;

    /// <summary>Adds a day's interest to the carried fraction, and returns the whole silver it makes now, leaving the rest carried.</summary>
    public static int Accrue(int owed, float yearlyRate, float mood, ref float carry)
    {
        carry += DailyInterest(owed, yearlyRate, mood);
        int whole = (int)MathF.Floor(carry);
        carry -= whole;
        return whole;
    }

    /// <summary>What the loan costs in all if nothing is repaid before its due day: shown before it is taken, rounded up.</summary>
    public static int OwedOnDueDay(int principal, float yearlyRate, float mood, int days) =>
        principal <= 0 ? 0 : (int)MathF.Ceiling(principal * (1f + Math.Max(0f, yearlyRate) * Held(mood) * Math.Max(0, days) / LedgerRule.DaysPerYear));

    /// <summary>Whether a new loan may be taken: the last one's whole term must have passed since it was taken (VTE's fix), even if repaid early.</summary>
    public static bool MayBorrowAgain(int nowDay, int lastTakenDay, int lastTermDays) => lastTakenDay < 0 || nowDay >= lastTakenDay + Math.Max(0, lastTermDays);

    /// <summary>
    /// How heavy a debt is for the town, 0 to 1: what is owed against the town's own silver, owing as much as it holds or more being 1. A heavy debt
    /// is answered sooner and harder (the owner's card: "as measured for the situation at hand").
    /// </summary>
    public static float Weight(int owed, int vault) => owed <= 0 ? 0f : Math.Clamp(owed / (float)Math.Max(1, vault), 0f, 1f);

    /// <summary>
    /// The days late before a step is taken, from its plain figure: sooner for a heavy debt and in hard times (half as long at the heaviest,
    /// half again as long for the lightest), never under a day.
    /// </summary>
    public static int StepAfter(int plainDays, float weight, float mood) =>
        Math.Max(1, (int)MathF.Round(plainDays * (1.5f - Math.Clamp(weight, 0f, 1f)) / Held(mood)));

    /// <summary>The goodwill a missed loan costs at each step: from the least to the most by the debt's weight, more in hard times, held to that span.</summary>
    public static int GoodwillLoss(float weight, float mood, int least, int most)
    {
        float part = Math.Clamp(Math.Clamp(weight, 0f, 1f) * Held(mood), 0f, 1f);
        return (int)MathF.Round(least + (Math.Max(least, most) - least) * part);
    }
}
