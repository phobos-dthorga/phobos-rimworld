using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class WorldFlightSpeedRuleTests
{
    // Vehicle Framework counts a leg in tiles: 0.001 tiles a tick for each point, 2,500 ticks an hour, 30 km a tile (Framework 0.679.0).
    [Fact]
    public void OnePointOfSpeedIs75KmhAtThirtyKilometresATile() => Assert.Equal(75, WorldFlightSpeedRule.KmhPerSpeed(), 9);

    [Fact]
    public void TheOspreysOldSpeedFlewAbout1310Kmh() => Assert.Equal(1312.5, WorldFlightSpeedRule.KmhFor(17.5), 6);

    [Fact]
    public void ItsRealCruiseIsAboutSixPoints() => Assert.Equal(5.95, WorldFlightSpeedRule.SpeedFor(446), 2);

    // The owner's C-17 flew at 5.49 points from the table in the 14 Dec 2026 save, about 412 km/h: half its 830 under the old figure.
    [Fact]
    public void TheGlobemastersCruiseIsAboutElevenPoints() => Assert.Equal(11.07, WorldFlightSpeedRule.SpeedFor(830), 2);

    [Fact]
    public void SpeedAndKmhAreInverse() => Assert.Equal(830, WorldFlightSpeedRule.KmhFor(WorldFlightSpeedRule.SpeedFor(830)), 6);

    [Fact]
    public void ASlowerAircraftBurnsLessEachTickSoTheFuelForALegStays()
    {
        double factor = WorldFlightSpeedRule.FuelFactor(17.5, 5.95);
        // Fuel for a leg goes as the burn per tick over the speed: unchanged.
        Assert.Equal(1.0 / 17.5, factor / 5.95, 9);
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
