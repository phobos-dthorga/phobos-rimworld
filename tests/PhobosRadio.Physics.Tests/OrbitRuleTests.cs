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
}
