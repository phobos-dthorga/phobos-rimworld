using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The world writing to the colony (Radio 0.196.0).</summary>
public class WorldPostRuleTests
{
    [Fact]
    public void A_letter_every_so_many_days_is_a_small_chance_each_hour()
    {
        Assert.Equal(1.0 / 144.0, WorldPostRule.HourlyChance(6), 9);
        Assert.Equal(0, WorldPostRule.HourlyChance(0));
        Assert.Equal(1, WorldPostRule.HourlyChance(0.01));
    }

    [Fact]
    public void Friends_and_neighbours_write_most_and_the_unanswered_least()
    {
        double near = WorldPostRule.Weight(0, false, 0);
        Assert.Equal(1, near);
        Assert.Equal(near / 2, WorldPostRule.Weight(WorldPostRule.HalfTiles, false, 0), 9);
        Assert.Equal(near * WorldPostRule.KnownWeight, WorldPostRule.Weight(0, true, 0), 9);
        Assert.Equal(near / 3, WorldPostRule.Weight(0, false, 2), 9);
        // A friend thirty tiles away is still likelier than a stranger next door.
        Assert.True(WorldPostRule.Weight(WorldPostRule.HalfTiles, true, 0) > near);
    }

    [Fact]
    public void They_ask_for_more_each_time_in_round_figures()
    {
        Assert.Equal(180, WorldPostRule.NextPrice(120));
        Assert.Equal(270, WorldPostRule.NextPrice(180));
        Assert.Equal(10, WorldPostRule.Round(1));
        Assert.Equal(600, WorldPostRule.Returned(120, 5));
        for (int silver = 50; silver < 500; silver += 7) Assert.Equal(0, WorldPostRule.NextPrice(silver) % 10);
    }

    [Fact]
    public void Talk_and_advice_are_never_sure()
    {
        Assert.Equal(0.25, WorldPostRule.PeaceChance(0), 9);
        Assert.Equal(0.85, WorldPostRule.PeaceChance(20), 9);
        Assert.Equal(0, WorldPostRule.AdviceChance(0));
        Assert.Equal(0.4, WorldPostRule.AdviceChance(10), 9);
        Assert.Equal(0.7, WorldPostRule.AdviceChance(20), 9);
    }
}
