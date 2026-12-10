using Xunit;
using Phobos.Framework.Space;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Slice 15 of the 6 Dec 2026 round (SPL10): the day a satellite's battery is worn.</summary>
public class SatelliteLifeRuleTests
{
    [Fact]
    public void ANewBatteryWearsInHalfOfItsLife()
    {
        // The rules' default: 1/240 a day, worn below a half: 120 days from new.
        Assert.Equal(120.0, SatelliteLifeRule.DaysUntilWorn(1.0, 0.5, 1.0 / 240.0), 6);
    }

    [Fact]
    public void AWornBatteryIsWornNow() => Assert.Equal(0.0, SatelliteLifeRule.DaysUntilWorn(0.4, 0.5, 1.0 / 240.0));

    [Fact]
    public void WithoutWearItNeverWears() => Assert.True(double.IsPositiveInfinity(SatelliteLifeRule.DaysUntilWorn(0.9, 0.5, 0.0)));
}
