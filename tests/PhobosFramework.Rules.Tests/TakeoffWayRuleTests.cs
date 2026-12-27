using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The ways off the ground (docs/development/vehicle-f35b.md, JT1, JT2 and JT6), against her record's worked cases and the Osprey's.</summary>
public class TakeoffWayRuleTests
{
    // Her 180 kN of lift over gravity, and her most weight at take-off.
    const double HoverKg = 180000 / 9.81, MostKg = 27200;

    static readonly TakeoffCraft Jet = new(Hovers: true, ByThrust: true, RollRule.RollingShareThrust(HoverKg, MostKg), MostKg, ShortestCells: 6, ShortRollCells: 24,
        RunwayCells: 40, AfterburnerRollShare: 116.0 / 169.0);

    static readonly TakeoffCraft Osprey = new(true, ByThrust: false, 0.886, MostKg: 0, 5, 20, 0, double.NaN);

    static readonly TakeoffCraft Aeroplane = new(Hovers: false, false, double.NaN, 32500, 8, 30, 30, double.NaN);

    static TakeoffNow At(double kg, double hoverKg = HoverKg, bool enginesOut = false, bool liftOut = false, bool past = false, bool burner = true) =>
        new(liftOut || enginesOut ? 0 : hoverKg / kg, kg, enginesOut, liftOut, past, burner);

    [Theory]
    // The cases her load screen page was checked by: leaving at 20,975 kg takes 13 cells, 22,215 takes 16 and 26,985 takes 24.
    [InlineData(20975, 13)]
    [InlineData(22215, 16)]
    [InlineData(26985, 24)]
    public void AJetsShortRollFollowsItsWeightAsThrust(double kg, int cells)
    {
        TakeoffAnswer roll = TakeoffWayRule.ShortRoll(Jet, At(kg));
        Assert.True(roll.Can);
        Assert.Equal(cells, roll.Cells);
        Assert.False(TakeoffWayRule.StraightUp(Jet, At(kg)).Can);
    }

    [Fact]
    public void TooHeavyForAHoverIsToldByThrustNotByRotor()
    {
        // Held up by thrust, what must come off is simply what it is over; a rotor's curve would have said less.
        TakeoffAnswer up = TakeoffWayRule.StraightUp(Jet, At(20000));
        Assert.Equal(TakeoffBar.TooHeavy, up.Bar);
        Assert.Equal(20000 - HoverKg, up.ShedKg, 6);
        TakeoffAnswer rotor = TakeoffWayRule.StraightUp(Osprey, At(20000));
        Assert.True(rotor.ShedKg < up.ShedKg);
    }

    [Fact]
    public void TheMostWeightHoldsForOneThatCanHoverToo()
    {
        TakeoffNow over = At(28000);
        foreach (TakeoffWay way in new[] { TakeoffWay.StraightUp, TakeoffWay.ShortRoll, TakeoffWay.RunwayRoll })
        {
            TakeoffAnswer answer = TakeoffWayRule.Of(way, Jet, over);
            Assert.Equal(way, answer.Way);
            Assert.Equal(TakeoffBar.OverMost, answer.Bar);
            Assert.Equal(800, answer.ShedKg, 6);
        }
        // None stated: no limit but the air's.
        Assert.Equal(TakeoffBar.TooHeavy, TakeoffWayRule.ShortRoll(Osprey, At(28000)).Bar);
    }

    [Fact]
    public void LightEnoughToHoverItMayStillRoll()
    {
        Assert.Equal(0, TakeoffWayRule.StraightUp(Jet, At(17000)).Cells);
        Assert.Equal(6, TakeoffWayRule.ShortRoll(Jet, At(17000)).Cells);
        Assert.Equal(5, TakeoffWayRule.ShortRoll(Osprey, At(17000)).Cells);
    }

    [Fact]
    public void WithoutItsLiftSystemItIsAnAeroplane()
    {
        TakeoffNow now = At(20000, liftOut: true);
        Assert.Equal(TakeoffBar.LiftSystem, TakeoffWayRule.StraightUp(Jet, now).Bar);
        Assert.Equal(TakeoffBar.LiftSystem, TakeoffWayRule.ShortRoll(Jet, now).Bar);
        TakeoffAnswer runway = TakeoffWayRule.RunwayRoll(Jet, now);
        Assert.True(runway.Can);
        Assert.Equal(TakeoffRule.RollCells(20000, MostKg, 6, 40), runway.Cells);
    }

