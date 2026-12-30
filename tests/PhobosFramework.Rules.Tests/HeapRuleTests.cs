using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The stockyard's heap and its loading end (docs/development/machines-and-chemistry/heavy-lifts.md, HM252 to HM256).</summary>
public class HeapRuleTests
{
    const int Places = 24;

    [Theory]
    [InlineData(100000, 0, 25, 4000)]
    [InlineData(100000, 99990, 25, 0)]
    [InlineData(100000, 99975, 25, 1)]
    [InlineData(100000, 120000, 1, 0)]
    [InlineData(100000, 0, 0, 0)]
    public void Only_what_fits_whole_goes_in(double room, double held, double each, int fits) => Assert.Equal(fits, HeapRule.RoomFor(room, held, each));

    [Fact]
    public void However_the_end_was_filled_sixteen_places_are_free_after_a_look()
    {
        foreach (int kinds in new[] { 1, 2, 3, 4 })
            foreach (int ready in HeapRule.ReadyChoices)
                foreach (int heap in new[] { 0, 1, 500 })
                {
                    var goods = Enumerable.Range(0, kinds).Select(_ => new GoodHere(heap, Places / kinds, ready, true)).ToArray();
                    HeapMoves[] moves = HeapRule.Plan(goods, false, Places);
                    int lies = goods.Zip(moves, (good, move) => good.Outside - move.TakeIn + move.LayOut).Sum();
                    Assert.True(Places - lies >= Places - HeapRule.MostReady);
                }
    }

    [Fact]
    public void No_good_goes_in_and_out_in_one_look()
    {
        foreach (int ready in HeapRule.ReadyChoices)
            for (int outside = 0; outside <= Places; outside++)
                foreach (bool ticked in new[] { true, false })
                {
                    HeapMoves move = HeapRule.Plan(new[] { new GoodHere(500, outside, ready, ticked) }, false, Places)[0];
                    Assert.False(move.TakeIn > 0 && move.LayOut > 0);
                }
    }

    [Fact]
    public void An_unticked_good_is_only_put_out()
    {
        HeapMoves[] moves = HeapRule.Plan(new[] { new GoodHere(500, 2, 2, false), new GoodHere(9, 0, 2, true) }, false, Places);
        Assert.Equal(new HeapMoves(6, 0, 4), moves[0]);
        Assert.Equal(new HeapMoves(2, 0, 2), moves[1]);
    }

    [Fact]
    public void Emptying_uses_every_place_and_takes_nothing()
    {
        HeapMoves[] moves = HeapRule.Plan(new[] { new GoodHere(500, 4, 2, true), new GoodHere(3, 0, 2, true) }, true, Places);
        Assert.All(moves, move => Assert.Equal(0, move.TakeIn));
        Assert.Equal(Places, moves.Sum(move => move.Ready));
        Assert.Equal(3, moves[1].LayOut);
    }

    [Fact]
    public void None_ready_keeps_all_of_it_on_the_heap() => Assert.Equal(new HeapMoves(0, 5, 0), HeapRule.Plan(new[] { new GoodHere(500, 5, 0, true) }, false, Places)[0]);

    [Fact]
    public void No_good_shuts_another_out()
    {
        Assert.Equal(new[] { 2, 2, 2, 2 }, HeapRule.Share(8, new[] { 4, 4, 4, 4 }));
        Assert.Equal(new[] { 2, 2, 2, 2 }, HeapRule.Share(8, new[] { 2, 2, 2, 8 }));
        Assert.Equal(new[] { 10, 2 }, HeapRule.Share(12, new[] { 4000, 2 }));
        Assert.Equal(new[] { 1, 0 }, HeapRule.Share(12, new[] { 1, 0 }));
    }

    [Fact]
    public void A_place_is_made_only_when_a_good_is_short_and_none_is_free()
    {
        Assert.Equal(2, HeapRule.PlacesToFree(0, 2));
        Assert.Equal(0, HeapRule.PlacesToFree(3, 2));
        Assert.Equal(0, HeapRule.PlacesToFree(0, 0));
    }

