using System.Linq;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A stack lifts smoke away by the square of its height, serves what is near, and what it lifts is not gone (HM413 to HM416).</summary>
public class StackRuleTests
{
    [Fact]
    public void TwiceAsTallLeavesAQuarter()
    {
        double thirty = StackRule.GroundShare(8, 30), sixty = StackRule.GroundShare(8, 60);
        Assert.Equal(thirty / 4, sixty, 9);
        Assert.InRange(thirty, 0.06, 0.08);
        Assert.Equal(1, StackRule.GroundShare(35, 30));
        Assert.Equal(StackRule.GroundShare(StackRule.OwnFlueMetres, 30), StackRule.GroundShare(0, 30));
    }

    [Fact]
    public void AStackEndsTheHazeThatPeopleMind()
    {
        double bare = StackRule.Haze(1, 1, 3), served = StackRule.Haze(1, StackRule.GroundShare(8, 30), 0);
        Assert.True(bare > StackRule.Minded);
        Assert.True(served < StackRule.Minded);
        Assert.Equal(0, StackRule.Haze(1, 1, StackRule.HazeReach));
        Assert.Equal(0, StackRule.Haze(0, 1, 0));
    }

    [Fact]
    public void AnArcFurnaceIsMindedAndABankedFireIsNot()
    {
        Assert.True(StackRule.Haze(StackRule.Smoke(220), 1, 5) > StackRule.Minded);
        Assert.True(StackRule.Haze(StackRule.Smoke(12), 1, 0) < StackRule.Minded);
    }

    [Fact]
    public void TheTallestInReachServesAndThenTheNearest()
    {
        Assert.Equal(1, StackRule.Best(new[] { (30.0, 2.0), (60.0, 11.0), (90.0, 13.0) }));
        Assert.Equal(1, StackRule.Best(new[] { (30.0, 9.0), (30.0, 4.0) }));
        Assert.Equal(-1, StackRule.Best(new[] { (90.0, 12.5) }));
    }

    [Fact]
    public void ThePlumeStandsOnTheStack()
    {
        Assert.Equal(25 + 52, StackRule.Rise(8, 60, 25));
        Assert.Equal(25, StackRule.Rise(8, 5, 25));
        Assert.Equal(0, StackRule.Rise(8, 60, 0));
    }

    [Fact]
    public void AFlueRunsAlongAndThenUp()
    {
        List<FlueRun> runs = StackRule.Flue(2, 3, 7, 9);
        Assert.Equal(2, runs.Count);
        Assert.Equal((runs[0].ToX, runs[0].ToZ), (runs[1].FromX, runs[1].FromZ));
        Assert.Equal(11, runs[0].Length + runs[1].Length);
        Assert.Single(StackRule.Flue(2, 3, 7, 3));
        Assert.Empty(StackRule.Flue(2, 3, 2, 3));
    }

    [Fact]
    public void WhatIsLiftedLandsElsewhere()
    {
        double share = StackRule.GroundShare(8, 30);
        (double bare, double bareHome) = StackRule.Sent(15, 15, 15);
        (double tall, double tallHome) = StackRule.Sent(15, 15 * share, 15);
        Assert.Equal(StackRule.TileShareAQuadrum, bare, 9);
        Assert.Equal(bare, tall, 9);
        Assert.Equal(1, bareHome);
        Assert.True(tallHome < 0.1);
        Assert.Equal((0.0, 0.0), StackRule.Sent(0, 0, 15));
    }

    [Fact]
    public void What_a_stack_lifts_off_goes_downwind_and_none_is_lost()
    {
        (double own, double[] parts) = IndustryPlaceRule.LiftedOff((0.6, new[] { 0.3, 0.1, 0.0 }), 0.25);
        Assert.Equal(0.15, own, 9);
        Assert.Equal(1.0, own + parts.Sum(), 9);
        Assert.Equal(3.0, parts[0] / parts[1], 9);
        Assert.Equal(0.0, parts[2]);
        Assert.Equal(1.0, IndustryPlaceRule.LiftedOff((1.0, new[] { 0.0, 0.0 }), 0.25).Own);
    }
}