    [Fact]
    public void TheAfterburnerShortensARunwayRollByItsThrust()
    {
        TakeoffAnswer full = TakeoffWayRule.RunwayRoll(Jet, At(MostKg));
        Assert.Equal(40, full.Cells);
        Assert.Equal(28, full.AfterburnerCells);    // 40 x 116 / 169 = 27.5
        Assert.Equal(0, TakeoffWayRule.RunwayRoll(Jet, At(MostKg, burner: false)).AfterburnerCells);
        // Never shorter than its shortest, and never offered where it saves nothing.
        TakeoffAnswer light = TakeoffWayRule.RunwayRoll(Jet, At(9000));
        Assert.Equal(6, light.Cells);
        Assert.Equal(0, light.AfterburnerCells);
        Assert.Equal(0, TakeoffWayRule.RunwayRoll(Aeroplane, At(30000)).AfterburnerCells);
    }

    [Fact]
    public void EnginesOutBarsEveryWay()
    {
        foreach (TakeoffCraft craft in new[] { Jet, Osprey, Aeroplane })
        {
            for (TakeoffWay way = TakeoffWay.StraightUp; way <= TakeoffWay.RunwayRoll; way++)
            {
                TakeoffBar bar = TakeoffWayRule.Of(way, craft, At(15000, enginesOut: true)).Bar;
                Assert.True(bar is TakeoffBar.Engines or TakeoffBar.NoSuchWay);
            }
        }
    }

    [Fact]
    public void AnAeroplaneHasOneWay()
    {
        Assert.Equal(TakeoffBar.NoSuchWay, TakeoffWayRule.StraightUp(Aeroplane, At(25000)).Bar);
        Assert.Equal(TakeoffBar.NoSuchWay, TakeoffWayRule.ShortRoll(Aeroplane, At(25000)).Bar);
        Assert.Equal(TakeoffRule.RollCells(25000, 32500, 8, 30), TakeoffWayRule.RunwayRoll(Aeroplane, At(25000)).Cells);
        Assert.Equal(TakeoffBar.NoSuchWay, TakeoffWayRule.RunwayRoll(Osprey, At(25000)).Bar);
    }

    [Fact]
    public void TheSettingMayLetItPastTheLimit()
    {
        Assert.True(TakeoffWayRule.StraightUp(Jet, At(20000, past: true)).Can);
        TakeoffAnswer roll = TakeoffWayRule.ShortRoll(Osprey, At(28000, past: true));
        Assert.True(roll.Can);
        Assert.Equal(20, roll.Cells);
        // Never on a lift system that gives nothing.
        Assert.Equal(TakeoffBar.LiftSystem, TakeoffWayRule.StraightUp(Jet, At(15000, liftOut: true, past: true)).Bar);
    }

    static TakeoffWay Usual(in TakeoffCraft craft, bool prefersRoll, in TakeoffNow now, bool clear) =>
        TakeoffWayRule.Usual(prefersRoll, TakeoffWayRule.StraightUp(craft, now), TakeoffWayRule.ShortRoll(craft, now), TakeoffWayRule.RunwayRoll(craft, now), clear).Way;

    [Fact]
    public void TheUsualWayIsAsItAlwaysWasForOneThatHovers()
    {
        Assert.Equal(TakeoffWay.StraightUp, Usual(Osprey, false, At(17000), clear: true));
        Assert.Equal(TakeoffWay.ShortRoll, Usual(Osprey, false, At(19000), clear: true));
        Assert.Equal(TakeoffWay.ShortRoll, Usual(Osprey, false, At(19000), clear: false));
        Assert.Equal(TakeoffWay.RunwayRoll, Usual(Aeroplane, false, At(25000), clear: false));
    }

    [Fact]
    public void AJetRollsWhenTheStripIsClear()
    {
        Assert.Equal(TakeoffWay.ShortRoll, Usual(Jet, true, At(17000), clear: true));
        Assert.Equal(TakeoffWay.StraightUp, Usual(Jet, true, At(17000), clear: false));
        // Too heavy to hover, it asks for the strip whether or not it is clear.
        Assert.Equal(TakeoffWay.ShortRoll, Usual(Jet, true, At(21000), clear: false));
        Assert.Equal(TakeoffWay.RunwayRoll, Usual(Jet, true, At(21000, liftOut: true), clear: false));
        // On a hot day at its most weight the short roll will not do, and the runway still does.
        Assert.Equal(TakeoffWay.RunwayRoll, Usual(Jet, true, At(26000, hoverKg: HoverKg * 0.86), clear: true));
    }

    [Fact]
    public void WhereNothingWillItSaysTheMostTellingReason()
    {
        TakeoffNow over = At(28000);
        TakeoffAnswer usual = TakeoffWayRule.Usual(true, TakeoffWayRule.StraightUp(Jet, over), TakeoffWayRule.ShortRoll(Jet, over), TakeoffWayRule.RunwayRoll(Jet, over), false);
        Assert.False(usual.Can);
        Assert.Equal(TakeoffWay.ShortRoll, usual.Way);
        Assert.Equal(800, usual.ShedKg, 6);
    }
}
