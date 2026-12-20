using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class SettleUpRuleTests
{
    // ---- The settled and waiting list ----

    [Fact]
    public void ARoomSettlesItsFoodSpoilingAndItsPeoplesMindsAndSaysTheRestWaits()
    {
        List<SettleEntry> list = SettleUpRule.List(SettleLines.Room);
        Assert.Equal(13, list.Count);
        var settled = new[] { SettleLines.Spoil, SettleLines.Rest, SettleLines.Recreation, SettleLines.Outdoors, SettleLines.Memories };
        Assert.All(list.Where(e => settled.Contains(e.Line)), e => Assert.True(e.Settled));
        Assert.All(list.Where(e => !settled.Contains(e.Line)), e => Assert.False(e.Settled));
    }

    [Fact]
    public void APlaceSettlesEveryLineButAClosedRoomsOwnAndHoldingPeopleStillLeavesOnlyPlantsAndSpoiling()
    {
        // A place's people may go outside, and nothing at a place keeps memories back: those two lines are a closed room's (sub-pe-s3).
        Assert.All(SettleUpRule.List(SettleUpRule.ForPlace(true)), e => Assert.Equal(e.Line is not (SettleLines.Outdoors or SettleLines.Memories), e.Settled));
        SettleLines still = SettleUpRule.ForPlace(false);
        Assert.Equal(SettleLines.Spoil | SettleLines.PlantsGrow | SettleLines.Frost | SettleLines.FuelAndCharge, still);
    }

    [Fact]
    public void SomeThingsAlwaysWaitButFuelAndChargeNoLonger()
    {
        Assert.Contains(WaitingLine.Work, SettleUpRule.AlwaysWaiting);
        Assert.DoesNotContain("FuelAndCharge", SettleUpRule.AlwaysWaiting.Select(static w => w.ToString()));
    }

    // ---- Foraging (card settle-hunger-kills) ----

    [Fact]
    public void ForagingFeedsTheShortHoursAtTheLesserOfWhatIsGatheredAndWanted()
    {
        // Wanted 0.1 an hour, gathered 0.05: 10 hours short take 0.5, worth 5 hours fed in full.
        (StockDraw draw, double fed) = SettleUpRule.Forage(pool: 10, gatherPerHour: 0.05, wantPerHour: 0.1, hoursShort: 10);
        Assert.Equal(0.5, draw.Drawn, 6);
        Assert.Equal(5.0, fed, 6);
    }

    [Fact]
    public void ForagingStopsWhenTheLandIsBare()
    {
        (StockDraw draw, double fed) = SettleUpRule.Forage(pool: 0.3, gatherPerHour: 1, wantPerHour: 0.1, hoursShort: 10);
        Assert.Equal(0.3, draw.Drawn, 6);
        Assert.Equal(3.0, fed, 6);
    }

    [Fact]
    public void AForagersRateIsTheGamesWorkOverTheDay()
    {
        // Work speed 1, a third of the day: 2,500 ticks an hour times a third, at 0.001 nutrition a work point.
        Assert.Equal(2500.0 / 3.0 * 0.001, SettleUpRule.ForageNutritionPerHour(1.0, 0.001), 9);
        Assert.Equal(2 * 1.2 / 24.0, SettleUpRule.HuntNutritionPerHour(2, 1.2), 9);
    }

    [Fact]
    public void APlantsYieldHasNoDice()
    {
        Assert.Equal(10.0, SettleUpRule.PlantYield(10, 0.5, 1.0, 1.0, 1.0), 9);
        Assert.Equal(10.0 * 0.5 * 0.75, SettleUpRule.PlantYield(10, 0.5, 0.4, 0.5, 1.0), 9);
    }

    // ---- The hourly frame ----

    [Fact]
    public void ASpellIsReadAtTheMiddleOfEachHourWithItsLastPartHour()
    {
        List<(int tick, double weight)> hours = SettleUpRule.HourTicks(1000, 1000 + 2500 * 2 + 1250);
        Assert.Equal(3, hours.Count);
        Assert.Equal((1000 + 1250, 1.0), hours[0]);
        Assert.Equal(0.5, hours[2].weight, 6);
        Assert.Empty(SettleUpRule.HourTicks(500, 500));
        Assert.Empty(SettleUpRule.HourTicks(-1, 9000));
    }

    [Fact]
    public void AStoreDrawnDownRunsOutAtTheRightHour()
    {
        StockDraw draw = SettleUpRule.DrawDown(stock: 10, perHour: 2, hours: 8);
        Assert.Equal(10, draw.Drawn, 6);
        Assert.Equal(5, draw.HoursMet, 6);
        Assert.Equal(3, draw.HoursShort, 6);
        Assert.Equal(new StockDraw(0, 4, 0), SettleUpRule.DrawDown(0, 0, 4));
    }

    [Fact]
    public void AFillStopsAtItsCap()
    {
        Assert.Equal(0.5, SettleUpRule.Fill(0.25, 0.05, 5), 6);
        Assert.Equal(1.0, SettleUpRule.Fill(0.9, 0.05, 100), 6);
    }

    // ---- Eating ----

    [Fact]
    public void DaysOfFoodAreTheStoresOverWhatEveryoneEats()
    {
        var people = new[] { new Eater(0.8, 1.6, 0, 0), new Eater(0.5, 1.6, 0, 0) };
        double perHour = SettleUpRule.NutritionPerHour(people);
        Assert.Equal(3.2 / 24, perHour, 6);
        Assert.Equal(10.0, SettleUpRule.DaysOfFood(32, 3.2)!.Value, 6);
        Assert.Null(SettleUpRule.DaysOfFood(32, 0));
    }

    [Fact]
    public void SomeoneFedThroughoutComesOutAsTheyWent()
    {
        Ate ate = SettleUpRule.Settle(new Eater(0.7, 1.6, 0.2, 0.02), hoursFed: 48, hoursShort: 0, malnutritionCap: 0.99);
        Assert.Equal(0.7, ate.FoodLevel, 6);
        Assert.Equal(0.0, ate.Malnutrition, 6); // eased by the hours fed
        Assert.False(ate.WentHungry);
    }

    [Fact]
    public void WhenTheStoresRunOutTheyEmptyThenStarve()
    {
        // A full stomach of 0.8 at 1.6 a day lasts 12 hours, then 12 hours starving.
        Ate ate = SettleUpRule.Settle(new Eater(0.8, 1.6, 0, 0.02), hoursFed: 10, hoursShort: 24, malnutritionCap: 0.99);
        Assert.Equal(0.0, ate.FoodLevel, 6);
        Assert.Equal(12.0, ate.HoursStarving, 6);
        Assert.Equal(0.24, ate.Malnutrition, 6);
        Assert.True(ate.WentHungry);
    }

    [Fact]
    public void HungerNeverPassesItsCap()
    {
        Ate ate = SettleUpRule.Settle(new Eater(0, 1.6, 0.5, 0.02), hoursFed: 0, hoursShort: 24 * 60, malnutritionCap: 0.9);
        Assert.Equal(0.9, ate.Malnutrition, 6);
    }

    [Fact]
    public void HungerStopsADayShortOfDeathAtTheirOwnRate()
    {
        // The game's own: lethal at 1, its extreme stage from 0.8; 0.453 a day at the middle of the spread.
        double perHour = SettleUpRule.MalnutritionPerHour(1.0);
        Assert.Equal(1.0 - perHour * 24.0, SettleUpRule.MalnutritionCap(1.0, 0.8, perHour), 9);
        // A slow rate stops at the start of the extreme stage, where they could no longer walk to food.
        Assert.Equal(0.8, SettleUpRule.MalnutritionCap(1.0, 0.8, 0.001), 9);
        // A Def with no figures still stops a day short of 1.
        Assert.Equal(1.0 - 0.24, SettleUpRule.MalnutritionCap(0.0, 0.0, 0.01), 9);
    }

    [Fact]
    public void StoppedShortOfDeathTheyWakeHungryNotStarving()
    {
        double cap = SettleUpRule.MalnutritionCap(1.0, 0.8, 0.02);
        Ate ate = SettleUpRule.Settle(new Eater(0, 1.6, 0, 0.02), hoursFed: 0, hoursShort: 24 * 60, malnutritionCap: cap);
        Assert.Equal(cap, ate.Malnutrition, 6);
        Assert.Equal(1.6 / 24.0 * SettleUpRule.FoodLeftHoursAtCap, ate.FoodLevel, 6);
        Assert.True(ate.WentHungry);
        // Short of the cap, the stomach is left empty, as it truly was.
        Ate brief = SettleUpRule.Settle(new Eater(0, 1.6, 0, 0.02), hoursFed: 0, hoursShort: 5, malnutritionCap: cap);
        Assert.Equal(0.0, brief.FoodLevel, 6);
    }

    [Fact]
    public void AWildPlantNeverAgesPastItsLifespan()
    {
        Assert.Equal(300, SettleUpRule.WildPlantAge(100, 200, 1000, limitedLifespan: true));
        // A spell that would end its life leaves it at the age it had, so a meadow does not die off together.
        Assert.Equal(900, SettleUpRule.WildPlantAge(900, 200, 1000, limitedLifespan: true));
        Assert.Equal(1100, SettleUpRule.WildPlantAge(900, 200, 1000, limitedLifespan: false));
    }

    [Fact]
    public void TheMalnutritionRateIsTheGamesOwn() =>
        // 0.0011325 every 150 ticks: about 0.0189 an hour at the middle of its spread.
        Assert.Equal(0.0011325 * 2500 / 150, SettleUpRule.MalnutritionPerHour(1.0), 9);

    [Fact]
    public void FoodIsTakenInOrderInWholeUnits()
    {
        var stacks = new[] { new FoodStack(3, 0.9), new FoodStack(75, 0.05) };
        int[] taken = SettleUpRule.Take(stacks, 3.0);
        Assert.Equal(3, taken[0]);   // the three meals first (2.7)
        Assert.Equal(6, taken[1]);   // then 0.3 of raw food
        Assert.Equal(new[] { 0, 0 }, SettleUpRule.Take(stacks, 0));
        Assert.Equal(new[] { 3, 75 }, SettleUpRule.Take(stacks, 1000));
    }

    // ---- Healing ----

    [Fact]
    public void WoundsHealAtTheGamesRate()
    {
        Assert.Equal(8.0, SettleUpRule.NaturalHealPerDay(1, 1, 1), 6);
        Assert.Equal(4.0, SettleUpRule.NaturalHealPerDay(0.5, 1, 1), 6);
        Assert.Equal(4.0, SettleUpRule.TendedHealPerDay(0, 1, 1), 6);
        Assert.Equal(12.0, SettleUpRule.TendedHealPerDay(1, 1, 1), 6);
    }

    [Fact]
    public void HealingIsSharedEvenlyAndNoWoundHealsPastWhole()
    {
        double[] heal = SettleUpRule.Spread(10, new[] { 2.0, 8.0, 8.0 });
        Assert.Equal(2.0, heal[0], 6);
        Assert.Equal(4.0, heal[1], 6);
        Assert.Equal(4.0, heal[2], 6);
        Assert.Equal(new[] { 1.0, 3.0 }, SettleUpRule.Spread(99, new[] { 1.0, 3.0 }));
    }

    // ---- Gatherables ----

    [Fact]
    public void MilkFillsOverItsIntervalAndEggsWaitUnfertilised()
    {
        // A cow milked every day fills in 24 hours.
        Assert.Equal(1.0 / 24, SettleUpRule.GatherPerHour(1, 1), 9);
        Assert.Equal(0, SettleUpRule.GatherPerHour(0, 1));
        Assert.Equal(0.5, SettleUpRule.EggCap(0.5, fertilized: false));
        Assert.Equal(1.0, SettleUpRule.EggCap(0.5, fertilized: true));
    }

    // ---- Plants ----

    static readonly PlantGrowthFigures Rice = new(GrowDays: 3, MinGrowthTemperature: 0, MinOptimalTemperature: 6,
        MaxOptimalTemperature: 42, MaxGrowthTemperature: 58, MinGlow: 0.51, OptimalGlow: 1.0);

    [Theory]
    [InlineData(-5, 0.0)]
    [InlineData(3, 0.5)]
    [InlineData(20, 1.0)]
    [InlineData(50, 0.5)]
    [InlineData(60, 0.0)]
    public void TheTemperaturesShareIsTheGamesOwn(double temperature, double share) =>
        Assert.Equal(share, SettleUpRule.TemperatureFactor(Rice, temperature), 6);

    [Fact]
    public void PlantsRestAtNightAndGrowByTheLight()
    {
        Assert.False(SettleUpRule.PlantsGrowAt(0.1));
        Assert.True(SettleUpRule.PlantsGrowAt(0.5));
        Assert.False(SettleUpRule.PlantsGrowAt(0.9));
        Assert.Equal(0.0, SettleUpRule.LightFactor(Rice, 0.3), 6);
        Assert.Equal(1.0, SettleUpRule.LightFactor(Rice, 1.0), 6);
    }

    /// <summary>A day of hours at one temperature and full sun by day.</summary>
    static List<SpellHour> Days(int days, double temperature) =>
        Enumerable.Range(0, days * 24).Select(h => new SpellHour(temperature, 1.0, (h % 24 + 0.5) / 24.0)).ToList();

    [Fact]
    public void ACropGrowsByItsDaysOfGrowth()
    {
        // Plants grow 0.55 of each day; a crop of 3 growing days at full rate takes 3 / 0.55 days.
        double hours = SettleUpRule.GrowingHours(Rice, Days(1, 20));
        Assert.InRange(hours, 13.0, 14.0);   // 13.2 hours of the day are between a quarter and four fifths
        double grown = SettleUpRule.Grow(0.1, Rice, hours, cellFactor: 1.0);
        Assert.Equal(0.1 + hours / 72, grown, 6);
        Assert.Equal(1.0, SettleUpRule.Grow(0.1, Rice, SettleUpRule.GrowingHours(Rice, Days(20, 20)), 1.0), 6);
        Assert.Equal(0.1, SettleUpRule.Grow(0.1, Rice, SettleUpRule.GrowingHours(Rice, Days(10, -5)), 1.0), 6);
    }

    [Fact]
    public void FrostIsTheColdestHourAgainstThePlantsOwnThreshold()
    {
        var hours = new List<SpellHour> { new(5, 1, 0.5), new(-12, 0, 0.1), new(2, 1, 0.6) };
        Assert.Equal(-12.0, SettleUpRule.Coldest(hours));
        Assert.True(SettleUpRule.MetFrost(-12, -10));
        Assert.False(SettleUpRule.MetFrost(-12, -15));
        Assert.False(SettleUpRule.MetFrost(null, 0));
    }

    [Fact]
    public void FoodOutdoorsRotsByTheHoursTemperatures()
    {
        var hours = new List<SpellHour> { new(20, 1, 0.5), new(5, 0, 0.1), new(-3, 0, 0.1), new(25, 1, 0.5, Weight: 0.5) };
        Assert.Equal(1.0 + 0.5 + 0 + 0.5, SettleUpRule.RotHours(hours), 6);
    }
}
