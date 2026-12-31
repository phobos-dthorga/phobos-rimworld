using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Betting pools, the habit and the colony's own shares (docs/development/world/stock-market.md, SX21 to SX36).</summary>
public class BetRuleTests
{
    static readonly BetFigures F = new();
    static readonly ColonyShareFigures C = new();

    [Fact]
    public void The_past_gives_the_chance_and_is_never_certain()
    {
        Assert.InRange(BetRule.Chance(4, 40, F), 0.09, 0.12);
        Assert.InRange(BetRule.Chance(0, 40, F), F.chanceLeast, 0.05);
        Assert.InRange(BetRule.Chance(40, 40, F), 0.95, F.chanceMost);
        Assert.Equal(0.5, BetRule.Chance(0, 0, F), 3); // Nothing known: even.
    }

    [Theory]
    [InlineData(100, 300, 900)]
    [InlineData(50, 1000, 40)]
    [InlineData(200, 200, 5)]
    public void Everything_paid_out_comes_from_the_pool(double stake, double right, double wrong)
    {
        // All the winning side's stakes together never bring back more than the pool holds, and nobody who was right gets back less than they staked.
        double all = BetRule.Payout(right, right, wrong, F);
        Assert.True(all <= BetRule.Pool(right, wrong) + 1e-6);
        Assert.True(BetRule.Payout(stake, right, wrong, F) >= stake);
    }

    [Fact]
    public void A_large_stake_spoils_its_own_odds()
    {
        double small = BetRule.Odds(40, 400, 5, F), large = BetRule.Odds(40, 400, 200, F);
        Assert.True(small > large * 2);
        Assert.Equal(1.0, BetRule.Odds(1000, 0, 10, F), 6);
    }

    [Fact]
    public void Knowing_no_more_than_the_past_loses_the_houses_part()
    {
        // The crowd stakes as the past says; betting the same way in the long run costs what the house keeps.
        double p = 0.25, back = p * BetRule.Payout(1, 1000 * p, 1000 * (1 - p), F);
        Assert.Equal(1 - F.houseShare, back, 3);
    }

    [Fact]
    public void Near_towns_bet_first_and_the_farthest_still_before_the_close()
    {
        CrowdStake near = BetRule.Town(200, 0, 0.3, 2, 40, F), far = BetRule.Town(200, 0, 0.3, 40, 40, F);
        Assert.True(near.Hour < far.Hour && far.Hour < F.openDays * 24);
        Assert.Equal(200 * F.crowdPerHead, near.Yes + near.No, 6);
        Assert.True(BetRule.Town(200, -0.3, 0.3, 2, 40, F) is { } poor && poor.Yes + poor.No < near.Yes + near.No);
    }

    [Fact]
    public void The_crowd_reads_back_as_written()
    {
        var crowd = new List<CrowdStake> { new(3, 12.5, 40), new(77, 0, 8.1) };
        Assert.Equal(crowd, BetRule.Crowd(BetRule.Line(crowd)));
        Assert.Empty(BetRule.Crowd("nonsense,1;2"));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(10, 5, 2)]
    [InlineData(25, 5, 5)]
    [InlineData(50, 10, 5)]
    public void Slips_for_a_sum_allowed(int allowed, int slip, int count) => Assert.Equal((slip, count), BetRule.Slips(allowed, F));

    /// <summary>Quadrums of ordinary betting: two slips each, a share of them lost.</summary>
    static float Years(int quadrums, int allowed, double lost)
    {
        (int slip, int count) = BetRule.Slips(allowed, F);
        float habit = 0;
        for (int q = 0; q < quadrums; q++)
        {
            for (int i = 0; i < count; i++) habit = HabitRule.AfterBet(habit, false, F);
            habit = HabitRule.AfterLoss(habit, (int)(slip * count * lost), false, F);
            for (int day = 0; day < 15; day++) habit = HabitRule.AfterDay(habit, day, F);
        }
        return habit;
    }

    [Fact]
    public void A_small_allowance_harms_few_and_a_large_one_many()
    {
        Assert.Equal(0, HabitRule.Stage(Years(2, 10, 1.0), F));   // Half a year of small bets, all lost: nothing to see yet.
        Assert.Equal(1, HabitRule.Stage(Years(5, 10, 1.0), F));   // Over a year of the same: it shows.
        Assert.True(HabitRule.Stage(Years(4, 50, 0.8), F) >= 2);  // Fifty a quadrum: they can't leave it alone within the year.
    }

