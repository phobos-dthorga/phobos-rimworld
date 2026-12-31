using System;
using System.Linq;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>The dock water's looks (docs/development/boats-and-submarines/dock-looks.md, DL10 to DL17).</summary>
public class DockWaterRuleTests
{
    const int Width = 11, Length = 49;

    [Fact]
    public void TheEdgeRunsSmoothlyFromOneLookToTheNext()
    {
        double now = DockWaterRule.Rows(110, 18, 0, Width, Length), half = DockWaterRule.Rows(110, 18, 0.5, Width, Length), next = DockWaterRule.Rows(110, 18, 1, Width, Length);
        Assert.Equal(10, now, 6);
        Assert.Equal((now + next) / 2, half, 6);
        // Where it ends is where the cells will be at the next look.
        Assert.Equal(DockWaterRule.Rows(128, 18, 0, Width, Length), next, 6);
        // Past the next look, as at a pause, it waits.
        Assert.Equal(next, DockWaterRule.Rows(110, 18, 3, Width, Length), 6);
    }

    [Fact]
    public void AColumnsEdgeIsWhereTheOrderPutIt()
    {
        int[] order = DryDockRule.FromTheMiddle(Width);
        for (int flooded = 0; flooded <= Width * Length; flooded += 7)
        {
            var first = DryDockRule.FloodOrder(Width, Length).Take(flooded).ToHashSet();
            for (int rank = 0; rank < Width; rank++)
                Assert.Equal(first.Count(cell => cell.column == order[rank]), DockWaterRule.Edge(flooded, Width, rank));
        }
    }

    [Fact]
    public void ItStaysInTheBasin()
    {
        Assert.Equal(0, DockWaterRule.Rows(0, 18, 0, Width, Length));
        Assert.Equal(Length, DockWaterRule.Rows(Width * Length - 2, 18, 1, Width, Length));
        for (int i = 0; i <= 10; i++)
        {
            Assert.InRange(DockWaterRule.Front(0, i / 10.0, Length), 0, Length);
            Assert.InRange(DockWaterRule.Front(Length, i / 10.0, Length), 0, Length);
        }
    }

    [Fact]
    public void TheFrontBulgesInTheMiddleAndHoldsAsMuchWater()
    {
        Assert.True(DockWaterRule.Front(20, 0.5, Length) > DockWaterRule.Front(20, 0, Length));
        Assert.Equal(DockWaterRule.Front(20, 0.2, Length), DockWaterRule.Front(20, 0.8, Length), 6);
        double mean = Enumerable.Range(0, 1000).Average(i => DockWaterRule.Front(20, (i + 0.5) / 1000, Length));
        Assert.Equal(20, mean, 3);
    }

    [Fact]
    public void AFloorDriesFasterInWarmthAndWindAndNotInRain()
    {
        Assert.Equal(0f, DockWaterRule.Dry(1f, DockWaterRule.HoursInMildRoom, 20, 0, false), 3);
        float still = DockWaterRule.Dry(1f, 1, 20, 0, false);
        Assert.Equal(0.8f, still, 3);
        Assert.True(DockWaterRule.Dry(1f, 1, 30, 0, false) < still);
        Assert.True(DockWaterRule.Dry(1f, 1, 20, 4, false) < still);
        Assert.True(DockWaterRule.Dry(1f, 1, 5, 0, false) > still);
        Assert.Equal(0.7f, DockWaterRule.Dry(0.7f, 5, 20, 4, true), 5);
        Assert.Equal(0f, DockWaterRule.Dry(0f, 1, 20, 0, false));
    }

    [Fact]
    public void ABoatLiftsAsTheWaterPassesHerAndSettlesAgain()
    {
        // Her rows 4 to 40: nothing while the water is at her stern, all of it once it is past her bow, and never a step back on the way.
        Assert.Equal(0, DockWaterRule.Lift(0, 4, 40, 0));
        Assert.Equal(0, DockWaterRule.Lift(12, 4, 40, 0));
        Assert.Equal(1, DockWaterRule.Lift(40, 4, 40, 0), 6);
        Assert.Equal(1, DockWaterRule.Lift(49, 4, 40, 0), 6);
        double before = 0;
        for (double rows = 0; rows <= 49; rows += 0.5)
        {
            double now = DockWaterRule.Lift(rows, 4, 40, 0);
            Assert.InRange(now, before, 1);
            before = now;
        }
        Assert.InRange(DockWaterRule.Lift(49, 4, 40, 0.5), 0.4, 0.6);
        Assert.Equal(0, DockWaterRule.Lift(49, 4, 40, 1), 6);
        // A boat with no length to pass is never lifted.
        Assert.Equal(0, DockWaterRule.Lift(49, 4, 4, 0));
    }

    [Fact]
    public void AWhirlTurnsRoundAndDrawsIn()
    {
        (double x, double z, double way) = DockWaterRule.Whirl(0, 1, 30);
        Assert.Equal(0, x, 6);
        Assert.Equal(1, z, 6);
        double at = way * Math.PI / 180;
        // At the north of the ring it goes east, and south, toward the middle.
        Assert.True(Math.Sin(at) > 0);
        Assert.True(Math.Cos(at) < 0);
    }

    [Fact]
    public void WhiteWaterFollowsThePumps()
    {
        Assert.Equal(0, DockWaterRule.Strength(0, 180));
        Assert.Equal(0.5, DockWaterRule.Strength(90, 180), 6);
        Assert.Equal(1.5, DockWaterRule.Strength(900, 180), 6);
        Assert.Equal(0, DockWaterRule.Strength(90, 0));
    }
}
