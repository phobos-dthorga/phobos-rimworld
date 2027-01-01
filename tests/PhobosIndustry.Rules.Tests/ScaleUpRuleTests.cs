using System;
using System.Linq;
using Xunit;

namespace Phobos.Industry.Rules.Tests;

/// <summary>A works copied from a pilot plant (docs/development/world/scale-up.md, HM440 to HM457).</summary>
public class ScaleUpRuleTests
{
    static readonly ScaleUpFigures F = new();

    [Fact]
    public void Four_quadrums_at_work_half_the_time_are_a_working_year()
    {
        Assert.Empty(ScaleUpRule.Year(new[] { 300.0, 179.0, 250.0, 200.0 }, F));
        Assert.Equal(3, ScaleUpRule.Counted(new[] { 300.0, 179.0, 250.0, 200.0 }, F));
        // A poor quadrum between good ones is passed over, and the latest four are taken.
        Assert.Equal(new[] { 1, 3, 4, 5 }, ScaleUpRule.Year(new[] { 300.0, 180.0, 20.0, 250.0, 360.0, 181.0 }, F));
        Assert.Equal(4, ScaleUpRule.Counted(Enumerable.Repeat(360.0, 6).ToArray(), F));
    }

    [Fact]
    public void Ten_times_the_size_costs_four_times_as_much_and_wants_twice_the_people()
    {
        Assert.Equal(3.98, ScaleUpRule.Cost(10, false, F), 2);
        Assert.Equal(3.98 * 1.15, ScaleUpRule.Cost(10, true, F), 2);
        Assert.Equal(1, ScaleUpRule.Hands(0.0, 2, F));
        Assert.Equal(2, ScaleUpRule.Hands(8.0, 10, F)); // 10 to the power 0.3 is 1.995
        Assert.Equal(3, ScaleUpRule.Hands(8.0, 30, F));
    }

    [Fact]
    public void Heat_given_off_is_lost_with_size_unless_it_is_cooled()
    {
        Assert.Equal(0.04, ScaleUpRule.Lost(10, 3.0, false, F), 6);
        Assert.Equal(0.02, ScaleUpRule.Lost(10, 1.5, false, F), 6);
        Assert.Equal(0.08, ScaleUpRule.Lost(100, 50.0, false, F), 6);
        Assert.Equal(0.0, ScaleUpRule.Lost(100, 50.0, true, F));
        Assert.Equal(0.0, ScaleUpRule.Lost(100, -2.0, false, F));
        Assert.Equal(0.0, ScaleUpRule.Lost(1, 3.0, false, F), 9);
    }

    [Fact]
    public void A_process_that_wants_heat_burns_less_with_size()
    {
        Assert.Equal(0.92, ScaleUpRule.Burnt(10, true, F), 6);
        Assert.Equal(1.0, ScaleUpRule.Burnt(10, false, F));
        Assert.True(ScaleUpRule.Burnt(1e9, true, F) >= F.leastBurnt);
    }

    [Theory]
    [InlineData(new[] { 40.0, 12.0 }, 1)]
    [InlineData(new[] { 2.5, 1.0 }, 2)]
    [InlineData(new[] { 3.3333, 10.0 }, 3)]
    public void A_run_is_as_short_as_whole_pieces_allow(double[] aDay, int days)
    {
        WorksRun run = ScaleUpRule.Run(aDay);
        Assert.Equal(days, run.Days);
        for (int i = 0; i < aDay.Length; i++) Assert.InRange(run.Pieces[i] / (aDay[i] * run.Days), 1.0 - ScaleUpRule.Near, 1.0 + ScaleUpRule.Near);
    }

    [Fact]
    public void Nothing_is_made_or_taken_for_free_in_a_run()
    {
        WorksRun run = ScaleUpRule.Run(new[] { 0.01, 500.0 });
        Assert.InRange(run.Days, 1, ScaleUpRule.LongestRun);
        Assert.All(run.Pieces, static pieces => Assert.True(pieces >= 1));
        Assert.InRange(ScaleUpRule.Run(new[] { double.NaN, 1e12 }).Pieces[1], 1, int.MaxValue / 4);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(6200)]
    public void A_cost_shared_over_the_stages_is_all_of_it(int count)
    {
        foreach (bool shell in new[] { true, false })
        {
            int[] shares = ScaleUpRule.Share(count, shell);
            Assert.Equal(ScaleUpRule.Stages, shares.Length);
            Assert.Equal(count, shares.Sum());
            Assert.All(shares, static share => Assert.True(share >= 0));
        }
    }

    [Fact]
    public void Wear_and_smoke_grow_and_end()
    {
        Assert.Equal(0, ScaleUpRule.Components(0.0, 50, 15, F));
        Assert.Equal(1, ScaleUpRule.Components(0.001, 2, 15, F));
        Assert.True(ScaleUpRule.Components(0.05, 50, 15, F) > ScaleUpRule.Components(0.05, 5, 15, F));
        Assert.Equal(0.01, ScaleUpRule.Smoke(1000.0, F), 6);
        Assert.Equal(F.mostSmoke, ScaleUpRule.Smoke(1e6, F));
        Assert.Equal(30, ScaleUpRule.Nearest(31));
        Assert.Equal(2, ScaleUpRule.Nearest(0));
    }

    [Fact]
    public void A_full_crew_does_a_full_day_and_no_crew_does_more()
    {
        Assert.Equal(1.0, ScaleUpRule.Crew(6.0, 6), 9);
        Assert.Equal(0.5, ScaleUpRule.Crew(3.0, 6), 9);
        Assert.Equal(1.0, ScaleUpRule.Crew(40.0, 6));
        Assert.Equal(0.0, ScaleUpRule.Crew(double.NaN, 6));
        Assert.Equal(9, ScaleUpRule.Places(6, F));
        Assert.Equal(2, ScaleUpRule.Places(1, F));
    }

    [Theory]
    [InlineData(10.0, 2.0, 1)]
    [InlineData(4000.0, 3000.0, 15)]
    [InlineData(500.0, 900.0, 7)]
    [InlineData(0.0, 800.0, 3)]
    public void There_is_room_for_two_runs_of_feed_beside_what_is_made(double feed, double goods, int run)
    {
        double holds = ScaleUpRule.Holds(feed, goods, run, F);
        Assert.True(holds >= F.leastRoom);
        Assert.True(HallStoreRule.RoomForInputs(holds, 0.0, 0.0) >= 2.0 * run * feed - 1e-6);
        // By-products that wait to be tipped never fill it, with all the feed it may hold.
        Assert.True(holds * (1.0 - HallStoreRule.InputShare) >= Math.Min(F.tipDays, F.daysOfGoods / 3.0) * goods - 1e-6);
    }

    [Fact]
    public void Wear_adds_up_to_its_plans_and_stops_a_works_nobody_mends()
    {
        double due = 0.0;
        for (int day = 0; day < 14; day++)
        {
            Assert.True(ScaleUpRule.Mended(due, 6));
            due = ScaleUpRule.Worn(due, 6, 15, 1.0);
        }
        Assert.True(ScaleUpRule.Mended(due, 6));
        due = ScaleUpRule.Worn(due, 6, 15, 1.0);
        Assert.Equal(6.0, due, 9);
        Assert.Equal(6, ScaleUpRule.Wants(due));
        Assert.False(ScaleUpRule.Mended(due, 6));
        Assert.Equal(0.2, ScaleUpRule.Worn(0.0, 6, 15, 0.5), 9);
        Assert.True(ScaleUpRule.Mended(50.0, 0));
        Assert.Equal(0, ScaleUpRule.Wants(double.NaN));
    }
}
