using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Industry.Rules;
using Xunit;

namespace Phobos.Industry.Rules.Tests;

/// <summary>The sums of a hall of the colony's own (world industry, IN55 to IN74; slice wi-s5.1).</summary>
public class OwnHallRuleTests
{
    readonly OwnHallFigures f = new();

    static HallTown Town(string key, double price = 1.0, double carriage = 0.0, double worth = 1000.0, double silver = double.PositiveInfinity) => new(key, price, carriage, worth, silver);

    [Fact]
    public void The_figures_are_sound_and_a_wrong_one_is_named()
    {
        Assert.Empty(f.Errors());
        Assert.NotEmpty(new OwnHallFigures { worthBest = 5f }.Errors());
        Assert.NotEmpty(new OwnHallFigures { neighbourShare = 2f }.Errors());
        Assert.NotEmpty(new OwnHallFigures { mostPaid = 0.9f }.Errors());
        Assert.NotEmpty(new OwnHallFigures { shareOld = 0.5f }.Errors());
    }

    [Theory]
    [InlineData(0, 12)]
    [InlineData(4, 18)]
    [InlineData(8, 24)]
    [InlineData(14, 29)]
    [InlineData(20, 34)]
    [InlineData(35, 34)]
    public void A_days_work_is_worth_more_with_skill(double skill, double silver) => Assert.Equal(silver, OwnHallRule.Worth(skill, f), 6);

    [Fact]
    public void The_setting_raises_everybody_alike_and_the_people_next_door_give_half()
    {
        double day = OwnHallRule.DayWorth(new double[] { 8, 20 }, new double[] { 8 }, 3, f);
        Assert.Equal(24 + 34 + 12 + 60, day, 6);
        Assert.Equal(day * 2, OwnHallRule.DayWorth(new double[] { 8, 20 }, new double[] { 8 }, 3, f, 2.0), 6);
        Assert.Equal(0.0, OwnHallRule.DayWorth(Array.Empty<double>(), Array.Empty<double>(), -2, f));
    }

    [Fact]
    public void A_hired_hand_leaves_about_five_silver_a_day() => Assert.Equal(5f, f.hiredWorth - f.payPerDay);

    [Fact]
    public void Work_left_over_goes_on_tomorrow()
    {
        // 50 silver of work a day on batches of 30: one, then two with what was left.
        HallMade first = OwnHallRule.Make(0, 50, 30, 10, 10);
        Assert.Equal((1, 20.0), (first.Batches, first.Begun));
        HallMade next = OwnHallRule.Make(first.Begun, 50, 30, 10, 10);
        Assert.Equal((2, 10.0), (next.Batches, next.Begun));
    }

    [Fact]
    public void No_more_is_made_than_there_are_goods_for_or_room_for_and_work_is_not_saved_up()
    {
        Assert.Equal(3, OwnHallRule.Make(0, 1000, 10, 3, 50).Batches);
        Assert.Equal(2, OwnHallRule.Make(0, 1000, 10, 50, 2).Batches);
        HallMade still = OwnHallRule.Make(5, 1000, 10, 0, 50);
        Assert.Equal((0, 10.0), (still.Batches, still.Begun));
        Assert.Equal(new HallMade(0, 0.0), OwnHallRule.Make(5, 1000, 0, 5, 5));
        Assert.Equal(0, OwnHallRule.Make(double.NaN, double.NaN, 10, 5, 5).Batches);
    }

    [Fact]
    public void The_work_on_a_batch_is_what_it_adds_and_never_nothing()
    {
        Assert.Equal(40.0, OwnHallRule.WorkOn(100, 60, 1000), 6);
        // Worth less than what it is made from: it still takes the recipe's own work.
        Assert.Equal(3.6, OwnHallRule.WorkOn(50, 60, 1000), 6);
        Assert.True(OwnHallRule.WorkOn(0, 0, 0) > 0.0);
    }

    [Fact]
    public void What_goes_out_is_worth_what_went_in_and_the_work()
    {
        // A year of two hands at skill 8 on batches worth 100 from goods worth 60.
        double each = OwnHallRule.WorkOn(100, 60, 0), begun = 0, day = OwnHallRule.DayWorth(new double[] { 8, 8 }, Array.Empty<double>(), 0, f);
        int made = 0;
        for (int i = 0; i < 60; i++)
        {
            HallMade did = OwnHallRule.Make(begun, day, each, 100, 100);
            made += did.Batches;
            begun = did.Begun;
        }
        Assert.Equal(60 * 48.0, made * (100 - 60) + begun, 6);
    }

