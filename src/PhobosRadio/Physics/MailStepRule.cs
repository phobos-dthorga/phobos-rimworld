using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>One crossing from a place to the next: the tick (since the year nought) its first bit leaves, and the tick its last one is there.</summary>
public readonly record struct StepCarry(double Begins, double Ends);

/// <summary>A step of a way by steps: the place it ends at, by its number in the list the way was asked over, and when it crosses.</summary>
public readonly record struct MailStepOf(int To, StepCarry Carry);

/// <summary>
/// Mail that goes step by step across the planet (Radio 0.188.0; docs/development/radio-mail.md, ML7 to ML11). Game-free. A place that holds mail sends it on
/// when the next one can be reached, so a way is the one that has the letter there soonest, waiting and all, never the one with the fewest stops. A band opens
/// and shuts by the hour, so a crossing is worked out hour by hour, and what is across stays across while it is shut. Every figure authored.
/// </summary>
public static class MailStepRule
{
    public const double TicksPerHour = 2500;
    /// <summary>How far ahead a crossing is looked for, in hours: two days, as the hours a path opens come round each day.</summary>
    public const int LookHours = 48;
    /// <summary>How many looks a day at a path: one for every two hours.</summary>
    public const int Slots = 12;
    /// <summary>What a further stop must save to be worth it, in ticks: an hour.</summary>
    public const double WorthwhileTicks = TicksPerHour;

    /// <summary>The hour a tick is in, counted since the year nought.</summary>
    public static long HourOf(double tick) => (long)Math.Floor(tick / TicksPerHour);

    /// <summary>Which of a day's looks an hour is in.</summary>
    public static int SlotOf(long hour) => (int)((hour % 24 + 24) % 24) / 2;

    /// <summary>When so many bits would cross, from a tick on, at so many bits a tick in each hour; null when they are not across within <see cref="LookHours"/>.</summary>
    public static StepCarry? Carry(double from, double bits, Func<long, double> bitsPerTick)
    {
        double at = from, left = bits;
        double? begins = null;
        long first = HourOf(from);
        for (long hour = first; hour < first + LookHours; hour++)
        {
            double speed = bitsPerTick(hour), ends = (hour + 1) * TicksPerHour;
            if (speed > 0)
            {
                begins ??= at;
                double needs = left / speed;
                if (needs <= ends - at) return new StepCarry(begins.Value, at + needs);
                left -= (ends - at) * speed;
            }
            at = ends;
        }
        return null;
    }

    /// <summary>Whether an hour of a place's own clock is one of those it connects at by itself.</summary>
    public static bool Connects(IReadOnlyList<int> hours, int localHour)
    {
        for (int i = 0; i < hours.Count; i++)
            if (hours[i] == localHour) return true;
        return false;
    }

    /// <summary>Whether a message is small enough for a modem's largest, in kilobytes; nought sets no limit.</summary>
    public static bool Fits(double bits, double largestKilobytes) => largestKilobytes <= 0 || bits <= largestKilobytes * 8000.0;

    /// <summary>
    /// The way from one place to another that has it there soonest, in at most so many steps, or null when none does. <paramref name="cross"/> says when a piece
    /// ready at a tick would cross from one place to the next, or null. A further stop must save <see cref="WorthwhileTicks"/>.
    /// </summary>
    public static List<MailStepOf>? Soonest(int places, int from, int to, double at, int mostSteps, Func<int, int, double, StepCarry?> cross)
    {
        var arrives = new double[mostSteps + 1, places];
        var before = new int[mostSteps + 1, places];
        var by = new StepCarry[mostSteps + 1, places];
        for (int k = 0; k <= mostSteps; k++)
            for (int i = 0; i < places; i++) (arrives[k, i], before[k, i]) = (double.PositiveInfinity, -1);
        arrives[0, from] = at;
        int best = 0;
        double bestWorth = double.PositiveInfinity;
        for (int k = 1; k <= mostSteps; k++)
        {
            for (int i = 0; i < places; i++)
            {
                // Nor is there anything to gain from a place it would reach later than another way has it there.
                if (i == to || double.IsPositiveInfinity(arrives[k - 1, i]) || arrives[k - 1, i] + k * WorthwhileTicks >= bestWorth) continue;
                for (int j = 0; j < places; j++)
                {
                    // Back to where it set out is never sooner.
                    if (j == i || j == from || cross(i, j, arrives[k - 1, i]) is not { } carry || carry.Ends >= arrives[k, j]) continue;
                    (arrives[k, j], before[k, j], by[k, j]) = (carry.Ends, i, carry);
                }
            }
            double worth = arrives[k, to] + k * WorthwhileTicks;
            if (worth < bestWorth) (best, bestWorth) = (k, worth);
        }
        if (best == 0) return null;
        var way = new List<MailStepOf>();
        for (int k = best, i = to; k > 0; i = before[k, i], k--) way.Insert(0, new MailStepOf(i, by[k, i]));
        return way;
    }

    /// <summary>Whether a piece goes by steps rather than as it would otherwise (both ticks; null where there is none): only for an hour sooner, or where nothing else would take it. One already going by steps stays until something else is an hour sooner.</summary>
    public static bool BySteps(bool going, double? steps, double? otherwise)
    {
        if (steps is not { } soon) return going && otherwise == null;
        if (otherwise is not { } other) return true;
        return going ? soon <= other + WorthwhileTicks : soon + WorthwhileTicks <= other;
    }
}
