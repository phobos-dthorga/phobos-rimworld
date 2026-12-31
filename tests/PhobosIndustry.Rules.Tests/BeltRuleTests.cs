using System.Collections.Generic;
using System.Linq;
using Phobos.Industry.Rules;
using Xunit;

namespace Phobos.Industry.Rules.Tests;

/// <summary>A conveyor's sums (D'thorga Industry 0.17.0; HM384 and HM385 in docs/development/world/open-cut.md).</summary>
public class BeltRuleTests
{
    static readonly float[] Slopes = { 1f, 0.8f, 0.6f, 0.35f };

    static BeltSpan Span(int a, int b, int steep = 0) => new() { A = a, B = b, Steep = steep };

    [Fact]
    public void TheSteepestTileDecidesHowMuchGetsOver()
    {
        Assert.Equal(8000, BeltRule.PerDay(8000, new[] { 0, 0 }, Slopes), 6);
        Assert.Equal(4800, BeltRule.PerDay(8000, new[] { 0, 2, 1 }, Slopes), 2);
        Assert.Equal(BeltRule.Share(3, Slopes), BeltRule.Share(9, Slopes));
        Assert.Equal(1.0, BeltRule.Share(3, new float[0]));
    }

    [Fact]
    public void AWayIsTheShortestAndEachPlaceThatNoWholeBeltReachesHasNone()
    {
        var spans = new List<BeltSpan> { Span(0, 1), Span(1, 2), Span(2, 3), Span(3, 0), Span(7, 8) };
        Dictionary<int, List<BeltSpan>> ways = BeltRule.Ways(0, spans);
        Assert.Equal(2, ways[2].Count);
        Assert.Single(ways[3]);
        Assert.Same(spans[3], ways[3][0]);
        Assert.False(ways.ContainsKey(7));
        Assert.Empty(ways[0]);
    }

    [Fact]
    public void TwoPitsShareWhatTheirCommonTilesCarry()
    {
        List<BeltSpan> spans = new() { Span(0, 1), Span(1, 2), Span(1, 3) };
        Dictionary<int, List<BeltSpan>> ways = BeltRule.Ways(0, spans);
        Assert.Equal(1000, BeltRule.Free(ways[2], 24000, Slopes, 1), 6);
        foreach (BeltSpan span in ways[2]) span.Carried += 700;
        Assert.Equal(300, BeltRule.Free(ways[3], 24000, Slopes, 1), 6);
        foreach (BeltSpan span in ways[3]) span.Carried += 300;
        Assert.Equal(0, BeltRule.Free(ways[3], 24000, Slopes, 1), 6);
        Assert.Equal(0, BeltRule.Free(new List<BeltSpan>(), 24000, Slopes, 1));
    }
}
