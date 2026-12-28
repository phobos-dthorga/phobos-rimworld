using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The towns' notice boards (Radio 0.590.0, RW29 and RW30).</summary>
public class TownBoardRuleTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(12, 1)]
    [InlineData(12.5, 2)]
    [InlineData(60, 5)]
    public void Word_goes_from_town_to_town_with_whoever_travels(double tiles, int days) => Assert.Equal(days, TownBoardRule.WordDays(tiles));

    [Fact]
    public void A_place_nobody_can_reach_is_never_heard_of()
    {
        Assert.False(TownBoardRule.HasHeard(double.PositiveInfinity, 0, 1_000_000));
        Assert.Equal((true, 14 + 15), TownBoardRule.Believes(double.PositiveInfinity, 14, 15));
    }

    [Fact]
    public void A_far_town_hears_later_than_a_near_one()
    {
        Assert.False(TownBoardRule.HasHeard(60, day: 100, today: 104));
        Assert.True(TownBoardRule.HasHeard(60, day: 100, today: 105));
        Assert.True(TownBoardRule.HasHeard(5, day: 100, today: 101));
    }

    [Fact]
    public void Until_word_comes_a_town_believes_what_was_so_last_quadrum()
    {
        // Two towns, two days into a quadrum: the near one knows how it stands now, the far one still tells last quadrum's news, and says how old it is.
        Assert.Equal((false, 2), TownBoardRule.Believes(10, 2, 15));
        Assert.Equal((true, 17), TownBoardRule.Believes(60, 2, 15));
        Assert.Equal((false, 5), TownBoardRule.Believes(60, 5, 15));
    }

    [Fact]
    public void The_same_notice_is_always_worded_the_same()
    {
        Assert.Equal(TownBoardRule.Seed(41, 200, 7), TownBoardRule.Seed(41, 200, 7));
        Assert.All(Enumerable.Range(0, 2000), town => Assert.InRange(TownBoardRule.Seed(town, -town, town * 31), 0, int.MaxValue));
        // Towns with numbers next to each other do not say the same things.
        Assert.InRange(Enumerable.Range(1, 200).Select(town => TownBoardRule.Seed(town, 200, 7) % 8).Distinct().Count(), 8, 8);
    }

    [Fact]
    public void About_one_town_in_four_has_a_small_notice_up_and_changes_it_every_eight_days()
    {
        int up = Enumerable.Range(1, 2000).Count(town => TownBoardRule.SmallSince(town, 300) != null);
        Assert.InRange(up, 400, 600);
        foreach (int town in Enumerable.Range(1, 200))
            for (int today = 0; today < 60; today++)
                if (TownBoardRule.SmallSince(town, today) is { } since) Assert.InRange(today - since, 0, TownBoardRule.SmallDays - 1);
        // Not all of them on one day.
        Assert.True(Enumerable.Range(1, 2000).Select(town => TownBoardRule.SmallSince(town, 300)).Where(day => day != null).Distinct().Count() == TownBoardRule.SmallDays);
    }

    [Theory]
    [InlineData(343.7, 340)]
    [InlineData(1290, 1300)]
    [InlineData(8.46, 8.5)]
    [InlineData(0, 0)]
    [InlineData(-3, 0)]
    public void A_weight_is_put_as_a_person_would(double kilograms, double said) => Assert.Equal(said, TownBoardRule.Rounded(kilograms), 6);

    [Theory]
    [InlineData(0, 2)]
    [InlineData(4, 2)]
    [InlineData(5, 3)]
    [InlineData(20, 6)]
    [InlineData(200, 6)]
    public void A_better_editor_finds_room_for_more(int skill, int printed) => Assert.Equal(printed, TownBoardRule.Printed(skill));

    [Fact]
    public void An_issue_prints_one_of_each_section_before_two_of_any()
    {
        BoardWeighed[] board = { new(0, 2, 1, 5), new(1, 2, 0, 9), new(2, 0, 6, 3), new(3, 5, 4, 3), new(4, 5, 4, 2) };
        Assert.Equal(new[] { 2, 1, 4 }, TownBoardRule.Pick(board, 3));
        // With room to spare, the rest follow, the newest first and the nearer of two as new.
        Assert.Equal(new[] { 2, 1, 4, 0, 3 }, TownBoardRule.Pick(board, 6));
        Assert.Empty(TownBoardRule.Pick(board, 0));
        Assert.Empty(TownBoardRule.Pick(new BoardWeighed[0], 4));
    }
}
