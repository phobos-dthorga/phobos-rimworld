using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class AirPlantRuleTests
{
    [Fact]
    public void AnElectrolyserTakesAboutAQuarterKilowattAPerson()
    {
        // 0.84 kg a day at 7 kWh a kg: 5.88 kWh a day, 245 W.
        Assert.Equal(245.0, AirPlantRule.ElectrolyserWatts(1), 6);
        Assert.Equal(0.945, AirPlantRule.ElectrolyserLitresPerDay(1), 6);
        Assert.Equal(1.1 * 1000 / 24.0, AirPlantRule.ScrubberWatts(1), 6);
    }

    [Fact]
    public void AirServesTheLesserOfItsTwoHalves() => Assert.Equal(4.0, new AirMade(6, 4).Served);

    [Fact]
    public void ALithiumHydroxideCanisterServesAboutEighteenPersonHoursAKilo() =>
        Assert.InRange(AirPlantRule.CanisterPersonHoursPerKg, 17.5, 17.8);

    [Fact]
    public void CandlesAndCanistersMakeUpTheShortfallOnlyAsNeeded()
    {
        // Six aboard, the machines serve four of oxygen and six of carbon dioxide: 2 people short of oxygen for 10 hours, 20 person-hours.
        AirSpell spell = AirPlantRule.Spell(6, new AirMade(4, 6), 10, candleKg: 10, canisterKg: 10);
        Assert.Equal(20.0 / AirPlantRule.CandlePersonHoursPerKg, spell.CandleKgBurnt, 6);
        Assert.Equal(0.0, spell.CanisterKgUsed, 6);
        Assert.Equal(0.0, spell.ShortPersonHours, 6);
    }

    [Fact]
    public void WhatNothingCoversIsShort()
    {
        AirSpell spell = AirPlantRule.Spell(6, new AirMade(0, 0), 10, candleKg: 1, canisterKg: 0);
        Assert.Equal(60.0 - AirPlantRule.CandlePersonHoursPerKg, spell.OxygenShortPersonHours, 6);
        Assert.Equal(60.0, spell.CarbonDioxideShortPersonHours, 6);
        Assert.Equal(60.0, spell.ShortPersonHours, 6);
    }

    [Fact]
    public void BadDayDaysAreTheStoresOverTheShortfall()
    {
        (double? candles, double? canisters) = AirPlantRule.BadDayDays(2, new AirMade(0, 2), candleKg: 13, canisterKg: 5);
        Assert.Equal(13 * 6.5 / 2 / 24.0, candles!.Value, 6);
        Assert.Null(canisters);
    }

    [Fact]
    public void WaterGoesToPeopleBeforeTheElectrolyser()
    {
        // A still of 60 litres a day, two people (50), an electrolyser splitting 20: half of it runs.
        Assert.Equal(0.5, AirPlantRule.ElectrolyserWaterShare(60, 2, 20), 6);
        Assert.Equal(0.0, AirPlantRule.ElectrolyserWaterShare(10, 2, 20), 6);
        Assert.Equal(1.0, AirPlantRule.ElectrolyserWaterShare(10, 2, 0), 6);
        Assert.Null(AirPlantRule.WaterDays(100, 60, 50));
        Assert.Equal(10.0, AirPlantRule.WaterDays(100, 40, 50));
    }

    [Fact]
    public void TanksMakeUpTheShortfallUntilTheyRunDry()
    {
        // The same short still, with 200 litres in the towers: the electrolyser runs in full, and the tanks last 200 / (70 - 10) days.
        Assert.Equal(1.0, AirPlantRule.ElectrolyserWaterShare(10, 2, 20, tankLitres: 200), 6);
        Assert.Equal(200.0 / 60.0, AirPlantRule.WaterDays(200, 10, 70)!.Value, 6);
        // Dry tanks change nothing.
        Assert.Equal(0.0, AirPlantRule.ElectrolyserWaterShare(10, 2, 20, tankLitres: 0), 6);
        // No still at all: the tanks alone, over everything used.
        Assert.Equal(4.0, AirPlantRule.WaterDays(200, 0, 50)!.Value, 6);
    }

    [Fact]
    public void StaleAirGrowsByTheShareShort()
    {
        Assert.Equal(0.15, AirPlantRule.StaleAirPerHour(4, 2, 0.3), 6);
        Assert.Equal(0.3, AirPlantRule.StaleAirPerHour(4, 9, 0.3), 6);
        Assert.Equal(0.0, AirPlantRule.StaleAirPerHour(0, 2, 0.3), 6);
    }

    [Fact]
    public void AStillTakesFifteenWattHoursALitre() => Assert.Equal(15.0 * 240 / 24.0, AirPlantRule.StillWatts(240), 6);
}
