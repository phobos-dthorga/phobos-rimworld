using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>When a band is open through a day: from this hour until that one (exclusive, 0 to 23, running past midnight where it must), and for how
/// many hours: 0 when it stays shut, 24 when it never shuts.</summary>
public readonly record struct OpenHours(int From, int Until, int Hours)
{
    public bool Never => Hours == 0;
    public bool Always => Hours >= 24;
}

/// <summary>
/// The HF bands tab's day (Radio 0.147.0; docs/development/radio-visuals.md, "The HF bands tab's new look"): the hours a band is open in one
/// stretch, from its share of days open at each hour. Game-free; compiled into the unit tests.
/// </summary>
public static class HfDayRule
{
    /// <summary>The longest stretch of hours at or over <paramref name="open"/>, the day taken as a ring so that a night counts as one stretch; the
    /// first of two as long.</summary>
    public static OpenHours Longest(IReadOnlyList<double> shares, double open)
    {
        int hours = shares.Count;
        int bestFrom = 0, best = 0, run = 0;
        // Twice round, so that a stretch over midnight is seen whole.
        for (int i = 0; i < hours * 2; i++)
        {
            run = shares[i % hours] >= open ? run + 1 : 0;
            if (run > hours) run = hours;
            if (run <= best) continue;
            best = run;
            bestFrom = i - run + 1;
        }
        if (best == 0) return default;
        if (best >= hours) return new OpenHours(0, 0, hours);
        return new OpenHours(bestFrom % hours, (bestFrom + best) % hours, best);
    }

    /// <summary>A value at any time of day between the hours' own, each hour's standing at its middle, the day taken as a ring.</summary>
    public static double At(IReadOnlyList<double> byHour, double hour)
    {
        int hours = byHour.Count;
        double at = (hour - 0.5 + hours) % hours;
        int first = (int)Math.Floor(at) % hours;
        double part = at - Math.Floor(at);
        return byHour[first] * (1.0 - part) + byHour[(first + 1) % hours] * part;
    }
}
