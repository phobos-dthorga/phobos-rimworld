using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The shared sums of a plan's life (IN1, piece 1 of world industry slice 3). The attack planner's own tests passing unchanged is the proof
/// that moving it onto this rule moved nothing.</summary>
public class PlanLifeRuleTests
{
    static readonly int[] Stages = { 100, 200, 300 };

    [Fact]
    public void AStageMovesOnOnceHeldForItsTicks()
    {
        Assert.Equal(0, PlanLifeRule.Next(0, 0, 99, Stages));
        Assert.Equal(1, PlanLifeRule.Next(0, 0, 100, Stages));
        Assert.Equal(1, PlanLifeRule.Next(1, 100, 299, Stages));
        Assert.Equal(2, PlanLifeRule.Next(1, 100, 300, Stages));
    }

    [Fact]
    public void PastItsLastStageAPlanHasEnded()
    {
        Assert.Equal(2, PlanLifeRule.Next(2, 0, 299, Stages));
        Assert.Equal(Stages.Length, PlanLifeRule.Next(2, 0, 300, Stages));
        Assert.False(PlanLifeRule.Afoot(Stages.Length, Stages.Length));
        Assert.True(PlanLifeRule.Afoot(2, Stages.Length));
    }

    [Fact]
    public void OneStepAtATimeEvenWhenLongOverdue()
    {
        Assert.Equal(1, PlanLifeRule.Next(0, 0, 100000, Stages));
    }

    [Fact]
    public void AForeverStageNeverMovesOnByItself()
    {
        ReadOnlySpan<int> stages = stackalloc int[] { 10, PlanLifeRule.Forever };
        Assert.Equal(1, PlanLifeRule.Next(1, 0, int.MaxValue, stages));
        Assert.Equal(1, PlanLifeRule.Next(1, 1, int.MaxValue, stages));
    }

    [Fact]
    public void AStageOutsideTheListNeverChanges()
    {
        Assert.Equal(-1, PlanLifeRule.Next(-1, 0, 100000, Stages));
        Assert.Equal(7, PlanLifeRule.Next(7, 0, 100000, Stages));
        Assert.False(PlanLifeRule.Afoot(-1, Stages.Length));
    }

    [Fact]
    public void TheStageStandingAtATickIsTheLastReachedByThen()
    {
        int[] reached = { 10, 20, 30 };
        Assert.Equal(-1, PlanLifeRule.ReachedAt(reached, 3, 9));
        Assert.Equal(0, PlanLifeRule.ReachedAt(reached, 3, 10));
        Assert.Equal(1, PlanLifeRule.ReachedAt(reached, 3, 29));
        Assert.Equal(2, PlanLifeRule.ReachedAt(reached, 3, 1000));
        Assert.Equal(1, PlanLifeRule.ReachedAt(reached, 2, 1000));
        Assert.Equal(2, PlanLifeRule.ReachedAt(reached, 9, 1000));
    }

    [Fact]
    public void OnlySomeoneWhoKnewIsToldItEnded()
    {
        Assert.True(PlanLifeRule.ToldEnded(true, 5, 5));
        Assert.False(PlanLifeRule.ToldEnded(true, 6, 5));
        Assert.False(PlanLifeRule.ToldEnded(true, -1, 5));
        Assert.False(PlanLifeRule.ToldEnded(false, 5, 9));
    }

    [Fact]
    public void OneAtATimeAndAWorldCap()
    {
        Assert.True(PlanLifeRule.MayMake(0, 3, 4));
        Assert.False(PlanLifeRule.MayMake(0, 4, 4));
        Assert.False(PlanLifeRule.MayMake(1, 0, 4));
        Assert.True(PlanLifeRule.MayMake(0, 99, 0));
    }
}
