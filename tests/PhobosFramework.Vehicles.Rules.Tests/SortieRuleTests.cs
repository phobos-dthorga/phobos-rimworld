using System;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class SortieRuleTests
{
    // Half a unit a second over a map, ten cells a second, a map of 100 cells, and two units a tile.
    static SortieRule Rule(double aboard) => new(new MissionRule(PerSecond: 0.5, CellsPerSecond: 10), 100, aboard, tiles => 2 * tiles);

    const double HourOver = 0.5 * 2500 / 60.0;
    const double Kept = 0.5 * (10 + 60);

    [Fact]
    public void The_parts_add_up_to_what_the_order_is_judged_by()
    {
        SortieSum sum = Rule(500).Sum(20, 30, 2);
        Assert.Equal(40, sum.There, 6);
        Assert.Equal(2 * HourOver, sum.Over, 6);
        Assert.Equal(Kept + 1.15 * 2 * (50 + 2), sum.Needed - sum.Over, 6);
        Assert.Equal(500 - sum.Needed, sum.Left, 6);
        Assert.Equal(Rule(500).Needed(50, 2), sum.Needed, 6);
    }

    [Fact]
    public void Enough_is_enough_to_the_last_drop()
    {
        double needed = Rule(0).Needed(50, 1);
        Assert.True(Rule(needed).Sum(25, 25, 1).Enough);
        Assert.False(Rule(needed - 0.001).Sum(25, 25, 1).Enough);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(8)]
    public void The_reach_is_where_the_order_stops_being_allowed(double hours)
    {
        SortieRule rule = Rule(600);
        double most = rule.MostTilesFor(hours);
        Assert.True(rule.Sum(most / 2, most / 2, hours).Enough);
        Assert.False(rule.Sum(most / 2 + 0.02, most / 2 + 0.02, hours).Enough);
    }

    [Fact]
    public void More_time_over_the_place_is_less_reach()
    {
        double last = double.PositiveInfinity;
        foreach (int hours in SortieRule.Hours)
        {
            double most = Rule(600).MostTilesFor(hours);
            Assert.True(most < last);
            last = most;
        }
    }

    [Fact]
    public void With_too_little_to_set_out_there_is_no_reach_at_all() => Assert.True(Rule(Kept).MostTilesFor(1) < 0);

    [Fact]
    public void One_that_burns_nothing_reaches_everywhere() =>
        Assert.Equal(SortieRule.MostTiles, new SortieRule(new MissionRule(0, 10), 100, 0, _ => 0).MostTilesFor(8));

    [Theory]
    [InlineData(0)]
    [InlineData(1.3)]
    [InlineData(Math.PI)]
    public void Home_where_she_stands_makes_a_round_ring_at_half_the_total(double bearing) => Assert.Equal(0.4, SortieRule.Reach(0.8, 0, bearing), 9);

    [Theory]
    [InlineData(0.8, 0.3)]
    [InlineData(2.5, 1.0)]
    [InlineData(4.0, 1.5)]
    public void Every_point_of_the_ring_takes_the_whole_total(double total, double away)
    {
        for (double bearing = 0; bearing < 2 * Math.PI; bearing += 0.2)
        {
            double reach = SortieRule.Reach(total, away, bearing);
            double home = Math.Acos(Math.Clamp(Math.Cos(reach) * Math.Cos(away) + Math.Sin(reach) * Math.Sin(away) * Math.Cos(bearing), -1, 1));
            // The two ways, whichever way about the planet the second is measured.
            Assert.True(Math.Abs(reach + home - total) < 1e-6 || Math.Abs(reach + 2 * Math.PI - home - total) < 1e-6, $"{bearing}: {reach} + {home}");
        }
    }

    [Fact]
    public void The_ring_is_drawn_out_towards_home() => Assert.True(SortieRule.Reach(0.8, 0.3, 0) > SortieRule.Reach(0.8, 0.3, Math.PI));

    [Fact]
    public void Home_out_of_reach_leaves_no_ring() => Assert.Equal(0, SortieRule.Reach(0.2, 0.3, 0));

    [Fact]
    public void Enough_for_right_round_the_planet_reaches_every_place() => Assert.Equal(Math.PI, SortieRule.Reach(6, 0.3, 1));

    [Fact]
    public void A_short_end_of_a_pass_is_flown_out_and_a_long_one_is_not()
    {
        Assert.True(SortieRule.MayFinishPass(20, 0.7, 0.5));
        Assert.False(SortieRule.MayFinishPass(22, 0.7, 0.5));
        Assert.False(SortieRule.MayFinishPass(-1, 0.7, 0.5));
    }
}
