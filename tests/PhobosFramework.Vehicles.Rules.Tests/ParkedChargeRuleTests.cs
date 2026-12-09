using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class ParkedChargeRuleTests
{
    [Fact]
    public void AParkedVehicleIdlesBelowTheStartLineUntilAboveTheStopLine()
    {
        // Framework 0.568.0: the route loops' lines, a quarter and a half.
        Assert.False(ParkedChargeRule.Runs(false, 0.6, false, 0.25, 0.5));
        Assert.False(ParkedChargeRule.Runs(false, 0.3, false, 0.25, 0.5));
        Assert.True(ParkedChargeRule.Runs(false, 0.2, false, 0.25, 0.5));
        Assert.True(ParkedChargeRule.Runs(true, 0.4, false, 0.25, 0.5));
        Assert.False(ParkedChargeRule.Runs(true, 0.55, false, 0.25, 0.5));
    }

    [Fact]
    public void ALoadHeldByTheReserveStartsItWhateverTheCharge()
    {
        // The reserve may hold the radios off above the start line (it reads the starting power): the engine runs until it lets them back.
        Assert.True(ParkedChargeRule.Runs(false, 0.4, true, 0.25, 0.5));
        Assert.True(ParkedChargeRule.Runs(true, 0.7, true, 0.25, 0.5));
    }

    [Fact]
    public void NoBatteryNeverIdlesForIt()
    {
        Assert.False(ParkedChargeRule.Runs(false, double.NaN, true, 0.25, 0.5));
    }
}
