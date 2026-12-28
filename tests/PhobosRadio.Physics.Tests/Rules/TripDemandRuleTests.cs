using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

/// <summary>Trips follow the deals (world industry slice 2, piece 5): longest due first, a seeded tie, and runs with no dice.</summary>
public class TripDemandRuleTests
{
    const int Seed = 1234;

    static IndustryDeal Deal(string seller, string buyer, double kg, int from, double tiles = 10) =>
        new() { seller = seller, buyer = buyer, family = "Metals", kilograms = kg, landedPerKg = 2, tiles = tiles, from = from, until = from + 4 };

    static int TickOf(int quadrum) => quadrum * 900_000;

    [Fact]
    public void Demands_GroupsPairsAndKeepsOnlyNearOnesWithinReach()
    {
        var deals = new[]
        {
            Deal("t1", "t2", 100, 3), Deal("t1", "t2", 50, 2), // one pair, two deals
            Deal("t1", "t9", 80, 1),                            // t9 is far from home
            Deal("t2", "t3", 60, 1, tiles: 40),                 // too far to walk
        };
        var near = new HashSet<string> { "t1", "t2", "t3" };
        List<TripDemand> pairs = TripDemandRule.Demands(deals, near.Contains, 25, null, TickOf);
        TripDemand only = Assert.Single(pairs);
        Assert.Equal("t1>t2", only.Key);
        Assert.Equal(150, only.Kilograms, 6);
        Assert.Equal(TickOf(2), only.Since); // since its first deal began
    }

    [Fact]
    public void Demands_ASentPartyResetsTheWait()
    {
        var deals = new[] { Deal("t1", "t2", 100, 2) };
        var served = new Dictionary<string, int> { ["t1>t2"] = TickOf(5) };
        Assert.Equal(TickOf(5), TripDemandRule.Demands(deals, _ => true, 25, served, TickOf)[0].Since);
        // A trip recorded before the deal began does not make it older.
        served["t1>t2"] = 10;
        Assert.Equal(TickOf(2), TripDemandRule.Demands(deals, _ => true, 25, served, TickOf)[0].Since);
    }

    [Fact]
    public void Due_APairJustServedWaitsItsShareOfTheQuadrum()
    {
        int every = TripDemandRule.EveryTicks(2.0, 900_000);
        Assert.Equal(450_000, every);
        var demands = new List<TripDemand> { new("t1", "t2", 100, 0, 10), new("t3", "t4", 100, 0, 10) };
        var served = new Dictionary<string, int> { ["t1>t2"] = 1_000_000 };
        Assert.Equal(new[] { "t3>t4" }, TripDemandRule.Due(demands, 1_000_000 + every - 1, every, served).Select(d => d.Key));
        Assert.Equal(2, TripDemandRule.Due(demands, 1_000_000 + every, every, served).Count);
        Assert.Equal(2, TripDemandRule.Due(demands, 0, every, null).Count);
        Assert.True(TripDemandRule.EveryTicks(0, 900_000) > 0);
    }

    [Fact]
    public void Next_TakesTheLongestDueAndSkipsBusyPairs()
    {
        var demands = new List<TripDemand>
        {
            new("t1", "t2", 100, 500, 10),
            new("t3", "t4", 100, 100, 10),
            new("t5", "t6", 100, 300, 10),
        };
        Assert.Equal("t3>t4", TripDemandRule.Next(demands, null, Seed)!.Value.Key);
        Assert.Equal("t5>t6", TripDemandRule.Next(demands, new[] { "t3>t4" }, Seed)!.Value.Key);
        Assert.Null(TripDemandRule.Next(demands, demands.Select(d => d.Key).ToList(), Seed));
    }

    [Fact]
    public void Order_ATieFallsTheSameWayEveryTime()
    {
        var demands = Enumerable.Range(0, 8).Select(i => new TripDemand("t" + i, "u" + i, 10, 100, 5)).ToList();
        List<string> once = TripDemandRule.Order(demands, null, Seed).Select(d => d.Key).ToList();
        demands.Reverse();
        Assert.Equal(once, TripDemandRule.Order(demands, null, Seed).Select(d => d.Key).ToList());
        Assert.Equal(8, once.Distinct().Count());
    }

    [Fact]
    public void RunRoll_IsTheSameForTheSameRunAndWeekAndWithinOne()
    {
        double a = TripDemandRule.RunRoll(Seed, "t1>t2", 7);
        Assert.Equal(a, TripDemandRule.RunRoll(Seed, "t1>t2", 7));
        Assert.InRange(a, 0.0, 1.0);
        var weeks = Enumerable.Range(0, 50).Select(w => TripDemandRule.RunRoll(Seed, "t1>t2", w)).ToList();
        Assert.True(weeks.Distinct().Count() > 40, "the weeks should not all fall the same");
    }

    [Fact]
    public void WeekOf_CountsWholePeriods()
    {
        Assert.Equal(0, TripDemandRule.WeekOf(0, 7, 60000));
        Assert.Equal(0, TripDemandRule.WeekOf(7 * 60000 - 1, 7, 60000));
        Assert.Equal(1, TripDemandRule.WeekOf(7 * 60000, 7, 60000));
        Assert.Equal(0, TripDemandRule.WeekOf(-5, 7, 60000));
    }

    [Fact]
    public void FirstHourAndWithin_StayInTheirRanges()
    {
        for (int i = 0; i < 200; i++)
        {
            string run = "r" + i;
            Assert.InRange(TripDemandRule.FirstHour(Seed, run, 7, 24), 1, 7 * 24);
            Assert.InRange(TripDemandRule.Within(Seed, run, 30, 60), 30, 60);
        }
        Assert.Equal(30, TripDemandRule.Within(Seed, "x", 30, 30));
        Assert.Equal(TripDemandRule.FirstHour(Seed, "x", 7, 24), TripDemandRule.FirstHour(Seed, "x", 7, 24));
    }

    [Fact]
    public void Choice_IsStableAndInRange()
    {
        Assert.Equal(0, TripDemandRule.Choice(Seed, "a", 1));
        var picks = Enumerable.Range(0, 100).Select(i => TripDemandRule.Choice(Seed, "party" + i, 6)).ToList();
        Assert.All(picks, p => Assert.InRange(p, 0, 5));
        Assert.True(picks.Distinct().Count() >= 5);
        Assert.Equal(TripDemandRule.Choice(Seed, "party3", 6), TripDemandRule.Choice(Seed, "party3", 6));
    }
}
