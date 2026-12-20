using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class SealedHazardRuleTests
{
    [Fact]
    public void ABatteryGivesOffNothingUntilNearFull()
    {
        Assert.Equal(0, SealedHazardRule.GassingShare(0.5));
        Assert.Equal(0, SealedHazardRule.GassingShare(SealedHazardRule.GassingFrom));
        Assert.Equal(SealedHazardRule.GassingShareAtFull / 2, SealedHazardRule.GassingShare(0.9), 6);
        Assert.Equal(SealedHazardRule.GassingShareAtFull, SealedHazardRule.GassingShare(1), 6);
        Assert.Equal(0, SealedHazardRule.HydrogenGrams(1000, 0.5));
    }

    [Fact]
    public void OneBurnerKeepsUpWithABankChargingAtAKilowatt()
    {
        double worst = SealedHazardRule.HydrogenGrams(1000, 1);
        Assert.Equal(30, worst, 6);
        Assert.True(SealedHazardRule.BurnersTake(1, 1).Hydrogen >= worst);
        Assert.Equal((0.0, 0.0), SealedHazardRule.BurnersTake(0, 5));
    }

    [Fact]
    public void WhatIsTakenLeavesTheRest()
    {
        Assert.Equal(0.75, SealedHazardRule.Kept(4, 1), 6);
        Assert.Equal(0, SealedHazardRule.Kept(1, 4));
        Assert.Equal(1, SealedHazardRule.Kept(2, 0));
        Assert.Equal(0, SealedHazardRule.Kept(0, 1));
    }

    [Fact]
    public void AWarningComesLongBeforeItCatches()
    {
        Assert.Equal(HydrogenLevel.Clear, SealedHazardRule.Level(0.1));
        Assert.Equal(HydrogenLevel.Warning, SealedHazardRule.Level(SealedHazardRule.WarningShare));
        Assert.Equal(HydrogenLevel.Warning, SealedHazardRule.Level(0.99));
        Assert.Equal(HydrogenLevel.Catches, SealedHazardRule.Level(1));
    }

    [Fact]
    public void ItCatchesOnlyWithASparkAndOnlyAtThePoint()
    {
        Assert.False(SealedHazardRule.Ignites(1, spark: false));
        Assert.False(SealedHazardRule.Ignites(0.9, spark: true));
        Assert.True(SealedHazardRule.Ignites(1, spark: true));
    }

    [Fact]
    public void MoreGasReachesFurtherWithinItsBounds()
    {
        Assert.Equal(SealedHazardRule.ReachAtLeast, SealedHazardRule.Reach(0), 6);
        Assert.Equal(SealedHazardRule.ReachAtMost, SealedHazardRule.Reach(1000), 6);
        Assert.True(SealedHazardRule.Reach(30) > SealedHazardRule.Reach(10));
    }
}
