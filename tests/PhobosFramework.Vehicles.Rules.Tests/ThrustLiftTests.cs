using System.Collections.Generic;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>One engine run three ways (docs/development/vehicle-f35b.md, JT1, JT4, JT9 and JT10): forward, held up, and with the afterburner.</summary>
public class ThrustLiftTests
{
    static TurbineSpec Jet() => new()
    {
        Ratings = new List<TurbineRating>
        {
            new() { Name = "military", Share = 1, TemperatureLimit = 800, ThrustKn = 116 },
            new() { Name = "lift", Share = 1.05, TemperatureLimit = 830, Minutes = 10, ThrustKn = 180, LiftOnly = true },
            new() { Name = "afterburner", Share = 1.46, TemperatureLimit = 840, Minutes = 30, ThrustKn = 169, ForwardOnly = true, FuelFactor = 2.1 },
        },
    };

    static TurbineSpec JumpJet() => new()
    {
        Ratings = new List<TurbineRating>
        {
            new() { Name = "maxContinuous", Share = 1, TemperatureLimit = 775, ThrustKn = 70 },
            new() { Name = "shortLiftDry", Share = 1.34, TemperatureLimit = 900, Minutes = 2.5, ThrustKn = 96 },
            new() { Name = "wet", Share = 1.49, TemperatureLimit = 950, Minutes = 1.5, ThrustKn = 106, Wet = true },
        },
    };

    [Fact]
    public void TheHoverIsJudgedByTheLiftSystemAlone()
    {
        TurbineSpec jet = Jet();
        // 180 kN over gravity is 18,349 kg, whatever the afterburner would push.
        Assert.Equal(18348.6, TurbineModel.HoverLimitKg(jet), 1);
        (double dry, double wet) = TurbineModel.HoverMargin(jet, 18000, 15, 1);
        Assert.Equal(180.0 / (18 * 9.81), dry, 3);
        Assert.Equal(dry, wet, 9);
        // The same while it flies forward with the afterburner open: the hover's answer never moves.
        jet.Work = TurbineWork.Forward;
        jet.AfterburnerOpen = true;
        Assert.Equal(dry, TurbineModel.HoverMargin(jet, 18000, 15, 1).dry, 9);
    }

    [Fact]
    public void ADamagedLiftSystemTakesFromTheHoverOnly()
    {
        TurbineSpec jet = Jet();
        double whole = TurbineModel.HoverMargin(jet, 18000, 15, 1).dry;
        jet.LiftCondition = 0.5;
        Assert.Equal(whole / 2, TurbineModel.HoverMargin(jet, 18000, 15, 1).dry, 9);
        Assert.Equal(116, jet.ForwardThrustKn(false), 9);
        jet.LiftCondition = 0;
        Assert.Equal(0, TurbineModel.HoverMargin(jet, 18000, 15, 1).dry, 9);
    }

    [Fact]
    public void EachRatingIsUsedOnlyWhereItMayBe()
    {
        TurbineSpec jet = Jet();
        Assert.Equal("military", jet.Top.Name);
        jet.AfterburnerOpen = true;
        Assert.Equal("afterburner", jet.Top.Name);
        jet.Work = TurbineWork.Lift;
        Assert.Equal("lift", jet.Top.Name);
        jet.AfterburnerOpen = false;
        Assert.Equal("lift", jet.Top.Name);
        // The fuel line's end is the highest rating of all, so what a cruise burns does not move with what the engine does now.
        Assert.Equal(1.46, jet.TopShare, 9);
    }

    [Fact]
    public void AHoverAsksTheLiftRatingsShareAtItsLimit()
    {
        TurbineSpec jet = Jet();
        jet.Work = TurbineWork.Lift;
        double demand = TurbineModel.ThrustHoverDemand(jet, TurbineModel.HoverLimitKg(jet));
        Assert.Equal(1.05, demand, 6);
        TurbineState state = TurbineModel.Evaluate(jet, demand, 15, 1, 1.0, true);
        Assert.Equal("lift", state.Rating);
        Assert.Equal(0, state.OverTop, 3);
        // A little heavier and it is past the lift system, not into the afterburner.
        Assert.True(TurbineModel.Evaluate(jet, demand * 1.05, 15, 1, 1.0, true).OverTop > 0);
    }

    [Fact]
    public void TheAfterburnerBurnsAboutThreeTimesTheFuel()
    {
        TurbineSpec jet = Jet();
        jet.AfterburnerOpen = true;
        TurbineState open = TurbineModel.Evaluate(jet, 1.46, 15, 1, 1.0, true);
        Assert.Equal("afterburner", open.Rating);
        double dry = TurbineModel.FuelFraction(0.15, 1, jet.TopShare);
        double burning = TurbineModel.FuelFraction(0.15, 1.46, jet.TopShare) * jet.FuelFactorOf(open.Rating);
        Assert.InRange(burning / dry, 2.7, 3.2);
        Assert.Equal(116.0 / 169.0, jet.AfterburnerRollShare, 9);
        Assert.Equal(1, jet.FuelFactorOf("military"), 9);
        Assert.Equal(1, jet.FuelFactorOf(null), 9);
    }

    [Fact]
    public void AnEngineWithoutEitherReadsAsItAlwaysDid()
    {
        TurbineSpec jump = JumpJet();
        Assert.False(jump.HasLiftSystem);
        Assert.False(jump.HasAfterburner);
        Assert.True(jump.LiftsByThrust);
        Assert.True(double.IsNaN(jump.AfterburnerRollShare));
        (double dry, double wet) = TurbineModel.HoverMargin(jump, 9000, 15, 1);
        Assert.Equal(96 / (9 * 9.81), dry, 3);
        Assert.Equal(106 / (9 * 9.81), wet, 3);
        Assert.Equal(9 * 9.81 / 70, TurbineModel.ThrustHoverDemand(jump, 9000), 6);
        Assert.Equal(jump.Top.Share, jump.TopShare, 9);
        foreach (TurbineWork work in new[] { TurbineWork.Forward, TurbineWork.Lift })
        {
            jump.Work = work;
            Assert.Equal("wet", jump.Top.Name);
        }
        // A rotor's engine gives no thrust: nothing here answers for it.
        var rotor = new TurbineSpec();
        Assert.False(rotor.LiftsByThrust);
        Assert.Equal(0, TurbineModel.ThrustHoverDemand(rotor, 9000), 9);
        Assert.True(double.IsNaN(TurbineModel.HoverLimitKg(rotor)));
    }
}
