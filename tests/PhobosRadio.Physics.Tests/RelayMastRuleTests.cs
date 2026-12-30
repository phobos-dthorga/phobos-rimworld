using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class RelayMastRuleTests
{
    [Fact]
    public void AMastWearsOutOverAYear()
    {
        Assert.Equal(0.5, RelayMastRule.Worn(1, 30), 6);
        Assert.Equal(0, RelayMastRule.Worn(1, 90));
        Assert.True(RelayMastRule.Works(RelayMastRule.Worn(1, 50)));
        Assert.False(RelayMastRule.Works(RelayMastRule.Worn(1, 55)));
    }

    [Fact]
    public void RaidsAreLikelierNearerTheirLands()
    {
        Assert.Equal(1, RelayMastRule.RaidShare(0));
        Assert.Equal(1 / RelayMastRule.BesideOverEdge, RelayMastRule.RaidShare(RelayMastRule.RaidReachTiles), 6);
        Assert.True(RelayMastRule.RaidShare(3) > RelayMastRule.RaidShare(9));
        Assert.Equal(0, RelayMastRule.RaidShare(RelayMastRule.RaidReachTiles + 1));
        Assert.Equal(0, RelayMastRule.RaidShare(double.PositiveInfinity));
    }

    [Fact]
    public void ManyMastsAddUpButNeverPastTheMost()
    {
        Assert.Equal(0, RelayMastRule.RaidChance([]));
        Assert.Equal(0.5, RelayMastRule.RaidChance([0.25, 0.25]), 6);
        Assert.Equal(RelayMastRule.MostShare, RelayMastRule.RaidChance([1, 1, 1, 1]));
    }
}
