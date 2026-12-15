using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class RoomSpoilRuleTests
{
    static ClosedSpell Spell(double hours, double powered, float closed, float outside, double drift = RoomSpoilRule.DefaultDriftHours) =>
        new(hours, powered, closed, outside, drift);

    [Theory]
    [InlineData(-5.0, 0.0)]
    [InlineData(0.0, 0.0)]
    [InlineData(5.0, 0.5)]
    [InlineData(10.0, 1.0)]
    [InlineData(30.0, 1.0)]
    public void TheRateIsTheGamesOwn(double temperature, double rate) => Assert.Equal(rate, RoomSpoilRule.RotRate(temperature), 6);

    [Fact]
    public void AFreezerWithPowerAllTheWayKeepsItsFood()
    {
        Assert.Equal(0, RoomSpoilRule.RotTicks(Spell(24 * 30, 24 * 30, -10f, 25f)));
    }

    [Fact]
    public void AWarmRoomSpoilsAtFullSpeedPowerOrNot()
    {
        Assert.Equal(48.0, RoomSpoilRule.FullSpeedHours(Spell(48, 48, 21f, 21f)), 6);
        Assert.Equal(48.0, RoomSpoilRule.FullSpeedHours(Spell(48, 0, 21f, 30f)), 6);
        Assert.Equal(48 * 2500, RoomSpoilRule.RotTicks(Spell(48, 0, 21f, 30f)));
    }

    [Fact]
    public void AFreezerThatLostPowerSpoilsOnceItHasWarmed()
    {
        // Powered for a day at -10 °C, then two days unpowered in 25 °C weather.
        double hours = RoomSpoilRule.FullSpeedHours(Spell(72, 24, -10f, 25f));
        Assert.InRange(hours, 30.0, 47.0); // less than the 48 unpowered hours: it took some hours to pass 0 °C and then 10 °C
        double sooner = RoomSpoilRule.FullSpeedHours(Spell(72, 0, -10f, 25f));
        Assert.True(sooner > hours, "losing power at once spoils more than losing it after a day");
    }

    [Fact]
    public void AFrozenRoomInFrozenWeatherKeepsItsFoodWithoutPower()
    {
        Assert.Equal(0, RoomSpoilRule.RotTicks(Spell(24 * 60, 0, -10f, -5f)));
    }

    [Fact]
    public void ASlowerDriftSpoilsLess()
    {
        double quick = RoomSpoilRule.FullSpeedHours(Spell(48, 0, -10f, 25f, 2));
        double slow = RoomSpoilRule.FullSpeedHours(Spell(48, 0, -10f, 25f, 24));
        Assert.True(slow < quick);
        Assert.Equal(48.0, RoomSpoilRule.FullSpeedHours(Spell(48, 0, -10f, 25f, 0)), 6); // no lag: at the outside temperature at once
    }

    [Fact]
    public void ADriftedRoomApproachesTheOutside()
    {
        Assert.Equal(-10.0, RoomSpoilRule.DriftedTemperature(-10, 25, 0, 8), 6);
        Assert.Equal(25 - 35 / System.Math.E, RoomSpoilRule.DriftedTemperature(-10, 25, 8, 8), 6);
        Assert.InRange(RoomSpoilRule.DriftedTemperature(-10, 25, 1000, 8), 24.999, 25.0);
    }

    [Fact]
    public void NeverMoreThanTheHoursClosedAndNothingFromNonsense()
    {
        Assert.True(RoomSpoilRule.FullSpeedHours(Spell(10, 50, 40f, 40f)) <= 10.0);
        Assert.Equal(0.0, RoomSpoilRule.FullSpeedHours(Spell(double.NaN, 0, 20f, 20f)));
        Assert.Equal(0.0, RoomSpoilRule.FullSpeedHours(Spell(-3, 0, 20f, 20f)));
        Assert.Equal(5.0, RoomSpoilRule.FullSpeedHours(Spell(5, double.PositiveInfinity, 20f, 20f)), 6);
    }

    [Fact]
    public void HoursClosedComeFromTheTwoTicks()
    {
        Assert.Equal(24.0, RoomSpoilRule.HoursClosed(60000, 120000), 6);
        Assert.Equal(0.0, RoomSpoilRule.HoursClosed(-1, 120000));
        Assert.Equal(0.0, RoomSpoilRule.HoursClosed(120000, 60000));
    }
}
