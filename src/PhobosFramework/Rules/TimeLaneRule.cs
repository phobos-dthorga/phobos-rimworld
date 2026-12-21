using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Where moments and stretches of the game's ticks fall on a strip of time (LC34, Framework 0.843.0): as shares of it from 0 to 1, clipped to
/// what it shows, and the round steps it is divided by. Game-free, with tests.
/// </summary>
public static class TimeLaneRule
{
    public const int TicksPerHour = 2500;
    public const int TicksPerDay = 24 * TicksPerHour;

    /// <summary>The most divisions a strip gets, so their labels have room.</summary>
    public const int MostDivisions = 6;

    // Whole hours within a day and whole days beyond, so a label is never a part of one.
    static readonly int[] StepHours = { 1, 2, 3, 6, 24, 48, 120, 240, 360, 720, 1440 };

    /// <summary>Where <paramref name="tick"/> falls: 0 at the strip's start, 1 at its end, outside that when it is out of view.</summary>
    public static double Share(int tick, int from, int span) => span <= 0 ? 0.0 : ((double)tick - from) / span;

    /// <summary>Whether a moment is on the strip.</summary>
    public static bool InView(int tick, int from, int span) => span > 0 && tick >= from && (long)tick <= (long)from + span;

    /// <summary>The part of a stretch the strip shows, as shares; false when it shows none of it.</summary>
    public static bool Clip(int start, int end, int from, int span, out double a, out double b)
    {
        a = Math.Clamp(Share(start, from, span), 0.0, 1.0);
        b = Math.Clamp(Share(end, from, span), 0.0, 1.0);
        return b > a;
    }

    /// <summary>The round step, in ticks, a strip of <paramref name="span"/> is divided by.</summary>
    public static int Step(int span)
    {
        foreach (int hours in StepHours)
            if ((long)hours * TicksPerHour * MostDivisions >= span) return hours * TicksPerHour;
        int largest = StepHours[^1] * TicksPerHour;
        int times = (int)Math.Ceiling((double)span / ((double)largest * MostDivisions));
        return (int)Math.Min((long)largest * times, int.MaxValue);
    }

    /// <summary>The divisions inside a strip of <paramref name="span"/>, as ticks from its start, into <paramref name="into"/>; not its two ends.</summary>
    public static void Divisions(int span, List<int> into)
    {
        into.Clear();
        if (span <= 0) return;
        int step = Step(span);
        for (long at = step; at < span; at += step) into.Add((int)at);
    }
}
