using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>World industry slice 2, piece 1: the price table (Framework 0.779.0; docs/development/world-industry-slice-2.md).</summary>
public class GoodsPriceRuleTests
{
    static readonly GoodsPriceSpan Ordinary = GoodsPriceRule.Span(GoodsPriceStrength.Ordinary);

    static List<GoodsFamilyFigures> Families() => new() { new() { Key = "metals" }, new() { Key = "crops" } };

    static IndustryTownSums Sums(double[] makes, double[] needs, double[]? has = null) =>
        new() { Makes = makes, Needs = needs, Has = has ?? makes, Met = new double[makes.Length], Change = new double[makes.Length] };

    [Fact]
    public void Target_is_the_towns_own_goods_against_its_needs()
    {
        Assert.Equal(1.0, GoodsPriceRule.Target(0, 0, 0, Ordinary));
        Assert.Equal(1.0, GoodsPriceRule.Target(50, 50, 0, Ordinary), 9);
        // Makes all and needs none: the cheap end. Needs all and has none: the dear end.
        Assert.Equal(0.8, GoodsPriceRule.Target(100, 0, 0, Ordinary), 9);
        Assert.Equal(1.2, GoodsPriceRule.Target(0, 100, 0, Ordinary), 9);
        // Half short: halfway to dear.
        Assert.Equal(1.1, GoodsPriceRule.Target(50, 100, 0, Ordinary), 9);
        // What its deals bring counts as had.
        Assert.Equal(1.0, GoodsPriceRule.Target(50, 100, 50, Ordinary), 9);
        Assert.Equal(1.0, GoodsPriceRule.Target(100, 0, 0, GoodsPriceRule.Span(GoodsPriceStrength.None)), 9);
    }

    [Fact]
    public void The_wide_span_is_uneven_down_and_up()
    {
        GoodsPriceSpan wide = GoodsPriceRule.Span(GoodsPriceStrength.Wide);
        Assert.Equal(0.6, GoodsPriceRule.Target(100, 0, 0, wide), 9);
        Assert.Equal(1.6, GoodsPriceRule.Target(0, 100, 0, wide), 9);
        Assert.Equal(1.3, GoodsPriceRule.Target(50, 100, 0, wide), 9);
        Assert.Equal(0.8, GoodsPriceRule.Target(100, 50, 0, wide), 9);
        GoodsPriceSpan gentle = GoodsPriceRule.Span(GoodsPriceStrength.Gentle);
        Assert.Equal(0.9, GoodsPriceRule.Target(100, 0, 0, gentle), 9);
        Assert.Equal(1.1, GoodsPriceRule.Target(0, 100, 0, gentle), 9);
    }

    [Fact]
    public void A_factor_moves_a_third_of_the_way_each_quadrum_and_fades_alike()
    {
        double f = GoodsPriceRule.Step(1.0, 1.2);
        Assert.Equal(1.0 + 0.2 / 3.0, f, 9);
        for (int i = 0; i < 2; i++) f = GoodsPriceRule.Step(f, 1.2);
        // After three quadrums, about 70 in 100 of the way.
        Assert.InRange((f - 1.0) / 0.2, 0.70, 0.71);
        // The cause gone, it fades the same way.
        double fade = GoodsPriceRule.Step(f, 1.0);
        Assert.Equal(f - (f - 1.0) / 3.0, fade, 9);
        Assert.Equal(1.0, GoodsPriceRule.Step(double.NaN, double.NaN));
    }

    [Fact]
    public void The_PriceShare_of_the_town_sums_is_the_same_rule()
    {
        var town = new GoodsTownFigures();
        Assert.Equal(GoodsPriceRule.Target(30, 80, 0, Ordinary), GoodsTownRule.PriceShare(30, 80, town), 12);
        Assert.Equal(GoodsPriceRule.Target(80, 30, 0, Ordinary), GoodsTownRule.PriceShare(80, 30, town), 12);
    }

