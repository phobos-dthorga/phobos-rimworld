using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A source that never rests beside a building's battery (Framework 0.440.0; docs/development/rtg.md).</summary>
public class SteadySourceRuleTests
{
    [Theory]
    [InlineData(60, 70, 0, 10)]     // a desk standing by: 10 W to spare for a battery
    [InlineData(80, 70, 10, 0)]     // an HF station standing by: 10 W short
    [InlineData(0, 70, 0, 70)]      // switched off: all of it charges
    [InlineData(80, 0, 80, 0)]      // no cell
    [InlineData(-5, 70, 0, 70)]     // a building never gives power back
    public void TheDrawIsCarriedFirstAndTheRestIsSpare(double draw, double source, double shortWatts, double spare)
    {
        (double s, double p) = SteadySourceRule.Split(draw, source);
        Assert.Equal(shortWatts, s, 9);
        Assert.Equal(spare, p, 9);
    }

    [Fact]
    public void ItCarriesABuildingAloneOnlyAtTheMostThatBuildingDraws()
    {
        Assert.True(SteadySourceRule.Carries(68.3, 70));    // a desk while it sends
        Assert.False(SteadySourceRule.Carries(80, 70));
        Assert.False(SteadySourceRule.Carries(0, 0));       // nothing fitted carries nothing
    }

    [Fact]
    public void ABatteryThatCutOutWaitsForATenthAboveItsLowWarning()
    {
        var chemistry = new BatteryChemistry { LowShare = 0.2 };
        Assert.Equal(0.3, SteadySourceRule.RestartShare(chemistry), 9);
        Assert.Equal(0.95, SteadySourceRule.RestartShare(new BatteryChemistry { LowShare = 0.9 }), 9);   // never more than it can be charged to
    }

    // Framework 0.795.0: the standby battery's cut-out on the shared stored-charge rule. Lead-acid's figures: cut-off a half, low 0.6, back from 0.7.
    static readonly BatteryChemistry LeadAcid = new() { CutoffShare = 0.5, LowShare = 0.6 };

    [Fact]
    public void AStandbyBatteryAboveItsCutOffGivesPower() =>
        Assert.Equal(0, SteadySourceRule.CutOutDepth(LeadAcid, new BatteryState(0.8, 1, 0), 0, charging: false));

    [Fact]
    public void AtItsCutOffExactlyItGivesNothing() =>
        Assert.Equal(1, SteadySourceRule.CutOutDepth(LeadAcid, new BatteryState(0.5, 1, 0), 0, charging: false));

    [Fact]
    public void CutOutItWaitsForItsRestartShareWhileCharging()
    {
        Assert.Equal(1, SteadySourceRule.CutOutDepth(LeadAcid, new BatteryState(0.65, 1, 0), 1, charging: true));
        Assert.Equal(0, SteadySourceRule.CutOutDepth(LeadAcid, new BatteryState(0.71, 1, 0), 1, charging: true));
    }

    [Fact]
    public void CutOutAndNotChargingItStaysOut() =>
        Assert.Equal(1, SteadySourceRule.CutOutDepth(LeadAcid, new BatteryState(0.9, 1, 0), 1, charging: false));

    [Fact]
    public void ACrackedBatteryIsOutHoweverFull() =>
        Assert.Equal(1, SteadySourceRule.CutOutDepth(LeadAcid, new BatteryState(1, 1, 1), 0, charging: true));
}
