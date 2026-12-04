using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>How far a town's prices can be trusted.</summary>
public enum PriceAge
{
    /// <summary>The stock they were read from still stands there.</summary>
    Fresh,
    /// <summary>The town has had new stock since: what it has and what it asks may be another thing altogether.</summary>
    Old,
}

/// <summary>
/// What is asked of towns by mail and comes back (Radio 0.191.0; docs/development/radio-mail.md, slice 4): when a standing order is due, how old a sheet of prices is, which
/// town is best for a thing, and how a week of HF is read. Game-free. Every figure authored.
/// </summary>
public static class AskedRule
{
    // ---- Standing orders ----

    /// <summary>
    /// When an order is sent again, once it has been sent: so many days after it was due, so that a wait for the right hour does not move it on for good; but never sooner than
    /// half its days from now, so that one long held up is not sent twice running.
    /// </summary>
    public static long NextAt(long due, long now, int days, long ticksPerDay) => Math.Max(due + days * ticksPerDay, now + days * ticksPerDay / 2);

    // ---- Prices ----

    public static PriceAge AgeOf(long restockAt, long now) => restockAt > 0 && now >= restockAt ? PriceAge.Old : PriceAge.Fresh;

    /// <summary>Which of some prices for one thing is best, for whoever buys (the least) or sells (the most); those that are not known are nought. -1 with none, or where all ask the same.</summary>
    public static int Best(IReadOnlyList<float> prices, bool buying)
    {
        int best = -1, known = 0;
        bool differ = false;
        for (int i = 0; i < prices.Count; i++)
        {
            if (prices[i] <= 0f) continue;
            known++;
            if (best >= 0 && prices[i] != prices[best]) differ = true;
            if (best < 0 || (buying ? prices[i] < prices[best] : prices[i] > prices[best])) best = i;
        }
        // Of one price alone nothing can be said, and of two alike neither is the better.
        return known > 1 && differ ? best : -1;
    }

    // ---- A week of HF ----

    public const int Days = 7;
    /// <summary>A look every two hours.</summary>
    public const int Slots = MailStepRule.Slots;
    public const int Looks = Days * Slots;

    /// <summary>The middle of a look, in ticks since the year nought; <paramref name="start"/> is the midnight the week begins at, by the clock it is written for.</summary>
    public static long TickOf(long start, int look) => start + (long)((look * (24 / Slots) + 1) * MailStepRule.TicksPerHour);

    /// <summary>The midnight before a tick, by a clock that stands so many hours into its day then.</summary>
    public static long Midnight(long tick, double localHour) => tick - (long)Math.Round(localHour * MailStepRule.TicksPerHour);

    /// <summary>
    /// The longest stretch of looks, one after another, over which at least this much is carried, from a look on: where it begins and how many looks it lasts. Speech is better than
    /// Morse however short, so speech is asked for first. (0, 0) with none.
    /// </summary>
    public static (int First, int Count) LongestOpen(IReadOnlyList<HfCarry> looks, int from, HfCarry least)
    {
        int best = 0, at = 0, run = 0;
        for (int i = Math.Max(0, from); i < looks.Count; i++)
        {
            run = looks[i] >= least ? run + 1 : 0;
            if (run <= best) continue;
            best = run;
            at = i - run + 1;
        }
        return (at, best);
    }
}
