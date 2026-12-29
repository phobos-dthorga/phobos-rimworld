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

    // PV9: his Viper Upgrade adds 1 to a flight speed of 10 and says "about 10% faster"; the Chinook's Block II adds 0.88 and says about 8%.
    [Theory]
    [InlineData(10, 274, 1, 10, 301.4)]
    [InlineData(10, 291, 0.88, 8.8, 316.6)]
    public void AnUpgradeAddsTheShareItsAuthorMeant(double authored, double cruiseKmh, double adds, double percent, double fliesKmh)
    {
        double real = WorldFlightSpeedRule.SpeedFor(cruiseKmh);
        double upgraded = WorldFlightSpeedRule.WithUpgrades(real + adds, adds, WorldFlightSpeedRule.Share(authored, real));
        Assert.Equal(percent, (upgraded / real - 1) * 100, 6);
        Assert.Equal(fliesKmh, WorldFlightSpeedRule.KmhFor(upgraded), 1);
    }

    [Fact]
    public void WithTheAuthorsOwnSpeedAnUpgradeStaysWhole() =>
        Assert.Equal(11, WorldFlightSpeedRule.WithUpgrades(11, 1, WorldFlightSpeedRule.Share(10, 10)), 9);

    [Fact]
    public void AnUpgradeThatSlowsTakesItsShareToo() =>
        Assert.Equal(2.7, WorldFlightSpeedRule.WithUpgrades(3 - 1, -1, WorldFlightSpeedRule.Share(10, 3)), 9);

    [Fact]
    public void NoCruiseGivesNoSpeed() => Assert.Equal(0, WorldFlightSpeedRule.SpeedFor(0));
}
