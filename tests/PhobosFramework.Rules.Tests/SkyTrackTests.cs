using System;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// A satellite's way across a place's sky (Radio 0.144.0 and 0.235.0), held to the orbit rule. Moved word for word from the Radio's
/// SkyPassTests with the rule (D'thorga Framework 0.593.0, SK3 in docs/development/satellite-kit.md); what a pass carries is tested there still.
/// </summary>
public class SkyTrackTests
{
    const double Earth = 6_371_000, Low = 400_000;
    const int Lap = 15_000;
    static readonly double Mask = 5 * Math.PI / 180;

    /// <summary>A place this many degrees off the track, seen from an orbit launched over the equator.</summary>
    static SkyTrack? Track(double offDegrees, double along = 0)
    {
        double off = offDegrees * Math.PI / 180;
        var place = new Vec3(Math.Cos(off) * Math.Cos(along), Math.Cos(off) * Math.Sin(along), Math.Sin(off));
        return SkyTrack.Circling(place, new Vec3(1, 0, 0), new Vec3(0, 1, 0), Lap, Earth, Low, Mask);
    }

    // ---- The planet turns (Radio 0.235.0, SPL1 and SPL3 in docs/development/satellite-planner.md) ----

    const int Day = 60_000;

    static SkyTrack? Turning(Vec3 place, Vec3 u, Vec3 v, int lap, double turnFrom = 0) =>
        SkyTrack.Circling(place, u, v, lap, Earth, Low, Mask, Day, turnFrom);

    [Fact]
    public void ItAgreesWithTheOrbitRuleAboutWhenItIsUp()
    {
        var silo = new Vec3(0.3, 0.8, -0.5).Normalized;
        var (u, v) = SatelliteOrbitRule.Plane(silo, 1.1);
        foreach (Vec3 place in new[] { silo, new Vec3(0.4, 0.75, -0.5), new Vec3(0.2, 0.9, -0.4), new Vec3(-1, 0.2, 0.3) })
        {
            SkyTrack? track = SkyTrack.Circling(place, u, v, Lap, Earth, Low, Mask);
            bool seen = false;
            for (int tick = 0; tick < Lap * 2; tick += 7)
            {
                double angle = place.AngleTo(SatelliteOrbitRule.Direction(u, v, SatelliteOrbitRule.Phase(tick, Lap)));
                bool up = SpaceSightRule.Reaches(angle, Earth, Low, Mask);
                seen |= up;
                if (track == null) { Assert.False(up); continue; }
                Assert.Equal(angle, track.AngleAt(tick), 5);
                // Within a tick of rising or setting either answer is right.
                var (rises, sets) = track.PassAt(tick);
                if (Math.Min(Math.Abs(tick - rises), Math.Abs(sets - tick)) > 1) Assert.Equal(up, track.UpAt(tick));
            }
            Assert.Equal(seen, track != null);
        }
    }

    [Fact]
    public void APassUnderWayIsThatPassAndAfterItComesTheNext()
    {
        SkyTrack track = Track(0, along: 1.0)!;
        var (rises, sets) = track.PassAt(0);
        Assert.Equal(track.PassTicks, sets - rises, 6);
        Assert.Equal(rises, track.PassAt((rises + sets) / 2).Rises, 6);
        Assert.Equal(sets, track.PassAt((rises + sets) / 2).Sets, 6);
        Assert.Equal(rises + Lap, track.PassAt(sets + 1).Rises, 6);
        Assert.Equal(Math.PI / 2, track.ElevationAt((rises + sets) / 2), 4);
        Assert.Equal(Math.PI / 2, track.Highest, 4);
        Assert.Equal(Mask, track.ElevationAt(rises), 6);
        Assert.Equal(Mask, track.ElevationAt(sets), 6);
    }

