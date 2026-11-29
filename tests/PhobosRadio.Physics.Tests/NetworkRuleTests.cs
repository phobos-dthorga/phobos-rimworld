using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class NetworkRuleTests
{
    [Theory]
    [InlineData(8, true)]
    [InlineData(20, true)]
    [InlineData(9, false)]
    [InlineData(0, false)]
    public void RollCallIsAtItsTwoHours(int hour, bool call) => Assert.Equal(call, NetworkRule.RollCallHour(hour, 8, 20));

    [Theory]
    [InlineData(true, true, true, false)]
    [InlineData(false, true, false, true)]
    [InlineData(false, false, true, true)]
    [InlineData(false, false, false, false)]
    public void NotHeardFromNeedsSomeoneToExpect(bool answered, bool radio, bool before, bool listed) =>
        Assert.Equal(listed, NetworkRule.NotHeardFrom(answered, radio, before));

    [Fact]
    public void CheckInMissedOnlyWhenDueAndNobodyOnWatch()
    {
        Assert.True(NetworkRule.CheckInMissed(due: true, onWatch: false));
        Assert.False(NetworkRule.CheckInMissed(due: true, onWatch: true));
        Assert.False(NetworkRule.CheckInMissed(due: false, onWatch: false));
    }

    [Theory]
    [InlineData(0, 0f)]
    [InlineData(1, 2f)]
    [InlineData(3, 4f)]
    [InlineData(10, 6f)]
    public void MoreNeighboursWarnEarlierUpToTheMost(int warners, float hours) =>
        Assert.Equal(hours, NetworkRule.AheadHours(warners, 2f, 1f, 6f), 3);

    [Fact]
    public void AMarginalNetIsHeardButNotMadeOut()
    {
        Assert.False(NetworkRule.Heard(LinkOutcome.NoContact));
        Assert.True(NetworkRule.Heard(LinkOutcome.Marginal));
        Assert.False(NetworkRule.MadeOut(LinkOutcome.Marginal));
        Assert.True(NetworkRule.MadeOut(LinkOutcome.Workable));
        Assert.True(NetworkRule.MadeOut(LinkOutcome.Clean));
    }

    [Theory]
    [InlineData(4, 60.0, true)]
    [InlineData(3, 200.0, false)]
    [InlineData(9, 59.0, false)]
    public void ALoadIsCalledForWhenEnoughLiesFarOut(int stacks, double fromDropOff, bool calls) =>
        Assert.Equal(calls, NetworkRule.CallsForLoad(stacks, 4, fromDropOff, 60.0));
}
