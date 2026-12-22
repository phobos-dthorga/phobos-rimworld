using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>World industry's whole watch-only pass (Framework 0.772.0; IN10 to IN17, IN20 to IN22, IN25 to IN27 in docs/development/world-industry.md).</summary>
public class IndustryWorldRuleTests
{
    static readonly GoodsTownFigures Town = new();
    static readonly IndustryDealFigures Deals = new();
    static readonly EconomyFigures Economy = new();
    static readonly Func<string, string, bool> Peace = (_, _) => false;

    static List<GoodsFamilyFigures> Families() => new()
    {
        new() { Key = "metals", MakeShare = 0.5, NeedShare = 0.2, GroundYields = new() { "Ore" } },
        new() { Key = "crops", MakeShare = 0.5, NeedShare = 0.8, GroundYields = new() { "Fields" } },
    };

    static readonly Dictionary<string, double> Worth = new() { ["metals"] = 10.0, ["crops"] = 1.0 };

    static IndustryTownFacts Facts(string key, double x, double[]? ground, double output = 1000, int people = 100) =>
        new() { Key = key, Faction = "f", X = x, Output = output, People = people, Place = 1, Tech = 4, Ground = ground };

    [Fact]
    public void Ground_lifts_the_families_it_feeds_and_leaves_the_rest()
    {
        double[] rich = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double> { ["Ore"] = 1.0 }, Town);
        Assert.Equal(Town.GroundRich, rich[0], 6);
        Assert.Equal(Town.GroundBare, rich[1], 6);
        double[] none = GoodsTownRule.GroundFactors(new List<GoodsFamilyFigures> { new() { Key = "x" } }, new Dictionary<string, double>(), Town);
        Assert.Equal(1.0, none[0]);
        // The ground divides the same output, never adds to it.
        double[] made = GoodsTownRule.Makes(1000, 1, 4, Families(), Town, rich);
        Assert.Equal(1000, made.Sum(), 6);
        Assert.True(made[0] > made[1]);
    }

    [Fact]
    public void A_town_prices_cheaper_what_it_has_to_spare_within_the_span()
    {
        Assert.Equal(1.0, GoodsTownRule.PriceShare(0, 0, Town));
        Assert.Equal(1.0 - Town.PriceSpan, GoodsTownRule.PriceShare(100, 0, Town), 6);
        Assert.Equal(1.0 + Town.PriceSpan, GoodsTownRule.PriceShare(0, 100, Town), 6);
        Assert.InRange(GoodsTownRule.PriceShare(60, 40, Town), 1.0 - Town.PriceSpan, 1.0);
    }

    [Fact]
    public void A_familys_worth_is_the_middle_of_its_goods()
    {
        var worths = GoodsInputRule.FamilyWorths(new[] { ("m", 10.0, 1.0), ("m", 400.0, 1.0), ("m", 20.0, 1.0), ("c", 5.0, 0.0), ("", 1.0, 1.0) });
        Assert.Equal(20.0, worths["m"], 6);
        Assert.False(worths.ContainsKey("c"));
    }

    [Fact]
    public void The_first_quadrum_only_sets_the_usual_and_a_town_without_ground_learns_nothing()
    {
        var world = new IndustryWorld();
        double[] ground = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double>(), Town);
        world.SumTowns(new[] { Facts("a", 0, ground), Facts("b", 5, null) }, Families(), Worth, 0, Town);
        Assert.All(world.Sums["a"].Change, change => Assert.Equal(0.0, change));
        Assert.True(world.Sums["a"].Learnt);
        Assert.False(world.Sums["b"].Learnt);
        Assert.True(world.Usual.ContainsKey("a"));
        Assert.False(world.Usual.ContainsKey("b"));
        // The same again: still no change. Less output: a change, and the usual learns.
        world.SumTowns(new[] { Facts("a", 0, ground, output: 500) }, Families(), Worth, 1, Town);
        Assert.Contains(world.Sums["a"].Change, change => change < 0);
        Assert.False(world.Usual.ContainsKey("b"));
    }

    [Fact]
    public void A_whole_pass_settles_a_deal_from_an_ore_town_to_a_farm_town_and_saves_it()
    {
        var world = new IndustryWorld();
        double[] ore = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double> { ["Ore"] = 1.0 }, Town);
        double[] farm = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double> { ["Fields"] = 1.0 }, Town);
        var facts = new[] { Facts("mine", 0, ore), Facts("farm", 5, farm) };
        world.SumTowns(facts, Families(), Worth, 0, Town);
        Assert.True(world.Towns.First(t => t.key == "mine").Spare("metals") > 0);
        Assert.True(world.Towns.First(t => t.key == "farm").Short("metals") > 0);
        Assert.True(world.UpdatePartners(Peace, null, 0, Deals));
        Assert.False(world.UpdatePartners(Peace, null, 0, Deals));
        IndustrySettled settled = world.Settle(Worth, 0, Deals);
        Assert.Contains(settled.made, d => d.buyer == "farm" && d.seller == "mine" && d.family == "metals");
        world.Deliver(Peace, null, 0, Economy, Deals);

        // Saved and read back, line by line, the book is the same.
        var lines = world.Deals.Deals.Select(IndustryDealLines.Line).ToList();
        var back = new IndustryWorld();
        back.Deals.Restore(lines.Select(IndustryDealLines.Deal).OfType<IndustryDeal>(), world.Deals.Pending);
        Assert.Equal(lines, back.Deals.Deals.Select(IndustryDealLines.Line).ToList());
        Assert.Null(IndustryDealLines.Deal("not|a|deal"));
        var due = new IndustryShortfall("farm", "metals", 1.5, 3);
        Assert.Equal(due, IndustryDealLines.Shortfall(IndustryDealLines.Line(due)));

        // The next quadrum, what the deal brings counts as at hand.
        world.SumTowns(facts, Families(), Worth, 1, Town);
        Assert.True(world.Sums["farm"].Covered["metals"] > 0);
    }

    [Fact]
    public void A_war_breaks_the_deal_with_its_reason()
    {
        var world = new IndustryWorld();
        double[] ore = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double> { ["Ore"] = 1.0 }, Town);
        double[] farm = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double> { ["Fields"] = 1.0 }, Town);
        var mine = Facts("mine", 0, ore);
        var town = Facts("farm", 5, farm);
        town.Faction = "g";
        world.SumTowns(new[] { mine, town }, Families(), Worth, 0, Town);
        world.UpdatePartners(Peace, null, 0, Deals);
        world.Settle(Worth, 0, Deals);
        IndustryDelivered delivered = world.Deliver((a, b) => a != b, null, 0, Economy, Deals);
        Assert.Contains(delivered.broken, b => b.Reason == DealBreak.War);
        Assert.Empty(world.Deals.Deals);
    }

    [Fact]
    public void A_usual_reads_back_from_its_line()
    {
        var usual = new GoodsUsual();
        usual.Turn(Families(), new[] { 0.5, 0.75 }, Town);
        GoodsUsual back = GoodsUsual.FromLine(usual.ToLine());
        Assert.Equal(usual.Values.OrderBy(p => p.Key), back.Values.OrderBy(p => p.Key));
        Assert.Empty(GoodsUsual.FromLine("bad;=1;x=y").Values);
    }

    static HallAt Smelter(double goods) => new(new HallKindFigures
    {
        Key = "Smelter", Family = "metals", Goods = new[] { goods, goods, goods }, Row = HallRule.RowOf("metals", null, 0.25, new Dictionary<string, double> { ["crops"] = 1.0 }),
    }, HallSize.Small);

    [Fact]
    public void A_halls_goods_join_the_towns_and_a_new_hall_is_no_shortage_of_its_people()
    {
        double[] ground = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double> { ["Fields"] = 1.0 }, Town);
        var world = new IndustryWorld();
        IndustryTownFacts town = Facts("a", 0, ground, output: 5000, people: 40);
        world.SumTowns(new[] { town }, Families(), Worth, 0, Town);
        double metals = world.Sums["a"].Makes[0], crops = world.Sums["a"].Needs[1];
        town.Halls = new[] { Smelter(400) };
        world.SumTowns(new[] { town }, Families(), Worth, 1, Town);
        IndustryTownSums sums = world.Sums["a"];
        Assert.Equal(400, sums.Makes[0] - metals, 3);
        Assert.Equal(300, sums.Needs[1] - crops, 3);
        Assert.Equal(sums.Basket[1], crops, 6);
        // Its first quadrum's work is a gain, the whole of it, and it wears off as the town grows used to it.
        Assert.Equal(100, sums.HallChange, 3);
        world.SumTowns(new[] { town }, Families(), Worth, 2, Town);
        Assert.InRange(world.Sums["a"].HallChange, 1, 99);
        Assert.True(world.Felt(Families(), Worth, Town)["a"].Silver > 0);
    }

    [Fact]
    public void A_hall_leaves_what_the_towns_deals_promised()
    {
        var world = new IndustryWorld();
        double[] ore = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double> { ["Ore"] = 1.0 }, Town);
        double[] farm = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double> { ["Fields"] = 1.0 }, Town);
        IndustryTownFacts mine = Facts("mine", 0, ore, output: 1000), fields = Facts("farm", 5, farm, output: 3000, people: 10);
        world.SumTowns(new[] { mine, fields }, Families(), Worth, 0, Town);
        world.UpdatePartners(Peace, null, 0, Deals);
        world.Settle(Worth, 0, Deals);
        double promised = world.Deals.Deals.Where(d => d.seller == "farm" && d.family == "crops").Sum(d => d.kilograms);
        Assert.True(promised > 0);
        fields.Halls = new[] { Smelter(1e6) };
        world.SumTowns(new[] { mine, fields }, Families(), Worth, 1, Town);
        Assert.True(world.Towns.First(t => t.key == "farm").Spare("crops") >= promised - 1e-6);
        Assert.Empty(world.Deliver(Peace, null, 1, Economy, Deals).broken);
        world.SellHalls(Families(), Worth);
        Assert.InRange(world.Sums["farm"].Halls!.Runs[0].Sold, 0.0, 1.0);

        // The mod gone: its towns' deals in those goods end as no fault, and they start a new usual.
        List<IndustryDeal> ended = world.ForgetHalls(new Dictionary<string, HashSet<string>> { ["farm"] = new() { "crops", "metals" } });
        Assert.NotEmpty(ended);
        Assert.Empty(world.Deals.Deals);
        Assert.False(world.Usual.ContainsKey("farm"));
        Assert.False(world.BroughtUsual.ContainsKey("mine"));
        fields.Halls = null;
        world.SumTowns(new[] { mine, fields }, Families(), Worth, 2, Town);
        Assert.All(world.Felt(Families(), Worth, Town).Values, felt => Assert.Equal(0.0, felt.Silver));
    }
}
