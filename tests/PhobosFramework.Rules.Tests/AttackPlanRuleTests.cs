using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class AttackPlanRuleTests
{
    static readonly PlanTimes Times = new(LookTicks: 100, GatherTicks: 200, GatherTicksPerHundredTiles: 50, RipeTicks: 300);

    [Fact]
    public void APlanLooksThenGathersThenIsRipe()
    {
        Assert.Equal(PlanStage.Look, AttackPlanRule.Next(PlanStage.Look, 0, 99, Times, 0f));
        Assert.Equal(PlanStage.Gather, AttackPlanRule.Next(PlanStage.Look, 0, 100, Times, 0f));
        Assert.Equal(PlanStage.Gather, AttackPlanRule.Next(PlanStage.Gather, 100, 299, Times, 0f));
        Assert.Equal(PlanStage.Ripe, AttackPlanRule.Next(PlanStage.Gather, 100, 300, Times, 0f));
    }

    [Fact]
    public void GatheringForAFarTargetTakesLonger()
    {
        Assert.Equal(200, AttackPlanRule.GatherTicks(Times, 0f));
        Assert.Equal(300, AttackPlanRule.GatherTicks(Times, 200f));
        Assert.Equal(200, AttackPlanRule.GatherTicks(Times, float.PositiveInfinity));
        Assert.Equal(PlanStage.Gather, AttackPlanRule.Next(PlanStage.Gather, 0, 299, Times, 200f));
        Assert.Equal(PlanStage.Ripe, AttackPlanRule.Next(PlanStage.Gather, 0, 300, Times, 200f));
    }

    [Fact]
    public void ARipePlanNobodyCallsOnStandsDown()
    {
        Assert.Equal(PlanStage.Ripe, AttackPlanRule.Next(PlanStage.Ripe, 0, 299, Times, 0f));
        Assert.Equal(PlanStage.StoodDown, AttackPlanRule.Next(PlanStage.Ripe, 0, 300, Times, 0f));
        Assert.Equal(PlanStage.Ripe, AttackPlanRule.Next(PlanStage.Ripe, 0, 100000, Times with { RipeTicks = -1 }, 0f));
    }

    [Fact]
    public void AnEndedPlanNeverChanges()
    {
        Assert.Equal(PlanStage.Struck, AttackPlanRule.Next(PlanStage.Struck, 0, 100000, Times, 0f));
        Assert.Equal(PlanStage.StoodDown, AttackPlanRule.Next(PlanStage.StoodDown, 0, 100000, Times, 0f));
        Assert.False(AttackPlanRule.Afoot(PlanStage.Struck));
        Assert.True(AttackPlanRule.Afoot(PlanStage.Ripe));
    }

    [Fact]
    public void OnePlanAtATimeForAFactionAndACapForTheWorld()
    {
        Assert.True(AttackPlanRule.MayMake(0, 3, 12));
        Assert.False(AttackPlanRule.MayMake(1, 3, 12));
        Assert.False(AttackPlanRule.MayMake(0, 12, 12));
        Assert.True(AttackPlanRule.MayMake(0, 50, 0));
    }

    [Fact]
    public void APictureShowsTheStageThatStoodWhenItWasTaken()
    {
        var stages = new[] { "Look", "Gather", "Ripe" };
        var ticks = new[] { 100, 300, 600 };
        Assert.Null(AttackPlanRule.StageAt(stages, ticks, 99));
        Assert.Equal(PlanStage.Look, AttackPlanRule.StageAt(stages, ticks, 100));
        Assert.Equal(PlanStage.Gather, AttackPlanRule.StageAt(stages, ticks, 599));
        Assert.Equal(PlanStage.Ripe, AttackPlanRule.StageAt(stages, ticks, 5000));
        Assert.Null(AttackPlanRule.StageAt(new[] { "Look", "Mustering" }, new[] { 0, 10 }, 20));
    }

    [Fact]
    public void OnlyAPlanTheColonyKnewOfAndThatStoodDownIsTold()
    {
        Assert.True(AttackPlanRule.ToldEnded(PlanStage.StoodDown, 50, 100));
        Assert.False(AttackPlanRule.ToldEnded(PlanStage.StoodDown, -1, 100));
        Assert.False(AttackPlanRule.ToldEnded(PlanStage.StoodDown, 150, 100));
        Assert.False(AttackPlanRule.ToldEnded(PlanStage.Struck, 50, 100));
    }

    [Fact]
    public void MeansLeftIsTheWeakerShare()
    {
        Assert.Equal(1.0, AttackPlanRule.MeansLeft(10, 10, 2, 2), 6);
        Assert.Equal(0.5, AttackPlanRule.MeansLeft(10, 10, 2, 1), 6);
        Assert.Equal(0.3, AttackPlanRule.MeansLeft(10, 3, 2, 2), 6);
        Assert.Equal(1.0, AttackPlanRule.MeansLeft(0, 0, 0, 0), 6);
        Assert.Equal(1.0, AttackPlanRule.MeansLeft(10, 12, 0, 0), 6);
        Assert.Equal(0.0, AttackPlanRule.MeansLeft(10, -2, 0, 0), 6);
    }

    [Fact]
    public void ASlipIsThatShareOfGathering()
    {
        Assert.Equal(50, AttackPlanRule.Slip(0.25, 200));
        Assert.Equal(0, AttackPlanRule.Slip(-0.1, 200));
        Assert.Equal(200, AttackPlanRule.Slip(3, 200));
        Assert.Equal(0, AttackPlanRule.Slip(double.NaN, 200));
    }

    [Fact]
    public void AGatheringPlanStartsLaterAndARipeOneGathersAgain()
    {
        Assert.Equal(1050, AttackPlanRule.SlippedSince(PlanStage.Gather, 1000, 2000, 50, 200));
        Assert.Equal(2000, AttackPlanRule.SlippedSince(PlanStage.Gather, 1000, 2000, 5000, 200));
        Assert.Equal(1850, AttackPlanRule.SlippedSince(PlanStage.Ripe, 1000, 2000, 50, 200));
        Assert.Equal(2000, AttackPlanRule.SlippedSince(PlanStage.Ripe, 1000, 2000, 500, 200));
        Assert.Equal(1000, AttackPlanRule.SlippedSince(PlanStage.Gather, 1000, 2000, 0, 200));
        Assert.True(AttackPlanRule.TooWeak(0.4, 0.5));
        Assert.False(AttackPlanRule.TooWeak(0.5, 0.5));
    }

    [Fact]
    public void WhatIsToldAddsUp()
    {
        PlanTold told = PlanTold.Sender | PlanTold.Target;
        Assert.True(told.HasFlag(PlanTold.Sender));
        Assert.False(told.HasFlag(PlanTold.Cause));
        Assert.Equal(3, (int)told);
    }
}
