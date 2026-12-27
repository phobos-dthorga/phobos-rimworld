using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The load screen's answers (StoresFlightRule, Framework 0.929.0), against docs/development/vehicle-f35b-stores.md, "Cases for the rules' tests".</summary>
public class StoresFlightRuleTests
{
    // The F-35B: 14,700 kg and 150 of pilot and kit; 18,349 kg held by thrust on a 15 °C day; 27,200 kg the most; a short roll of 6 to 24 cells.
    const double Dry = 14850, Hover = 18349, Most = 27200;

    static readonly StoresCraft Jet = new(Dry, 6078, 0, 1.15, 6125, new TakeoffCraft(true, true, Hover / Most, Most, 6, 24, 40, double.NaN), PrefersRoll: true, LandsRolling: true, Dumps: true,
        KeepKg: 150);

    static StoresAir Air(double hoverHere = Hover, double? hoverHome = null) =>
        new(kg => hoverHere / kg, kg => (hoverHome ?? hoverHere) / kg, false, false, false, true);

    [Theory]
    [InlineData(0, 0, 0, 0, 6125, 600, 20975, 13, HomeLanding.StraightDown, HomeLanding.StraightDown)]
    [InlineData(1240, 0, 920, 0, 6125, 600, 22215, 16, HomeLanding.StraightDown, HomeLanding.StraightDown)]
    [InlineData(1240, 0, 920, 0, 6125, 90, 22215, 16, HomeLanding.OnceLighter, HomeLanding.OnceLighter)]
    [InlineData(1240, 0, 920, 0, 2210, 300, 18300, 0, HomeLanding.StraightDown, HomeLanding.StraightDown)]
    [InlineData(580, 0.06, 460, 0.03, 6125, 600, 21555, 14, HomeLanding.StraightDown, HomeLanding.StraightDown)]
    [InlineData(480, 0.12, 0, 0.12, 6125, 600, 21455, 14, HomeLanding.StraightDown, HomeLanding.StraightDown)]
    [InlineData(1860, 0.24, 1380, 0.12, 6125, 600, 22835, 17, HomeLanding.StraightDown, HomeLanding.StraightDown)]
    [InlineData(3690, 0.32, 2300, 0.20, 6125, 450, 24665, 20, HomeLanding.OnceLighter, HomeLanding.Rolling)]
    [InlineData(6010, 0.36, 4620, 0.20, 6125, 450, 26985, 24, HomeLanding.StraightDown, HomeLanding.Rolling)]
    public void EveryCaseOfTheRecordsTable(double stores, double loss, double released, double lossBack, double fuel, double km, double leaves, int cells, HomeLanding used, HomeLanding kept)
    {
        StoresAnswer answer = StoresFlightRule.Of(Jet, Air(), fuel, km, new StoresSum(stores, 0, loss), new StoresSum(stores - released, 0, lossBack));
        Assert.Equal(leaves, answer.LeavesKg, 6);
        Assert.True(answer.TakeOff.Can);
        Assert.Equal(cells, answer.TakeOff.Cells);
        Assert.Equal((used, kept), (answer.Released.How, answer.Kept.How));
        Assert.Equal(released > 0, answer.Leaves);
        Assert.True(answer.Gets);
        Assert.Equal(WorldRangeRule.HomeKg(leaves, km, 6078, loss, released, lossBack), answer.Released.Kg, 6);
        Assert.Equal(WorldRangeRule.LeastFuel(Dry + stores, km, 6078, loss, 1.15, 6125), answer.LeastFuelKg);
    }

    [Fact]
    public void TheHeatAtHomeDecidesTheLandingAndTheHeatHereTheTakeOff()
    {
        StoresAnswer cool = StoresFlightRule.Of(Jet, Air(), 2210, 300, new StoresSum(1240, 0, 0), new StoresSum(320, 0, 0));
        // At 40 °C she can hold about 15,100 kg.
        StoresAnswer hotHome = StoresFlightRule.Of(Jet, Air(Hover, 15100), 2210, 300, new StoresSum(1240, 0, 0), new StoresSum(320, 0, 0));
        Assert.Equal(TakeoffWay.StraightUp, cool.TakeOff.Way);
        Assert.Equal(TakeoffWay.StraightUp, hotHome.TakeOff.Way);
        Assert.Equal(HomeLanding.StraightDown, cool.Kept.How);
        Assert.NotEqual(HomeLanding.StraightDown, hotHome.Kept.How);
        Assert.InRange(cool.Kept.SpareKg, 1760, 1780);
        Assert.InRange(hotHome.Kept.SpareKg, -1490, -1470);
    }

    [Fact]
    public void TooHeavyToLeaveSaysByHowMuch()
    {
        StoresAnswer answer = StoresFlightRule.Of(Jet, Air(), 6125, 100, new StoresSum(7000, 0, 0.36), default);
        Assert.Equal(TakeoffBar.OverMost, answer.TakeOff.Bar);
        Assert.Equal(775, answer.TakeOff.ShedKg, 6);
    }

    /// <summary>One whose burn does not follow its weight: a plain amount a kilometre, and what hangs outside adds to it.</summary>
    [Fact]
    public void AnAircraftWithNoRangeConstantBurnsAPlainAmount()
    {
        var plane = new StoresCraft(10000, 0, 2, 1.15, 2000, new TakeoffCraft(false, false, double.NaN, 0, 10, 0, 30, double.NaN), false, LandsRolling: true, Dumps: false, KeepKg: 50);
        StoresAnswer answer = StoresFlightRule.Of(plane, new StoresAir(_ => double.NaN, _ => double.NaN, false, false, false, false), 1150, 100, new StoresSum(500, 0.1, 0.25), new StoresSum(0, 0, 0));
        Assert.Equal(200, answer.ReachKm, 6);
        Assert.Equal(TakeoffWay.RunwayRoll, answer.TakeOff.Way);
        Assert.Equal(HomeLanding.Rolling, answer.Released.How);
        Assert.Equal(11650 - 250 - 500 - 200, answer.Released.Kg, 6);
        Assert.Equal(575, answer.LeastFuelKg, 6);
        Assert.True(double.IsNaN(StoresFlightRule.Of(plane, new StoresAir(_ => double.NaN, _ => double.NaN, false, false, false, false), 1150, 1000, default, default).LeastFuelKg));
    }

    [Fact]
    public void ARotorCraftThatCannotRollHasNoWayDownTooHeavy()
    {
        var helicopter = new StoresCraft(5000, 0, 1, 1.15, 1000, new TakeoffCraft(true, false, double.NaN, 0, 0, 0, 0, double.NaN), false, LandsRolling: false, Dumps: false, KeepKg: 100);
        StoresAnswer answer = StoresFlightRule.Of(helicopter, new StoresAir(_ => 1.2, kg => Math.Pow(5200 / kg, 1.5), false, false, false, false), 200, 10, new StoresSum(500, 0, 0), new StoresSum(500, 0, 0));
        Assert.Equal(HomeLanding.None, answer.Kept.How);
        Assert.InRange(answer.Kept.SpareKg, -481, -479);
        Assert.False(answer.Leaves);
    }
}
