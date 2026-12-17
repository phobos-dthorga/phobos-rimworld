using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class StandingOrderRuleTests
{
    [Fact]
    public void RetaliateStrikesTheNamedPlace()
    {
        Assert.Equal(StandingAct.Strike, StandingOrderRule.Decide(StandingOrderKind.Retaliate, true, CaptainLeaning.Gentle, false));
        Assert.Equal(StandingAct.Hold, StandingOrderRule.Decide(StandingOrderKind.Retaliate, false, CaptainLeaning.Bloodthirsty, true));
    }

    [Fact]
    public void HoldFireAlwaysHolds()
    {
        Assert.Equal(StandingAct.Hold, StandingOrderRule.Decide(StandingOrderKind.HoldFire, true, CaptainLeaning.Bloodthirsty, true));
    }

    [Fact]
    public void AllyNeedsAnAllyInReach()
    {
        Assert.Equal(StandingAct.Ally, StandingOrderRule.Decide(StandingOrderKind.Ally, false, CaptainLeaning.Steady, true));
        Assert.Equal(StandingAct.Hold, StandingOrderRule.Decide(StandingOrderKind.Ally, false, CaptainLeaning.Steady, false));
    }

    [Theory]
    [InlineData(CaptainLeaning.Gentle, true, true, StandingAct.Hold)]
    [InlineData(CaptainLeaning.Bloodthirsty, true, true, StandingAct.Strike)]
    [InlineData(CaptainLeaning.Bloodthirsty, false, true, StandingAct.Ally)]
    [InlineData(CaptainLeaning.Steady, true, true, StandingAct.Ally)]
    [InlineData(CaptainLeaning.Steady, true, false, StandingAct.Hold)]
    public void TheCaptainsJudgementGoesByTheCaptain(CaptainLeaning captain, bool named, bool ally, StandingAct expected)
    {
        Assert.Equal(expected, StandingOrderRule.Decide(StandingOrderKind.Judgement, named, captain, ally));
    }

    [Fact]
    public void GentleWinsOverBloodthirsty()
    {
        Assert.Equal(CaptainLeaning.Gentle, StandingOrderRule.Leaning(kind: true, moodLow: false, bloodthirsty: true));
        Assert.Equal(CaptainLeaning.Gentle, StandingOrderRule.Leaning(kind: false, moodLow: true, bloodthirsty: true));
        Assert.Equal(CaptainLeaning.Bloodthirsty, StandingOrderRule.Leaning(kind: false, moodLow: false, bloodthirsty: true));
        Assert.Equal(CaptainLeaning.Steady, StandingOrderRule.Leaning(false, false, false));
    }
}
