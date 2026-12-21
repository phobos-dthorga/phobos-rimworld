using System;
using System.Collections.Generic;

namespace Phobos.Framework.Space;

/// <summary>
/// The window search a little at a time (Framework 0.844.0; LC43 in docs/development/launch-control.md): one launch time a step, by the same sums and
/// the same choice as <see cref="LaunchWindowRule.Best"/>, so that once done it gives the same windows. Game-free, with tests that hold the two to that.
/// </summary>
public sealed class LaunchWindowSteps
{
    readonly List<(double, double)> others;
    readonly SkyTrack track;
    readonly long now;
    readonly int dayTicks, stepTicks, apartTicks, most;
    readonly List<LaunchWindow> all = new();
    List<LaunchWindow>? best;
    int at;

    /// <summary>The figures are <see cref="LaunchWindowRule.Best"/>'s own.</summary>
    public LaunchWindowSteps(List<(double, double)> others, SkyTrack track, long now, int dayTicks, int stepTicks, int apartTicks, int most)
    {
        (this.others, this.track, this.now) = (others, track, now);
        (this.dayTicks, this.stepTicks, this.apartTicks, this.most) = (dayTicks, stepTicks, apartTicks, most);
    }

    /// <summary>How much of the day is looked at, from 0 to 1.</summary>
    public float Done => Math.Min(1f, at / (float)dayTicks);

    /// <summary>The best windows of those tried so far, best first.</summary>
    public List<LaunchWindow> Best => best ??= LaunchWindowRule.Pick(all, apartTicks, most);

    /// <summary>Tries one launch time; whether more are left.</summary>
    public bool Step()
    {
        if (at >= dayTicks) return false;
        all.Add(LaunchWindowRule.Try(others, track, now, dayTicks, at));
        best = null;
        at += stepTicks;
        return at < dayTicks;
    }
}

/// <summary>
/// The search for the best heading a little at a time (Framework 0.844.0; LC43): a step makes one heading's track, or tries one launch time on it. Once
/// done it gives the same heading as <see cref="LaunchWindowRule.BestHeading"/> over the same day. Game-free, with tests that hold the two to that.
/// </summary>
public sealed class LaunchHeadingSteps
{
    readonly Func<float, SkyTrack?> trackOf;
    readonly Func<SkyTrack, LaunchWindowSteps> dayOf;
    readonly float headingStep;
    float trying;
    LaunchWindowSteps? day;

    /// <param name="start">The heading given back where none covers the place.</param>
    /// <param name="headingStep">How far apart the headings tried are, in degrees.</param>
    /// <param name="trackOf">A heading's way over the place, or null where it has none.</param>
    /// <param name="dayOf">The search through the day for one track, for its one best window.</param>
    public LaunchHeadingSteps(float start, float headingStep, Func<float, SkyTrack?> trackOf, Func<SkyTrack, LaunchWindowSteps> dayOf)
    {
        (Heading, this.headingStep, this.trackOf, this.dayOf) = (start, headingStep, trackOf, dayOf);
    }

    /// <summary>The best heading so far, in degrees, and its best window; no window while none covers the place.</summary>
    public float Heading { get; private set; }
    public LaunchWindow? Window { get; private set; }

    /// <summary>How much of the circle is looked at, from 0 to 1.</summary>
    public float Done => Math.Min(1f, (trying + headingStep * (day?.Done ?? 0f)) / 360f);

    /// <summary>Does one step; whether more are left.</summary>
    public bool Step()
    {
        if (trying >= 360f) return false;
        if (day == null)
        {
            if (trackOf(trying) is { } track) day = dayOf(track);
            else trying += headingStep;
            return trying < 360f;
        }
        if (day.Step()) return true;
        if (day.Best is { Count: > 0 } found && LaunchWindowRule.Beats(found[0], Window)) (Heading, Window) = (trying, found[0]);
        day = null;
        trying += headingStep;
        return trying < 360f;
    }
}
