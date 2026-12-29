using System;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class WorldFalloutRuleTests
{
    static readonly WorldFalloutFigures F = new();

    static double Share(double tiles, double bearing, double heading = 90) => WorldFalloutRule.Share(tiles, bearing, heading, 0.3, 1.0, F);

    [Fact]
    public void TheWholeRateLiesWhereItBurst_AndAShareAllRoundIt()
    {
        Assert.Equal(1, Share(0, 0));
        foreach (double bearing in new[] { 0.0, 90, 180, 270 }) Assert.Equal(0.3, Share(1, bearing), 6);
    }

    [Fact]
    public void ThePlumeGoesDownwindOnly()
    {
        Assert.Equal(0, Share(3, 270));
        Assert.Equal(0, Share(3, 0), 3);
        double near = Share(2, 90), far = Share(5, 90);
        Assert.InRange(near, 0.1, 0.3);
        Assert.InRange(far, 0.005, near);
        Assert.Equal(0, Share(7, 90));
    }

    [Fact]
    public void ItIsLongerThanItIsWide_AndWidensDownwind()
    {
        double onAxis = Share(4, 90), beside = Share(Math.Sqrt(16 + 1), 90 + Math.Atan(1.0 / 4) * 180 / Math.PI);
        Assert.True(beside < onAxis && beside > 0);
        double nearAcross = Share(Math.Sqrt(1 + 1), 135) / Share(1.0001, 90), farAcross = beside / onAxis;
        Assert.True(farAcross > nearAcross);
    }

    [Fact]
    public void AHeadingPastNorthReadsTheSame() => Assert.Equal(Share(3, 5, 355), Share(3, 365, -5), 9);

    [Fact]
    public void AFarmLosesByTenths()
    {
        Assert.Equal(0, WorldFalloutRule.FarmLoss(0.99e-5, F));
        Assert.Equal(1.0 / 3, WorldFalloutRule.FarmLoss(1e-4, F), 5);
        Assert.Equal(2.0 / 3, WorldFalloutRule.FarmLoss(1e-3, F), 5);
        Assert.Equal(1, WorldFalloutRule.FarmLoss(0.5, F));
        Assert.Equal(0, WorldFalloutRule.FarmLoss(0, F));
    }

    [Fact]
    public void AStruckTownsGroundIsHotForYears_AndAPlumesEdgeForWeeks()
    {
        double struck = WorldFalloutRule.DaysUntilSafe(1.5, F), edge = WorldFalloutRule.DaysUntilSafe(1.5 * Share(5, 90), F);
        Assert.InRange(struck, 600, 1000);
        Assert.InRange(edge, 5, 60);
        // The rule and the rate agree: the day it is safe, the rate is the safe one.
        Assert.Equal(F.farmsSafeAt, FalloutRule.RateAt(struck * 24, 1.5), 7);
    }

    [Theory]
    [InlineData(1.5)]
    [InlineData(0.45)]
    [InlineData(0.01)]
    public void GroundSpoilsAHarvestUntilTheDayItIsSafe_AndNeverAfter(double firstHour)
    {
        double days = WorldFalloutRule.DaysUntilSafe(firstHour, F);
        Assert.True(WorldFalloutRule.Spoils(FalloutRule.RateAt((days - 1) * 24, firstHour), F));
        Assert.False(WorldFalloutRule.Spoils(FalloutRule.RateAt((days + 1) * 24, firstHour), F));
    }

    [Fact]
    public void ABurstThatLaidNoFalloutSpoilsNothing() => Assert.False(WorldFalloutRule.Spoils(0, F));
}
