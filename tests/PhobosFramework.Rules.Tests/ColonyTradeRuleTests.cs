using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>What the colony buys moves prices and starts talk, and what a town offers for a great work (Framework 0.937.0; YD27 to YD29).</summary>
public class ColonyTradeRuleTests
{
    static ColonyTradeBook Book()
    {
        var book = new ColonyTradeBook();
        book.Add(10, 150, "t1", 7, "metals", 1500, 0);
        book.Add(10, 150, "t1", 7, "metals", 500, 40);
        book.Add(10, 152, "t2", 8, "metals", 2100, 0);
        book.Add(10, 152, "t3", 9, "metals", 100, 0);
        book.Add(11, 166, "t1", 7, "crops", 300, 0);
        return book;
    }

    [Fact]
    public void A_days_trades_with_a_town_are_one_entry_and_a_quadrum_is_summed()
    {
        ColonyTradeBook book = Book();
        Assert.Equal(4, book.Entries.Count);
        var sums = book.In(10)!;
        Assert.Equal((2000.0, 40.0), sums[("t1", "metals")]);
        Assert.False(sums.ContainsKey(("t1", "crops")));
        Assert.Null(book.In(9));
        // Nothing, or no town, is no entry.
        book.Add(11, 166, "t1", 7, "metals", 0, 0);
        book.Add(11, 166, "", 7, "metals", 5, 0);
        Assert.Equal(4, book.Entries.Count);
    }

    [Fact]
    public void Traders_talk_once_enough_was_bought_and_only_those_who_sold_a_tenth()
    {
        ColonyTradeBook book = Book();
        List<(int Faction, double Took)> talk = book.Talk(170, "metals", 60, 4000);
        Assert.Equal(new[] { 8, 7 }, talk.Select(static t => t.Faction));
        Assert.Empty(book.Talk(170, "metals", 60, 5000));
        // Days gone by take the oldest out of it.
        Assert.Empty(book.Talk(211, "metals", 60, 4000));
        Assert.Empty(book.Talk(170, "crops", 60, 4000));
    }

    [Fact]
    public void Old_trade_is_forgotten_and_the_rest_comes_back_from_a_save()
    {
        ColonyTradeBook book = Book();
        book.Prune(150 + ColonyTradeBook.KeptDays);
        Assert.Equal(4, book.Entries.Count);
        book.Prune(152 + ColonyTradeBook.KeptDays);
        Assert.Equal(3, book.Entries.Count);
        var back = new ColonyTradeBook();
        back.Restore(book.ToLines().Append("not a line").Append("1|2|t9|x|metals|1|1"));
        Assert.Equal(book.Entries, back.Entries);
        back.Restore(null);
        Assert.Empty(back.Entries);
    }

    [Fact]
    public void What_the_colony_took_makes_a_town_dearer_and_what_it_brought_cheaper()
    {
        GoodsPriceSpan span = GoodsPriceRule.Span(GoodsPriceStrength.Ordinary);
        var families = new List<GoodsFamilyFigures> { new() { Key = "metals" }, new() { Key = "crops" } };
        var sums = new Dictionary<string, IndustryTownSums>
        {
            ["t1"] = new() { Makes = new[] { 100.0, 50.0 }, Needs = new[] { 100.0, 50.0 }, Has = new[] { 100.0, 50.0 }, Met = new double[2], Change = new double[2] },
        };
        var book = new ColonyTradeBook();
        book.Add(3, 45, "t1", 7, "metals", 300, 0);
        book.Add(3, 45, "t1", 7, "crops", 0, 150);
        var table = new GoodsPriceTable();
        table.Update(sums, families, span, traded: book.In(3));
        // Its first quadrum in the table still holds it at 1.
        Assert.Equal(1.0, table.Factor("t1", 0));
        table.Update(sums, families, span, traded: book.In(3));
        // It has 100 against 400 wanted: three quarters of the way to dear, a third of it at once.
        Assert.Equal(1.0 + 0.2 * 0.75 / 3.0, table.Factor("t1", 0), 9);
        // It has 200 against 50 wanted: three quarters of the way to cheap.
        Assert.Equal(1.0 - 0.2 * 0.75 / 3.0, table.Factor("t1", 1), 9);
        // The next quadrum nothing was bought, and it fades.
        double was = table.Factor("t1", 0);
        table.Update(sums, families, span, traded: book.In(4));
        Assert.Equal(1.0 + (was - 1.0) * 2.0 / 3.0, table.Factor("t1", 0), 9);
        // However much is bought, the price stays inside its span.
        book.Add(5, 80, "t1", 7, "metals", 1e9, 0);
        for (int i = 0; i < 40; i++) table.Update(sums, families, span, traded: book.In(5));
        Assert.InRange(table.Factor("t1", 0), 1.19, 1.2);
    }

    [Fact]
    public void A_town_offers_what_the_work_wants_up_to_half_its_halls_quadrum()
    {
        // All of a small need.
        Assert.Equal(5, WorkOfferRule.Count(5, 100, 4000));
        // Half of what the hall makes, and never more than the most a letter asks for.
        Assert.Equal(20, WorkOfferRule.Count(500, 100, 4000));
        Assert.Equal(30, WorkOfferRule.Count(500, 100, 40000));
        // One dear piece the hall could make in a quadrum.
        Assert.Equal(1, WorkOfferRule.Count(4, 3500, 4000));
        Assert.Equal(0, WorkOfferRule.Count(4, 4500, 4000));
        // Not worth a letter, nothing wanted, or no hall.
        Assert.Equal(0, WorkOfferRule.Count(2, 40, 4000));
        Assert.Equal(0, WorkOfferRule.Count(0, 100, 4000));
        Assert.Equal(0, WorkOfferRule.Count(5, 100, 0));
        Assert.Equal(120.0, WorkOfferRule.Price(100, 1.0), 9);
        Assert.Equal(96.0, WorkOfferRule.Price(100, 0.8), 9);
        Assert.Equal(120.0, WorkOfferRule.Price(100, 0.0), 9);
    }

    [Theory]
    // A foundry's quadrum, small, medium and large (D'thorga Industry's HallKinds.xml), and what a hull swallows most of at the game's own worth.
    [InlineData(250, 1.9, 65)] [InlineData(600, 1.9, 157)] [InlineData(1200, 1.9, 315)]
    [InlineData(250, 9, 13)] [InlineData(600, 9, 33)] [InlineData(1200, 9, 66)]
    [InlineData(250, 32, 3)] [InlineData(600, 32, 9)] [InlineData(1200, 32, 18)]
    // A shipyard's, and a section of a pressure hull: only a large one makes one in a quadrum.
    [InlineData(400, 1121, 0)] [InlineData(900, 1121, 0)] [InlineData(1800, 1121, 1)]
    public void A_hall_of_every_size_has_something_to_offer(double quadrum, double worth, int offers) =>
        Assert.Equal(offers, WorkOfferRule.Count(5000, worth, quadrum));
}
