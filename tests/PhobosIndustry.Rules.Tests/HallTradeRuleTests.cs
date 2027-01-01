using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Industry.Rules;
using Xunit;

namespace Phobos.Industry.Rules.Tests;

/// <summary>What a hall buys, makes for sale and sends home (world industry IN63 to IN65).</summary>
public class HallTradeRuleTests
{
    static readonly HallNeed Cloth = new("Cloth", 10, 1.5, 0.03), Wool = new("Wool", 10, 3.0, 0.03), Steel = new("Steel", 4, 1.9, 0.5);

    static Func<string, int> Have(params (string Good, int Count)[] goods) => good => goods.FirstOrDefault(each => each.Good == good).Count;
    static double? Plain(HallNeed need) => need.WorthEach;

    [Theory]
    [InlineData(5, 20, 0, 1, 25)] // five to keep and twenty wanted
    [InlineData(5, 20, 25, 1, 0)]
    [InlineData(0, 0, 0, 1, 0)] // nobody wants any, and none are kept
    [InlineData(0, 7, 0, 5, 2)] // a batch is five: two of them
    [InlineData(0, int.MaxValue, 0, 1, int.MaxValue)]
    public void It_makes_what_is_kept_and_what_towns_would_take(int keep, int wanted, int have, int each, int batches) => Assert.Equal(batches, HallTradeRule.Until(keep, wanted, have, each));

    [Fact]
    public void It_buys_the_cheapest_of_what_an_ingredient_could_be()
    {
        List<HallLack> lacks = HallTradeRule.Lacking(new[] { new[] { Wool, Cloth } }, Have(), 6, Plain, 1000.0);
        HallLack lack = Assert.Single(lacks);
        Assert.Equal(("Cloth", 60), (lack.Need.Good, lack.Pieces));
    }

    [Fact]
    public void What_lies_there_is_not_bought_again()
    {
        // Two batches of wool and one of cloth lie there: three more are wanted.
        HallLack lack = Assert.Single(HallTradeRule.Lacking(new[] { new[] { Wool, Cloth } }, Have(("Wool", 25), ("Cloth", 10)), 6, Plain, 1000.0));
        Assert.Equal(30, lack.Pieces);
        Assert.Empty(HallTradeRule.Lacking(new[] { new[] { Wool, Cloth } }, Have(("Cloth", 60)), 6, Plain, 1000.0));
    }

    [Fact]
    public void An_ingredient_nobody_sells_holds_the_others_back()
    {
        IReadOnlyList<IReadOnlyList<HallNeed>> both = new[] { new[] { Cloth }, new[] { Steel } };
        double? OnlyCloth(HallNeed need) => need.Good == "Cloth" ? 1.5 : null;
        Assert.Empty(HallTradeRule.Lacking(both, Have(), 6, OnlyCloth, 1000.0));
        // Steel for two batches lies there, so cloth for two is bought.
        Assert.Equal(20, Assert.Single(HallTradeRule.Lacking(both, Have(("Steel", 9)), 6, OnlyCloth, 1000.0)).Pieces);
    }

    [Fact]
    public void It_buys_whole_batches_the_silver_pays_for()
    {
        // A batch of cloth and steel costs 15 and 7.6 silver: 50 silver pays for two.
        List<HallLack> lacks = HallTradeRule.Lacking(new[] { new[] { Cloth }, new[] { Steel } }, Have(), 6, Plain, 50.0);
        Assert.Equal(new[] { ("Cloth", 20), ("Steel", 8) }, lacks.Select(static lack => (lack.Need.Good, lack.Pieces)).OrderBy(static each => each.Good));
        Assert.Empty(HallTradeRule.Lacking(new[] { new[] { Cloth } }, Have(), 6, Plain, 10.0));
    }

    [Fact]
    public void A_good_two_ingredients_could_be_is_counted_once()
    {
        // Ten cloth lie there: one of the two takes it, and the other is bought.
        List<HallLack> lacks = HallTradeRule.Lacking(new[] { new[] { Cloth }, new[] { Cloth, Wool } }, Have(("Cloth", 10)), 1, Plain, 1000.0);
        Assert.Equal(10, Assert.Single(lacks).Pieces);
    }

    [Theory]
    [InlineData(900, 250, 60.0, 5, 600)] // five days' pay is more than the mark
    [InlineData(900, 500, 60.0, 5, 400)]
    [InlineData(900, -1, 0.0, 5, 0)] // all of it is kept there
    [InlineData(100, 250, 0.0, 5, 0)]
    public void What_is_over_the_mark_goes_home_and_never_the_hands_pay(int purse, int mark, double pay, int days, int home) => Assert.Equal(home, HallTradeRule.Home(purse, mark, pay, days));
}