    [Fact]
    public void Talks_and_time_are_a_way_out()
    {
        float habit = 0.7f;
        for (int day = 0; day < 30; day++)
        {
            if (day % F.habitTalkDays == 0) habit = HabitRule.AfterTalk(habit, true, 8, F);
            habit = HabitRule.AfterDay(habit, day, F);
        }
        Assert.Equal(0, HabitRule.Stage(habit, F));
        Assert.True(HabitRule.AfterTalk(0.7f, true, 8, F) < HabitRule.AfterTalk(0.7f, false, 8, F));
        Assert.True(HabitRule.AfterBet(0.1f, true, F) > HabitRule.AfterBet(0.1f, false, F)); // It comes back sooner.
    }

    [Fact]
    public void A_breakdown_takes_by_how_bad_the_habit_is()
    {
        Assert.Equal(0, HabitRule.Takes(0.1f, F));
        Assert.Equal(F.breakLeast, HabitRule.Takes(F.habitShows, F));
        Assert.Equal(F.breakMost, HabitRule.Takes(1f, F));
        Assert.InRange(HabitRule.Takes(0.6f, F), 200, 350);
    }

    static ColonyQuadrum Q(double taken, double spent, double goods) => new(taken, spent, goods, 0);

    [Fact]
    public void The_colonys_earnings_are_the_average_of_trade_and_growth()
    {
        var kept = new List<ColonyQuadrum> { Q(0, 0, 10000), Q(1000, 200, 11000), Q(1000, 200, 12000), Q(1000, 200, 13000), Q(1000, 200, 14000) };
        Assert.Equal((3200 + 4000) / 2.0, ColonyShareRule.Earnings(kept), 6);
        Assert.Equal((800 + 1000) / 2.0, ColonyShareRule.LastEarned(kept), 6);
        Assert.Equal(0, ColonyShareRule.Earnings(kept.Take(1).ToList()), 6);
        // Two quadrums known are taken to a year.
        Assert.Equal((800 + 1000) / 2.0 * 4, ColonyShareRule.Earnings(kept.Take(2).ToList()), 6);
    }

    [Fact]
    public void Neither_spending_it_all_nor_selling_the_furniture_hides_anything()
    {
        // The same thousand silver, kept, turned into goods, or got by selling a thousand of goods.
        double kept = ColonyShareRule.LastEarned(new[] { Q(0, 0, 10000), Q(1000, 0, 11000) });
        double spent = ColonyShareRule.LastEarned(new[] { Q(0, 0, 10000), Q(1000, 1000, 11000) });
        double sold = ColonyShareRule.LastEarned(new[] { Q(0, 0, 10000), Q(1000, 0, 10000) });
        Assert.Equal(1000, kept, 6);
        Assert.Equal(500, spent, 6);
        Assert.Equal(500, sold, 6);
        // A year that shrank earns nothing, never less.
        Assert.Equal(0, ColonyShareRule.LastEarned(new[] { Q(0, 0, 10000), Q(0, 500, 9000) }), 6);
    }

    [Fact]
    public void Holders_are_never_owed_more_than_their_part_of_the_silver_taken_in()
    {
        Assert.Equal(0.2 * 8000 * 0.1 / 4, ColonyShareRule.Due(200, 8000, 5000, false, C), 3);
        Assert.Equal(2 * 0.2 * 8000 * 0.1 / 4, ColonyShareRule.Due(200, 8000, 5000, true, C), 3);
        Assert.Equal(0.2 * 50, ColonyShareRule.Due(200, 8000, 50, false, C), 3);
        Assert.Equal(0, ColonyShareRule.Due(200, 8000, 0, true, C), 3);
    }

    [Fact]
    public void The_price_follows_earnings_and_falls_with_refusals()
    {
        var market = new ShareFigures();
        Assert.Equal(10, ColonyShareRule.Price(4000, 0, C, market), 3);
        Assert.Equal(9.5, ColonyShareRule.Price(4000, 0.05f, C, market), 3);
        Assert.Equal(7, ColonyShareRule.Price(4000, 5f, C, market), 3);
        Assert.Equal(500, ColonyShareRule.MaySell(0, false, C));
        Assert.Equal(0, ColonyShareRule.MaySell(600, false, C));
        Assert.Equal(400, ColonyShareRule.MaySell(600, true, C));
        Assert.False(ColonyShareRule.WouldSell(6, 10, false));
        Assert.True(ColonyShareRule.WouldSell(6, 10, true));
    }

    [Fact]
    public void A_quadrums_books_read_back() => Assert.Equal(new ColonyQuadrum(1200, 30, 45000, 2), ColonyQuadrum.Parse(new ColonyQuadrum(1200, 30, 45000, 2).ToLine()));
}