    [Fact]
    public void A_new_good_has_the_lowest_free_bay()
    {
        Assert.Equal(0, HeapRule.LowestFree(System.Array.Empty<int>()));
        Assert.Equal(1, HeapRule.LowestFree(new[] { 0, 2, 3 }));
        Assert.Equal(-1, HeapRule.LowestFree(new[] { 3, 1, 0, 2 }));
    }

    [Theory]
    [InlineData(0, 150, 0)]
    [InlineData(1, 150, 1)]
    [InlineData(301, 150, 3)]
    [InlineData(5, 1, 5)]
    public void Part_of_a_stack_counts_as_one(int count, int limit, int stacks) => Assert.Equal(stacks, HeapRule.Stacks(count, limit));

    /// <summary>The cells the picture paints: 0.5 to each side of the middle, 7.5 behind it (LOADING in draw_stockyard.py).</summary>
    [Theory]
    [InlineData(8, 16, 0, "3,0 4,0")]
    [InlineData(16, 8, 1, "0,3 0,4")]
    [InlineData(8, 16, 2, "3,15 4,15")]
    [InlineData(16, 8, 3, "15,3 15,4")]
    public void The_loading_end_is_the_middle_of_the_edge_behind(int w, int h, int facing, string cells) =>
        Assert.Equal(cells, string.Join(" ", HeapRule.LoadingEnd(w, h, facing, 2).Select(cell => cell.x + "," + cell.z)));

    [Theory]
    [InlineData(8, 16, 0, "0,0 1,0 2,0 3,0 4,0 5,0 6,0 7,0")]
    [InlineData(16, 8, 1, "0,0 0,1 0,2 0,3 0,4 0,5 0,6 0,7")]
    [InlineData(8, 16, 2, "0,15 1,15 2,15 3,15 4,15 5,15 6,15 7,15")]
    [InlineData(16, 8, 3, "15,0 15,1 15,2 15,3 15,4 15,5 15,6 15,7")]
    public void A_loading_end_of_eight_is_the_whole_edge_behind(int w, int h, int facing, string cells) =>
        Assert.Equal(cells, string.Join(" ", HeapRule.LoadingEnd(w, h, facing, 8).Select(cell => cell.x + "," + cell.z)));

    [Fact]
    public void Coal_smoulders_after_forty_mild_days_with_two_warnings()
    {
        double warmed = 0;
        int days = 0, turns = 0, alert = 0;
        while (warmed < 0.9999)
        {
            warmed = HeapRule.Warm(warmed, 50, 10, 40, 20, 1);
            days++;
            if (turns == 0 && warmed >= HeapRule.TurnsAt - 1e-9) turns = days;
            if (alert == 0 && warmed >= HeapRule.AlertAt - 1e-9) alert = days;
        }
        Assert.Equal((40, 24, 32), (days, turns, alert));
        Assert.Equal(8, HeapRule.DaysToCatch(HeapRule.AlertAt, 40, 20), 6);
    }

    [Fact]
    public void Small_heaps_cool_fresh_coal_cools_and_cold_slows()
    {
        Assert.Equal(0.475, HeapRule.Warm(0.5, 9, 10, 40, 20, 1), 6);
        Assert.Equal(0, HeapRule.Warm(0, 9, 10, 40, 20, 1));
        Assert.Equal(0.3, HeapRule.WithFresh(0.6, 1000, 1000), 6);
        Assert.Equal(0.3, HeapRule.WithTaken(0.6, 1000, 500), 6);
        Assert.Equal(0, HeapRule.WithTaken(0.6, 0, 5));
        Assert.Equal(0.25, HeapRule.TemperatureFactor(-30), 6);
        Assert.Equal(1.75, HeapRule.TemperatureFactor(60), 6);
    }

    /// <summary>Turning must never be a chore (the "nothing to babysit" line of the shared rules).</summary>
    [Theory]
    [InlineData(20)]
    [InlineData(30)]
    public void A_full_yard_of_coal_takes_under_a_tenth_of_one_person(double celsius)
    {
        double daysBetween = HeapRule.TurnsAt * 40 / HeapRule.TemperatureFactor(celsius);
        Assert.True(HeapRule.TurningDays(100) / daysBetween < 0.1);
    }
}
