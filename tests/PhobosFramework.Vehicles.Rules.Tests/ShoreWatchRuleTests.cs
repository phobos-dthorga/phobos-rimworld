using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>What a friendly coastal town asks to watch, fill and mend the boats left with it (working boats, WB17).</summary>
public class ShoreWatchRuleTests
{
    [Fact]
    public void AFullBoatPaysOnlyTheCharge() => Assert.Equal(ShoreWatchRule.SilverPerBoat, ShoreWatchRule.Fee(1, 0, 2.3));

    [Fact]
    public void FuelIsPaidAtItsValueAndRoundedUp() => Assert.Equal(30 + 49, ShoreWatchRule.Fee(1, 21, 2.3)); // 48.3 silver of fuel, rounded up

    [Fact]
    public void EachBoatPaysTheCharge() => Assert.Equal(60, ShoreWatchRule.Fee(2, 0, 2.3));

    [Fact]
    public void NothingIsNeverBelowNothing() => Assert.Equal(0, ShoreWatchRule.Fee(0, -5, 2.3));
}
