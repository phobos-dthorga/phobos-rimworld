using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>World industry's deals' sums (IN16, IN17, IN20 to IN22 in docs/development/world-industry.md), the "watch only" slice.</summary>
public class IndustryDealRuleTests
{
    readonly ITestOutputHelper output;
    public IndustryDealRuleTests(ITestOutputHelper output) => this.output = output;

    static readonly Func<string, string, bool> Peace = (_, _) => false;
    static readonly IndustryDealFigures F = new();
    static readonly EconomyFigures Economy = new();
    static readonly Dictionary<string, double> Worth = new() { ["ore"] = 2.0, ["components"] = 50.0, ["steel"] = 4.0 };

    static IndustryTown Town(string key, double x, string faction = "a", string? spare = null, double spareKg = 0, string? lacks = null, double lackKg = 0,
        double price = 1.0)
    {
        var t = new IndustryTown { key = key, faction = faction, x = x };
        if (spare != null) { t.spare[spare] = spareKg; t.price[spare] = price; }
        if (lacks != null) t.shortOf[lacks] = lackKg;
        return t;
    }

    static IndustryPartners Partners(IReadOnlyList<IndustryTown> towns, Func<string, string, bool>? hostile = null,
        Func<string, string, CarriageWay>? way = null)
    {
        var p = new IndustryPartners();
        p.Update(towns, hostile ?? Peace, way, 0, F);
        return p;
    }

    [Fact]
    public void Carriage_is_by_weight_and_cheaper_by_road_river_and_harbour()
    {
        var c = new CarriageFigures();
        Assert.Equal(20.0, CarriageRule.Reach(3.0, CarriageWay.Overland, c), 6);
        Assert.Equal(40.0, CarriageRule.Reach(3.0, CarriageWay.Road, c), 6);
        Assert.Equal(50.0, CarriageRule.Reach(3.0, CarriageWay.River, c), 6);
        Assert.Equal(80.0, CarriageRule.Reach(3.0, CarriageWay.Harbour, c), 6);
        Assert.True(CarriageRule.PerKilogram(10, CarriageWay.Road, c) < CarriageRule.PerKilogram(10, CarriageWay.Overland, c));
        // Dear goods go far, cheap heavy ones do not.
        Assert.True(CarriageRule.Carries(50.0, 60, CarriageWay.Overland, c));
        Assert.False(CarriageRule.Carries(3.0, 30, CarriageWay.Overland, c));
        Assert.True(CarriageRule.Carries(3.0, 30, CarriageWay.Road, c));
        Assert.False(CarriageRule.Carries(0.0, 1, CarriageWay.Overland, c));
    }

    [Fact]
    public void Partners_are_the_nearest_not_hostile_within_reach()
    {
        var towns = new List<IndustryTown> { Town("home", 0) };
        for (int i = 1; i <= 15; i++) towns.Add(Town("t" + i, i * 3.0));
        towns.Add(Town("foe", 1.0, faction: "b"));
        towns.Add(Town("far", 61.0));
        var p = Partners(towns, (x, y) => x != y);
        IReadOnlyList<IndustryPartner> home = p.Of("home");
        Assert.Equal(F.partnerCount, home.Count);
        Assert.Equal(Enumerable.Range(1, 12).Select(i => "t" + i), home.Select(h => h.Key));
        Assert.DoesNotContain(p.Of("foe"), h => h.Key == "home");
        Assert.DoesNotContain(home, h => h.Key == "far");
        Assert.Equal(18 * 17 / 2, p.DistancesWorked);
    }

    [Fact]
    public void Partners_are_worked_out_only_when_towns_or_relations_change()
    {
        var towns = new List<IndustryTown> { Town("a", 0), Town("b", 5) };
        var p = new IndustryPartners();
        Assert.True(p.Update(towns, Peace, null, 0, F));
        Assert.False(p.Update(towns, Peace, null, 0, F));
        towns[1].shortOf["ore"] = 10;
        Assert.False(p.Update(towns, Peace, null, 0, F));
        Assert.True(p.Update(towns, Peace, null, 1, F));
        towns.Add(Town("c", 6));
        Assert.True(p.Update(towns, Peace, null, 1, F));
        towns[2].fallen = true;
        Assert.True(p.Update(towns, Peace, null, 1, F));
        Assert.Empty(p.Of("c"));
    }

