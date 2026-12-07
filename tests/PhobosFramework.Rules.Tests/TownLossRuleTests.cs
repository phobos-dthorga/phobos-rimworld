using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>How a beaten raid weakens its home town, and how the town gets over it (Framework 0.477.0, LM3).</summary>
public class TownLossRuleTests
{
    [Fact]
    public void Losses_fade_evenly_to_none()
    {
        Assert.Equal(12.0, TownLossRule.Remaining(12, 0), 6);
        Assert.Equal(6.0, TownLossRule.Remaining(12, TownLossRule.RecoverDays / 2), 6);
        Assert.Equal(0.0, TownLossRule.Remaining(12, TownLossRule.RecoverDays));
        Assert.Equal(0.0, TownLossRule.Remaining(12, TownLossRule.RecoverDays * 3));
        Assert.Equal(0.0, TownLossRule.Remaining(0, 1));
    }

    [Fact]
    public void Those_who_come_home_are_taken_off_never_below_none()
    {
        Assert.Equal(11.0, TownLossRule.Returned(12, 0, 1), 6);
        Assert.Equal(5.0, TownLossRule.Returned(12, TownLossRule.RecoverDays / 2, 1), 6);
        Assert.Equal(0.0, TownLossRule.Returned(1, 0, 3), 6);
        Assert.Equal(12.0, TownLossRule.Returned(12, 0, -2), 6);
    }

    [Fact]
    public void New_losses_add_to_what_is_still_felt()
    {
        Assert.Equal(9.0, TownLossRule.Added(12, TownLossRule.RecoverDays / 2, 3), 6);
        Assert.Equal(3.0, TownLossRule.Added(12, TownLossRule.RecoverDays, 3), 6);
        Assert.Equal(12.0, TownLossRule.Added(12, 0, -4), 6);
    }

    [Fact]
    public void A_town_with_no_losses_keeps_every_defender()
    {
        Assert.Equal(1.0, TownLossRule.DefenderShare(0, 500));
        Assert.Equal(1.0, TownLossRule.DefenderShare(-3, 500));
    }

    [Fact]
    public void Losses_count_against_the_fighters_a_town_of_its_size_has()
    {
        // 100 people: 30 fighters. Six lost: a fifth fewer defenders.
        Assert.Equal(30, TownLossRule.Fighters(100));
        Assert.Equal(0.8, TownLossRule.DefenderShare(6, 100), 6);
        // The same six hurt a big town less.
        Assert.True(TownLossRule.DefenderShare(6, 1000) > TownLossRule.DefenderShare(6, 100));
    }

    [Fact]
    public void A_town_is_weakened_but_never_left_open()
    {
        Assert.Equal(TownLossRule.LeastDefenderShare, TownLossRule.DefenderShare(500, 100));
        Assert.Equal(TownLossRule.LeastFighters, TownLossRule.Fighters(0));
        Assert.Equal(TownLossRule.LeastDefenderShare, TownLossRule.DefenderShare(1000, 0));
    }

    [Fact]
    public void Days_to_full_strength_count_down_from_the_last_loss()
    {
        Assert.Equal(30, TownLossRule.DaysToFull(0));
        Assert.Equal(20, TownLossRule.DaysToFull(10));
        Assert.Equal(1, TownLossRule.DaysToFull(29.2));
        Assert.Equal(0, TownLossRule.DaysToFull(30));
    }

    [Fact]
    public void Raiders_count_only_for_a_few_days_after_they_came()
    {
        Assert.True(TownLossRule.StillCounts(0));
        Assert.True(TownLossRule.StillCounts(TownLossRule.WatchDays));
        Assert.False(TownLossRule.StillCounts(TownLossRule.WatchDays + 0.1));
        Assert.False(TownLossRule.StillCounts(-1));
    }
}
