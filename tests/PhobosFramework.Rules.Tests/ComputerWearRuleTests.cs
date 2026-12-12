using Phobos.Framework.Computing;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class ComputerWearRuleTests
{
    [Fact]
    public void APartWearsByHoursRunAndTwiceAsFastWhenHot()
    {
        // A part of a thousand hours' life wears a hundredth in ten hours, a fiftieth when hot; nothing with no life or no hours.
        Assert.Equal(0.01, ComputerWearRule.WornShare(10, 1000, hot: false), 9);
        Assert.Equal(0.02, ComputerWearRule.WornShare(10, 1000, hot: true), 9);
        Assert.Equal(0, ComputerWearRule.WornShare(-3, 1000, hot: true), 9);
        Assert.Equal(0, ComputerWearRule.WornShare(10, 0, hot: false), 9);
    }

    [Fact]
    public void DisksFollowTheRoomAndChipsTheirOwnHeat()
    {
        // A hot desktop (parts at 87 °C in a 40 °C room): its chips wear fast, its disk at 50 °C does not.
        Assert.True(ComputerWearRule.RunsHot(PartRole.Processor, 40, 87.28, 85));
        Assert.False(ComputerWearRule.RunsHot(PartRole.Storage, 40, 87.28, 85));
        // A disk wears fast only past its 60 °C rating: a room above 50 °C.
        Assert.Equal(60, ComputerWearRule.DiskTemperature(50), 9);
        Assert.False(ComputerWearRule.RunsHot(PartRole.Storage, 50, 20, 85));
        Assert.True(ComputerWearRule.RunsHot(PartRole.Storage, 51, 20, 85));
    }
}
