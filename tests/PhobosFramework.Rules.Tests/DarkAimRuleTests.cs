using System;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Tests;

/// <summary>AR48: an attack run in the dark with no night sight lands wider, by sums and never by a roll.</summary>
public class DarkAimRuleTests
{
    [Fact]
    public void WithASightNothingStrays()
    {
        Assert.Equal(0, DarkAimRule.RoundAside(7, 0));
        Assert.Equal((0, 0), DarkAimRule.Strays(3, 0, 12.5));
        Assert.Equal(0, new GunLinePlan(120, 20).RoundAside(5));
    }

    [Fact]
    public void AGunsRoundsFillBothSidesOfTheLineEvenly()
    {
        double[] asides = Enumerable.Range(0, 120).Select(i => new GunLinePlan(120, 20, 1.5).RoundAside(i)).ToArray();
        Assert.All(asides, a => Assert.InRange(a, -1.5, 1.5));
        Assert.InRange(asides.Average(), -0.05, 0.05);
        // A third of them to each third of its width, give or take two.
        Assert.InRange(asides.Count(a => a < -0.5), 38, 42);
        Assert.InRange(asides.Count(a => a > 0.5), 38, 42);
    }

    [Fact]
    public void OneAloneMayLandAnywhereWithinReachOfItsMark()
    {
        double[] far = Enumerable.Range(0, 6000).Select(t => DarkAimRule.Strays(0, 3, t / 60.0)).Select(s => Math.Sqrt(s.Along * s.Along + s.Aside * s.Aside)).ToArray();
        Assert.All(far, f => Assert.InRange(f, 0, 3));
        // By area: a quarter of them within half the reach, and two thirds of the reach on average.
        Assert.InRange(far.Count(f => f < 1.5) / 6000.0, 0.22, 0.28);
        Assert.InRange(far.Average(), 1.9, 2.1);
    }

    [Fact]
    public void APassSpreadsRoundItsMarksRatherThanToOneSide()
    {
        var strays = Enumerable.Range(0, 24).Select(i => DarkAimRule.Strays(i, 3, 40)).ToArray();
        Assert.InRange(strays.Average(s => s.Along), -0.6, 0.6);
        Assert.InRange(strays.Average(s => s.Aside), -0.6, 0.6);
        Assert.Equal(24, strays.Distinct().Count());
    }

    [Fact]
    public void TheSameMomentGivesTheSamePlace() => Assert.Equal(DarkAimRule.Strays(2, 4, 81.25), DarkAimRule.Strays(2, 4, 81.25));
}
