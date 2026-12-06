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

    // ---- Overlap: what two places see at once (Framework 0.501.0) ----

    [Fact]
    public void OverlapIsWhatBothCover()
    {
        Assert.Equal(new[] { (0.2, 0.3), (0.5, 0.6) }, SpanRule.Overlap(new[] { (0.0, 0.3), (0.5, 0.9) }, new[] { (0.2, 0.6) }));
        Assert.Empty(SpanRule.Overlap(new[] { (0.0, 0.3) }, new[] { (0.4, 0.6) }));
        Assert.Empty(SpanRule.Overlap(new[] { (0.0, 0.3) }, System.Array.Empty<(double, double)>()));
    }

    [Fact]
    public void OverlapWithTheWholeStretchIsTheOther()
    {
        var spans = new[] { (0.1, 0.2), (0.7, 0.8) };
        Assert.Equal(spans, SpanRule.Overlap(new[] { (0.0, 1.0) }, spans));
        Assert.Equal(spans, SpanRule.Overlap(spans, new[] { (0.0, 1.0) }));
    }

    [Fact]
    public void OverlapNeverCoversMoreThanEither()
    {
        var a = new[] { (0.05, 0.25), (0.3, 0.55), (0.6, 0.95) };
        var b = new[] { (0.0, 0.1), (0.2, 0.4), (0.5, 0.65), (0.9, 1.0) };
        double both = SpanRule.Covered(SpanRule.Overlap(a, b));
        Assert.True(both <= SpanRule.Covered(a) + 1e-9 && both <= SpanRule.Covered(b) + 1e-9);
        Assert.Equal(0.05 + 0.05 + 0.1 + 0.05 + 0.05 + 0.05, both, 9);
    }
}
