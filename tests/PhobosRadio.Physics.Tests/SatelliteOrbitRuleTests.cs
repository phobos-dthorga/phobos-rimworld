using System;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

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
        var now = SatelliteOrbitRule.NextPass(silo, u, v, 0, 15_000, Earth, Low, Mask);
        Assert.NotNull(now);
        Assert.True(now!.Value.Now);
        // Half a lap on it is over the far side: the next pass starts about half a lap later, and lasts a few percent of a lap.
        var later = SatelliteOrbitRule.NextPass(silo, u, v, Math.PI, 15_000, Earth, Low, Mask);
        Assert.NotNull(later);
        Assert.InRange(later!.Value.StartsInTicks, 6_000, 7_500);
        Assert.InRange(later.Value.LastsTicks, 300, 1_500);
    }

    [Fact]
    public void APlaceFarFromItsPathNeverSeesIt()
    {
        var silo = new Vec3(0, 0, 1);
        var (u, v) = SatelliteOrbitRule.Plane(silo, 0);   // a north-south circle through the silo
        var farEast = new Vec3(1, 0, 0);                  // a quarter turn east: 90 degrees from every point of that circle
        Assert.Null(SatelliteOrbitRule.NextPass(farEast, u, v, 0, 15_000, Earth, Low, Mask));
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
}
