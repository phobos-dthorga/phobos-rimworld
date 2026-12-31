using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Smoke at home makes people ill only after long breathing of it, and clean air, a mask or a stack each help (HM500 to HM503).</summary>
public class SmokeIllRuleTests
{
    /// <summary>The first day the chest reaches a mark, with so many hours a day in the haze; -1 for never in two years.</summary>
    static int Day(double haze, double hours, double mark, double breathed = 1)
    {
        double chest = 0;
        for (int day = 1; day <= 120; day++)
        {
            chest += SmokeIllRule.Adds(haze, breathed, hours / 24) - SmokeIllRule.ClearsADay;
            if (chest < 0) chest = 0;
            if (chest >= mark) return day;
        }
        return -1;
    }

    [Fact]
    public void HalfADayBesideABoilerIsACoughInAWeekAndHarmInThree()
    {
        Assert.InRange(Day(0.8, 12, SmokeIllRule.Cough), 4, 8);
        Assert.InRange(Day(0.8, 12, SmokeIllRule.Lasting), 14, 22);
    }

    [Fact]
    public void AMealOutsideNeverDoesIt() => Assert.Equal(-1, Day(1, 2, SmokeIllRule.Cough));

    [Fact]
    public void ABedInThinHazeTakesMostOfAQuadrumToGiveACough() => Assert.InRange(Day(0.5, 8, SmokeIllRule.Cough), 15, 45);

    [Fact]
    public void AStackOrAFullMaskEndsIt()
    {
        double served = StackRule.Haze(1, StackRule.GroundShare(StackRule.OwnFlueMetres, 30), 0);
        Assert.Equal(0, SmokeIllRule.Adds(served, 1, 1));
        Assert.Equal(-1, Day(1, 24, SmokeIllRule.Cough, breathed: 0));
        Assert.True(Day(1, 24, SmokeIllRule.Lasting, breathed: 0.5) > Day(1, 24, SmokeIllRule.Lasting));
    }

    [Fact]
    public void ACoughClearsInCleanAir()
    {
        Assert.Equal(0, SmokeIllRule.DaysToClear(0.2));
        Assert.Equal(35, SmokeIllRule.DaysToClear(1), 6);
    }

    [Fact]
    public void HazeOfSeveralWorksCountsAsNoMoreThanWhole() => Assert.Equal(SmokeIllRule.Adds(1, 1, 1), SmokeIllRule.Adds(3, 1, 1));
}
