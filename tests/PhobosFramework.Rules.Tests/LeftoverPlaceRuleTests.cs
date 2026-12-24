using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Maps left open after their place has gone (Framework 0.883.0; docs/development/leftover-places.md).</summary>
public class LeftoverPlaceRuleTests
{
    [Theory]
    [InlineData(false, true, false, LeftoverState.None)]
    [InlineData(false, true, true, LeftoverState.Left)]
    [InlineData(false, false, false, LeftoverState.Lost)]
    // A pocket map keeps ground of its own, so it is never one of these.
    [InlineData(true, false, false, LeftoverState.None)]
    [InlineData(true, true, true, LeftoverState.None)]
    public void AMapIsLeftOverOnlyWithoutItsPlace(bool pocket, bool hasPlace, bool gone, LeftoverState expected) =>
        Assert.Equal(expected, LeftoverPlaceRule.Of(pocket, hasPlace, gone));

    [Fact]
    public void ItNeverClosesOnSomeoneNorAPlaceInUse()
    {
        Assert.True(LeftoverPlaceRule.MayClose(LeftoverState.Lost, 0));
        Assert.True(LeftoverPlaceRule.MayClose(LeftoverState.Left, 0));
        Assert.False(LeftoverPlaceRule.MayClose(LeftoverState.Lost, 1));
        Assert.False(LeftoverPlaceRule.MayClose(LeftoverState.None, 0));
    }

    [Fact]
    public void TheGoodsWorthMostAreNamedAndTheRestCounted()
    {
        var kinds = Enumerable.Range(1, 10).ToDictionary(static i => "kind " + i.ToString("00"), static i => (i, (double)i));
        (List<(string Name, int Count)> named, int more) = LeftoverPlaceRule.Goods(kinds);
        Assert.Equal((LeftoverPlaceRule.MostGoodsNamed, 2), (named.Count, more));
        Assert.Equal(("kind 10", 10), named[0]);
        Assert.Equal((0, 0), (LeftoverPlaceRule.Goods(new Dictionary<string, (int, double)>()).Named.Count, LeftoverPlaceRule.Goods(new Dictionary<string, (int, double)>()).More));
    }

    [Fact]
    public void EqualWorthFallsToTheNameInAnyOrder() =>
        Assert.Equal(new[] { "a", "b" }, LeftoverPlaceRule.Goods(new Dictionary<string, (int, double)> { ["b"] = (1, 5), ["a"] = (2, 5) }).Named.Select(static g => g.Name));
}
