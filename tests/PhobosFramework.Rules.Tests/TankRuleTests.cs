using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class TankRuleTests
{
    [Fact]
    public void AShellAtTheFloorStillTakesALoad()
    {
        Assert.True(TankRule.TakesLoad(0.25f, 0.25f));
        Assert.False(TankRule.TakesLoad(0.24f, 0.25f));
    }

    [Fact]
    public void BeingSetUpHoldsTheVehicleOnlyWhileThereIsATank()
    {
        Assert.True(TankRule.HoldsVehicle(setUp: true, tankFitted: true));
        Assert.False(TankRule.HoldsVehicle(setUp: true, tankFitted: false));
        Assert.False(TankRule.HoldsVehicle(setUp: false, tankFitted: true));
    }

    [Fact]
    public void WholeItemsAreCountedDown() => Assert.Equal(2, TankRule.WholeItems(70f, 30f, 500f));

    [Fact]
    public void ASmallStepStillMovesOneItemWhenOneFits() => Assert.Equal(1, TankRule.WholeItems(12f, 30f, 30f));

    [Fact]
    public void ASmallStepMovesNothingWhenNoItemFits() => Assert.Equal(0, TankRule.WholeItems(12f, 30f, 29f));

    [Theory]
    [InlineData(0f, 30f, 500f)]
    [InlineData(-5f, 30f, 500f)]
    [InlineData(12f, 0f, 500f)]
    public void NothingToMoveMovesNothing(float most, float unitsPerItem, float limit) =>
        Assert.Equal(0, TankRule.WholeItems(most, unitsPerItem, limit));

    [Theory]
    [InlineData(3300f, 1f, 3300)]
    [InlineData(74.9996f, 1f, 75)]
    [InlineData(74.6f, 1f, 74)]
    [InlineData(89f, 30f, 2)]
    [InlineData(0.6f, 1f, 0)]
    [InlineData(0f, 1f, 0)]
    [InlineData(-3f, 1f, 0)]
    [InlineData(50f, 0f, 0)]
    [InlineData(float.NaN, 1f, 0)]
    public void ALoadSetDownMakesWholeItemsCountedDown(float units, float unitsPerItem, int items) =>
        Assert.Equal(items, TankRule.ItemsSetDown(units, unitsPerItem));

    [Fact]
    public void AStoreOfWholePacksIsThirtyUnitsAPack() => Assert.Equal(300f, TankRule.UnitsInStore(10f, 1f, 30f), 3);

    [Fact]
    public void AStoreOnAGenerousDifficultyHoldsFewerItemsThanItsGauge() => Assert.Equal(5f, TankRule.UnitsInStore(10f, 2f, 1f), 3);

    [Theory]
    [InlineData(-4f, 1f, 30f)]
    [InlineData(10f, 0f, 30f)]
    [InlineData(10f, 1f, 0f)]
    public void ABrokenStoreFigureHoldsNothing(float fuel, float multiplier, float unitsPerItem) =>
        Assert.Equal(0f, TankRule.UnitsInStore(fuel, multiplier, unitsPerItem));

    [Theory]
    [InlineData(45f, 1f, 30f)]
    [InlineData(7f, 2f, 1f)]
    [InlineData(12.5f, 0.5f, 30f)]
    public void TakingUnitsFromAStoreAndCountingThemBackAgree(float units, float multiplier, float unitsPerItem) =>
        Assert.Equal(units, TankRule.UnitsInStore(TankRule.StoreFuelForUnits(units, multiplier, unitsPerItem), multiplier, unitsPerItem), 3);

    [Fact]
    public void ContentsAreAlmostThereAfterTheStatedTime() =>
        Assert.InRange(TankRule.NextTemperature(20f, 0f, 6f, 6f), 0f, 1.1f);

    [Fact]
    public void AnInsulatedTankChangesMoreSlowly() =>
        Assert.True(TankRule.NextTemperature(20f, -10f, 1f, 24f) > TankRule.NextTemperature(20f, -10f, 1f, 6f));

    [Fact]
    public void TemperatureNeverOvershootsTheOutsideAir() =>
        Assert.InRange(TankRule.NextTemperature(20f, 0f, 500f, 6f), 0f, 0.001f);

    [Theory]
    [InlineData(10f, 1f)]
    [InlineData(-8f, 1f)]
    [InlineData(-20f, 0.15f)]
    [InlineData(-40f, 0.15f)]
    public void FuelThickensDownToItsFloorAndNeverStops(float temperature, float expected) =>
        Assert.Equal(expected, TankRule.PumpFactor(temperature, -8f, -20f, 0.15f), 3);

    [Fact]
    public void HalfwayDownTheCurveIsHalfwayToTheFloor() =>
        Assert.Equal(0.575f, TankRule.PumpFactor(-14f, -8f, -20f, 0.15f), 3);

    [Fact]
    public void ContentsWithNoCurvePumpFreely() => Assert.Equal(1f, TankRule.PumpFactor(-50f, float.NaN, float.NaN, 0.15f));

    [Theory]
    [InlineData(-0.1f, true)]
    [InlineData(0f, false)]
    [InlineData(5f, false)]
    public void WaterFreezesBelowZero(float temperature, bool frozen) => Assert.Equal(frozen, TankRule.Frozen(temperature, 0f));

    [Fact]
    public void WhatHasNoFreezingPointNeverFreezes() => Assert.False(TankRule.Frozen(-100f, float.NaN));

    [Fact]
    public void TheSpoilClockPausesAtFreezing() => Assert.Equal(5f, TankRule.NextSpoilHours(5f, 0f, 1f, 1f));

    [Fact]
    public void TheSpoilClockRunsAtItsRate() => Assert.Equal(5.5f, TankRule.NextSpoilHours(5f, 10f, 1f, 0.5f));

    [Fact]
    public void ThreeQuartersOfADayIsEighteenHours()
    {
        Assert.False(TankRule.Spoiled(17.9f, 0.75f));
        Assert.True(TankRule.Spoiled(18f, 0.75f));
    }

    [Fact]
    public void WhatDoesNotSpoilNeverDoes() => Assert.False(TankRule.Spoiled(100000f, 0f));

    [Theory]
    [InlineData(600f, 0.1f, 1f, 1000f, 1000f, 60f)]
    [InlineData(600f, 0.1f, 0.15f, 1000f, 1000f, 9f)]
    [InlineData(600f, 0.1f, 1f, 20f, 1000f, 20f)]
    [InlineData(600f, 0.1f, 1f, 1000f, 5f, 5f)]
    [InlineData(600f, 0.1f, 1f, 0f, 1000f, 0f)]
    public void APumpMovesNoMoreThanThereIsOrThereIsRoomFor(float rate, float hours, float factor, float available, float space, float expected) =>
        Assert.Equal(expected, TankRule.Moved(rate, hours, factor, available, space), 3);

    [Fact]
    public void ASoundShellDoesNotLeak() => Assert.Equal(0f, TankRule.Leaked(3000f, 1f, 0.1f, 1f, 3000f));

    [Fact]
    public void AHoledShellLeaksInProportion() => Assert.Equal(150f, TankRule.Leaked(3000f, 0.5f, 0.1f, 1f, 3000f), 3);

    [Fact]
    public void ALeakCannotTakeMoreThanIsThere() => Assert.Equal(10f, TankRule.Leaked(3000f, 0f, 0.1f, 1f, 10f), 3);

    [Fact]
    public void AFullFixedTanksWorthOfFuelGivesItsOwnRadius() => Assert.Equal(12f, TankRule.ExplosionRadius(4500f, 4500f, 12f), 3);

    [Fact]
    public void AnEighthOfTheLoadGivesHalfTheRadius() => Assert.Equal(6f, TankRule.ExplosionRadius(562.5f, 4500f, 12f), 3);

    [Fact]
    public void AnEmptyTankDoesNotExplode() => Assert.Equal(0f, TankRule.ExplosionRadius(0f, 4500f, 12f));

    [Theory]
    [InlineData(3000f, 1, 3000f)]
    [InlineData(3000f, 2, 1500f)]
    [InlineData(3000f, 3, 1000f)]
    [InlineData(3000f, 0, 3000f)]
    public void CompartmentsDivideTheTankEqually(float capacity, int compartments, float expected) =>
        Assert.Equal(expected, TankRule.CompartmentCapacity(capacity, compartments), 3);

    [Theory]
    [InlineData(3300f, 3.3f, 1000f)]
    [InlineData(3300f, 1f, 3300f)]
    [InlineData(3300f, 0f, 3300f)]
    public void ALoadThatTakesMoreRoomFitsFewerUnits(float room, float roomPerUnit, float expected) =>
        Assert.Equal(expected, TankRule.UnitsInRoom(room, roomPerUnit), 2);

    [Theory]
    [InlineData(1000f, 3.3f, 3300f)]
    [InlineData(104f, 25f, 2600f)]
    [InlineData(50f, -1f, 50f)]
    public void UnitsFillTheirShareOfTheTank(float units, float roomPerUnit, float expected) =>
        Assert.Equal(expected, TankRule.RoomOfUnits(units, roomPerUnit), 2);

    [Theory]
    [InlineData(3120f, 30f, 104f)]
    [InlineData(250f, 25f, 10f)]
    [InlineData(800f, 1f, 800f)]
    [InlineData(800f, 0f, 800f)]
    public void AnOldSaveIsCountedInTodaysUnits(float saved, float savedUnitsPerUnit, float expected) =>
        Assert.Equal(expected, TankRule.FromSavedUnits(saved, savedUnitsPerUnit), 3);

    [Fact]
    public void AStrongerLoadHasALargerBlast() => Assert.Equal(16.8f, TankRule.ExplosionRadius(4500f, 4500f, 12f, 1.4f), 3);

    [Fact]
    public void TheBlastNeverPassesItsCap() => Assert.Equal(15f, TankRule.ExplosionRadius(4500f, 4500f, 12f, 1.4f, 15f), 3);

    [Theory]
    [InlineData(false, false, false, true)]
    [InlineData(true, false, true, false)]
    [InlineData(true, true, false, false)]
    [InlineData(true, true, true, true)]
    public void ATrailerPushesOnlyWithAPoweredPump(bool needsPower, bool fitted, bool powered, bool expected) =>
        Assert.Equal(expected, TankRule.Pushes(needsPower, fitted, powered));

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void EitherPumpMovesALoadBetweenTanks(bool giver, bool taker, bool expected) => Assert.Equal(expected, TankRule.Transfers(giver, taker));

    [Fact]
    public void ADrainLetsGoItsRate() => Assert.Equal(75f, TankRule.Drained(1000f, 300f, 0.25f), 3);

    [Fact]
    public void ADrainNeverLetsGoMoreThanIsHeld() => Assert.Equal(20f, TankRule.Drained(20f, 300f, 0.25f), 3);
}