    [Fact]
    public void ItCrossesTheSkyFromOneSideToTheOther()
    {
        SkyTrack track = Track(0)!;
        var (rises, sets) = track.PassAt(0);
        Assert.InRange(track.SkyAt(rises).Along, -1.0, -0.98);
        Assert.InRange(track.SkyAt(sets).Along, 0.98, 1.0);
        Assert.Equal(1.0, track.SkyAt((rises + sets) / 2).Up, 5);
        // The way it looks is a direction, so never longer than one.
        SkyTrack low = Track(10)!;
        var (r, s) = low.PassAt(0);
        for (double t = r; t <= s; t += 20)
        {
            var (along, up) = low.SkyAt(t);
            Assert.InRange(along * along + up * up, 0, 1.0000001);
        }
    }

    [Fact]
    public void TurningItAgreesWithTheOrbitRuleAboutWhenItIsUp()
    {
        var silo = new Vec3(0.3, 0.8, -0.5).Normalized;
        var (u, v) = SatelliteOrbitRule.Plane(silo, 1.1);
        const int lap = 3_750;
        const double turnFrom = 1_234;
        foreach (Vec3 place in new[] { silo, new Vec3(0.4, 0.75, -0.5), new Vec3(-0.2, 0.7, 0.6), new Vec3(-1, 0.2, 0.3) })
        {
            SkyTrack? track = Turning(place, u, v, lap, turnFrom);
            bool seen = false;
            for (int tick = 0; tick < Day * 2; tick += 7)
            {
                Vec3 there = SatelliteOrbitRule.Direction(u, v, SatelliteOrbitRule.Phase(tick, lap), SatelliteOrbitRule.TurnRadians(tick - turnFrom, Day));
                double angle = place.AngleTo(there);
                bool up = SpaceSightRule.Reaches(angle, Earth, Low, Mask);
                seen |= up;
                if (track == null) { Assert.False(up); continue; }
                Assert.Equal(angle, track.AngleAt(tick), 5);
                var (rises, sets) = track.PassAt(tick);
                if (Math.Min(Math.Abs(tick - rises), Math.Abs(sets - tick)) > 1) Assert.Equal(up, track.UpAt(tick));
            }
            Assert.Equal(seen, track != null);
        }
    }

    [Fact]
    public void ADaysPassesComeBackTheNextDay()
    {
        var silo = new Vec3(0, 0.5, 0.86).Normalized;
        var (u, v) = SatelliteOrbitRule.Plane(silo, 0.4);
        SkyTrack track = Turning(silo, u, v, 3_750)!;
        Assert.Equal(Day, track.RepeatTicks);
        // A few passes a day, not one a lap: the track has moved away between them.
        Assert.InRange(track.Passes.Count, 2, 15);
        foreach (double tick in new[] { 0.0, 4_321, 17_000, 33_333, 59_999 })
        {
            var (rises, sets) = track.PassAt(tick);
            var (later, laterSets) = track.PassAt(tick + 3 * Day);
            Assert.Equal(rises + 3 * Day, later, 6);
            Assert.Equal(sets + 3 * Day, laterSets, 6);
            Assert.Equal(track.AngleAt(tick), track.AngleAt(tick + Day), 6);
        }
        // Each pass rises and sets at the least elevation, and its highest is its own.
        foreach (SkyPass pass in track.Passes)
        {
            Assert.Equal(Mask, track.ElevationAt(pass.Rises), 5);
            Assert.Equal(Mask, track.ElevationAt(pass.Sets), 5);
            Assert.Equal(track.HighestOf(pass.Top), track.ElevationAt(pass.Top), 6);
            Assert.True(track.HighestOf(pass.Top) <= track.Highest + 1e-9);
        }
    }

    [Fact]
    public void APlaceFarFromTheLaunchPathSeesItOnceThePlanetTurns()
    {
        var silo = new Vec3(0, 0, 1);
        var (u, v) = SatelliteOrbitRule.Plane(silo, 0.3);
        var farEast = new Vec3(0.9, 0.3, 0.1).Normalized;
        Assert.Null(SkyTrack.Circling(farEast, u, v, 3_750, Earth, Low, Mask));
        Assert.NotNull(Turning(farEast, u, v, 3_750));
    }
}
