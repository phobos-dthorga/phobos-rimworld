using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class StorageBatteryRuleTests
{
    // The vehicles' house battery figures (Systems_HouseBattery.xml, Systems_HouseBatteryLithium.xml; docs/development/house-battery.md),
    // which the chemistry Defs carry for the station battery: 100 Ah at 12 V, 1,200 watt-hours.
    const double WattHours = 1200;

    static BatteryChemistry LeadAcid() => new()
    {
        CutoffShare = 0.5, LowShare = 0.6, TaperFrom = 0.8, SelfDischargePerHour = 0.00007,
        Freezes = true, FrostByCelsius = new[] { (-40.0, 1.0), (-10.0, 0.0) }, FrostByCharge = new[] { (0.0, 1.0), (0.6, 0.0) },
        FrostThreshold = 0.05, CrackPerHour = 0.08,
        Wears = true, CycleWearPerCapacity = 0.0008, DepthMultiplier = new[] { (0.0, 6.0), (0.3, 3.0), (0.5, 1.5), (0.6, 1.0), (1.0, 1.0) },
        SulfationPerHour = 0.0003, SulfationByCharge = new[] { (0.0, 1.0), (0.5, 0.4), (0.55, 0.0) },
    };

    static BatteryChemistry Lithium() => new()
    {
        CutoffShare = 0.1, LowShare = 0.2, TaperFrom = 0.95, SelfDischargePerHour = 0.00004, ChargeStopCelsius = 0, ChargeFullCelsius = 2,
    };

    static BatteryStep Draw(double watts, double hours, double celsius = 20) => new(hours, watts, 0, 0, WattHours, celsius, true, true);

    [Fact]
    public void TheHfStationRunsAboutSevenAndAHalfHoursOnLeadAcidAndThirteenAndAHalfOnLithium()
    {
        // The design record's figures: the HF station's 80 W from full to the cut-off.
        Assert.Equal(7.5, StorageBatteryRule.HoursLeft(LeadAcid(), BatteryState.New, 80, WattHours), 6);
        Assert.Equal(13.5, StorageBatteryRule.HoursLeft(Lithium(), BatteryState.New, 80, WattHours), 6);
    }

    [Fact]
    public void ItStopsGivingPowerAtItsCutoff()
    {
        var chemistry = LeadAcid();
        var state = BatteryState.New;
        for (int i = 0; i < 100; i++) state = StorageBatteryRule.Step(state, Draw(80, 0.1), chemistry);
        Assert.False(StorageBatteryRule.Supplies(state, chemistry));
        double stopped = state.Charge;
        // Past the cut-off only its self-discharge moves it.
        state = StorageBatteryRule.Step(state, Draw(80, 10), chemistry);
        Assert.Equal(stopped - 0.00007 * 10, state.Charge, 9);
    }

    [Fact]
    public void LithiumTakesNoChargeBelowFreezingAndAllFromTwoDegrees()
    {
        var chemistry = Lithium();
        var half = new BatteryState(0.5, 1, 0);
        Assert.Equal(0, StorageBatteryRule.StoredWatts(chemistry, half, 120, -5));
        Assert.Equal(60, StorageBatteryRule.StoredWatts(chemistry, half, 120, 1), 9);
        Assert.Equal(120, StorageBatteryRule.StoredWatts(chemistry, half, 120, 2), 9);
        // Lead-acid charges in any cold.
        Assert.Equal(120, StorageBatteryRule.StoredWatts(LeadAcid(), half, 120, -30), 9);
    }

    [Fact]
    public void TheChargerEasesOffNearFull()
    {
        var chemistry = LeadAcid();
        Assert.Equal(120, StorageBatteryRule.StoredWatts(chemistry, new BatteryState(0.8, 1, 0), 120, 20), 9);
        Assert.Equal(60, StorageBatteryRule.StoredWatts(chemistry, new BatteryState(0.9, 1, 0), 120, 20), 9);
        Assert.Equal(0, StorageBatteryRule.StoredWatts(chemistry, BatteryState.New, 120, 20));
    }

    [Fact]
    public void ARunDownLeadAcidBatteryFreezesInDeepColdAndAFullOneDoesNot()
    {
        var chemistry = LeadAcid();
        Assert.True(StorageBatteryRule.Freezing(chemistry, -20, 0.2));
        Assert.False(StorageBatteryRule.Freezing(chemistry, -20, 0.9));
        Assert.False(StorageBatteryRule.Freezing(chemistry, 5, 0));
        Assert.False(StorageBatteryRule.Freezing(Lithium(), -40, 0));
        // About twelve and a half hours freezing cracks it.
        var state = new BatteryState(0.1, 1, 0);
        for (int i = 0; i < 125; i++) state = StorageBatteryRule.Step(state, new BatteryStep(0.1, 0, 0, 0, WattHours, -30, true, true), chemistry);
        Assert.True(state.Cracked);
        Assert.False(StorageBatteryRule.Supplies(state, chemistry));
    }

    [Fact]
    public void WithFreezingOffItNeverCracks()
    {
        var state = StorageBatteryRule.Step(new BatteryState(0.1, 1, 0), new BatteryStep(100, 0, 0, 0, WattHours, -40, true, false), LeadAcid());
        Assert.Equal(0, state.Crack);
    }

    [Fact]
    public void DeepDrainsAndSittingRunDownWearLeadAcidButNotLithium()
    {
        var shallow = StorageBatteryRule.Step(new BatteryState(0.9, 1, 0), Draw(120, 1), LeadAcid());
        var deep = StorageBatteryRule.Step(new BatteryState(0.3, 1, 0), new BatteryStep(1, 0, 0, 0, WattHours, 20, true, true), LeadAcid());
        Assert.True(shallow.Capacity < 1);
        Assert.Equal(1 - 0.0008 * 0.1, shallow.Capacity, 9);
        // Sitting at 30 %: sulfation alone, 0.0003 an hour at full strength below half.
        Assert.Equal(1 - 0.0003 * (1 - 0.6 * 0.3 / 0.5), deep.Capacity, 9);
        Assert.Equal(1, StorageBatteryRule.Step(new BatteryState(0.3, 1, 0), Draw(500, 1), Lithium()).Capacity);
        // With wear off, nothing.
        Assert.Equal(1, StorageBatteryRule.Step(new BatteryState(0.3, 1, 0), new BatteryStep(1, 0, 0, 0, WattHours, 20, false, true), LeadAcid()).Capacity);
    }

    [Fact]
    public void AWornBatteryEmptiesFaster()
    {
        var chemistry = LeadAcid();
        var whole = StorageBatteryRule.Step(BatteryState.New, new BatteryStep(1, 120, 0, 0, WattHours, 20, false, false), chemistry);
        var worn = StorageBatteryRule.Step(new BatteryState(1, 0.5, 0), new BatteryStep(1, 120, 0, 0, WattHours, 20, false, false), chemistry);
        Assert.Equal(1 - 0.1 - 0.00007, whole.Charge, 9);
        Assert.Equal(1 - 0.2 - 0.00007, worn.Charge, 9);
    }

    [Fact]
    public void TheSunChargesItWithNoGrid()
    {
        var state = StorageBatteryRule.Step(new BatteryState(0.5, 1, 0), new BatteryStep(1, 0, 0, 170, WattHours, 20, true, true), LeadAcid());
        Assert.Equal(0.5 + 170.0 / WattHours - 0.00007, state.Charge, 9);
    }

    [Theory]
    [InlineData(-50, 1)]
    [InlineData(-25, 0.5)]
    [InlineData(0, 0)]
    public void ACurveReadsInStraightLinesAndHoldsAtItsEnds(double x, double y) =>
        Assert.Equal(y, StorageBatteryRule.Curve(new[] { (-40.0, 1.0), (-10.0, 0.0) }, x), 9);
}
