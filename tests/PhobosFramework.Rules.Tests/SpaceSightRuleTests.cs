using System;
using Xunit;
using Phobos.Framework.Space;

namespace Phobos.Framework.Rules.Tests;

public class SpaceSightRuleTests
{
    private const double Earth = 6_371_000;
    private const double Low = 400_000;

    [Fact]
    public void StraightOverheadTheDistanceIsTheHeight()
    {
        Assert.Equal(Low, SpaceSightRule.SlantMetres(0, Earth, Low), 0);
    }

    [Fact]
    public void AtFourHundredKilometresTheHorizonIsAboutTwentyDegreesAway()
    {
        // acos(6371 / 6771) = 19.8 degrees; the distance to an object right on the horizon is about 2,290 km.
        double angle = SpaceSightRule.HorizonAngleRadians(Earth, Low);
        Assert.Equal(19.8, angle * 180 / Math.PI, 1);
        Assert.InRange(SpaceSightRule.SlantMetres(angle, Earth, Low), 2_280_000, 2_300_000);
    }

    [Fact]
    public void ARadarSeesWhatIsAboveItsHorizonAndWithinItsRange()
    {
        double tenDegrees = 10 * Math.PI / 180;
        Assert.True(SpaceSightRule.Sees(tenDegrees, Earth, Low, 1_500_000));
        Assert.False(SpaceSightRule.Sees(tenDegrees, Earth, Low, 1_000_000));           // above the horizon, too far for the sum
        Assert.False(SpaceSightRule.Sees(30 * Math.PI / 180, Earth, Low, 9_000_000));   // below the horizon, however strong
    }

    [Fact]
    public void ElevationIsAQuarterTurnOverheadAndNoughtOnTheHorizon()
    {
        Assert.Equal(90.0, SpaceSightRule.ElevationRadians(0, Earth, Low) * 180 / Math.PI, 6);
        Assert.Equal(0.0, SpaceSightRule.ElevationRadians(SpaceSightRule.HorizonAngleRadians(Earth, Low), Earth, Low) * 180 / Math.PI, 6);
        Assert.True(SpaceSightRule.ElevationRadians(25 * Math.PI / 180, Earth, Low) < 0);   // past the horizon
    }

    [Fact]
    public void ALinkNeedsTheMinimumElevation()
    {
        double fiveDegrees = 5 * Math.PI / 180;
        Assert.True(SpaceSightRule.Reaches(10 * Math.PI / 180, Earth, Low, fiveDegrees));    // about 14 degrees up
        Assert.False(SpaceSightRule.Reaches(18 * Math.PI / 180, Earth, Low, fiveDegrees));   // about 1.9 degrees up: above the horizon, below the mask
        Assert.False(SpaceSightRule.Reaches(0, Earth, 0, fiveDegrees));                      // nothing in orbit
    }

    [Fact]
    public void TheFootprintEndsWhereTheLinkDoes()
    {
        // acos(6371 cos 5 / 6771) - 5 = about 15.4 degrees: about 1,710 km of ground each way, 3,400 km across.
        double fiveDegrees = 5 * Math.PI / 180;
        double edge = SpaceSightRule.FootprintAngleRadians(Earth, Low, fiveDegrees);
        Assert.Equal(15.4, edge * 180 / Math.PI, 1);
        Assert.True(SpaceSightRule.Reaches(edge - 1e-6, Earth, Low, fiveDegrees));
        Assert.False(SpaceSightRule.Reaches(edge + 1e-6, Earth, Low, fiveDegrees));
        // With no mask, the footprint is the horizon; with nothing in orbit, there is none.
        Assert.Equal(SpaceSightRule.HorizonAngleRadians(Earth, Low), SpaceSightRule.FootprintAngleRadians(Earth, Low, 0), 9);
        Assert.Equal(0.0, SpaceSightRule.FootprintAngleRadians(Earth, 0, fiveDegrees));
    }
}
