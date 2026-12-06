using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Spans of a repeating stretch of time, each from 0 to 1 of it (slice 15 of the 6 Dec 2026 round; SPL7 in
/// docs/development/satellite-planner.md): what several of them cover together, and the longest stretch none covers. The stretch repeats
/// (a day's satellite passes do), so a gap may run over its end into its start. Game-free, with tests.
/// </summary>
public static class SpanRule
{
    /// <summary>The spans joined where they touch or overlap, clipped to 0 to 1, in order.</summary>
    public static List<(double From, double To)> Union(IEnumerable<(double From, double To)> spans)
    {
        var sorted = new List<(double From, double To)>();
        foreach ((double from, double to) in spans)
        {
            double a = Math.Clamp(from, 0.0, 1.0), b = Math.Clamp(to, 0.0, 1.0);
            if (b > a) sorted.Add((a, b));
        }
        sorted.Sort(static (x, y) => x.From.CompareTo(y.From));
        var joined = new List<(double From, double To)>();
        foreach ((double from, double to) in sorted)
        {
            if (joined.Count > 0 && from <= joined[^1].To) joined[^1] = (joined[^1].From, Math.Max(joined[^1].To, to));
            else joined.Add((from, to));
        }
        return joined;
    }

    /// <summary>How much of the stretch they cover together, from 0 to 1.</summary>
    public static double Covered(IEnumerable<(double From, double To)> spans)
    {
        double sum = 0.0;
        foreach ((double from, double to) in Union(spans)) sum += to - from;
        return sum;
    }

    /// <summary>The longest stretch none covers, from 0 to 1, a gap over the end running on into the start: 1 with no span, 0 when they cover it all.</summary>
    public static double LongestGap(IEnumerable<(double From, double To)> spans)
    {
        List<(double From, double To)> joined = Union(spans);
        if (joined.Count == 0) return 1.0;
        double longest = 0.0;
        for (int i = 1; i < joined.Count; i++) longest = Math.Max(longest, joined[i].From - joined[i - 1].To);
        return Math.Max(longest, joined[0].From + (1.0 - joined[^1].To));
    }

    /// <summary>
    /// The stretches both sets cover at once, joined and in order (Framework 0.501.0, for the satellite planner's towns and aircraft: a call needs
    /// one satellite both ends can see).
    /// </summary>
    public static List<(double From, double To)> Overlap(IEnumerable<(double From, double To)> one, IEnumerable<(double From, double To)> other)
    {
        List<(double From, double To)> a = Union(one), b = Union(other);
        var both = new List<(double From, double To)>();
        int i = 0, j = 0;
        while (i < a.Count && j < b.Count)
        {
            double from = Math.Max(a[i].From, b[j].From), to = Math.Min(a[i].To, b[j].To);
            if (to > from) both.Add((from, to));
            if (a[i].To < b[j].To) i++;
            else j++;
        }
        return both;
    }

    /// <summary>The gaps between them, in order; a gap over the end is given as two pieces, one at each end.</summary>
    public static List<(double From, double To)> Gaps(IEnumerable<(double From, double To)> spans)
    {
        List<(double From, double To)> joined = Union(spans);
        var gaps = new List<(double From, double To)>();
        double at = 0.0;
        foreach ((double from, double to) in joined)
        {
            if (from > at) gaps.Add((at, from));
            at = to;
        }
        if (at < 1.0) gaps.Add((at, 1.0));
        return gaps;
    }
}
