using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class ThreatPolicyRuleTests
{
    [Fact]
    public void AClearWayAlwaysGoes()
    {
        Assert.True(ThreatPolicyRule.Goes(ThreatPolicy.Refuse, 0.01, 0.05));
        Assert.True(ThreatPolicyRule.Goes(ThreatPolicy.Accept, 0.0, 0.05));
        Assert.False(ThreatPolicyRule.SaysSo(0.01, 0.05));
    }

    [Fact]
    public void RefuseStaysAndAcceptGoesAndSaysSo()
    {
        Assert.False(ThreatPolicyRule.Goes(ThreatPolicy.Refuse, 0.05, 0.05));
        Assert.True(ThreatPolicyRule.Goes(ThreatPolicy.Accept, 0.9, 0.05));
        Assert.True(ThreatPolicyRule.SaysSo(0.9, 0.05));
    }

    [Fact]
    public void ARoundRefusesByDefault() => Assert.Equal(ThreatPolicy.Refuse, ThreatPolicyRule.RoundDefault);
}
