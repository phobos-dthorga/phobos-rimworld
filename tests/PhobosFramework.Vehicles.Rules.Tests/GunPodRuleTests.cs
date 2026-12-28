using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

/// <summary>A gun pod's magazine (GunPodRule, Framework 0.930.0).</summary>
public class GunPodRuleTests
{
    [Theory]
    [InlineData(220, 1.0, 220)]
    [InlineData(1200, 0.05f, 60)]
    [InlineData(10, 0.05f, 1)]
    [InlineData(21, 0.05f, 2)]
    [InlineData(0, 1.0, 0)]
    [InlineData(-3, 1.0, 0)]
    [InlineData(40, 0.0, 1)]
    public void ItAsksForWhatFillsIt(int missing, double each, int things) => Assert.Equal(things, GunPodRule.ThingsFor(missing, each));

    [Theory]
    [InlineData(220, 1.0, 220, 220)]
    [InlineData(60, 0.05f, 1200, 1200)]
    [InlineData(1, 0.05f, 10, 10)]
    [InlineData(30, 0.05f, 1200, 600)]
    [InlineData(0, 1.0, 50, 0)]
    [InlineData(5, 1.0, 0, 0)]
    [InlineData(1, 0.0, 40, 40)]
    public void WhatIsBroughtIsRounds(int things, double each, int missing, int rounds) => Assert.Equal(rounds, GunPodRule.RoundsFrom(things, each, missing));

    /// <summary>Whatever a gun takes for a round, bringing what it asked for fills it.</summary>
    [Fact]
    public void WhatItAsksForFillsIt()
    {
        foreach (double each in new[] { 1.0, 0.5, 0.05f, 0.1f, 0.3f, 2.0 })
            for (int missing = 1; missing <= 1200; missing += 7)
                Assert.Equal(missing, GunPodRule.RoundsFrom(GunPodRule.ThingsFor(missing, each), each, missing));
    }
}
