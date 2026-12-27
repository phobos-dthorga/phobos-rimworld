using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Direction finding's sums (Radio 0.262.0): docs/development/electronic-warfare.md, EW12.</summary>
public class BearingRuleTests
{
    [Fact]
    public void BearingsReadAsACompass()
    {
        Assert.Equal(0.0, BearingRule.Bearing(0, 0, 0, 10), 6);
        Assert.Equal(90.0, BearingRule.Bearing(0, 0, 10, 0), 6);
        Assert.Equal(180.0, BearingRule.Bearing(0, 0, 0, -10), 6);
        Assert.Equal(270.0, BearingRule.Bearing(0, 0, -10, 0), 6);
        Assert.Equal(45.0, BearingRule.Bearing(5, 5, 15, 15), 6);
    }

    [Fact]
    public void TwoBearingsCrossAtTheEmitter()
    {
        // An emitter at (50, 80), heard from (0, 0) and from (100, 0).
        double a = BearingRule.Bearing(0, 0, 50, 80), b = BearingRule.Bearing(100, 0, 50, 80);
        Assert.True(BearingRule.Cross(0, 0, a, 100, 0, b, 20, out double x, out double z));
        Assert.Equal(50.0, x, 6);
        Assert.Equal(80.0, z, 6);
    }

    [Fact]
    public void AShallowCrossingSaysNothing()
    {
        // From two places almost in line with the emitter, the lines meet at a few degrees.
        double a = BearingRule.Bearing(0, 0, 0, 100), b = BearingRule.Bearing(5, 0, 0, 100);
        Assert.True(BearingRule.CrossingAngle(a, b) < 5);
        Assert.False(BearingRule.Cross(0, 0, a, 5, 0, b, 20, out _, out _));
    }

    [Fact]
    public void LinesThatMeetBehindAPlaceDoNotCross()
    {
        // Both look north from places side by side but splaying apart: their lines meet only behind them.
        Assert.False(BearingRule.Cross(0, 0, 330, 10, 0, 30, 20, out _, out _));
    }

    [Fact]
    public void TheCrossingAngleIsTheSameForOppositeBearings()
    {
        Assert.Equal(0.0, BearingRule.CrossingAngle(10, 190), 6);
        Assert.Equal(90.0, BearingRule.CrossingAngle(0, 270), 6);
        Assert.Equal(30.0, BearingRule.CrossingAngle(350, 20), 6);
    }

    [Fact]
    public void AReadBearingStaysWithinItsError()
    {
        Assert.Equal(357.0, BearingRule.Read(2, 5, -1), 6);
        Assert.Equal(7.0, BearingRule.Read(2, 5, 1), 6);
        Assert.Equal(7.0, BearingRule.Read(2, 5, 3), 6);
    }

    [Fact]
    public void ASquareCutSpreadsByTheSidewaysError() => Assert.Equal(1000 * System.Math.Sin(3 * System.Math.PI / 180), BearingRule.Spread(1000, 3, 90), 6);

    [Theory]
    [InlineData(90, 1)]
    [InlineData(30, 0.5)]
    [InlineData(0, 0)]
    [InlineData(-90, 1)]
    public void AFixIsAsSureAsItsBearingsCrossSquare(double cross, double sure) => Assert.Equal(sure, BearingRule.Sure(cross), 5);

    [Fact]
    public void AShallowCutSpreadsFurther() => Assert.True(BearingRule.Spread(1000, 3, 20) > 2.9 * BearingRule.Spread(1000, 3, 90));
}
