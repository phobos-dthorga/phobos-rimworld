using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>MA63 of radio-mail-answers.md: a letter's hops along a strip.</summary>
public class HopLayoutRuleTests
{
    [Fact]
    public void WidthsFollowLengthAboveTheLeast()
    {
        double[] widths = HopLayoutRule.Widths(new[] { 1.0, 3.0 }, 100, 10);
        Assert.Equal(30.0, widths[0], 9);
        Assert.Equal(70.0, widths[1], 9);
    }

    [Fact]
    public void AHopOfNoTimeStillShows()
    {
        double[] widths = HopLayoutRule.Widths(new[] { 0.0, 5.0 }, 100, 10);
        Assert.Equal(10.0, widths[0], 9);
        Assert.Equal(90.0, widths[1], 9);
    }

    [Fact]
    public void TooManyOrNoTimeAtAllAreAlike()
    {
        Assert.All(HopLayoutRule.Widths(new[] { 1.0, 2.0, 3.0 }, 20, 10), width => Assert.Equal(20.0 / 3, width, 9));
        Assert.All(HopLayoutRule.Widths(new[] { 0.0, 0.0 }, 50, 5), width => Assert.Equal(25.0, width, 9));
        Assert.Empty(HopLayoutRule.Widths(new double[0], 50, 5));
    }
}
