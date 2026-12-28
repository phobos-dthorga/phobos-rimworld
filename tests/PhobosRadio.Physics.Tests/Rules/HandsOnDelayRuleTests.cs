using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The hands-on delay curve (signal delay LT3), with the radio's figures: felt from 0.2 s, its end at 2 s, aim twice as long, 0.8 at worst.</summary>
public class HandsOnDelayRuleTests
{
    const double Felt = 0.2, HandOver = 2.0, Slowest = 2.0, Worst = 0.8, Floor = 0.5;

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.001)]
    [InlineData(0.2)]
    public void UpToFeltNothingChanges(double roundTrip)
    {
        Assert.Equal(1.0, HandsOnDelayRule.AimTime(roundTrip, Felt, HandOver, Slowest));
        Assert.Equal(1.0, HandsOnDelayRule.AimPace(roundTrip, Felt, HandOver, Slowest));
        Assert.Equal(1.0, HandsOnDelayRule.MovingAim(roundTrip, Felt, HandOver, Worst));
    }

    [Fact]
    public void AtItsEndAimTakesTwiceAsLongAndMovingAimIsWorst()
    {
        Assert.Equal(2.0, HandsOnDelayRule.AimTime(HandOver, Felt, HandOver, Slowest), 12);
        Assert.Equal(0.5, HandsOnDelayRule.AimPace(HandOver, Felt, HandOver, Slowest), 12);
        Assert.Equal(0.8, HandsOnDelayRule.MovingAim(HandOver, Felt, HandOver, Worst), 12);
    }

    [Fact]
    public void PastItsEndTheCurveHoldsAndHandsOver()
    {
        Assert.Equal(2.0, HandsOnDelayRule.AimTime(2.56, Felt, HandOver, Slowest), 12);
        Assert.True(HandsOnDelayRule.TooSlowByHand(2.56, HandOver));
        Assert.False(HandsOnDelayRule.TooSlowByHand(1.10, HandOver));
    }

    /// <summary>LT7's cases: geostationary overhead 0.477 s (1.15 times, 97%); two geostationary, widest crosslink, 1.10 s (1.5 times, 90%).</summary>
    [Theory]
    [InlineData(0.477, 1.154, 0.969)]
    [InlineData(1.10, 1.500, 0.900)]
    public void TheMockUpsWorstCases(double roundTrip, double aimTime, double moving)
    {
        Assert.Equal(aimTime, HandsOnDelayRule.AimTime(roundTrip, Felt, HandOver, Slowest), 3);
        Assert.Equal(moving, HandsOnDelayRule.MovingAim(roundTrip, Felt, HandOver, Worst), 3);
    }

    [Fact]
    public void TheCapKeepsPictureAndDelayAboveTheFloor()
    {
        // A whole picture: delay alone.
        Assert.Equal(0.9, HandsOnDelayRule.Together(1.0, 0.9, Floor), 12);
        // A coarse picture at its worst already sits on the floor: delay takes nothing more (LT7's finding).
        Assert.Equal(0.5, HandsOnDelayRule.Together(0.5, 0.9, Floor), 12);
        // Between: the product, until it would cross the floor.
        Assert.Equal(0.54, HandsOnDelayRule.Together(0.6, 0.9, Floor), 12);
        Assert.Equal(0.5, HandsOnDelayRule.Together(0.55, 0.8, Floor), 12);
    }

    /// <summary>
    /// LT5: every link on one map, and between neighbouring world tiles, gives exactly no effect. The longest such line is a few hundred
    /// kilometres (a map of 1,000 cells at 300 m a cell, or two tiles apart), far under the 30,000 km a 0.2 s round trip needs.
    /// </summary>
    [Theory]
    [InlineData(300_000.0)]
    [InlineData(2 * WorldScaleRule.KilometresPerTile * 1000.0)]
    public void OneMapAndNeighbouringTilesGiveExactlyNothing(double metres)
    {
        const double speedOfLight = 299_792_458.0;
        double roundTrip = 2 * metres / speedOfLight;
        Assert.Equal(0.0, HandsOnDelayRule.Along(roundTrip, Felt, HandOver));
        Assert.Equal(1.0, HandsOnDelayRule.Together(1.0, HandsOnDelayRule.MovingAim(roundTrip, Felt, HandOver, Worst), Floor));
    }

    [Fact]
    public void NoNumberCountsAsNoDelay() => Assert.Equal(0.0, HandsOnDelayRule.Along(double.NaN, Felt, HandOver));
}
