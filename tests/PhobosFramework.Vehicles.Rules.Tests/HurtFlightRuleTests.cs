using System;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>What damage does to an aircraft still flying, and what its speed does to a shot at it (AR35 and AR39).</summary>
public class HurtFlightRuleTests
{
    const double Least = 0.35;

    [Fact]
    public void ASoundAircraftHoldsItsLine_EvenInAGale()
    {
        Assert.Equal(0, HurtFlightRule.Swing(1, Least, 0));
        Assert.Equal(0, HurtFlightRule.Swing(1, Least, HurtFlightRule.WindFrom));
        // Inside a gun's one cell, so weather alone never holds its fire.
        Assert.True(HurtFlightRule.Swing(1, Least, 60) < 1);
    }

    [Fact]
    public void WornControlsSwingIt_AndTheWindWorse()
    {
        double half = HurtFlightRule.Swing(0.675, Least, 0);
        Assert.Equal(1, half, 9);
        Assert.Equal(2, HurtFlightRule.Swing(Least, Least, 0), 9);
        Assert.True(HurtFlightRule.Swing(0.675, Least, 37) > half + HurtFlightRule.GustSwing);
        // Below the least it can fly with is no worse than at it.
        Assert.Equal(HurtFlightRule.Swing(Least, Least, 20), HurtFlightRule.Swing(0, Least, 20), 9);
    }

    [Fact]
    public void TheShareOnTheLineIsTheShareTheSwingSpendsThere()
    {
        Assert.Equal(1, HurtFlightRule.ShareOnLine(0.8, 1));
        Assert.Equal(1, HurtFlightRule.ShareOnLine(0, 0));
        Assert.Equal(0, HurtFlightRule.ShareOnLine(2, 0), 9);
        double told = HurtFlightRule.ShareOnLine(2, 1);
        int within = Enumerable.Range(0, 10000).Count(i => Math.Abs(HurtFlightRule.Aside(2, i * HurtFlightRule.SwingSeconds / 10000)) <= 1);
        Assert.InRange(within / 10000.0, told - 0.01, told + 0.01);
    }

    [Fact]
    public void AnEngineOutSlowsIt()
    {
        Assert.Equal(1, HurtFlightRule.SpeedShare(2, 2));
        Assert.InRange(HurtFlightRule.SpeedShare(1, 2), 0.79, 0.80);
        Assert.InRange(HurtFlightRule.SpeedShare(3, 4), 0.90, 0.92);
        // With none it glides, and with none fitted there is nothing to lose.
        Assert.Equal(1, HurtFlightRule.SpeedShare(0, 2));
        Assert.Equal(1, HurtFlightRule.SpeedShare(0, 0));
    }

    [Fact]
    public void AShotAtItIsWorstSideOn()
    {
        // North-bound, seen from due west: all of its speed is across.
        Assert.Equal(8, HurtFlightRule.Across(8, 0, 10, 0), 9);
        // Coming straight over the shooter: none of it.
        Assert.Equal(0, HurtFlightRule.Across(8, 0, 0, -20), 9);
        Assert.Equal(8 * Math.Sqrt(0.5), HurtFlightRule.Across(8, 45, 0, 20), 9);
        Assert.Equal(0, HurtFlightRule.Across(0, 45, 5, 20));
        Assert.Equal(0, HurtFlightRule.Across(8, 45, 0, 0));

        Assert.Equal(1, HurtFlightRule.HitShare(0));
        Assert.Equal(0.5, HurtFlightRule.HitShare(HurtFlightRule.HalvedAt), 9);
        Assert.True(HurtFlightRule.HitShare(5) > HurtFlightRule.HitShare(9));
    }
}
