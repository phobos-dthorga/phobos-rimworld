using System;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>RB14 to RB18 (docs/development/ramp-bombs.md).</summary>
public class HeavyDropRuleTests
{
    const double Fall = 26, Taken = 0.5, Cell = 1.5;

    [Fact]
    public void TheFallTakesHalfItsRealTimeOnTheMap()
    {
        Assert.Equal(13, HeavyDropRule.MapSeconds(Fall));
        Assert.Equal(0, HeavyDropRule.MapSeconds(-1));
    }

    [Fact]
    public void AStrongerWindCarriesItFurtherAndACalmNotAtAll()
    {
        Assert.Equal(0, HeavyDropRule.DriftCells(0, Fall, Taken, Cell));
        double ten = HeavyDropRule.DriftCells(10, Fall, Taken, Cell);
        // Ten knots is 5.14 m/s: 134 m in 26 s, half of it taken, a fifth of that shown, at 1.5 m to a cell.
        Assert.InRange(ten, 8.9, 8.93);
        Assert.Equal(2 * ten, HeavyDropRule.DriftCells(20, Fall, Taken, Cell), 9);
        Assert.Equal(0, HeavyDropRule.DriftCells(10, Fall, Taken, 0));
    }

    [Theory]
    [InlineData(0, 6, 0, 6, 0)]        // flying north with a wind to the north: all along
    [InlineData(0, 0, 6, 0, 6)]        // flying north with a wind to the east: all to her right
    [InlineData(90, 0, 6, 6, 0)]       // flying east with a wind to the east
    [InlineData(180, 6, 0, -6, 0)]     // flying south into a wind to the north
    public void TheWindIsReadFromTheWaySheFlies(double heading, double north, double east, double along, double aside)
    {
        (double a, double s) = HeavyDropRule.FromLine(east, north, heading);
        Assert.Equal(along, a, 9);
        Assert.Equal(aside, s, 9);
    }

    /// <summary>The whole of it: let go where the rule says, carried by the wind they read, it comes down on the mark, whichever way she flies.</summary>
    [Fact]
    public void LetGoForTheWindTheyReadItComesDownOnTheMark()
    {
        const double east = 7, north = -3, ramp = -6;
        for (double heading = 0; heading < 360; heading += 15)
        {
            (double along, double aside) = HeavyDropRule.FromLine(east, north, heading);
            double rad = heading * Math.PI / 180, at = HeavyDropRule.Leaves(along, ramp) + ramp, side = HeavyDropRule.FliesAside(aside);
            double x = Math.Sin(rad) * at + Math.Cos(rad) * side + east, z = Math.Cos(rad) * at - Math.Sin(rad) * side + north;
            Assert.Equal(0, x, 9);
            Assert.Equal(0, z, 9);
        }
    }

    [Fact]
    public void InTheWindTheyReadItStaysOnTheMarkAndInAnotherItMissesByTheDifference()
    {
        (double x, double z) = (50, 60);
        for (int i = 0; i < 52; i++) (x, z) = HeavyDropRule.Blown(x, z, 4, 2, 4, 2, 0.25, 13);
        Assert.Equal(50, x, 9);
        Assert.Equal(60, z, 9);
        for (int i = 0; i < 52; i++) (x, z) = HeavyDropRule.Blown(x, z, 6, -1, 4, 2, 0.25, 13);
        Assert.Equal(52, x, 9);
        Assert.Equal(57, z, 9);
    }

    [Fact]
    public void AWindThatTurnedLateMovesItLess()
    {
        (double x, double _) = HeavyDropRule.Blown(0, 0, 10, 0, 0, 0, 13 / 4.0, 13);
        Assert.Equal(2.5, x, 9);
    }

    [Fact]
    public void OneThatSteersGoesBackToItsMarkAndNoFurther()
    {
        (double x, double z) = HeavyDropRule.Steered(0, 0, 3, 4, 1);
        Assert.Equal(0.6, x, 9);
        Assert.Equal(0.8, z, 9);
        Assert.Equal((3, 4), HeavyDropRule.Steered(2.8, 3.9, 3, 4, 1));
        Assert.Equal((3, 4), HeavyDropRule.Steered(3, 4, 3, 4, 1));
    }

    /// <summary>The ring the preview draws holds every turn the wind can make: it wanders at most five degrees every 250 ticks.</summary>
    [Fact]
    public void NoTurnOfTheWindTakesItPastTheRing()
    {
        const double drift = 12, step = 250 / 60.0;
        double ring = HeavyDropRule.MostStray(drift, 13, 5, step);
        Assert.InRange(ring, 1, drift);
        for (int way = -1; way <= 1; way += 2)
        {
            double x = 0, z = 0;
            for (int i = 0; i < 52; i++)
            {
                double turned = way * 5 * Math.Ceiling((i + 1) * 0.25 / step) * Math.PI / 180;
                (x, z) = HeavyDropRule.Blown(x, z, drift * Math.Sin(turned), drift * Math.Cos(turned), 0, drift, 0.25, 13);
            }
            Assert.InRange(Math.Sqrt(x * x + z * z), 0.1, ring);
        }
        Assert.Equal(0, HeavyDropRule.MostStray(0, 13, 5, step));
        Assert.Equal(2 * drift, HeavyDropRule.MostStray(drift, 10000, 5, step), 9);
    }

    /// <summary>At the C-27J's speed on the run she is out of the second zone of the largest one, and out of the third as well (RB15).</summary>
    [Fact]
    public void SheIsWellClearByTheTimeItBursts() =>
        Assert.Equal(LargeBurstZone.None, LargeBurstRule.Zone(7 * HeavyDropRule.MapSeconds(Fall), LargeBurstReach.For(30, 52, 78, 6, onGround: false, 0.7)));
}
