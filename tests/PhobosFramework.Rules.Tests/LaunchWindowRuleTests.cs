using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Space;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// Launch windows (Radio 0.240.0 and 0.316.0, SPL9 in docs/development/satellite-planner.md), held as the satellite kit's game-free rule since
/// Framework 0.605.0 (SK10 in docs/development/satellite-kit.md), where the sums moved word for word from the Radio's LaunchWindows.
/// </summary>
public class LaunchWindowRuleTests
{
    const double Earth = 6_371_000, Low = 400_000, Geo = 35_786_000;
    const int Lap = 15_000, Day = 60_000, Hour = 2_500, Step = 625;
    static readonly double Mask = 5 * Math.PI / 180;

    static SkyTrack Circling()
    {
        var silo = new Vec3(0.3, 0.8, -0.5).Normalized;
        var (u, v) = SatelliteOrbitRule.Plane(silo, 1.1);
        return SkyTrack.Circling(silo, u, v, Lap, Earth, Low, Mask, Day, 0)!;
    }

    static SkyTrack Overhead() => SkyTrack.Fixed(0.0, Earth, Geo, Mask)!;

    [Fact]
    public void OneThatNeverSetsFillsTheDay()
    {
        var spans = new List<(double, double)>();
        LaunchWindowRule.AddPasses(spans, Overhead(), 12_345, Day);
        Assert.Equal(new[] { (0.0, 1.0) }, spans);
    }

    [Fact]
    public void PassesAreSharesOfTheDayInOrderAndApart()
    {
        var spans = new List<(double, double)>();
        LaunchWindowRule.AddPasses(spans, Circling(), 0, Day);
        Assert.NotEmpty(spans);
        for (int i = 0; i < spans.Count; i++)
        {
            Assert.InRange(spans[i].Item1, 0.0, 1.0);
            Assert.InRange(spans[i].Item2, spans[i].Item1, 1.0);
            if (i > 0) Assert.True(spans[i].Item1 >= spans[i - 1].Item2, "passes must not overlap");
        }
    }

    [Fact]
    public void WindowsAreTheBestFirstAndAnHourApart()
    {
        List<LaunchWindow> windows = LaunchWindowRule.Best(new List<(double, double)>(), Circling(), 1_000_000, Day, Step, Hour, 3);
        Assert.InRange(windows.Count, 1, 3);
        for (int i = 1; i < windows.Count; i++)
        {
            Assert.True(Math.Round(windows[i - 1].CoveredHours, 1) >= Math.Round(windows[i].CoveredHours, 1));
            Assert.All(windows.Take(i), earlier => Assert.True(Math.Abs(earlier.Tick - windows[i].Tick) >= Hour));
        }
        Assert.All(windows, w => Assert.InRange(w.Tick, 1_000_000, 1_000_000 + Day - 1));
    }

    [Fact]
    public void AlonePlaceItCoversWhatTheTrialCovers()
    {
        foreach (LaunchWindow window in LaunchWindowRule.Best(new List<(double, double)>(), Circling(), 0, Day, Step, Hour, 3))
            Assert.Equal(window.CoveredHours, window.OwnHours, 3);
    }

    [Fact]
    public void CoveredAllDayAlreadyEveryWindowReadsAllDayAndTheTrialsOwnHoursDecide()
    {
        var already = new List<(double, double)> { (0.0, 1.0) };
        List<LaunchWindow> windows = LaunchWindowRule.Best(already, Circling(), 0, Day, Step, Hour, 3);
        Assert.All(windows, w => Assert.Equal(24f, w.CoveredHours, 3));
        Assert.All(windows, w => Assert.Equal(0f, w.GapHours, 3));
        for (int i = 1; i < windows.Count; i++) Assert.True(Math.Round(windows[i - 1].OwnHours, 1) >= Math.Round(windows[i].OwnHours, 1));
    }

    [Fact]
    public void AHeadingBeatsByHoursThenGapThenItsOwnHours()
    {
        Assert.True(LaunchWindowRule.Beats(new LaunchWindow(0, 10f, 5f, 2f), 9f, 1f, 9f));
        Assert.False(LaunchWindowRule.Beats(new LaunchWindow(0, 10f, 5f, 2f), 10.03f, 1f, 0f));
        Assert.True(LaunchWindowRule.Beats(new LaunchWindow(0, 10f, 4f, 2f), 10f, 5f, 9f));
        Assert.True(LaunchWindowRule.Beats(new LaunchWindow(0, 24f, 0f, 3f), 24f, 0f, 2f));
        Assert.False(LaunchWindowRule.Beats(new LaunchWindow(0, 24f, 0f, 2.02f), 24f, 0f, 2f));
    }

    [Fact]
    public void ALaunchSetAheadIsMeasuredAsItsWindowIs()
    {
        // The figure for the time set is a whole day once it is up: the same sum a window tried at that time gives (LC66).
        SkyTrack track = Circling();
        var others = new List<(double, double)> { (0.10, 0.20) };
        const long now = 1_000_000;
        foreach (int at in new[] { 0, Step, 9 * Hour + Step, Day - Step })
        {
            LaunchWindow window = LaunchWindowRule.Try(others, track, now, Day, at);
            (float covered, _, float own) = LaunchWindowRule.With(others, track, LaunchWindowRule.SteadyClock(now, now + at, Day), Day);
            Assert.Equal(window.CoveredHours, covered * 24f, 3);
            Assert.Equal(window.OwnHours, own * 24f, 3);
        }
    }

    [Fact]
    public void ALaunchADayAheadStillAddsItsHours()
    {
        // Counted only within the next day, a launch a day ahead added nothing at any place: the fault LC66 names.
        SkyTrack track = Circling();
        const long now = 1_000_000;
        (_, _, float own) = LaunchWindowRule.With(new List<(double, double)>(), track, LaunchWindowRule.SteadyClock(now, now + Day, Day), Day);
        Assert.True(own > 0f);
        // More than a day ahead is the same time of day; once launched, its real clock.
        Assert.Equal(LaunchWindowRule.SteadyClock(now, now + Day + 3 * Hour, Day), LaunchWindowRule.SteadyClock(now, now + 3 * Hour, Day));
        Assert.Equal(5.0 * Hour, LaunchWindowRule.SteadyClock(now, now - 5 * Hour, Day));
    }
}
