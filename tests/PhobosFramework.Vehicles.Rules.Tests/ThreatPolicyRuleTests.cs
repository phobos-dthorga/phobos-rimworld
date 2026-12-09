using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class ThreatPolicyRuleTests
{
    [Fact]
    public void AClearWayAlwaysGoes()
    {
        Assert.True(ThreatPolicyRule.Goes(0.005, 1, false, 0.01));
        Assert.False(ThreatPolicyRule.SaysSo(0.005, 0.01));
    }

    [Fact]
    public void ItGoesUpToTheRiskAllowedAndNoFurther()
    {
        Assert.True(ThreatPolicyRule.Goes(0.05, 5, false, 0.01));
        Assert.False(ThreatPolicyRule.Goes(0.06, 5, false, 0.01));
        Assert.True(ThreatPolicyRule.Goes(0.2, 25, false, 0.01));
        Assert.True(ThreatPolicyRule.SaysSo(0.05, 0.01));
    }

    [Fact]
    public void IgnoringAirDefencesAlwaysGoes() => Assert.True(ThreatPolicyRule.Goes(0.9, 1, true, 0.01));

    [Fact]
    public void ASaferWayRoundIsTakenWhenItsFuelAllows()
    {
        Assert.Equal(ThreatChoice.Round, ThreatPolicyRule.Choose(0.3, 0.02, true, 5, false, 0.01));
        // Even where straight across is within the risk: known fire is avoided where it can be.
        Assert.Equal(ThreatChoice.Round, ThreatPolicyRule.Choose(0.04, 0.0, true, 5, false, 0.01));
        Assert.Equal(ThreatChoice.Wait, ThreatPolicyRule.Choose(0.3, 0.02, false, 5, false, 0.01));
        Assert.Equal(ThreatChoice.Straight, ThreatPolicyRule.Choose(0.04, 0.0, false, 5, false, 0.01));
    }

    [Fact]
    public void AWayRoundStillTooRiskyIsNoWay()
    {
        Assert.Equal(ThreatChoice.Wait, ThreatPolicyRule.Choose(0.5, 0.2, true, 5, false, 0.01));
        Assert.Equal(ThreatChoice.Wait, ThreatPolicyRule.Choose(0.5, double.NaN, true, 5, false, 0.01));
        Assert.Equal(ThreatChoice.Straight, ThreatPolicyRule.Choose(0.5, 0.2, true, 5, true, 0.01));
    }
}
