using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Tests;

/// <summary>AR47: what a raiders' aircraft leaves is decided by how it came down and who of its people can still act.</summary>
public class RaiderDownRuleTests
{
    [Theory]
    // Smashed, whatever else is so.
    [InlineData(false, false, true, true, 0, RaiderDown.Lost, RaiderDownWhy.Smashed)]
    [InlineData(false, true, false, true, 3, RaiderDown.Lost, RaiderDownWhy.Smashed)]
    // At rest: the fire first, then what is left of it, then whose it is, then its people.
    [InlineData(true, true, true, true, 0, RaiderDown.Hull, RaiderDownWhy.Burning)]
    [InlineData(true, false, false, true, 0, RaiderDown.Hull, RaiderDownWhy.Broken)]
    [InlineData(true, false, true, false, 0, RaiderDown.Hull, RaiderDownWhy.Friends)]
    [InlineData(true, false, true, true, 1, RaiderDown.Hull, RaiderDownWhy.TheirPeople)]
    // Whole, an enemy's, and nobody fit to wreck it.
    [InlineData(true, false, true, true, 0, RaiderDown.Prize, RaiderDownWhy.Nobody)]
    public void WhatHappenedToItDecides(bool rests, bool burning, bool holds, bool hostile, int fit, RaiderDown fate, RaiderDownWhy why) =>
        Assert.Equal((fate, why), RaiderDownRule.For(rests, burning, holds, hostile, fit));
}
