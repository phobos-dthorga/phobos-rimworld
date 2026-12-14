using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class SpreadRuleTests
{
    [Fact]
    public void ThreeThatFitShareOneLineWithTheMiddleCentred()
    {
        SpreadRule.Layout layout = SpreadRule.For(600f, 100f, 80f, 120f);
        Assert.Equal(1, layout.Lines);
        Assert.Equal(0f, layout.Left.X);
        Assert.Equal(480f, layout.Right.X);
        Assert.Equal(260f, layout.Middle.X);
        Assert.False(layout.Left.Cut || layout.Middle.Cut || layout.Right.Cut);
    }

    [Fact]
    public void TheMiddleMovesAsideForALongEndRatherThanRunIntoIt()
    {
        // Centred it would start at 260, inside the 300-wide left end.
        SpreadRule.Layout layout = SpreadRule.For(600f, 300f, 80f, 100f);
        Assert.Equal(1, layout.Lines);
        Assert.Equal(300f + SpreadRule.Gap, layout.Middle.X);
        Assert.True(layout.Middle.X + layout.Middle.Width + SpreadRule.Gap <= layout.Right.X);
    }

    [Fact]
    public void ThreeThatDoNotFitPutTheMiddleOnASecondLine()
    {
        // The owner's screenshot: two long place names and a distance across about 680 pixels.
        SpreadRule.Layout layout = SpreadRule.For(680f, 300f, 180f, 280f);
        Assert.Equal(2, layout.Lines);
        Assert.Equal(0, layout.Left.Line);
        Assert.Equal(0, layout.Right.Line);
        Assert.Equal(1, layout.Middle.Line);
        Assert.Equal(250f, layout.Middle.X);
        Assert.False(layout.Left.Cut || layout.Right.Cut);
        Assert.True(layout.Left.Width + SpreadRule.Gap <= layout.Right.X);
    }

    [Fact]
    public void EndsTooWideForOneLineShareItAndAreCut()
    {
        SpreadRule.Layout both = SpreadRule.For(412f, 500f, 50f, 500f);
        Assert.Equal(200f, both.Left.Width);
        Assert.Equal(200f, both.Right.Width);
        Assert.True(both.Left.Cut && both.Right.Cut);
        Assert.Equal(212f, both.Right.X);

        // A short end keeps all it needs and gives the rest to the long one.
        SpreadRule.Layout one = SpreadRule.For(412f, 100f, 50f, 500f);
        Assert.Equal(100f, one.Left.Width);
        Assert.False(one.Left.Cut);
        Assert.Equal(300f, one.Right.Width);
        Assert.True(one.Right.Cut);
    }

    [Fact]
    public void AMissingLabelTakesNoRoom()
    {
        SpreadRule.Layout layout = SpreadRule.For(300f, 0f, 100f, 0f);
        Assert.Equal(1, layout.Lines);
        Assert.Equal(100f, layout.Middle.X);

        SpreadRule.Layout ends = SpreadRule.For(300f, 140f, 0f, 140f);
        Assert.Equal(1, ends.Lines);
        Assert.Equal(160f, ends.Right.X);
    }
}
