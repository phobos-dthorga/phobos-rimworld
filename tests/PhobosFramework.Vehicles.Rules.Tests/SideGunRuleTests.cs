using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class SideGunRuleTests
{
    [Theory]
    [InlineData(0, 1)]      // nobody at a sensor: aimed by eye, all on one
    [InlineData(1, 1)]
    [InlineData(2, 2)]      // the television and the infrared operator: two at once
    [InlineData(3, 2)]      // never more than her fire control handles
    public void OneTargetForEachSensorWorked(int operators, int allowed) => Assert.Equal(allowed, SideGunRule.Targets(operators, 2));

    [Fact]
    public void WhatAGunIsMeantForComesFirst()
    {
        int worstOfItsOwn = SideGunRule.Rank(true, false, true), bestOfAnother = SideGunRule.Rank(false, true, false);
        Assert.True(worstOfItsOwn < bestOfAnother);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void HeavyGunsShareAndTheLightOneTakesTheOther(bool meantFor)
    {
        int alike = SideGunRule.Rank(meantFor, true, false), free = SideGunRule.Rank(meantFor, false, false), other = SideGunRule.Rank(meantFor, false, true);
        Assert.True(alike < free);
        Assert.True(free < other);
        Assert.Equal(alike, SideGunRule.Rank(meantFor, true, true));
    }

    [Fact]
    public void TheLongestHeldGivesWay()
    {
        Assert.Equal(new[] { 1 }, SideGunRule.GiveWay(new[] { 300, 100, 500 }, 2, 2));
        Assert.Equal(new[] { 1, 0 }, SideGunRule.GiveWay(new[] { 300, 100, 500 }, 1, 2));
        Assert.Empty(SideGunRule.GiveWay(new[] { 300, 100 }, 2, -1));
    }

    [Fact]
    public void OneJustChosenByHandNeverGivesWay()
    {
        // Taken at the same tick, or by a clock that went back: still the other one.
        Assert.Equal(new[] { 1 }, SideGunRule.GiveWay(new[] { 0, 700 }, 1, 0));
        Assert.Empty(SideGunRule.GiveWay(new[] { 5 }, 0, -1));
    }

    [Theory]
    [InlineData(2, 2, 1, 1)]
    [InlineData(1, 2, 1, 2)]        // one gunner at the 105 mm: twice as long
    [InlineData(3, 2, 1, 1)]        // a third pair of hands is no help
    [InlineData(0, 2, 1, 2)]        // never without end
    [InlineData(2, 2, 0.5, 2)]
    [InlineData(1, 1, 1, 1)]
    public void HandsSetTheTimeBetweenShots(int hands, int wanted, double pace, double factor) =>
        Assert.Equal(factor, SideGunRule.LoadTime(hands, wanted, pace), 6);

    [Theory]
    [InlineData(40, 60, 100, 100)]
    [InlineData(40, 20, 100, 60)]   // what was in the racks stays there
    [InlineData(90, 60, 100, 100)]
    [InlineData(0, 0, 100, 0)]
    public void RacksKeepWhatTheyHeld(int before, int added, int capacity, int after) => Assert.Equal(after, SideGunRule.AfterRefill(before, added, capacity));
}
