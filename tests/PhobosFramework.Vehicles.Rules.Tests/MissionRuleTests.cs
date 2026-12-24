using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class MissionRuleTests
{
    static readonly MissionRule Rule = new(PerSecond: 0.5, CellsPerSecond: 10);

    [Fact]
    public void Home_on_this_map_is_the_way_there_and_the_reserve() => Assert.Equal(0.5 * (10 + 60), Rule.Home(100, 0), 6);

    [Fact]
    public void Home_across_the_world_adds_the_holding_margin() => Assert.Equal(0.5 * 70 + 200 * 1.15, Rule.Home(100, 200), 6);

    [Fact]
    public void Setting_out_needs_time_over_the_target_too() => Assert.Equal(Rule.Home(100, 200) + 30, Rule.Out(100, 200), 6);

    [Fact]
    public void One_that_set_out_with_just_enough_does_not_turn_back_at_once() => Assert.False(Rule.Bingo(Rule.Out(100, 200), 100, 200));

    [Fact]
    public void It_turns_for_home_at_the_figure()
    {
        double keep = Rule.Home(100, 200);
        Assert.True(Rule.Bingo(keep, 100, 200));
        Assert.False(Rule.Bingo(keep + 0.01, 100, 200));
    }

    [Fact]
    public void One_that_burns_nothing_never_must() => Assert.False(new MissionRule(0, 10).Bingo(0, 100, 0));
}
