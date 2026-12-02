using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class NearHelpRuleTests
{
    const float Far = 50f, Closer = 0.5f;

    [Fact]
    public void SomeoneCloseByNeverLeavesIt() => Assert.False(NearHelpRule.Leaves(50 * 50, 1, Far, Closer));

    /// <summary>The owner's save of 2 Dec 2026 (PG7): 168 cells to a patient with a doctor 4 cells from them.</summary>
    [Fact]
    public void AcrossTheMapLeavesItToTheDoctorBesideThem() => Assert.True(NearHelpRule.Leaves(168 * 168, 4 * 4, Far, Closer));

    [Theory]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void OnlyAClearlyNearerPersonCounts(int nearest, bool leaves) =>
        Assert.Equal(leaves, NearHelpRule.Leaves(100 * 100, nearest * nearest, Far, Closer));

    [Fact]
    public void TheUsualWaitStandsForSomeoneNotDying() => Assert.Equal(1250, NearHelpRule.Wait(1250, int.MaxValue, 0.1f));

    [Fact]
    public void SomeoneBleedingOutWaitsLess() => Assert.Equal(500, NearHelpRule.Wait(1250, 5000, 0.1f));

    [Fact]
    public void SomeoneAtDeathsDoorDoesNotWait() => Assert.Equal(0, NearHelpRule.Wait(1250, 0, 0.1f));

    [Fact]
    public void AfterTheWaitAnyoneMayGoAndTheyStayFreeTo()
    {
        var left = new LeftToNearer<int>();
        Assert.True(left.StillWaits(1, 1000, 1250, 7500));
        Assert.True(left.StillWaits(1, 2249, 1250, 7500));
        Assert.False(left.StillWaits(1, 2250, 1250, 7500));
        Assert.False(left.StillWaits(1, 6000, 1250, 7500));
    }

    /// <summary>A far helper asks only between jobs, which may be hours apart: the wait must run on, not start again at each asking.</summary>
    [Fact]
    public void AskingSeldomNeverLeavesSomeoneWaitingForEver()
    {
        var left = new LeftToNearer<int>();
        Assert.True(left.StillWaits(1, 0, 1250, 7500));
        Assert.False(left.StillWaits(1, 5000, 1250, 7500));
    }

    [Fact]
    public void ANewNeedLongAfterStartsANewWait()
    {
        var left = new LeftToNearer<int>();
        left.StillWaits(1, 0, 1250, 7500);
        Assert.True(left.StillWaits(1, 7501, 1250, 7500));
    }

    [Fact]
    public void TheNearerPersonIsCalledOncePerWait()
    {
        var left = new LeftToNearer<int>();
        Assert.False(left.CallOnce(1));
        left.StillWaits(1, 0, 1250, 7500);
        Assert.True(left.CallOnce(1));
        Assert.False(left.CallOnce(1));
    }

    [Fact]
    public void WhatIsNoLongerAskedAboutIsForgotten()
    {
        var left = new LeftToNearer<int>();
        left.StillWaits(1, 0, 1250, 7500);
        left.StillWaits(2, 7000, 1250, 7500);
        left.Prune(7501, 7500);
        Assert.Equal(1, left.Count);
    }
}
