using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>World industry slice 2, piece 3: traders' stock and silver (Framework 0.816.0; docs/development/world-industry-slice-2.md).</summary>
public class GoodsStockRuleTests
{
    static readonly GoodsPriceSpan Prices = GoodsPriceRule.Span(GoodsPriceStrength.Ordinary);
    static readonly GoodsPriceSpan Stock = GoodsStockRule.Span(GoodsPriceStrength.Ordinary);

    [Fact]
    public void Ordinary_stock_runs_from_half_to_one_and_a_half_and_none_moves_nothing()
    {
        Assert.Equal(0.5, GoodsStockRule.CountFactor(1.2, Prices, Stock), 9);
        Assert.Equal(1.5, GoodsStockRule.CountFactor(0.8, Prices, Stock), 9);
        GoodsPriceSpan none = GoodsStockRule.Span(GoodsPriceStrength.None);
        Assert.Equal(1.0, GoodsStockRule.CountFactor(1.2, GoodsPriceRule.Span(GoodsPriceStrength.None), none), 9);
        Assert.Equal(1.0, GoodsStockRule.SilverFactor(50, 100, none), 9);
    }

    [Fact]
    public void A_dear_family_is_stocked_less_and_a_cheap_one_more_by_how_far_its_price_stands()
    {
        Assert.Equal(1.0, GoodsStockRule.CountFactor(1.0, Prices, Stock), 9);
        // Halfway to the dear end: a quarter fewer. Halfway to the cheap end: a quarter more.
        Assert.Equal(0.75, GoodsStockRule.CountFactor(1.1, Prices, Stock), 9);
        Assert.Equal(1.25, GoodsStockRule.CountFactor(0.9, Prices, Stock), 9);
        // Beyond the span's end (a setting lowered since the table was built): held at the stock span's end.
        Assert.Equal(0.5, GoodsStockRule.CountFactor(1.6, Prices, Stock), 9);
    }

    [Fact]
    public void A_price_that_has_not_moved_yet_moves_no_stock()
    {
        // A town's first quadrum in the price table holds it at 1 (IN13), so its stock is the game's.
        Assert.Equal(1.0, GoodsStockRule.CountFactor(1.0, GoodsPriceRule.Span(GoodsPriceStrength.Wide), GoodsStockRule.Span(GoodsPriceStrength.Wide)), 9);
        Assert.Equal(1.0, GoodsStockRule.CountFactor(double.NaN, Prices, Stock), 9);
    }

    [Fact]
    public void Silver_follows_output_against_trend_and_stays_in_its_span()
    {
        Assert.Equal(1.0, GoodsStockRule.SilverFactor(100, 100, Stock), 9);
        Assert.Equal(0.75, GoodsStockRule.SilverFactor(95, 100, Stock), 9);
        Assert.Equal(1.25, GoodsStockRule.SilverFactor(105, 100, Stock), 9);
        // A starving town holds half its silver at Ordinary, never less; a booming one one and a half, never more.
        Assert.Equal(0.5, GoodsStockRule.SilverFactor(40, 100, Stock), 9);
        Assert.Equal(1.5, GoodsStockRule.SilverFactor(200, 100, Stock), 9);
        // No trend yet (a town's first quadrum): as the game makes it.
        Assert.Equal(1.0, GoodsStockRule.SilverFactor(100, 0, Stock), 9);
    }

    [Fact]
    public void A_line_that_had_some_keeps_at_least_one()
    {
        Assert.Equal(1, GoodsStockRule.Count(1, 0.5));
        Assert.Equal(1, GoodsStockRule.Count(3, 0.01));
        Assert.Equal(0, GoodsStockRule.Count(0, 1.5));
        Assert.Equal(15, GoodsStockRule.Count(10, 1.5));
        Assert.Equal(5, GoodsStockRule.Count(9, 0.5));
        Assert.Equal(10, GoodsStockRule.Count(10, double.NaN));
    }

    [Fact]
    public void The_wide_step_reaches_further_both_ways()
    {
        GoodsPriceSpan prices = GoodsPriceRule.Span(GoodsPriceStrength.Wide), stock = GoodsStockRule.Span(GoodsPriceStrength.Wide);
        Assert.Equal(0.35, GoodsStockRule.CountFactor(1.6, prices, stock), 9);
        Assert.Equal(2.0, GoodsStockRule.CountFactor(0.6, prices, stock), 9);
    }
}
