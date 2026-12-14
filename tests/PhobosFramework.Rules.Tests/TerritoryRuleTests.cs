using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class TerritoryRuleTests
{
    static readonly TerritoryFigures F = new();

    /// <summary>A line of nodes, each beside the one before and after: land unless named as water or impassable.</summary>
    static TerritoryGraph Line(int count, float cost = 1f, IEnumerable<int>? water = null, IEnumerable<int>? blocked = null, Dictionary<int, float>? costs = null)
    {
        var beside = new List<int[]>();
        for (int n = 0; n < count; n++)
            beside.Add(new[] { n - 1, n + 1 }.Where(x => x >= 0 && x < count).ToArray());
        var ground = Enumerable.Repeat(TerritoryGround.Land, count).ToArray();
        foreach (int w in water ?? Enumerable.Empty<int>()) ground[w] = TerritoryGround.Water;
        foreach (int b in blocked ?? Enumerable.Empty<int>()) ground[b] = TerritoryGround.Impassable;
        float[] cost2 = Enumerable.Repeat(cost, count).ToArray();
        foreach (KeyValuePair<int, float> c in costs ?? new Dictionary<int, float>()) cost2[c.Key] = c.Value;
        return TerritoryGraph.From(beside, cost2, ground);
    }

    static TerritorySeed Seed(int node, int holder, float reach, int age = 0, int? owner = null) => new(node, holder, owner ?? holder, age, reach);

    [Fact]
    public void ATownHoldsTheLandWithinItsReachAndNoMore()
    {
        TerritoryMap map = TerritoryRule.Spread(Line(20), new[] { Seed(10, 1, 4f) }, F);
        Assert.Equal(9, map.AreaOf(1));
        Assert.Equal(1, map.HolderAt(6));
        Assert.Equal(1, map.HolderAt(14));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(5));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(15));
    }

    [Fact]
    public void HardGroundBeyondTheFirstStepsShortensTheReach()
    {
        // Steps 1 to 3 cost one each over any ground; the fourth, into ground costing 2, would cost 5 against a reach of 4.
        TerritoryMap map = TerritoryRule.Spread(Line(20, cost: 2f), new[] { Seed(10, 1, 4f) }, F);
        Assert.Equal(1, map.HolderAt(13));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(14));
    }

    [Fact]
    public void ImpassableGroundIsNeverClaimedAndStopsTheSpread()
    {
        TerritoryMap map = TerritoryRule.Spread(Line(20, blocked: new[] { 12 }), new[] { Seed(10, 1, 6f) }, F);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(12));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(13));
        Assert.Equal(1, map.HolderAt(11));
    }

    [Fact]
    public void WhereTwoClaimsMeetTheCheaperWins()
    {
        TerritoryMap map = TerritoryRule.Spread(Line(21), new[] { Seed(4, 1, 8f), Seed(12, 2, 8f) }, F);
        Assert.Equal(1, map.HolderAt(7));
        Assert.Equal(2, map.HolderAt(9));
        Assert.Equal(1, map.Border(1, 2));
    }

    [Fact]
    public void ATieGoesToTheOlderTown()
    {
        // Node 8 is four steps from both.
        TerritoryMap older = TerritoryRule.Spread(Line(17), new[] { Seed(4, 1, 8f, age: 5), Seed(12, 2, 8f, age: 3) }, F);
        Assert.Equal(2, older.HolderAt(8));
        TerritoryMap younger = TerritoryRule.Spread(Line(17), new[] { Seed(4, 1, 8f, age: 3), Seed(12, 2, 8f, age: 5) }, F);
        Assert.Equal(1, younger.HolderAt(8));
    }

    [Fact]
    public void CoastalWaterGoesToTheCoastsHolderAndOpenSeaToNobody()
    {
        TerritoryMap map = TerritoryRule.Spread(Line(12, water: new[] { 6, 7, 8, 9, 10, 11 }), new[] { Seed(3, 1, 3f) }, F);
        Assert.Equal(1, map.HolderAt(6));
        Assert.Equal(1, map.HolderAt(7));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(8));
    }

    [Fact]
    public void LandAcrossTheSeaIsNotReachedByLand()
    {
        TerritoryMap map = TerritoryRule.Spread(Line(12, water: new[] { 5 }), new[] { Seed(3, 1, 6f) }, F);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(6));
        Assert.Equal(1, map.HolderAt(5));
    }

    [Fact]
    public void ASmallPocketInsideOneHoldersLandIsTheirs()
    {
        // A ring of six nodes and a centre node 6 beside all of them; the centre is costly, so no seed reaches it, but it sits inside holder 1's land.
        var beside = new List<int[]>
        {
            new[] { 1, 5, 6 }, new[] { 0, 2, 6 }, new[] { 1, 3, 6 }, new[] { 2, 4, 6 }, new[] { 3, 5, 6 }, new[] { 4, 0, 6 }, new[] { 0, 1, 2, 3, 4, 5 },
        };
        float[] cost = { 1, 1, 1, 1, 1, 1, 50 };
        var ground = Enumerable.Repeat(TerritoryGround.Land, 7).ToArray();
        var figures = new TerritoryFigures { flatSteps = 0 };
        TerritoryMap map = TerritoryRule.Spread(TerritoryGraph.From(beside, cost, ground), new[] { Seed(0, 1, 3f) }, figures);
        Assert.Equal(1, map.HolderAt(6));
        Assert.Equal(7, map.AreaOf(1));
    }

    [Fact]
    public void ASliverBetweenTwoHoldersStaysABorder()
    {
        // Node 8 lies between two towns whose reach just misses it.
        TerritoryMap map = TerritoryRule.Spread(Line(17), new[] { Seed(4, 1, 3f), Seed(12, 2, 3f) }, F);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(8));
    }

    [Fact]
    public void LandFollowsItsTownsHolderAndRemembersItsOwner()
    {
        TerritoryMap map = TerritoryRule.Spread(Line(10), new[] { Seed(5, holder: 2, reach: 2f, owner: 1) }, F);
        Assert.Equal(2, map.HolderAt(5));
        Assert.True(map.SeedAt(5)!.Value.Occupied);
        Assert.Equal(1, map.SeedAt(5)!.Value.Owner);
    }

    [Fact]
    public void TheSameWorldAlwaysGivesTheSameLand()
    {
        TerritorySeed[] seeds = { Seed(3, 1, 6f, age: 2), Seed(9, 2, 5f, age: 1), Seed(15, 3, 7f, age: 3) };
        TerritoryMap first = TerritoryRule.Spread(Line(20, costs: new Dictionary<int, float> { [6] = 1.5f, [12] = 3f }), seeds, F);
        TerritoryMap second = TerritoryRule.Spread(Line(20, costs: new Dictionary<int, float> { [6] = 1.5f, [12] = 3f }), seeds, F);
        Assert.Equal(first.SeedOf, second.SeedOf);
    }

    [Theory]
    [InlineData(100, 100, 0)]
    [InlineData(199, 100, 0)]
    [InlineData(200, 100, 1)]
    [InlineData(400, 100, 2)]
    [InlineData(1600, 100, 2)]
    [InlineData(50, 100, -1)]
    [InlineData(51, 100, 0)]
    [InlineData(10, 100, -2)]
    [InlineData(0, 100, -2)]
    [InlineData(100, 0, 0)]
    public void PeopleAddAStepForEachDoubling(double now, double usual, int steps) => Assert.Equal(steps, TerritoryRule.PeopleSteps(now, usual, F));

    [Fact]
    public void ReachIsTheSizesBaseAndItsPeoplesSteps()
    {
        Assert.Equal(F.villageReach, TerritoryRule.Reach(0, 100, 100, F));
        Assert.Equal(F.townReach + 1, TerritoryRule.Reach(1, 200, 100, F));
        Assert.Equal(F.largeTownReach, TerritoryRule.Reach(2, 100, 100, F));
        Assert.Equal(F.cityReach - 2, TerritoryRule.Reach(3, 10, 100, F));
        Assert.Equal(F.cityReach, TerritoryRule.Reach(9, 100, 100, F));
    }

    [Fact]
    public void ReachIsNeverBelowOneStep()
    {
        var tiny = new TerritoryFigures { villageReach = 1f };
        Assert.Equal(1f, TerritoryRule.Reach(0, 1, 100, tiny));
    }

    [Theory]
    [InlineData(100, 110, 1)]
    [InlineData(100, 109, 0)]
    [InlineData(100, 90, -1)]
    [InlineData(100, 91, 0)]
    [InlineData(0, 50, 0)]
    [InlineData(50, 0, 0)]
    public void OnlyATenthOrMoreIsNews(int before, int now, int news) => Assert.Equal(news, TerritoryRule.NewsWorthy(before, now, F));
}
