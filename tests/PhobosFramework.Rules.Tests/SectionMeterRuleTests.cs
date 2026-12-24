using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class SectionMeterRuleTests
{
    [Fact]
    public void WhatOneSectionCostsIsTheRunSharedOut()
    {
        Assert.Equal(1.25, SectionMeterRule.CostOfOne(1250, 1000), 6);
        Assert.Equal(0.0, SectionMeterRule.CostOfOne(1250, 0));
        Assert.Equal(0.0, SectionMeterRule.CostOfOne(-5, 1000));   // a clock that stepped back costs nothing
    }

    [Fact]
    public void TheTimingsOwnCostIsEverySectionAtTheCostOfAnEmptyOne()
    {
        // 20,000 sections at 1.5 ticks of a 10 MHz clock: 3 ms.
        Assert.Equal(3.0, SectionMeterRule.OwnMs(20_000, 1.5, 10_000_000), 6);
        Assert.Equal(0.0, SectionMeterRule.OwnMs(0, 1.5, 10_000_000));
        Assert.Equal(0.0, SectionMeterRule.OwnMs(20_000, 1.5, 0));
    }

    [Theory]
    [InlineData(500, 200, 300)]
    [InlineData(500, 500, 0)]
    [InlineData(100, 500, 0)]
    public void AResetCountsFromThenOn(long now, long atReset, long since) => Assert.Equal(since, SectionMeterRule.Since(now, atReset));

    [Fact]
    public void ThreeCountersOfEverySectionStayWithinWhatAToolKeeps() => Assert.InRange(SectionMeterRule.MostSections * 3, 1, 900);
}
