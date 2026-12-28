using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class WakeRuleTests
{
    [Fact]
    public void TheKelvinAngleIsAboutNineteenAndAHalfDegrees() => Assert.Equal(19.47, WakeRule.KelvinHalfAngleDegrees, 2);

    [Fact]
    public void AnArmOpensAtTheKelvinAngleWhateverTheDistance()
    {
        foreach (double along in new[] { 1.0, 5.0, 12.0 })
        {
            (double back, double side) = WakeRule.ArmPoint(along);
            Assert.Equal(along, back, 9);
            Assert.Equal(WakeRule.KelvinHalfAngleDegrees, Math.Atan2(side, back) * 180 / Math.PI, 6);
        }
    }

    [Fact]
    public void TheArmsRunAsternEitherSide()
    {
        Assert.Equal(180 - WakeRule.KelvinHalfAngleDegrees, WakeRule.ArmBearing(right: true), 9);
        Assert.Equal(180 + WakeRule.KelvinHalfAngleDegrees, WakeRule.ArmBearing(right: false), 9);
    }

    [Fact]
    public void TheWakeIsLongerTheFasterSheGoesUpToItsLongest()
    {
        Assert.Equal(0, WakeRule.ArmLength(0, 3, 14));
        Assert.Equal(6, WakeRule.ArmLength(2, 3, 14), 9);
        Assert.Equal(14, WakeRule.ArmLength(10, 3, 14), 9);
    }

    [Fact]
    public void StrengthRisesFromTheLeastSpeedToTheFull()
    {
        Assert.Equal(0, WakeRule.Strength(0.2, 0.3, 3));
        Assert.Equal(0.5, WakeRule.Strength(1.65, 0.3, 3), 9);
        Assert.Equal(1, WakeRule.Strength(5, 0.3, 3));
    }

    [Fact]
    public void ATurnIsTheShortWayRound()
    {
        Assert.Equal(20, WakeRule.Turn(350, 10), 9);
        Assert.Equal(-20, WakeRule.Turn(10, 350), 9);
    }

    [Fact]
    public void ChurnComesFromAHardStartStopOrTurn()
    {
        Assert.Equal(0, WakeRule.Churn(2, 2, 0, 0.25, 2, 40));
        Assert.Equal(1, WakeRule.Churn(0, 1, 0, 0.25, 2, 40), 9);       // 4 cells a second each second: past full
        Assert.Equal(0.5, WakeRule.Churn(2, 2, 5, 0.25, 2, 40), 9);     // 20 degrees a second of 40
        Assert.Equal(0, WakeRule.Churn(0, 3, 0, 0, 2, 40));             // no time, no churn
    }

    [Fact]
    public void SprayFollowsTheSeaAndHerSpeed()
    {
        Assert.Equal(0, WakeRule.Spray(0.4, 0.5, 4, 1, 0.3));
        Assert.Equal(1, WakeRule.Spray(5, 0.5, 4, 1, 0.3), 9);
        Assert.Equal(0.3, WakeRule.Spray(5, 0.5, 4, 0, 0.3), 9);
    }

    [Fact]
    public void AFeatherNeedsHerMastsUpUnderAndUnderWay()
    {
        Assert.Equal(0, WakeRule.Feathers(hidden: false, mastsUp: true, moving: true, snorkelling: false));
        Assert.Equal(0, WakeRule.Feathers(hidden: true, mastsUp: false, moving: true, snorkelling: false));
        Assert.Equal(0, WakeRule.Feathers(hidden: true, mastsUp: true, moving: false, snorkelling: true));
        Assert.Equal(1, WakeRule.Feathers(hidden: true, mastsUp: true, moving: true, snorkelling: false));
        Assert.Equal(2, WakeRule.Feathers(hidden: true, mastsUp: true, moving: true, snorkelling: true));
    }

    [Fact]
    public void AHullWithNoLadderIsSeenAsBefore()
    {
        Assert.Equal(3, WakeRule.SeenFactor(ladder: false, mastsUp: false, moving: true, snorkelling: false, 3, 2));
        Assert.Equal(1, WakeRule.SeenFactor(ladder: false, mastsUp: false, moving: false, snorkelling: false, 3, 2));
    }

    [Fact]
    public void WithALadderTheFeatherAndTheSnorkelAreWhatIsSeen()
    {
        Assert.Equal(1, WakeRule.SeenFactor(ladder: true, mastsUp: false, moving: true, snorkelling: false, 3, 2));
        Assert.Equal(3, WakeRule.SeenFactor(ladder: true, mastsUp: true, moving: true, snorkelling: false, 3, 2));
        Assert.Equal(2, WakeRule.SeenFactor(ladder: true, mastsUp: true, moving: false, snorkelling: true, 3, 2));
        Assert.Equal(6, WakeRule.SeenFactor(ladder: true, mastsUp: true, moving: true, snorkelling: true, 3, 2));
        Assert.Equal(1, WakeRule.SeenFactor(ladder: true, mastsUp: false, moving: false, snorkelling: true, 3, 2));
    }

    [Fact]
    public void FactorsBelowOneNeverHideAHull() =>
        Assert.Equal(1, WakeRule.SeenFactor(ladder: true, mastsUp: true, moving: true, snorkelling: true, 0.2, 0.5));
}
