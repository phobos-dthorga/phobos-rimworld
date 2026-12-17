using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class BallisticRuleTests
{
    [Fact]
    public void FlightTimesMatchTheRoundFigures()
    {
        // About 30 minutes for 10,000 km, under 15 for 3,000 (the record's fit, TB11).
        Assert.InRange(BallisticRule.FlightMinutes(10000), 29.5, 30.5);
        Assert.InRange(BallisticRule.FlightMinutes(3000), 13.0, 15.0);
        Assert.Equal(BallisticRule.BaseMinutes, BallisticRule.FlightMinutes(0), 9);
    }

    [Fact]
    public void TicksAreGameMinutes()
    {
        // A game hour is 2,500 ticks, so 30 minutes is 1,250.
        Assert.Equal(1250, BallisticRule.FlightTicks(10000));
        Assert.True(BallisticRule.FlightTicks(-5) >= 1);
    }

    [Fact]
    public void ItClimbsToAQuarterOfItsDistanceAndComesDown()
    {
        Assert.Equal(750, BallisticRule.HeightKm(3000, 0.5), 9);
        Assert.Equal(0, BallisticRule.HeightKm(3000, 0), 9);
        Assert.Equal(0, BallisticRule.HeightKm(3000, 1), 9);
        Assert.True(BallisticRule.HeightKm(3000, 0.25) < BallisticRule.HeightKm(3000, 0.5));
    }

    [Fact]
    public void ProgressRunsFromLaunchToArrival()
    {
        Assert.Equal(0, BallisticRule.Progress(100, 100, 200), 9);
        Assert.Equal(0.5, BallisticRule.Progress(150, 100, 200), 9);
        Assert.Equal(1, BallisticRule.Progress(300, 100, 200), 9);
        Assert.Equal(1, BallisticRule.Progress(100, 100, 100), 9);
    }

    [Fact]
    public void ReachExcludesItsOwnPlace()
    {
        Assert.True(BallisticRule.InReach(3000, 3000));
        Assert.False(BallisticRule.InReach(3001, 3000));
        Assert.False(BallisticRule.InReach(0, 3000));
    }
}

public class MissileDefenceRuleTests
{
    [Fact]
    public void ItEngagesWhatComesDownInReachInTime()
    {
        Assert.Equal(DefenceAnswer.Engage, MissileDefenceRule.Answer(0, 200, 300, 83, 1));
        Assert.Equal(DefenceAnswer.OutOfReach, MissileDefenceRule.Answer(250, 200, 300, 83, 1));
        Assert.Equal(DefenceAnswer.NoneReady, MissileDefenceRule.Answer(0, 200, 300, 83, 0));
        Assert.Equal(DefenceAnswer.TooLate, MissileDefenceRule.Answer(0, 200, 82, 83, 2));
        // Exactly the fly-out left is still in time.
        Assert.Equal(DefenceAnswer.Engage, MissileDefenceRule.Answer(0, 200, 83, 83, 1));
    }

    [Fact]
    public void ItSendsTwoWhereItHasThem()
    {
        Assert.Equal(2, MissileDefenceRule.Sent(5));
        Assert.Equal(1, MissileDefenceRule.Sent(1));
        Assert.Equal(0, MissileDefenceRule.Sent(0));
    }

    [Fact]
    public void TheyMeetBeforeItArrives()
    {
        Assert.Equal(183, MissileDefenceRule.Meets(100, 83, 1000));
        Assert.Equal(149, MissileDefenceRule.Meets(100, 83, 150));
    }
}