    [Fact]
    public void A_short_town_settles_with_the_cheapest_landed_price_for_a_year()
    {
        var towns = new List<IndustryTown>
        {
            Town("foundry", 0, lacks: "ore", lackKg: 100),
            Town("near", 5, spare: "ore", spareKg: 60, price: 1.2),
            Town("cheap", 10, spare: "ore", spareKg: 60, price: 0.8),
        };
        var deals = new IndustryDeals();
        IndustrySettled s = deals.Settle(towns, Partners(towns), Worth, 0, F);
        // cheap: 2 x 0.8 + 10 x 0.075 = 2.35; near: 2 x 1.2 + 5 x 0.075 = 2.775.
        Assert.Equal(new[] { ("cheap", 60.0), ("near", 40.0) }, s.made.Select(d => (d.seller, d.kilograms)));
        Assert.Equal(2.35, s.made[0].landedPerKg, 6);
        Assert.Equal(4, s.made[0].until);
        // Settled lacks are not settled twice while the year runs.
        Assert.Empty(deals.Settle(towns, Partners(towns), Worth, 1, F).made);
        IndustrySettled year = deals.Settle(towns, Partners(towns), Worth, 4, F);
        Assert.Equal(2, year.expired.Count);
        Assert.Equal(2, year.made.Count);
    }

    [Fact]
    public void Carriage_keeps_a_cheap_good_near_and_a_road_widens_its_market()
    {
        var towns = new List<IndustryTown> { Town("mill", 0, lacks: "ore", lackKg: 10), Town("mine", 25, spare: "ore", spareKg: 50) };
        Assert.Empty(new IndustryDeals().Settle(towns, Partners(towns), Worth, 0, F).made);
        var road = Partners(towns, way: (_, _) => CarriageWay.Road);
        Assert.Single(new IndustryDeals().Settle(towns, road, Worth, 0, F).made);
    }

    [Fact]
    public void A_family_with_no_worth_is_named_not_guessed()
    {
        var towns = new List<IndustryTown> { Town("a", 0, lacks: "relics", lackKg: 1), Town("b", 1, spare: "relics", spareKg: 5) };
        IndustrySettled s = new IndustryDeals().Settle(towns, Partners(towns), Worth, 0, F);
        Assert.Empty(s.made);
        Assert.Equal(new[] { "relics" }, s.unpriced);
    }

    [Fact]
    public void Ties_fall_by_the_fixed_seed_the_same_every_time()
    {
        List<IndustryTown> World() => new()
        {
            Town("buyer", 0, lacks: "steel", lackKg: 10),
            Town("left", -5, spare: "steel", spareKg: 10),
            Town("right", 5, spare: "steel", spareKg: 10),
        };
        var picks = Enumerable.Range(0, 5).Select(_ => { var w = World(); return new IndustryDeals().Settle(w, Partners(w), Worth, 0, F).made.Single().seller; });
        Assert.Single(picks.Distinct());
        // The seed decides, not the order the towns were listed in.
        var reversed = World(); reversed.Reverse();
        Assert.Equal(picks.First(), new IndustryDeals().Settle(reversed, Partners(reversed), Worth, 0, F).made.Single().seller);
    }

    [Theory]
    [InlineData("war", DealBreak.War)]
    [InlineData("embargo", DealBreak.Embargo)]
    [InlineData("fallen", DealBreak.Fallen)]
    [InlineData("gone", DealBreak.Fallen)]
    [InlineData("occupied", DealBreak.Occupied)]
    public void A_deal_breaks_with_its_reason_and_is_told_once(string what, DealBreak expected)
    {
        var towns = new List<IndustryTown> { Town("a", 0, lacks: "steel", lackKg: 10), Town("b", 5, spare: "steel", spareKg: 10) };
        var deals = new IndustryDeals();
        deals.Settle(towns, Partners(towns), Worth, 0, F);
        Func<string, string, bool> hostile = Peace;
        Func<string, string, bool>? embargo = null;
        switch (what)
        {
            case "war": hostile = (_, _) => true; break;
            case "embargo": embargo = (_, _) => true; break;
            case "fallen": towns[1].fallen = true; break;
            case "gone": towns.RemoveAt(1); break;
            case "occupied": towns[1].faction = "c"; break;
        }
        IndustryDelivered d = deals.Deliver(towns, hostile, embargo, 0, Economy, F);
        Assert.Equal(expected, d.broken.Single().Reason);
        Assert.Empty(deals.Deliver(towns, hostile, embargo, 1, Economy, F).broken);
        Assert.Empty(deals.Deals);
    }

    [Fact]
    public void A_partner_that_fails_twice_breaks_the_deal()
    {
        var towns = new List<IndustryTown> { Town("a", 0, lacks: "steel", lackKg: 10), Town("b", 5, spare: "steel", spareKg: 10) };
        var deals = new IndustryDeals();
        deals.Settle(towns, Partners(towns), Worth, 0, F);
        Assert.Empty(deals.Deliver(towns, Peace, null, 0, Economy, F).broken);
        towns[1].spare["steel"] = 4;
        Assert.Empty(deals.Deliver(towns, Peace, null, 1, Economy, F).broken);
        Assert.Equal(DealBreak.FailedTwice, deals.Deliver(towns, Peace, null, 2, Economy, F).broken.Single().Reason);
    }

