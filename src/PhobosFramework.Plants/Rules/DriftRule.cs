using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A reading on its way to a worse stage: the hours until it gets there as it moves now, and which stage that is.</summary>
public readonly record struct Drift(double Hours, int Stage);

/// <summary>
/// Whether a gauge is on its way to trouble (Framework 0.1036.0; docs/development/machines-and-chemistry/running-a-works.md, HM341): what a watch-keeper sees that an
/// alarm cannot, since an alarm waits for the limit. It reads two days of a reading and follows its line on. No dice: the same line gives the same answer. Game-free.
/// </summary>
public static class DriftRule
{
    /// <summary>The hours of a reading its line is taken from, and the last of them alone, so one that is levelling off is not followed past where it stops [A].</summary>
    public const double LineHours = 3, LastHours = 1;
    /// <summary>The hours ahead anybody sees, and the more for each level of Intellectual [A] (HM341).</summary>
    public const double LeastAhead = 2, AheadPerLevel = 0.5;

    public static double Ahead(int level) => LeastAhead + AheadPerLevel * Math.Max(0, level);

    /// <summary>
    /// The drift of a reading, or null while it holds still, moves away from every worse stage, or only swings as it has over the two days before: a wood store that is
    /// burnt down and filled again is no drift until it is lower than it has been.
    /// </summary>
    public static Drift? Of(HistoryRing samples, double samplesPerHour, IReadOnlyList<ReadingStage> stages)
    {
        int line = (int)Math.Round(LineHours * samplesPerHour), last = Math.Max(2, (int)Math.Round(LastHours * samplesPerHour));
        if (samples.Count < line || line < 3) return null;
        double slope = Slope(samples, line, samplesPerHour), lately = Slope(samples, last, samplesPerHour);
        if (slope == 0 || Math.Sign(slope) != Math.Sign(lately)) return null;
        double pace = Math.Min(Math.Abs(slope), Math.Abs(lately)), now = samples.Newest;
        ReadingLevel level = Level(stages, now);
        // It must have stood as it does now for the whole line: one still warming up passes through on its way to where it is set.
        for (int i = samples.Count - line; i < samples.Count; i++)
        {
            if (Level(stages, samples[i]) != level) return null;
        }
        Drift? nearest = null;
        for (int s = 0; s < stages.Count; s++)
        {
            if (stages[s].level <= level) continue;
            double edge = slope > 0 ? stages[s].from : stages[s].to;
            double way = slope > 0 ? edge - now : now - edge;
            // No edge on this side of it, or the stage lies behind.
            if (double.IsNaN(edge) || way < 0) continue;
            double hours = way / pace;
            if (nearest == null || hours < nearest.Value.Hours) nearest = new Drift(hours, s);
        }
        return nearest != null && !HasBeen(samples, samples.Count - line, now, slope > 0) ? nearest : null;
    }

    static ReadingLevel Level(IReadOnlyList<ReadingStage> stages, double value)
    {
        ReadingLevel level = ReadingLevel.Fine;
        for (int s = 0; s < stages.Count; s++)
        {
            if (stages[s].Holds(value) && stages[s].level > level) level = stages[s].level;
        }
        return level;
    }

    /// <summary>Whether it stood this far, or further, at any time before the line began.</summary>
    static bool HasBeen(HistoryRing samples, int before, double now, bool rising)
    {
        for (int i = 0; i < before; i++)
        {
            if (rising ? samples[i] >= now : samples[i] <= now) return true;
        }
        return false;
    }

    /// <summary>How fast the last of the samples rise, an hour: the straight line nearest to them all.</summary>
    static double Slope(HistoryRing samples, int last, double samplesPerHour)
    {
        double middle = (last - 1) / 2.0, mean = 0, up = 0, across = 0;
        int first = samples.Count - last;
        for (int i = 0; i < last; i++) mean += samples[first + i];
        mean /= last;
        for (int i = 0; i < last; i++)
        {
            up += (i - middle) * (samples[first + i] - mean);
            across += (i - middle) * (i - middle);
        }
        return up / across * samplesPerHour;
    }
}
