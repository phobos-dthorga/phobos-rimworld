using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class WaitRuleTests
{
    [Fact]
    public void HalfWaitedIsHalf() => Assert.Equal(0.5, WaitRule.Share(0, 625, 625), 6);

    [Fact]
    public void NothingWaitedIsNothing() => Assert.Equal(0, WaitRule.Share(0, 0, 1250), 6);

    [Fact]
    public void NothingLeftIsAll()
    {
        Assert.Equal(1, WaitRule.Share(0, 0, 0));
        Assert.Equal(1, WaitRule.Share(0.2, 10, -5));
    }

    [Fact]
    public void AWaitThatGrowsStandsStillUntilItCatchesUp()
    {
        double half = WaitRule.Share(0, 600, 600);
        Assert.Equal(half, WaitRule.Share(half, 610, 3000));
        Assert.True(WaitRule.Share(half, 2000, 1000) > half);
    }

    [Fact]
    public void AClockBeforeTheStartCountsAsNotWaited() => Assert.Equal(0, WaitRule.Share(0, -40, 100), 6);
}
