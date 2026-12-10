using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Space;

/// <summary>
/// One launch window (Radio 0.240.0, SPL9; in the satellite kit since Framework 0.605.0, SK10): when, the hours a day the place would then be covered
/// with its longest gap, and the hours the trial alone would cover there (Radio 0.316.0: with the place already covered all day, every window read
/// "24 h, gap 0", and only these tell them apart).
/// </summary>
public readonly record struct LaunchWindow(long Tick, float CoveredHours, float GapHours, float OwnHours);

/// <summary>
/// When to launch (slice 17 of the 6 Dec 2026 round; SPL9 in docs/development/satellite-planner.md; moved word for word from the Radio's
/// LaunchWindows into the satellite kit's game-free rules in Framework 0.605.0, SK10 in docs/development/satellite-kit.md). A trial's track over the
/// ground is fixed by where it launches from and its heading alone: the planet turns under it from its launch, so launching later only moves its
/// passes later in the day. So a window is about what is already up: the time of day whose passes fill the most of a place's gaps. Spans are shares
/// of a day, from 0 to 1. Game-free, with tests.
/// </summary>
public static class LaunchWindowRule
{
    /// <summary>
    /// The best times over the next day to launch, best first, at least <paramref name="apartTicks"/> apart: by the hours covered together with
    /// <paramref name="others"/>, then the shorter longest gap, then the more hours the trial covers by itself. <paramref name="now"/> is the
    /// absolute tick the day starts at; a window is tried every <paramref name="stepTicks"/>.
    /// </summary>
    public static List<LaunchWindow> Best(List<(double, double)> others, SkyTrack track, long now, int dayTicks, int stepTicks, int apartTicks, int most)
    {
        var windows = new List<LaunchWindow>();
        var all = new List<LaunchWindow>();
        for (int at = 0; at < dayTicks; at += stepTicks)
        {
            // Launched "at" ticks from now and up for a long while: its passes over the day from now, as they will stand each day.
            (float covered, float gap, float own) = With(others, track, dayTicks - at, dayTicks);
            all.Add(new LaunchWindow(now + at, covered * 24f, gap * 24f, own * 24f));
        }
        foreach (LaunchWindow window in all.OrderByDescending(static w => Math.Round(w.CoveredHours, 1)).ThenBy(static w => w.GapHours)
            .ThenByDescending(static w => Math.Round(w.OwnHours, 1)).ThenBy(static w => w.Tick))
        {
            if (windows.Any(w => Math.Abs(w.Tick - window.Tick) < apartTicks)) continue;
            windows.Add(window);
            if (windows.Count >= most) break;
        }
        return windows;
    }

    /// <summary>
    /// Whether a heading's best window beats the best so far (Radio 0.316.0): more hours covered, or as many with a shorter gap, or the same again
    /// with more hours the trial covers by itself (where every heading leaves the place covered alike, covered all day already).
    /// </summary>
    public static bool Beats(LaunchWindow window, float bestHours, float bestGap, float bestOwn)
    {
        bool same = Math.Abs(window.CoveredHours - bestHours) <= 0.05f;
        return window.CoveredHours > bestHours + 0.05f || same && window.GapHours < bestGap - 0.05f
            || same && Math.Abs(window.GapHours - bestGap) <= 0.05f && window.OwnHours > bestOwn + 0.05f;
    }

    /// <summary>The share of the day covered with the trial's passes added, the longest gap, and the share the trial covers alone.</summary>
    public static (float Covered, float Gap, float Own) With(List<(double, double)> others, SkyTrack track, double clockNow, double dayTicks)
    {
        var own = new List<(double, double)>();
        AddPasses(own, track, clockNow, dayTicks);
        var spans = new List<(double, double)>(others);
        spans.AddRange(own);
        return ((float)SpanRule.Covered(spans), (float)SpanRule.LongestGap(spans), (float)SpanRule.Covered(own));
    }

    /// <summary>A track's passes over the day from its clock now, as shares of the day; one that never sets fills it.</summary>
    public static void AddPasses(List<(double, double)> spans, SkyTrack track, double start, double day)
    {
        if (track.Always)
        {
            spans.Add((0.0, 1.0));
            return;
        }
        double end = start + day, at = start;
        for (int guard = 0; guard < 256; guard++)
        {
            SkyPass pass = track.PassOf(at);
            if (pass.Rises >= end || pass.Sets <= at) break;
            spans.Add(((Math.Max(pass.Rises, start) - start) / day, (Math.Min(pass.Sets, end) - start) / day));
            at = pass.Sets + 1.0;
        }
    }
}
