using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class DialRuleTests
{
    [Theory]
    [InlineData(double.NaN, 0)]
    [InlineData(-0.5, 0)]
    [InlineData(0, 0)]
    [InlineData(0.001, 1)]
    [InlineData(0.5, 20)]
    [InlineData(0.999, 39)]
    [InlineData(1, 40)]
    [InlineData(1.7, 40)]
    public void NearlyNeverLooksLikeNoneOrAll(double share, int lit) => Assert.Equal(lit, DialRule.Lit(share));

    [Fact]
    public void ItRunsFromLowerLeftOverTheTopToLowerRight()
    {
        Assert.Equal(135, DialRule.DegreesAt(0));
        Assert.Equal(270, DialRule.DegreesAt(0.5)); // straight up, with y down
        Assert.Equal(405, DialRule.DegreesAt(1));
        Assert.Equal(405, DialRule.DegreesAt(3));
    }

    [Fact]
    public void TheFootIsOpen()
    {
        Assert.Equal(-1, DialRule.StrokeAt(90).Stroke);
        Assert.Equal(0, DialRule.StrokeAt(135).Stroke);
        Assert.Equal(DialRule.Strokes - 1, DialRule.StrokeAt(44).Stroke);
        Assert.Equal(DialRule.Strokes - 1, DialRule.StrokeAt(404).Stroke);
        Assert.Equal(-1, DialRule.StrokeAt(46).Stroke);
    }

    [Fact]
    public void AStrokesMiddleIsItsMiddle()
    {
        double middle = DialRule.DegreesAt(4.5 / DialRule.Strokes);
        (int stroke, double from) = DialRule.StrokeAt(middle);
        Assert.Equal(4, stroke);
        Assert.Equal(0, from, 6);
    }
}
