using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>An enemy's claim at the colony (EB2, EB3): the listener's Social against the bar.</summary>
public class EnemyClaimRuleTests
{
    [Fact]
    public void TheBarRisesWithTheLiarsTechLevel()
    {
        Assert.Equal(6, IffRule.SeeThroughBar(BluffAgainst.Industrial, false, 0));
        Assert.Equal(10, IffRule.SeeThroughBar(BluffAgainst.Spacer, false, 0));
        Assert.Equal(14, IffRule.SeeThroughBar(BluffAgainst.Ultra, false, 0));
    }

    [Fact]
    public void AnExpectedFlightRaisesItAndEachRadarAidLowersIt()
    {
        Assert.Equal(10, IffRule.SeeThroughBar(BluffAgainst.Industrial, true, 0));
        Assert.Equal(4, IffRule.SeeThroughBar(BluffAgainst.Spacer, false, 3));
        Assert.Equal(6, IffRule.SeeThroughBar(BluffAgainst.Industrial, false, -2));
    }

    [Fact]
    public void AListenerAtTheBarSeesThroughIt()
    {
        Assert.True(IffRule.SeesThrough(6, BluffAgainst.Industrial, false, 0, false));
        Assert.False(IffRule.SeesThrough(5, BluffAgainst.Industrial, false, 0, false));
        Assert.True(IffRule.SeesThrough(8, BluffAgainst.Spacer, false, 1, false));
    }

    [Fact]
    public void NamedByTheRadarItIsAlwaysSeenThrough()
    {
        Assert.True(IffRule.SeesThrough(-1, BluffAgainst.Ultra, true, 0, true));
    }

    [Fact]
    public void NobodyWhoCannotTalkSeesThroughIt()
    {
        Assert.False(IffRule.SeesThrough(-1, BluffAgainst.Industrial, false, 9, false));
    }
}
