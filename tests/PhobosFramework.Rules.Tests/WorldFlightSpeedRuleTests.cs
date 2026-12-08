using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class WorldFlightSpeedRuleTests
{
    [Fact]
    public void OnePointOfSpeedIsAbout151KmhAtThirtyKilometresATile() => Assert.Equal(151.3, WorldFlightSpeedRule.KmhPerSpeed(), 1);

    [Fact]
    public void TheOspreysOldSpeedFlewAbout2650Kmh() => Assert.InRange(WorldFlightSpeedRule.KmhFor(17.5), 2600, 2700);

    [Fact]
    public void ItsRealCruiseIsAboutThreePoints() => Assert.Equal(2.95, WorldFlightSpeedRule.SpeedFor(446), 2);

    [Fact]
    public void SpeedAndKmhAreInverse() => Assert.Equal(830, WorldFlightSpeedRule.KmhFor(WorldFlightSpeedRule.SpeedFor(830)), 6);

    [Fact]
    public void ASlowerAircraftBurnsLessEachTickSoTheFuelForALegStays()
    {
        double factor = WorldFlightSpeedRule.FuelFactor(17.5, 2.95);
        // Fuel for a leg goes as the burn per tick over the speed: unchanged.
        Assert.Equal(1.0 / 17.5, factor / 2.95, 9);
    }

    [Fact]
    public void NoSpeedChangesNoFuel()
    {
        Assert.Equal(1, WorldFlightSpeedRule.FuelFactor(0, 3));
        Assert.Equal(1, WorldFlightSpeedRule.FuelFactor(3, 0));
    }

    [Fact]
    public void NoCruiseGivesNoSpeed() => Assert.Equal(0, WorldFlightSpeedRule.SpeedFor(0));
}
