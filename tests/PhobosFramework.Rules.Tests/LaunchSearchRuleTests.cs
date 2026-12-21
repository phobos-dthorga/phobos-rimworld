using System;
using System.Collections.Generic;
using Phobos.Framework.Space;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The launch searches done in steps give the one-frame searches' own answers (Framework 0.844.0; LC43 in docs/development/launch-control.md).
/// </summary>
public class LaunchSearchRuleTests
{
    const double Earth = 6_371_000, Low = 400_000, Geo = 35_786_000;
    const int Lap = 15_000, Day = 60_000, Hour = 2_500, Step = 625;
    const long Now = 1_234_567;
    const float HeadingStep = 15f;
    static readonly double Mask = 5 * Math.PI / 180;
    static readonly Vec3 Silo = new Vec3(0.3, 0.8, -0.5).Normalized, Town = new Vec3(0.5, 0.6, -0.6).Normalized;

    static SkyTrack? OnHeading(float degrees)
    {
        var (u, v) = SatelliteOrbitRule.Plane(Silo, degrees * Math.PI / 180);
        return SkyTrack.Circling(Town, u, v, Lap, Earth, Low, Mask, Day, 0);
    }

    public static TheoryData<string> Skies => new() { "nothing up", "one up", "two up", "covered all day" };

    /// <summary>What is up already, as the passes of others over the day.</summary>
    static List<(double, double)> Others(string sky)
    {
        var spans = new List<(double, double)>();
        if (sky is "one up" or "two up") LaunchWindowRule.AddPasses(spans, OnHeading(40)!, 7_000, Day);
        if (sky == "two up") LaunchWindowRule.AddPasses(spans, OnHeading(200)!, 31_000, Day);
        if (sky == "covered all day") LaunchWindowRule.AddPasses(spans, SkyTrack.Fixed(0.0, Earth, Geo, Mask)!, 0, Day);
        return spans;
    }

    [Theory, MemberData(nameof(Skies))]
    public void WindowsFoundInStepsAreTheOnesFoundAtOnce(string sky)
    {
        SkyTrack track = OnHeading(75)!;
        foreach (int most in new[] { 1, 3 })
        {
            var steps = new LaunchWindowSteps(Others(sky), track, Now, Day, Step, Hour, most);
            int taken = 1;
            float before = 0f;
            while (steps.Step())
            {
                taken++;
                Assert.True(steps.Done > before);
                before = steps.Done;
                Assert.NotEmpty(steps.Best); // something to show as it goes
            }
            Assert.Equal(Day / Step, taken);
            Assert.Equal(1f, steps.Done);
            Assert.Equal(LaunchWindowRule.Best(Others(sky), track, Now, Day, Step, Hour, most), steps.Best);
            Assert.False(steps.Step());
        }
    }

    [Theory, MemberData(nameof(Skies))]
    public void TheHeadingFoundInStepsIsTheOneFoundAtOnce(string sky)
    {
        // One heading has no track, as a trial with nowhere to launch from has none.
        SkyTrack? TrackOf(float heading) => heading == 30f ? null : OnHeading(heading);
        LaunchWindow? WindowOf(float heading) =>
            TrackOf(heading) is { } track && LaunchWindowRule.Best(Others(sky), track, Now, Day, Step, Hour, 1) is { Count: > 0 } found ? found[0] : null;

        float atOnce = LaunchWindowRule.BestHeading(5f, HeadingStep, WindowOf);
        var steps = new LaunchHeadingSteps(5f, HeadingStep, TrackOf, track => new LaunchWindowSteps(Others(sky), track, Now, Day, Step, Hour, 1));
        int guard = 0;
        while (steps.Step()) Assert.True(++guard < 10_000);
        Assert.Equal(atOnce, steps.Heading);
        Assert.Equal(WindowOf(atOnce), steps.Window);
        Assert.Equal(1f, steps.Done);
    }

    [Fact]
    public void WithNoTrackAtAllTheHeadingIsLeftAsItWas()
    {
        var steps = new LaunchHeadingSteps(5f, HeadingStep, _ => null, _ => throw new InvalidOperationException());
        while (steps.Step()) { }
        Assert.Equal(5f, steps.Heading);
        Assert.Null(steps.Window);
        Assert.Equal(5f, LaunchWindowRule.BestHeading(5f, HeadingStep, _ => null));
    }

    /// <summary>The heading loop as the satellite kit had it before it was moved here, so that the move is held to change nothing.</summary>
    [Theory, MemberData(nameof(Skies))]
    public void TheHeadingLoopIsWhatItWas(string sky)
    {
        // On some headings the satellite never stands high enough over the town, and has no track: the loop passed over those.
        LaunchWindow? WindowOf(float heading) => OnHeading(heading) is { } track ? LaunchWindowRule.Best(Others(sky), track, Now, Day, Step, Hour, 1)[0] : null;
        float best = 5f, bestHours = -1f, bestGap = float.MaxValue, bestOwn = -1f;
        for (float heading = 0f; heading < 360f; heading += HeadingStep)
        {
            if (WindowOf(heading) is not { } window) continue;
            if (LaunchWindowRule.Beats(window, bestHours, bestGap, bestOwn)) (best, bestHours, bestGap, bestOwn) = (heading, window.CoveredHours, window.GapHours, window.OwnHours);
        }
        Assert.Equal(best, LaunchWindowRule.BestHeading(5f, HeadingStep, WindowOf));
    }
}