    [Fact]
    public void The_scarcest_good_decides_how_many_can_be_made()
    {
        Assert.Equal(4, OwnHallRule.Fed(new[] { (100, 10), (9, 2) }));
        Assert.Equal(0, OwnHallRule.Fed(new[] { (100, 10), (1, 2) }));
        Assert.Equal(int.MaxValue, OwnHallRule.Fed(Array.Empty<(int, int)>()));
    }

    [Fact]
    public void It_sells_where_it_pays_best_after_carriage()
    {
        List<HallDeal> sold = OwnHallRule.Sell(10, 20, 2, 10, new[] { Town("near", 1.0, 0.0, 100), Town("dear", 1.3, 1.0, 100), Town("far", 1.3, 9.0) }, f);
        Assert.Equal(new[] { "dear", "near" }, sold.Select(static d => d.Town));
        // Five worth 20 is all the dear town lacks.
        Assert.Equal((5, 130.0, 10.0), (sold[0].Pieces, sold[0].Silver, sold[0].Carriage));
        Assert.Equal(5, sold[1].Pieces);
    }

    [Fact]
    public void A_town_takes_no_more_than_it_lacks_nor_than_its_shop_can_pay()
    {
        Assert.Equal(5, Assert.Single(OwnHallRule.Sell(50, 20, 1, 0, new[] { Town("a", worth: 119) }, f)).Pieces);
        Assert.Equal(3, Assert.Single(OwnHallRule.Sell(50, 20, 1, 0, new[] { Town("a", silver: 79) }, f)).Pieces);
        Assert.Empty(OwnHallRule.Sell(50, 20, 1, 0, new[] { Town("a", worth: 0), Town("b", silver: 0) }, f));
    }

    [Fact]
    public void Goods_are_kept_rather_than_sold_for_too_little()
    {
        Assert.Single(OwnHallRule.Sell(1, 20, 0, 0, new[] { Town("a", 0.75) }, f));
        Assert.Empty(OwnHallRule.Sell(1, 20, 0, 0, new[] { Town("a", 0.74) }, f));
        // Nor for less than what they were made from.
        Assert.Empty(OwnHallRule.Sell(1, 20, 0, 18, new[] { Town("a", 0.85) }, f));
        Assert.Empty(OwnHallRule.Sell(0, 20, 0, 0, new[] { Town("a") }, f));
        Assert.Empty(OwnHallRule.Sell(5, 0, 0, 0, new[] { Town("a") }, f));
    }

    [Fact]
    public void It_buys_the_cheapest_first_within_its_purse_and_never_too_dear()
    {
        List<HallDeal> bought = OwnHallRule.Buy(10, 10, 1, 95, new[] { Town("dear", 1.4), Town("near", 1.0, 1.0, 40), Town("cheap", 0.8, 0.5, 30) }, f);
        Assert.Equal(new[] { ("cheap", 3), ("near", 4) }, bought.Select(static d => (d.Town, d.Pieces)));
        Assert.True(bought.Sum(static d => d.Silver + d.Carriage) <= 95);
        // The purse decides the last.
        Assert.Equal(5, OwnHallRule.Buy(10, 10, 1, 60, new[] { Town("near", 1.0, 1.0) }, f).Sum(static d => d.Pieces));
        Assert.Empty(OwnHallRule.Buy(10, 10, 1, 0, new[] { Town("near") }, f));
    }

    [Fact]
    public void Towns_that_pay_the_same_are_taken_in_one_order_every_time()
    {
        HallTown[] towns = { Town("b", worth: 20), Town("a", worth: 20), Town("c", worth: 20) };
        Assert.Equal(new[] { "a", "b", "c" }, OwnHallRule.Sell(3, 20, 0, 0, towns, f).Select(static d => d.Town));
        Assert.Equal(new[] { "a", "b", "c" }, OwnHallRule.Buy(3, 20, 0, 1000, towns.Reverse(), f).Select(static d => d.Town));
    }

