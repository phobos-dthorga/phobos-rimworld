using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// World industry slice 2, piece 6 (Framework 0.783.0; docs/development/world-industry-slice-2.md): deals felt in towns' fortunes, only by the change from
/// the usual (the owner's card wi2-verdicts), with deal partners counted for the spill and the deals' own worth never counted as trade.
/// </summary>
public class GoodsFeltTests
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

    static IndustryTownFacts Facts(string key, double x, double[] ground, double output = 1000, string faction = "f") =>
        new() { Key = key, Faction = faction, X = x, Output = output, People = 100, Place = 1, Tech = 4, Ground = ground };

    [Fact]
    public void Only_the_change_counts_a_gain_is_capped_and_a_loss_held()
    {
        double[] needs = { 200, 800 };
        Assert.Equal(new GoodsFelt(0.0, -1), GoodsTownRule.OutputChange(new[] { 0.0, 0.0 }, needs, 1000, Town));
        GoodsFelt lack = GoodsTownRule.OutputChange(new[] { -0.5, 0.0 }, needs, 1000, Town);
        Assert.Equal(-100.0, lack.Silver, 6);
        Assert.Equal(0, lack.Family);
        // Plenty is capped below the boom line; a lack is held at its own share.
        Assert.Equal(Town.FeltGainMost * 1000, GoodsTownRule.OutputChange(new[] { 1.0, 1.0 }, needs, 1000, Town).Silver, 6);
        Assert.Equal(-Town.FeltLossMost * 1000, GoodsTownRule.OutputChange(new[] { -1.0, -1.0 }, needs, 1000, Town).Silver, 6);
        Assert.True(Town.FeltGainMost < Economy.boomGap);
        // The family named is the one that moved it most, the way it moved.
        Assert.Equal(1, GoodsTownRule.OutputChange(new[] { 0.1, -0.5 }, needs, 1000, Town).Family);
        Assert.Equal(0.0, GoodsTownRule.OutputChange(new[] { double.NaN, 0.0 }, needs, 1000, Town).Silver);
    }

    [Fact]
    public void What_a_town_makes_itself_is_never_felt_twice()
    {
        // The share brought is the deals' alone: made goods are left out, so a poor harvest's lower output adds no goods lack to it.
        Assert.Equal(new[] { 0.5, 0.0 }, GoodsTownRule.BroughtShare(new[] { 100.0, 0.0 }, new[] { 200.0, 0.0 }));
        Assert.Equal(1.0, GoodsTownRule.BroughtShare(new[] { 900.0 }, new[] { 200.0 })[0]);

        var world = new IndustryWorld();
        double[] plain = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double>(), Town);
        world.SumTowns(new[] { Facts("a", 0, plain) }, Families(), Worth, 0, Town);
        world.SumTowns(new[] { Facts("a", 0, plain, output: 400) }, Families(), Worth, 1, Town);
        Assert.Contains(world.Sums["a"].Change, change => change < 0);
        Assert.All(world.Sums["a"].BroughtChange, change => Assert.Equal(0.0, change));
        Assert.Equal(0.0, world.Felt(Families(), Worth, Town)["a"].Silver);
    }

    [Fact]
    public void A_usual_starts_only_when_first_seen()
    {
        var usual = new GoodsUsual();
        double[] change = usual.Turn(Families(), new[] { 0.0, 0.0 }, new[] { false, false }, Town);
        Assert.Empty(usual.Values);
        Assert.All(change, c => Assert.Equal(0.0, c));
        usual.Turn(Families(), new[] { 0.4, 0.0 }, new[] { true, false }, Town);
        Assert.Equal(0.4, usual.Values["metals"], 6);
        Assert.False(usual.Values.ContainsKey("crops"));
        // Known now, it learns whether seen or not, and its fall counts.
        Assert.True(usual.Turn(Families(), new[] { 0.0, 0.0 }, new[] { false, false }, Town)[0] < 0);
    }

    [Fact]
    public void A_first_deal_moves_nothing_and_a_broken_one_is_felt_next_quadrum_with_its_reason()
    {
        var world = new IndustryWorld();
        double[] ore = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double> { ["Ore"] = 1.0 }, Town);
        double[] farm = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double> { ["Fields"] = 1.0 }, Town);
        var facts = new[] { Facts("mine", 0, ore), Facts("farm", 5, farm, faction: "g") };
        bool war = false;
        bool Hostile(string a, string b) => war && a != b;
        Dictionary<string, IndustryTownFelt> Pass(int quadrum)
        {
            world.SumTowns(facts, Families(), Worth, quadrum, Town);
            world.UpdatePartners(Hostile, null, war ? 1 : 0, Deals);
            world.Settle(Worth, quadrum, Deals);
            world.Deliver(Hostile, null, quadrum, Economy, Deals);
            return world.Felt(Families(), Worth, Town);
        }

        // Quadrum 0 makes the deal; quadrum 1 first sees what it brings, which sets the usual: no gain on the day it is built (IN13).
        Assert.All(Pass(0).Values, t => Assert.Equal(0.0, t.Silver));
        Dictionary<string, IndustryTownFelt> first = Pass(1);
        Assert.All(first.Values, t => Assert.Equal(0.0, t.Silver));
        // Its partners are known for the spill, both ways, by the deal's worth.
        Assert.True(first["farm"].Partners["mine"] > 0);
        Assert.Equal(first["farm"].Partners["mine"], first["mine"].Partners["farm"]);

        // War breaks it at quadrum 2's deliveries; quadrum 3's sums miss its goods, felt as a lack named by the seller and the war.
        war = true;
        Pass(2);
        IndustryTownFelt felt = Pass(3)["farm"];
        Assert.True(felt.Silver < 0);
        Assert.Equal("metals", felt.Family);
        Assert.Equal("mine", felt.From);
        Assert.Equal(DealBreak.War, felt.Broke);
        Assert.Empty(felt.Partners);
    }

    [Fact]
    public void Felt_goods_count_in_the_next_output_never_as_trade_and_are_named()
    {
        var place = new EconomyPlace { key = "t1" };
        for (int i = 0; i < 4; i++)
        {
            place.now.days = 15;
            (place.now.realGrowth, place.now.ordinaryGrowth, place.now.blight) = (15, 15, 15);
            place.Turn(100, Economy, new Dictionary<int, double>());
        }
        double usual = place.Output;
        var felt = new IndustryTownFelt { Silver = -200, Family = "metals", From = "t2", Broke = DealBreak.War };
        felt.Partners["t2"] = 300;
        felt.ApplyTo(place, key => int.TryParse(key.Substring(1), out int id) ? id : null);
        Assert.Equal(0.0, place.now.trade);
        Assert.Equal(300.0, place.partners[2]);

        // The saved line keeps the quadrum's goods and why.
        EconomyPlace back = EconomyPlace.Parse(place.ToLine())!;
        Assert.Equal((-200.0, "metals", 2, (int)DealBreak.War), (back.now.goods, back.now.goodsFamily, back.now.goodsFrom, back.now.goodsBroke));

        place.now.days = 15;
        (place.now.realGrowth, place.now.ordinaryGrowth, place.now.blight) = (15, 15, 15);
        var spill = new Dictionary<int, double>();
        place.Turn(100, Economy, spill);
        Assert.Equal(usual - 200, place.Output, 6);
        Assert.Equal(EconomyCause.GoodsShort, place.causes[^1]);
        Assert.Equal(("metals", 2, (int)DealBreak.War), (place.goodsLastFamily, place.goodsLastFrom, place.goodsLastBroke));
        // The deal partner shares in the town's hard times, by the economy's own spill.
        Assert.True(spill[2] < 0);
        Assert.Equal(0.0, place.now.goods);
        EconomyPlace again = EconomyPlace.Parse(place.ToLine())!;
        Assert.Equal(EconomyCause.GoodsShort, again.causes[^1]);
        Assert.Equal("metals", again.goodsLastFamily);
        // A line from before piece 6 still loads, with nothing felt.
        Assert.Equal(0.0, EconomyPlace.Parse("t9|0;0;0|100|0")!.now.goods);
    }
}
