using Phobos.Framework.Computing;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class PartWearRuleTests
{
    [Fact]
    public void APartWearsByHoursRunAndTwiceAsFastWhenHot()
    {
        Assert.Equal(10, PartWearRule.Worn(0, 10, hot: false), 9);
        Assert.Equal(20, PartWearRule.Worn(0, 10, hot: true), 9);
        Assert.Equal(5, PartWearRule.Worn(5, -3, hot: true), 9);
    }

    [Fact]
    public void DisksFollowTheRoomAndChipsTheirOwnHeat()
    {
        // A hot desktop (parts at 87 °C in a 40 °C room): its chips wear fast, its disk at 50 °C does not.
        Assert.True(PartWearRule.RunsHot(PartRole.Processor, 40, 87.28, 85));
        Assert.False(PartWearRule.RunsHot(PartRole.Storage, 40, 87.28, 85));
        // A disk wears fast only past its 60 °C rating: a room above 50 °C.
        Assert.Equal(60, PartWearRule.DiskTemperature(50), 9);
        Assert.False(PartWearRule.RunsHot(PartRole.Storage, 50, 20, 85));
        Assert.True(PartWearRule.RunsHot(PartRole.Storage, 51, 20, 85));
    }

    [Fact]
    public void ItWarnsThenSlowsThenFails()
    {
        Assert.Equal(PartState.Sound, PartWearRule.State(799, 1000));
        Assert.Equal(PartState.Worn, PartWearRule.State(800, 1000));
        Assert.Equal(PartState.Slowing, PartWearRule.State(900, 1000));
        Assert.Equal(PartState.Failed, PartWearRule.State(1000, 1000));
        // No life given: it never wears out.
        Assert.Equal(PartState.Sound, PartWearRule.State(1e9, 0));
    }

    [Fact]
    public void EachStateGivesItsShare()
    {
        Assert.Equal(1, PartWearRule.Working(PartState.Sound), 9);
        Assert.Equal(1, PartWearRule.Working(PartState.Worn), 9);
        Assert.Equal(0.75, PartWearRule.Working(PartState.Slowing), 9);
        Assert.Equal(0, PartWearRule.Working(PartState.Failed), 9);
    }

    [Fact]
    public void TheHoursToTheNextStateFollowTheRate()
    {
        Assert.Equal(800, PartWearRule.HoursToNextState(0, 1000, hot: false), 9);
        Assert.Equal(400, PartWearRule.HoursToNextState(0, 1000, hot: true), 9);
        Assert.Equal(100, PartWearRule.HoursToNextState(800, 1000, hot: false), 9);
        Assert.Equal(100, PartWearRule.HoursToNextState(900, 1000, hot: false), 9);
        Assert.Equal(0, PartWearRule.HoursToNextState(1000, 1000, hot: false), 9);
        Assert.Equal(double.PositiveInfinity, PartWearRule.HoursToNextState(0, 0, hot: false));
    }
}