    [Fact]
    public void Shortage_passes_on_a_quadrum_late_and_weaker_by_the_economys_spill()
    {
        var towns = new List<IndustryTown>
        {
            Town("gunsmith", 0, lacks: "steel", lackKg: 30),
            Town("other", 1, lacks: "steel", lackKg: 10),
            Town("foundry", 3, spare: "steel", spareKg: 40),
        };
        var deals = new IndustryDeals();
        deals.Settle(towns, Partners(towns), Worth, 0, F);
        towns[2].spare["steel"] = 20; // the mine behind it failed: half its steel is gone.
        IndustryDelivered d = deals.Deliver(towns, Peace, null, 5, Economy, F);
        // EC4: (20 - 40) x share x 0.5. The gunsmith had 30 of 40, the other 10 of 40.
        var gun = d.passedOn.Single(s => s.Buyer == "gunsmith");
        Assert.Equal(-EconomyRule.Spill(20, 40, 30.0 / 40.0, 30, Economy), gun.Kilograms, 9);
        Assert.Equal(7.5, gun.Kilograms, 9);
        Assert.Equal(2.5, d.passedOn.Single(s => s.Buyer == "other").Kilograms, 9);
        Assert.Equal(6, gun.Due);
        Assert.Empty(deals.Arriving(5));
        Assert.Equal(2, deals.Arriving(6).Count);
        Assert.Empty(deals.Arriving(6));
    }

    [Fact]
    public void At_the_owners_size_it_costs_little()
    {
        // 469 towns and 20 families, on a sphere of the owner's 590,492 tiles (radius about 217 tiles). Positions and goods from a fixed seed.
        var random = new Random(469);
        double radius = Math.Sqrt(590492 / (4 * Math.PI));
        var families = Enumerable.Range(0, 20).Select(i => "family" + i).ToArray();
        var worth = families.Select((k, i) => (k, 1.0 + i * 3.0)).ToDictionary(p => p.k, p => p.Item2);
        var towns = new List<IndustryTown>();
        for (int i = 0; i < 469; i++)
        {
            double u = random.NextDouble() * 2 - 1, a = random.NextDouble() * 2 * Math.PI, r = Math.Sqrt(1 - u * u);
            var t = new IndustryTown { key = "town" + i, faction = "f" + (i % 7), x = radius * r * Math.Cos(a), y = radius * r * Math.Sin(a), z = radius * u };
            for (int k = 0; k < 3; k++) t.spare[families[random.Next(20)]] = 20 + random.Next(200);
            for (int k = 0; k < 3; k++) t.shortOf[families[random.Next(20)]] = 20 + random.Next(200);
            towns.Add(t);
        }
        Func<string, string, bool> hostile = (x, y) => (x == "f0") != (y == "f0");
        Func<string, string, CarriageWay> way = (x, y) => (x.Length + y.Length) % 3 == 0 ? CarriageWay.Road : CarriageWay.Overland;

        var partners = new IndustryPartners();
        var deals = new IndustryDeals();
        partners.Update(towns, hostile, way, 0, F);
        deals.Settle(towns, partners, worth, 0, F);
        deals.Deliver(towns, hostile, null, 0, Economy, F); // warm up

        var watch = System.Diagnostics.Stopwatch.StartNew();
        partners = new IndustryPartners();
        partners.Update(towns, hostile, way, 0, F);
        double partnersMs = watch.Elapsed.TotalMilliseconds;
        watch.Restart();
        bool again = partners.Update(towns, hostile, way, 0, F);
        double keptMs = watch.Elapsed.TotalMilliseconds;
        deals = new IndustryDeals();
        watch.Restart();
        IndustrySettled settled = deals.Settle(towns, partners, worth, 0, F);
        double settleMs = watch.Elapsed.TotalMilliseconds;
        watch.Restart();
        deals.Deliver(towns, hostile, null, 0, Economy, F);
        double deliverMs = watch.Elapsed.TotalMilliseconds;

        int median = towns.Select(t => partners.Of(t.key).Count).OrderBy(c => c).ElementAt(towns.Count / 2);
        output.WriteLine($"Partners: {partnersMs:0.00} ms for {partners.DistancesWorked} distances (median {median} partners); kept: {keptMs:0.000} ms");
        output.WriteLine($"Settle: {settleMs:0.00} ms for {settled.offers} offers, {settled.made.Count} deals; deliver: {deliverMs:0.00} ms");
        Assert.False(again);
        Assert.Equal(469 * 468 / 2, partners.DistancesWorked);
        Assert.True(settled.offers <= 469 * 20 * 12);
        Assert.NotEmpty(settled.made);
        // Once a quadrum, spread over its hours: even at a whole second it would be under 3 ms an in-game hour. The bound is loose for slow runners.
        Assert.True(partnersMs + settleMs + deliverMs < 1000, $"{partnersMs + settleMs + deliverMs:0} ms");
    }
}