    [Fact]
    public void A_new_town_starts_at_one_so_adding_it_moves_nothing_at_once()
    {
        var table = new GoodsPriceTable();
        var sums = new Dictionary<string, IndustryTownSums> { ["t1"] = Sums(new[] { 100.0, 0.0 }, new[] { 0.0, 100.0 }) };
        Assert.Equal(1.0, table.Factor("t1", 0));
        table.Update(sums, Families(), Ordinary);
        // Its first quadrum in the table moves nothing; from the next, a third of the way.
        Assert.Equal(1.0, table.Factor("t1", 0));
        Assert.Equal(1, table.Count);
        table.Update(sums, Families(), Ordinary);
        Assert.Equal(1.0 - 0.2 / 3.0, table.Factor("t1", 0), 9);
        Assert.Equal(1.0 + 0.2 / 3.0, table.Factor("t1", 1), 9);
        // A town no longer summed leaves the table.
        table.Update(new Dictionary<string, IndustryTownSums>(), Families(), Ordinary);
        Assert.Equal(0, table.Count);
    }

    [Fact]
    public void Arriving_goods_count_as_had()
    {
        var table = new GoodsPriceTable();
        var sums = new Dictionary<string, IndustryTownSums> { ["t1"] = Sums(new[] { 0.0, 0.0 }, new[] { 100.0, 100.0 }, new[] { 100.0, 0.0 }) };
        table.Update(sums, Families(), Ordinary);
        table.Update(sums, Families(), Ordinary);
        Assert.Equal(1.0, table.Factor("t1", 0), 9);
        Assert.True(table.Factor("t1", 1) > 1.0);
    }

    [Fact]
    public void Saved_lines_come_back_by_family_key_whatever_the_order()
    {
        var table = new GoodsPriceTable();
        for (int i = 0; i < 2; i++) table.Update(new Dictionary<string, IndustryTownSums> { ["t1"] = Sums(new[] { 100.0, 0.0 }, new[] { 0.0, 100.0 }) }, Families(), Ordinary);
        Assert.NotEqual(1.0, table.Factor("t1", 0));
        (List<string> towns, List<string> lines) = table.ToLines();
        Assert.Equal(new[] { "t1" }, towns);
        Assert.StartsWith("crops=", lines[0]);

        var back = new GoodsPriceTable();
        back.Restore(towns, lines);
        Assert.Equal(1, back.Count);
        var reordered = new List<GoodsFamilyFigures> { new() { Key = "crops" }, new() { Key = "fuel" }, new() { Key = "metals" } };
        back.Bind(reordered);
        Assert.Equal(table.Factor("t1", 1), back.Factor("t1", 0), 4);
        Assert.Equal(1.0, back.Factor("t1", 1));
        Assert.Equal(table.Factor("t1", 0), back.Factor("t1", 2), 4);
        // A damaged line costs only itself.
        back.Restore(new[] { "t2" }, new[] { "metals=x;crops=1.1" });
        back.Bind(Families());
        Assert.Equal(1.0, back.Factor("t2", 0));
        Assert.Equal(1.1, back.Factor("t2", 1), 9);
    }

    [Fact]
    public void A_lowered_reach_ends_deals_beyond_it_and_off_settles_none()
    {
        var deals = new IndustryDeals();
        deals.Restore(new[]
        {
            new IndustryDeal { buyer = "near", seller = "near2", family = "metals", kilograms = 1, until = 99 },
            new IndustryDeal { buyer = "near", seller = "far", family = "metals", kilograms = 1, until = 99 },
        }, new[] { new IndustryShortfall("far", "metals", 1, 5) });
        List<IndustryDeal> ended = deals.EndOutside(key => key.StartsWith("near", StringComparison.Ordinal));
        Assert.Single(ended);
        Assert.Equal("far", ended[0].seller);
        Assert.Single(deals.Deals);
        Assert.Empty(deals.Pending);

        var world = new IndustryWorld();
        world.Deals.Restore(deals.Deals, Array.Empty<IndustryShortfall>());
        var (settled, off) = world.Settle(new Dictionary<string, double>(), 1, new IndustryDealFigures(), IndustryReach.Off, _ => true);
        Assert.Single(off);
        Assert.Empty(world.Deals.Deals);
        Assert.Empty(settled.made);
    }
}
