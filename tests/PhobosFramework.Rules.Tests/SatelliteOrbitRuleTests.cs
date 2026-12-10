using System;
using Xunit;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;

namespace Phobos.Framework.Rules.Tests;

public class SatelliteOrbitRuleTests
{
    private const double Earth = 6_371_000;
    private const double Low = 400_000;
    private static readonly double Mask = 5 * Math.PI / 180;

    [Fact]
    public void AtLaunchItStandsStraightOverTheSilo()
    {
        var silo = new Vec3(1, 0.3, 0.2).Normalized;
        var (u, v) = SatelliteOrbitRule.Plane(silo, 0.7);
        Assert.True(SatelliteOrbitRule.Direction(u, v, 0).AngleTo(silo) < 1e-9);
        Assert.Equal(0, u.Dot(v), 9);
    }

    [Fact]
    public void ItGoesRoundOnceALap()
    {
        Assert.Equal(0, SatelliteOrbitRule.Phase(15_000, 15_000), 9);
        Assert.Equal(Math.PI, SatelliteOrbitRule.Phase(7_500, 15_000), 9);
    }

    [Fact]
    public void TheSiloSeesItNowAndAgainNextLap()
    {
        var silo = new Vec3(0, 0, 1);
        var (u, v) = SatelliteOrbitRule.Plane(silo, 0);
        SkyTrack? track = SkyTrack.Circling(silo, u, v, 15_000, Earth, Low, Mask);
        Assert.NotNull(track);
        Assert.True(track!.UpAt(0));
        // Half a lap on it is over the far side: the next pass starts about half a lap later, and lasts a few percent of a lap.
        (double rises, double sets) = track.PassAt(7_500);
        Assert.InRange(rises - 7_500, 6_000, 7_500);
        Assert.InRange(sets - rises, 300, 1_500);
    }

    [Fact]
    public void APlaceFarFromItsPathNeverSeesItWhileThePlanetStandsStill()
    {
        var silo = new Vec3(0, 0, 1);
        var (u, v) = SatelliteOrbitRule.Plane(silo, 0);   // a north-south circle through the silo
        var farEast = new Vec3(1, 0, 0);                  // a quarter turn east: 90 degrees from every point of that circle
        Assert.Null(SkyTrack.Circling(farEast, u, v, 15_000, Earth, Low, Mask));
    }

    // ---- The planet turns (Radio 0.235.0, SPL1 and SPL2 in docs/development/satellite-planner.md) ----

    const int Day = 60_000;

    [Fact]
    public void EachLapItsTrackMovesWestByTheShareOfADay()
    {
        // Launched north over a place on the equator: a lap later it crosses the equator again, 360 x lap / day further west.
        var silo = new Vec3(0, 0, 1);
        var (u, v) = SatelliteOrbitRule.Plane(silo, 0);
        foreach (int lap in new[] { 3_750, 7_500, 15_000, 30_000 })
        {
            Vec3 crossing = SatelliteOrbitRule.Direction(u, v, 2 * Math.PI, SatelliteOrbitRule.TurnRadians(lap, Day));
            Assert.Equal(360.0 * lap / Day, crossing.AngleTo(silo) * 180 / Math.PI, 6);
            Assert.True(crossing.Dot(SatelliteOrbitRule.East(silo)) < 0, "west of the silo");
            Assert.Equal(0, crossing.Y, 9);
        }
    }

    [Fact]
    public void WhenTheTurningBeginsItStandsWhereAStillPlanetHadIt()
    {
        var silo = new Vec3(0.3, 0.8, -0.5).Normalized;
        var (u, v) = SatelliteOrbitRule.Plane(silo, 1.1);
        Vec3 still = SatelliteOrbitRule.Direction(u, v, 0.9);
        Assert.True(SatelliteOrbitRule.Direction(u, v, 0.9, 0).AngleTo(still) < 1e-12);
        // A whole day on, the planet is back where it was.
        Assert.True(SatelliteOrbitRule.Direction(u, v, 0.9, SatelliteOrbitRule.TurnRadians(Day, Day)).AngleTo(still) < 1e-9);
    }

    [Fact]
    public void TurningMovesPointsEastAndKeepsTheirLatitude()
    {
        var p = new Vec3(0.6, 0.5, 0.62).Normalized;
        Vec3 turned = SatelliteOrbitRule.Turn(p, 0.01);
        Assert.Equal(p.Y, turned.Y, 12);
        Assert.True((turned + p * -1).Dot(SatelliteOrbitRule.East(p)) > 0);
    }

    [Fact]
    public void EveryLapTheSettingsOfferRepeatsEachDay()
    {
        foreach (int minutes in new[] { 90, 180, 360, 720 })
            Assert.Equal(Day, SkyTrack.PeriodTicks(minutes * 2_500 / 60, Day));
        // A lap that does not divide a day repeats after the days and laps first agree, or, past ten days, after the laps nearest a day.
        Assert.Equal(2 * Day, SkyTrack.PeriodTicks(Day * 2 / 3, Day));
        Assert.Equal(16 * 3_749, SkyTrack.PeriodTicks(3_749, Day));
    }

    [Fact]
    public void TwoSatellitesSeeEachOtherUntilThePlanetIsInTheWay()
    {
        double r = Earth + Low, air = Earth + 100_000;
        // 30 degrees apart: the line stays well above the air; about 3,500 km.
        Assert.InRange(SatelliteOrbitRule.CrosslinkMetres(30 * Math.PI / 180, r, r, air)!.Value, 3_400_000, 3_600_000);
        // 50 degrees apart: the middle of the line is (R + h) cos 25° ≈ 6,137 km from the centre, below the planet: no link.
        Assert.Null(SatelliteOrbitRule.CrosslinkMetres(50 * Math.PI / 180, r, r, air));
    }

    // Radio 0.240.0 (SPL12): the inclination of an orbit launched from a latitude.
    static Vec3 At(double latitudeDegrees)
    {
        double lat = latitudeDegrees * Math.PI / 180;
        return new Vec3(Math.Cos(lat), Math.Sin(lat), 0);
    }

    [Fact]
    public void DueEastIsInclinedByTheLatitude()
    {
        var (u, v) = SatelliteOrbitRule.Plane(At(40), Math.PI / 2);
        Assert.Equal(40.0, SatelliteOrbitRule.InclinationRadians(u, v) * 180 / Math.PI, 6);
    }

    [Fact]
    public void NoHeadingIsInclinedLessThanTheLatitude()
    {
        for (int heading = 0; heading < 360; heading += 15)
        {
            var (u, v) = SatelliteOrbitRule.Plane(At(35), heading * Math.PI / 180);
            Assert.True(SatelliteOrbitRule.InclinationRadians(u, v) * 180 / Math.PI >= 35.0 - 1e-6, "heading " + heading);
        }
    }

    [Fact]
    public void NorthIsPolarAndWestIsRetrograde()
    {
        var (u, v) = SatelliteOrbitRule.Plane(At(20), 0.0);
        Assert.Equal(90.0, SatelliteOrbitRule.InclinationRadians(u, v) * 180 / Math.PI, 6);
        (u, v) = SatelliteOrbitRule.Plane(At(20), 3 * Math.PI / 2);
        Assert.Equal(160.0, SatelliteOrbitRule.InclinationRadians(u, v) * 180 / Math.PI, 6);
    }
}
