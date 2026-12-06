using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>MA60 of radio-mail-answers.md: things round a ring, groups apart.</summary>
public class RingLayoutRuleTests
{
    [Fact]
    public void OneGroupIsEvenlySpacedFromTheTop()
    {
        double[] at = RingLayoutRule.Angles(new[] { 0, 0, 0, 0 });
        Assert.Equal(0.0, at[0], 9);
        Assert.Equal(System.Math.PI / 2, at[1], 9);
        Assert.Equal(System.Math.PI, at[2], 9);
        Assert.Equal(3 * System.Math.PI / 2, at[3], 9);
    }

    [Fact]
    public void GroupsHaveAGapBetweenThemAndRoundTheEnd()
    {
        // Two groups of two, a gap of one place after each: six places in all.
        double[] at = RingLayoutRule.Angles(new[] { 0, 0, 1, 1 });
        double step = 2 * System.Math.PI / 6;
        Assert.Equal(0.0, at[0], 9);
        Assert.Equal(step, at[1], 9);
        Assert.Equal(3 * step, at[2], 9);
        Assert.Equal(4 * step, at[3], 9);
    }

    [Fact]
    public void NothingHasNoAngles() => Assert.Empty(RingLayoutRule.Angles(System.Array.Empty<int>()));

    [Fact]
    public void OneThingStandsAtTheTop() => Assert.Equal(0.0, RingLayoutRule.Angles(new[] { 3 })[0], 9);
}
