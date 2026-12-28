using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>How long a raid on foot is warned of (Framework 0.865.0; docs/development/raid-warnings.md, slice fa-s10).</summary>
public class RaidWarningRuleTests
{
    /// <summary>The game's own caravans on foot: about 18.2 tiles a day.</summary>
    const double Pace = 18.18 / 24.0;

    [Theory]
    [InlineData(6.0, 40, 5)]
    [InlineData(12.0, 40, 10)]
    [InlineData(12.0, 3, 3)]   // their town is nearer than that
    [InlineData(0.0, 40, 0)]
    [InlineData(6.0, 0, 0)]
    public void It_asks_no_farther_out_than_its_most(double most, int way, int window) => Assert.Equal(window, RaidWarningRule.Window(Pace, most, way));

    [Fact]
    public void An_even_sum_is_not_pushed_a_tile_on() => Assert.Equal(6, RaidWarningRule.Window(0.1, 60.0, 40));

    [Fact]
    public void The_farthest_place_heard_from_is_where_they_first_come_within_reach()
    {
        var asked = new List<int>();
        Assert.Equal(3, RaidWarningRule.FirstWithin(5, place => { asked.Add(place); return place <= 3; }));
        Assert.Equal(new[] { 5, 4, 3 }, asked);
        Assert.Equal(0, RaidWarningRule.FirstWithin(5, _ => false));
        Assert.Equal(0, RaidWarningRule.FirstWithin(0, _ => true));
    }

    [Fact]
    public void A_mast_beside_the_way_hears_them_long_before_home_could()
    {
        Assert.Equal(20, RaidWarningRule.FirstWithin(10, place => place >= 18, beyond: 20));
        Assert.Equal(0, RaidWarningRule.FirstWithin(10, _ => false, beyond: 20));
    }

    [Fact]
    public void The_warning_is_the_walk_up_to_the_sources_most_and_never_under_its_least()
    {
        Assert.Equal(4.0 / Pace, RaidWarningRule.Hours(4, Pace, 6.0), 6);
        Assert.Equal(6.0, RaidWarningRule.Hours(5, Pace, 6.0), 6);
        Assert.Equal(12.0, RaidWarningRule.Hours(20, Pace, 12.0), 6);
        Assert.Equal(2.0, RaidWarningRule.Hours(1, Pace, 6.0, least: 2.0), 6);
        Assert.Equal(0.0, RaidWarningRule.Hours(0, Pace, 6.0, least: 2.0), 6);
    }

    [Fact]
    public void A_radar_sees_until_the_way_leaves_its_reach()
    {
        Assert.Equal(0.7, RaidWarningRule.RadarTiles(0.7, 40, place => place, _ => false), 6);
        Assert.Equal(2.5, RaidWarningRule.RadarTiles(2.5, 40, place => place, _ => false), 6);
        Assert.Equal(3.0, RaidWarningRule.RadarTiles(9.0, 3, place => place, _ => false), 6);
        Assert.Equal(0.0, RaidWarningRule.RadarTiles(0.0, 40, place => place, _ => false), 6);
    }

    [Fact]
    public void High_ground_hides_the_way_behind_it() =>
        Assert.Equal(1.5, RaidWarningRule.RadarTiles(9.0, 40, place => place, place => place >= 2), 6);
}
