using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Coming home too heavy to land straight down (docs/development/vehicle-f35b.md, JT13), and what hot exhaust does to a floor (JT14).</summary>
public class HeavyLandingRuleTests
{
    const double HoverKg = 180000 / 9.81;

    static HeavyLanding Jet(double kg, double aboard, double keep = 200, double burn = 2, double dump = 60) =>
        new(HeavyLanding.OverKilograms(HoverKg / kg, kg, byThrust: true), 1, aboard, keep, burn, dump);

    [Fact]
    public void LightEnoughAsksNothing()
    {
        Assert.Equal(0, HeavyLanding.OverKilograms(1.2, 15000, byThrust: true));
        Assert.Equal(0, HeavyLanding.OverKilograms(double.NaN, 15000, byThrust: true));
        Assert.False(Jet(15000, 1000).TooHeavy);
        Assert.Equal(0, Jet(15000, 1000).UnitsOver);
    }

    [Fact]
    public void AJetIsOverByWhatItWeighsPastItsThrustWithAHundredthInHand()
    {
        double over = HeavyLanding.OverKilograms(HoverKg / 20000, 20000, byThrust: true);
        Assert.Equal(20000 - HoverKg / 1.01, over, 6);
    }

    [Fact]
    public void LosingWhatItIsOverIsEnoughForARotorToo()
    {
        // A rotor's margin follows weight to the power -1.5: with the figure gone it hovers with the hundredth in hand.
        double kg = 25000, margin = 0.93;
        double left = kg - HeavyLanding.OverKilograms(margin, kg, byThrust: false);
        Assert.Equal(HeavyLanding.MarginInHand, margin * Math.Pow(kg / left, 1.5), 6);
    }

    [Fact]
    public void DumpingIsQuickerThanBurningAndBurnsTheWhile()
    {
        HeavyLanding heavy = Jet(19000, 3000);
        Assert.True(heavy.FuelIsEnough);
        Assert.Equal(heavy.UnitsOver / 2, heavy.BurnSeconds, 6);
        Assert.Equal(heavy.UnitsOver / 62, heavy.DumpSeconds, 6);
    }

    [Fact]
    public void OneThatCannotDumpHasNoTimeForIt()
    {
        HeavyLanding heavy = Jet(19000, 3000, dump: 0);
        Assert.False(heavy.Dumps);
        Assert.True(double.IsNaN(heavy.DumpSeconds));
        Assert.True(double.IsNaN(Jet(19000, 3000, burn: 0).BurnSeconds));
    }

    [Fact]
    public void TooLittleFuelToSpareSaysWhatElseMustGo()
    {
        // Its load, not its fuel, is what is heavy: only 300 to spare.
        HeavyLanding heavy = Jet(20000, aboard: 500, keep: 200);
        Assert.False(heavy.FuelIsEnough);
        Assert.Equal(300, heavy.UnitsToSpare);
        Assert.Equal(heavy.OverKg - 300, heavy.StillOverKg, 6);
    }

    [Fact]
    public void FuelThatWeighsNothingIsNeverEnough()
    {
        var heavy = new HeavyLanding(500, 0, 1000, 0, 2, 10);
        Assert.False(heavy.FuelIsEnough);
        Assert.Equal(500, heavy.StillOverKg);
    }

    [Theory]
    [InlineData(0.98, 900, 200, true)]     // still too heavy, with fuel to lose
    [InlineData(1.005, 900, 200, true)]    // it could just hover: the hundredth in hand is waited for
    [InlineData(1.01, 900, 200, false)]    // light enough
    [InlineData(0.98, 200, 200, false)]    // only what it must land with is left
    public void ItCirclesUntilLightOrOutOfFuelToSpare(double margin, double aboard, double keep, bool circles) =>
        Assert.Equal(circles, HeavyLanding.KeepsCircling(margin, aboard, keep));

    // ---- Hot exhaust ----

    [Fact]
    public void HeatFallsToNothingAtTheEdge()
    {
        Assert.Equal(1, HotExhaustRule.HeatAt(0, 2, 1));
        Assert.Equal(0.5, HotExhaustRule.HeatAt(1, 2, 1), 6);
        Assert.Equal(0, HotExhaustRule.HeatAt(2, 2, 1));
        Assert.Equal(0, HotExhaustRule.HeatAt(0, 0, 1));
    }

    [Fact]
    public void AHeatProofFloorTakesItsShareAway()
    {
        Assert.Equal(0, HotExhaustRule.Reaching(1, 1));
        Assert.Equal(0.25, HotExhaustRule.Reaching(1, 0.75), 6);
        Assert.Equal(1, HotExhaustRule.Reaching(1, 0));
        Assert.False(HotExhaustRule.Lights(ExhaustGround.Burns, 0, 0));
    }

    [Fact]
    public void WoodBurnsStoneFloorsWearAndTheGroundTakesIt()
    {
        Assert.True(HotExhaustRule.Lights(ExhaustGround.Burns, 0.8, 0.4));
        Assert.False(HotExhaustRule.Lights(ExhaustGround.Burns, 0.3, 0.4));
        Assert.False(HotExhaustRule.Lights(ExhaustGround.Floor, 1, 0.4));
        Assert.Equal(0, HotExhaustRule.Worn(ExhaustGround.Burns, 0.5, 1, 0.04));
        Assert.Equal(0, HotExhaustRule.Worn(ExhaustGround.Bare, 0.5, 1, 0.04));
        Assert.Equal(0.54, HotExhaustRule.Worn(ExhaustGround.Floor, 0.5, 1, 0.04), 6);
    }

    [Fact]
    public void AFloorBreaksUpAfterAsManyAsWereSaid()
    {
        double worn = 0;
        int said = HotExhaustRule.EventsLeft(0, 1, 0.04), took = 0;
        while (worn < 1 && took < 100)
        {
            worn = HotExhaustRule.Worn(ExhaustGround.Floor, worn, 1, 0.04);
            took++;
        }
        Assert.Equal(25, said);
        Assert.Equal(said, took);
        Assert.Equal(0, HotExhaustRule.EventsLeft(0.5, 0, 0.04));
    }
}
