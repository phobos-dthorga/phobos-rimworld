using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A boat under in another side's water (WM21 to WM24 in docs/development/strategic-submarine-world.md).</summary>
public class ForeignWaterRuleTests
{
    static readonly ForeignWaterFigures F = new();

    [Theory]
    [InlineData(30, true, false, true)]
    [InlineData(0, true, false, false)]
    [InlineData(30, false, false, false)]
    [InlineData(30, true, true, false)]
    public void OnlyABoatUnderInWaterClosedToHerIsInBreach(double depth, bool anothers, bool granted, bool breach) =>
        Assert.Equal(breach, ForeignWaterRule.Breach(depth, anothers, granted));

    [Fact]
    public void DistressIsWhatHerPlantShowsAndOnlyOnTheSurface()
    {
        Assert.False(ForeignWaterRule.InDistress(under: false, reserveFlat: false, flooding: false, burning: false, cannotMove: false));
        Assert.True(ForeignWaterRule.InDistress(under: false, reserveFlat: true, flooding: false, burning: false, cannotMove: false));
        Assert.True(ForeignWaterRule.InDistress(under: false, reserveFlat: false, flooding: true, burning: false, cannotMove: false));
        Assert.True(ForeignWaterRule.InDistress(under: false, reserveFlat: false, flooding: false, burning: true, cannotMove: false));
        Assert.True(ForeignWaterRule.InDistress(under: false, reserveFlat: false, flooding: false, burning: false, cannotMove: true));
        Assert.False(ForeignWaterRule.InDistress(under: true, reserveFlat: true, flooding: true, burning: true, cannotMove: true));
    }

    static WaterStep After(bool inWater = true, bool under = true, bool canLeave = true, bool waits = false, bool hoursUp = false, bool holds = true) =>
        ForeignWaterRule.After(inWater, under, canLeave, waits, hoursUp, holds);

    [Fact]
    public void SheIsSeenOutAsSoonAsSheHasLeft()
    {
        Assert.Equal(WaterStep.SeenOut, After(inWater: false));
        Assert.Equal(WaterStep.SeenOut, After(inWater: false, under: false, canLeave: false, hoursUp: true));
    }

    [Fact]
    public void NothingHappensWhileHerHoursRun()
    {
        Assert.Equal(WaterStep.Wait, After());
        Assert.Equal(WaterStep.Wait, After(under: false, canLeave: false));
    }

    [Fact]
    public void WhenHerHoursAreUpHowSheLiesDecides()
    {
        Assert.Equal(WaterStep.StillThere, After(hoursUp: true));
        // On the surface and able to go, she passes as any ship may.
        Assert.Equal(WaterStep.SeenOut, After(under: false, hoursUp: true));
        Assert.Equal(WaterStep.Held, After(under: false, canLeave: false, hoursUp: true));
        // With the setting off, or no port, or a side that takes no boats in, nobody takes her in.
        Assert.Equal(WaterStep.SeenOut, After(under: false, canLeave: false, hoursUp: true, holds: false));
    }

    [Fact]
    public void ABoatThatWaitsForThemIsTakenInAsSoonAsSheIsUp()
    {
        Assert.Equal(WaterStep.Held, After(under: false, waits: true));
        Assert.Equal(WaterStep.Wait, After(under: true, waits: true));
        Assert.Equal(WaterStep.Wait, After(under: false, waits: true, holds: false));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(19, 10)]
    [InlineData(20, 8)]
    [InlineData(75, 4)]
    [InlineData(100, 1)]
    [InlineData(-20, 12)]
    [InlineData(-75, 16)]
    public void HowLongTheyHoldHerFollowsWhatTheyThinkOfHerSide(int goodwill, float days) => Assert.Equal(days, ForeignWaterRule.HeldDays(goodwill, F));

    [Fact]
    public void AnApologyHalvesTheTrustLost()
    {
        Assert.Equal(1f, ForeignWaterRule.TrustShare(false, F));
        Assert.Equal(0.5f, ForeignWaterRule.TrustShare(true, F));
    }

    [Fact]
    public void WhatTheyLearnedOfHerLoadsIsOutOfDateOnceSheHasBeenHome()
    {
        ArmsWord held = ArmsKnowledgeRule.Learn(ArmsWord.Bare, 1000, 8, LoadsKnown.None, told: true);
        Assert.Equal(held, ArmsKnowledgeRule.AsOf(held, ArmsWord.NotKnown));
        Assert.Equal(held, ArmsKnowledgeRule.AsOf(held, 900));
        ArmsWord later = ArmsKnowledgeRule.AsOf(held, 2000);
        Assert.Equal(LoadsKnown.Unknown, later.Loads);
        Assert.Equal(LoadsKnown.Unknown, later.ToldLoads);
        // Her tubes are the same tubes, and that they know of her does not pass.
        Assert.Equal(8, later.Launchers);
        Assert.True(later.Told);
        Assert.Equal(ArmsWord.Bare, ArmsKnowledgeRule.AsOf(ArmsWord.Bare, 2000));
    }
}
