using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A held raid on the road (Framework 0.861.0; FA30, FA31, FA39, slice fa-s5).</summary>
public class RaidColumnRuleTests
{
    [Theory]
    [InlineData(18.0, 0.125, 40, 2)]   // three hours' walk, 2.25 tiles: a part counts as one, and the last step is into the colony
    [InlineData(18.0, 0.125, 2, 2)]    // the town is nearer than that: it is only just setting out
    [InlineData(18.0, 0.01, 40, 1)]    // nearly here
    [InlineData(18.0, 0.0, 40, 1)]
    [InlineData(18.0, 1.0, 40, 17)]
    [InlineData(18.0, 1.0, 17, 17)]
    [InlineData(18.0, 5.0, 17, 17)]
    [InlineData(18.0, 0.125, 0, 0)]    // no way between them
    public void It_is_as_far_out_as_it_walks_in_the_time_left(double tilesPerDay, double days, int way, int steps) =>
        Assert.Equal(steps, RaidColumnRule.Steps(tilesPerDay, days, way));

    [Fact]
    public void A_raid_loses_the_share_of_its_strength_that_fell()
    {
        Assert.Equal(600.0, RaidColumnRule.PointsLeft(1000.0, 500.0, 300.0), 6);
        Assert.Equal(1000.0, RaidColumnRule.PointsLeft(1000.0, 500.0, 500.0), 6);
        Assert.Equal(0.0, RaidColumnRule.PointsLeft(1000.0, 500.0, 0.0), 6);
    }

    [Fact]
    public void A_raid_never_grows_on_the_road() => Assert.Equal(1000.0, RaidColumnRule.PointsLeft(1000.0, 500.0, 800.0), 6);

    [Fact]
    public void A_raid_nobody_met_is_whole() => Assert.Equal(1000.0, RaidColumnRule.PointsLeft(1000.0, 0.0, 0.0), 6);

    [Fact]
    public void Too_few_left_turn_back()
    {
        Assert.True(RaidColumnRule.TurnsBack(0.0, 0.0));
        Assert.True(RaidColumnRule.TurnsBack(40.0, 70.0));
        Assert.False(RaidColumnRule.TurnsBack(70.0, 70.0));
    }
}
