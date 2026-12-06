using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Slice 15 of the 6 Dec 2026 round (SPL7): cover over a repeating day, and its longest gap.</summary>
public class SpanRuleTests
{
    [Fact]
    public void OverlappingSpansJoin()
    {
        var joined = SpanRule.Union(new[] { (0.1, 0.3), (0.2, 0.4), (0.6, 0.7) });
        Assert.Equal(2, joined.Count);
        Assert.Equal((0.1, 0.4), joined[0]);
        Assert.Equal(0.4, SpanRule.Covered(new[] { (0.1, 0.3), (0.2, 0.4), (0.6, 0.7) }), 9);
    }

    [Fact]
    public void NothingCoversNothing()
    {
        Assert.Equal(0.0, SpanRule.Covered(System.Array.Empty<(double, double)>()));
        Assert.Equal(1.0, SpanRule.LongestGap(System.Array.Empty<(double, double)>()));
    }

    [Fact]
    public void AGapRunsOverTheEndIntoTheStart()
    {
        // Covered from 0.2 to 0.5 and 0.6 to 0.9: the gap 0.9 to 1 and 0 to 0.2 is one gap of 0.3, longer than 0.1 between.
        Assert.Equal(0.3, SpanRule.LongestGap(new[] { (0.2, 0.5), (0.6, 0.9) }), 9);
    }

    [Fact]
    public void AllCoveredLeavesNoGap()
    {
        Assert.Equal(0.0, SpanRule.LongestGap(new[] { (0.0, 0.6), (0.5, 1.0) }), 9);
        Assert.Empty(SpanRule.Gaps(new[] { (0.0, 1.0) }));
    }

    [Fact]
    public void SpansAreClippedToTheStretch()
    {
        Assert.Equal(0.3, SpanRule.Covered(new[] { (-0.5, 0.1), (0.8, 1.4) }), 9);
        Assert.Equal(new[] { (0.1, 0.8) }, SpanRule.Gaps(new[] { (-0.5, 0.1), (0.8, 1.4) }));
    }
}
