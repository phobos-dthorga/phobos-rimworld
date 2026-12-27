using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One straight stretch of a graph: from one sample to another, each a place across (0 oldest, 1 newest) and a share of the height.</summary>
public readonly record struct TraceStretch(float FromX, float FromShare, float ToX, float ToShare)
{
    /// <summary>Whether it runs level.</summary>
    public bool Level => Math.Abs(FromShare - ToShare) < TraceRule.LevelShare;
}

/// <summary>
/// A small graph's line as few straight stretches as say the same (Framework 0.910.0): most of a machine's readings stand still for hours, and
/// a stretch that runs level is one stroke, not forty-seven. Game-free, with tests.
/// </summary>
public static class TraceRule
{
    /// <summary>Two samples closer than this share of the graph's height are level: under half a pixel on a small one [A].</summary>
    public const float LevelShare = 0.01f;

    /// <summary>How much room is left over the highest sample.</summary>
    const float Headroom = 1.15f;

    /// <summary>
    /// The span to draw samples over when their reading's own is far wider than they ever go (watts out of a hundred thousand): from nought, or
    /// the lowest below it, to a little over the highest, so a change shows and a steady figure is not mistaken for none.
    /// </summary>
    public static (float Min, float Max) SpanOf(HistoryRing ring)
    {
        float low = 0f, high = 0f;
        for (int i = 0; i < ring.Count; i++)
        {
            low = Math.Min(low, ring[i]);
            high = Math.Max(high, ring[i]);
        }
        return (low * Headroom, high <= 0f && low >= 0f ? 1f : high * Headroom);
    }

    /// <summary>
    /// Fills <paramref name="into"/> with the stretches of <paramref name="ring"/>'s samples scaled to <paramref name="min"/>..<paramref name="max"/>. A
    /// ring not yet full starts part of the way across, so the newest sample is always at the right.
    /// </summary>
    public static void Stretches(HistoryRing ring, float min, float max, List<TraceStretch> into)
    {
        into.Clear();
        int count = ring.Count;
        if (count < 2) return;
        float span = Math.Abs(max - min) < 1e-6f ? 1e-6f : max - min;
        float start = 1f - (float)(count - 1) / Math.Max(1, ring.Capacity - 1);
        float X(int i) => start + (1f - start) * i / (count - 1);
        float Share(int i) => Math.Max(0f, Math.Min(1f, (ring[i] - min) / span));

        int from = 0;
        float fromShare = Share(0);
        while (from < count - 1)
        {
            int to = from + 1;
            float toShare = Share(to);
            // Level: run on while each sample stays with the first, so a slow drift still shows once it adds up.
            if (Math.Abs(toShare - fromShare) < LevelShare)
            {
                while (to < count - 1 && Math.Abs(Share(to + 1) - fromShare) < LevelShare) to++;
                toShare = fromShare;
            }
            into.Add(new TraceStretch(X(from), fromShare, X(to), toShare));
            from = to;
            fromShare = toShare;
        }
    }
}
