using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Which of a faction's towns a raid set out from (Framework 0.476.0, LM1).</summary>
public class RaidHomeRuleTests
{
    [Fact]
    public void Bigger_and_nearer_towns_weigh_more()
    {
        Assert.True(RaidHomeRule.Weight(new RaidHomeChoice(1000, 10)) > RaidHomeRule.Weight(new RaidHomeChoice(100, 10)));
        Assert.True(RaidHomeRule.Weight(new RaidHomeChoice(100, 5)) > RaidHomeRule.Weight(new RaidHomeChoice(100, 50)));
    }

    [Fact]
    public void A_towns_share_is_its_weight_over_its_factions()
    {
        Assert.Equal(0.25, RaidHomeRule.Share(10, 40), 6);
        Assert.Equal(1.0, RaidHomeRule.Share(40, 40), 6);
        Assert.Equal(0.0, RaidHomeRule.Share(10, 0));
        Assert.Equal(0.0, RaidHomeRule.Share(0, 40));
    }

    [Fact]
    public void A_town_next_door_counts_as_one_tile_away()
    {
        Assert.Equal(RaidHomeRule.Weight(new RaidHomeChoice(200, 1)), RaidHomeRule.Weight(new RaidHomeChoice(200, 0)));
        Assert.Equal(200.0, RaidHomeRule.Weight(new RaidHomeChoice(200, 0.2)));
    }

    [Fact]
    public void A_town_on_another_layer_or_with_nobody_never_sends_one()
    {
        Assert.Equal(0.0, RaidHomeRule.Weight(new RaidHomeChoice(4000, double.PositiveInfinity)));
        Assert.Equal(0.0, RaidHomeRule.Weight(new RaidHomeChoice(4000, double.NaN)));
        Assert.Equal(0.0, RaidHomeRule.Weight(new RaidHomeChoice(0, 3)));
        var towns = new List<RaidHomeChoice> { new(4000, double.PositiveInfinity), new(150, 40) };
        for (int seed = 0; seed < 200; seed++) Assert.Equal(1, RaidHomeRule.Pick(seed, towns));
    }

    [Fact]
    public void No_town_that_can_send_one_gives_none()
    {
        Assert.Equal(-1, RaidHomeRule.Pick(7, new List<RaidHomeChoice>()));
        Assert.Equal(-1, RaidHomeRule.Pick(7, new List<RaidHomeChoice> { new(500, double.PositiveInfinity) }));
    }

    [Fact]
    public void The_same_seed_gives_the_same_town()
    {
        var towns = new List<RaidHomeChoice> { new(300, 4), new(3000, 30), new(130, 2) };
        for (int seed = 0; seed < 100; seed++) Assert.Equal(RaidHomeRule.Pick(seed, towns), RaidHomeRule.Pick(seed, towns));
    }

    [Fact]
    public void Towns_are_picked_about_as_often_as_they_weigh()
    {
        // A city of 3,000 at 30 tiles weighs 100; a village of 100 at 1 tile weighs 100; a town of 400 at 8 tiles weighs 50.
        var towns = new List<RaidHomeChoice> { new(3000, 30), new(100, 1), new(400, 8) };
        var picks = Enumerable.Range(0, 5000).Select(seed => RaidHomeRule.Pick(seed, towns)).ToList();
        Assert.InRange(picks.Count(static at => at == 0) / 5000.0, 0.36, 0.44);
        Assert.InRange(picks.Count(static at => at == 1) / 5000.0, 0.36, 0.44);
        Assert.InRange(picks.Count(static at => at == 2) / 5000.0, 0.16, 0.24);
    }
}