    [Theory]
    [InlineData(-50, 1.0 / 3.0)]
    [InlineData(20, 1.0 / 3.0)]
    [InlineData(60, 0.2166667)]
    [InlineData(100, 0.1)]
    public void An_old_friend_asks_less(double goodwill, double share) => Assert.Equal(share, OwnHallRule.LeastShare(goodwill, f), 5);

    [Fact]
    public void A_town_shares_a_profit_and_never_a_loss()
    {
        Assert.Equal(default, OwnHallRule.TownShare(-200, 0.5, 0.1));
        (double share, double over) = OwnHallRule.TownShare(1000, 0.3, 0.1);
        Assert.Equal((300.0, 200.0), (Math.Round(share, 6), Math.Round(over, 6)));
        // Less than its least is never given.
        Assert.Equal((100.0, 0.0), OwnHallRule.TownShare(1000, 0.0, 0.1));
    }

    [Theory]
    [InlineData(400, 0.0, 1.0, 0.0)] // nothing given at once is thanked for by nothing
    [InlineData(40, 400, 1.0, 5.0)] // half of what the gift would do
    [InlineData(40, 400, 0.25, 1.25)] // as little as a gift does to an old friend
    [InlineData(0, 400, 1.0, 0.0)]
    public void A_larger_share_is_thanked_for_as_half_a_gift(double giftSilver, double over, double factor, double thanks) => Assert.Equal(thanks, OwnHallRule.Thanks(over, giftSilver, factor, f), 6);

    [Fact]
    public void It_stands_still_for_one_reason_at_a_time()
    {
        var works = new HallState(War: false, Known: true, Off: false, Built: true, Chosen: true, Hungry: false, Unpaid: false, Anybody: true, Skilled: true, Powered: true, Wanted: 1, Fed: 1, Room: 1);
        Assert.Equal(HallStop.None, OwnHallRule.Stop(works));
        Assert.Equal(HallStop.War, OwnHallRule.Stop(works with { War = true, Known = false, Hungry = true, Fed = 0 }));
        Assert.Equal(HallStop.Unknown, OwnHallRule.Stop(works with { Known = false, Off = true }));
        Assert.Equal(HallStop.Off, OwnHallRule.Stop(works with { Off = true, Hungry = true }));
        Assert.Equal(HallStop.Food, OwnHallRule.Stop(works with { Hungry = true, Anybody = false }));
        Assert.Equal(HallStop.Pay, OwnHallRule.Stop(works with { Unpaid = true, Anybody = false }));
        // Unpaid hands do not stop those who live there.
        Assert.Equal(HallStop.None, OwnHallRule.Stop(works with { Unpaid = true }));
        Assert.Equal(HallStop.Nobody, OwnHallRule.Stop(works with { Anybody = false, Powered = false }));
        Assert.Equal(HallStop.Power, OwnHallRule.Stop(works with { Powered = false, Fed = 0 }));
        // A works' own two: a refit before anything it could be short of, and parts before the power to run it.
        Assert.Equal(HallStop.Building, OwnHallRule.Stop(works with { Built = false, Refitting = true }));
        Assert.Equal(HallStop.Refit, OwnHallRule.Stop(works with { Refitting = true, Anybody = false, Mended = false }));
        Assert.Equal(HallStop.Nobody, OwnHallRule.Stop(works with { Mended = false, Anybody = false }));
        Assert.Equal(HallStop.Parts, OwnHallRule.Stop(works with { Mended = false, Powered = false, Fed = 0 }));
        Assert.Equal(HallStop.Inputs, OwnHallRule.Stop(works with { Fed = 0, Room = 0 }));
        Assert.Equal(HallStop.Room, OwnHallRule.Stop(works with { Room = 0 }));
        Assert.Equal(HallStop.Building, OwnHallRule.Stop(works with { Built = false, Chosen = false }));
        Assert.Equal(HallStop.NoGood, OwnHallRule.Stop(works with { Chosen = false, Anybody = false }));
        Assert.Equal(HallStop.Skill, OwnHallRule.Stop(works with { Skilled = false, Powered = false }));
        // Having enough comes before wanting goods: nobody should be sent for what is not needed.
        Assert.Equal(HallStop.Enough, OwnHallRule.Stop(works with { Wanted = 0, Fed = 0 }));
    }
}
