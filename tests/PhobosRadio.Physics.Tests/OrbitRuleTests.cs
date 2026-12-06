using System;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class OrbitRuleTests
{
    private const double Earth = 6_371_000;
    private const double Low = 400_000;

    [Fact]
    public void StraightOverheadTheDistanceIsTheHeight()
    {
        Assert.Equal(Low, OrbitRule.SlantMetres(0, Earth, Low), 0);
    }

    [Fact]
    public void AtFourHundredKilometresTheHorizonIsAboutTwentyDegreesAway()
    {
        // acos(6371 / 6771) = 19.8 degrees; the distance to an object right on the horizon is about 2,290 km.
        double angle = OrbitRule.HorizonAngleRadians(Earth, Low);
        Assert.Equal(19.8, angle * 180 / Math.PI, 1);
        Assert.InRange(OrbitRule.SlantMetres(angle, Earth, Low), 2_280_000, 2_300_000);
    }

    [Fact]
    public void ARadarSeesWhatIsAboveItsHorizonAndWithinItsRange()
    {
        double tenDegrees = 10 * Math.PI / 180;
        Assert.True(OrbitRule.Sees(tenDegrees, Earth, Low, 1_500_000));
        Assert.False(OrbitRule.Sees(tenDegrees, Earth, Low, 1_000_000));           // above the horizon, too far for the sum
        Assert.False(OrbitRule.Sees(30 * Math.PI / 180, Earth, Low, 9_000_000));   // below the horizon, however strong
    }

    [Fact]
    public void ElevationIsAQuarterTurnOverheadAndNoughtOnTheHorizon()
    {
        Assert.Equal(90.0, OrbitRule.ElevationRadians(0, Earth, Low) * 180 / Math.PI, 6);
        Assert.Equal(0.0, OrbitRule.ElevationRadians(OrbitRule.HorizonAngleRadians(Earth, Low), Earth, Low) * 180 / Math.PI, 6);
        Assert.True(OrbitRule.ElevationRadians(25 * Math.PI / 180, Earth, Low) < 0);   // past the horizon
    }

    [Fact]
    public void ALinkNeedsTheMinimumElevation()
    {
        double fiveDegrees = 5 * Math.PI / 180;
        Assert.True(OrbitRule.Reaches(10 * Math.PI / 180, Earth, Low, fiveDegrees));    // about 14 degrees up
        Assert.False(OrbitRule.Reaches(18 * Math.PI / 180, Earth, Low, fiveDegrees));   // about 1.9 degrees up: above the horizon, below the mask
        Assert.False(OrbitRule.Reaches(0, Earth, 0, fiveDegrees));                      // nothing in orbit
    }

    [Fact]
    public void TheFootprintEndsWhereTheLinkDoes()
    {
        // acos(6371 cos 5 / 6771) - 5 = about 15.4 degrees: about 1,710 km of ground each way, 3,400 km across.
        double fiveDegrees = 5 * Math.PI / 180;
        double edge = OrbitRule.FootprintAngleRadians(Earth, Low, fiveDegrees);
        Assert.Equal(15.4, edge * 180 / Math.PI, 1);
        Assert.True(OrbitRule.Reaches(edge - 1e-6, Earth, Low, fiveDegrees));
        Assert.False(OrbitRule.Reaches(edge + 1e-6, Earth, Low, fiveDegrees));
        // With no mask, the footprint is the horizon; with nothing in orbit, there is none.
        Assert.Equal(OrbitRule.HorizonAngleRadians(Earth, Low), OrbitRule.FootprintAngleRadians(Earth, Low, 0), 9);
        Assert.Equal(0.0, OrbitRule.FootprintAngleRadians(Earth, 0, fiveDegrees));
    }
}
