using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The figures of docs/development/radio-data-links.md, "Joint research: the figures", and what its mock-up found with them.</summary>
public class JointWorkRuleTests
{
    static readonly JointWorkFigures Figures = new();
    /// <summary>The game's own research a work hour at normal speed: 0.00825 points a tick, 2,500 ticks.</summary>
    const double Normal = 0.00825 * 2500;

    [Fact]
    public void AStrangerAddsTwoFifthsAndAnOldFriendMore()
    {
        Assert.Equal(0.4, JointWorkRule.Share(0, Figures), 6);
        Assert.Equal(0.55, JointWorkRule.Share(1, Figures), 6);
        Assert.Equal(0.55, JointWorkRule.Share(7, Figures), 6);
    }

    [Fact]
    public void APartnerAddsMoreToWhatTheyAreGoodAt()
    {
        Assert.Equal(0, JointWorkRule.Extra(false, false, Figures), 6);
        Assert.Equal(0.55, JointWorkRule.Share(0, Figures, JointWorkRule.Extra(true, false, Figures)), 6);
        // The most a partner ever adds: a friend, in their own field, while they are taken up with it.
        Assert.Equal(0.75, JointWorkRule.Share(1, Figures, JointWorkRule.Extra(true, true, Figures)), 6);
    }

    [Fact]
    public void AProjectTheyAreGoodAtIsDoneNoLaterAndIsStillMostlyOurs()
    {
        JointWorkPlan With(double extra) => JointWorkRule.Plan(2000, 0, 0, 0, Normal, 8, _ => 40, Figures, extra)!.Value;
        Assert.True(With(0.2).HoursTogether <= With(0).HoursTogether);
        Assert.True(With(0.2).PartnerPoints <= Figures.most * 2000 + 1e-6);
    }

    [Fact]
    public void TrustCountsProjectsOfWorkAndStopsAtThree()
    {
        Assert.Equal(0, JointWorkRule.Trust(0, Figures));
        Assert.Equal(0.5, JointWorkRule.Trust(1.5, Figures), 6);
        Assert.Equal(1, JointWorkRule.Trust(9, Figures));
    }

    [Theory]
    [InlineData(100, 60.0, 60)]   // A project bought or given some of its progress: only what people did counts.
    [InlineData(40, 60.0, 40)]    // People who also worked on something else: only this project's gain counts.
    [InlineData(40, 0.0, 0)]      // Nobody at a bench: nothing to send.
    [InlineData(-5, 60.0, 0)]
    public void WorkIsTheSmallerOfTheTwoCounts(double gained, double done, double work) => Assert.Equal(work, JointWorkRule.Measured(gained, done), 6);

    [Fact]
    public void WhereNothingKeepsCountTheProjectsOwnGainStands() => Assert.Equal(40, JointWorkRule.Measured(40, null), 6);

    [Theory]
    [InlineData(1000, 50000)]
    [InlineData(5, 1000)]
    [InlineData(5000, 64000)]
    public void ARoundIsAsBigAsItsWork(double work, double kilobytes) => Assert.Equal(kilobytes, JointWorkRule.Kilobytes(work, Figures), 3);

    [Fact]
    public void ARoundNeverOutgrowsASatellitesMemory() => Assert.Equal(1280, JointWorkRule.RoundWork(5000, Figures), 6);

    [Fact]
    public void AHugeProjectCanStillSendARound() => Assert.Equal(1280, JointWorkRule.LeastWork(50000, Figures), 6);

    [Fact]
    public void TheTownTakesEightHoursToADayAndAHalf()
    {
        Assert.Equal(8, JointWorkRule.PartnerHours(100, 1000, Figures), 4);
        Assert.Equal(22, JointWorkRule.PartnerHours(250, 1000, Figures), 4);
        Assert.Equal(36, JointWorkRule.PartnerHours(900, 1000, Figures), 4);
    }

    [Fact]
    public void NoPartnerDoesMoreThanTwoFifthsOrGoesPastTheEnd()
    {
        Assert.Equal(400, JointWorkRule.Room(1000, 0, 0, Figures), 3);
        Assert.Equal(50, JointWorkRule.Room(1000, 100, 350, Figures), 3);
        Assert.Equal(20, JointWorkRule.Room(1000, 980, 0, Figures), 3);
        Assert.Equal(0, JointWorkRule.Room(1000, 600, 450, Figures), 3);
    }

    [Fact]
    public void WhatTheyAskIsNeverMoreThanAPartOfWhatTheySaved() => Assert.Equal(15, JointWorkRule.Ask(100, Figures), 4);

    /// <summary>The owner's one condition, "faster in the end": over the game's own range of costs, at three speeds of bench.</summary>
    [Theory]
    [InlineData(300)]
    [InlineData(600)]
    [InlineData(1000)]
    [InlineData(1600)]
    [InlineData(3000)]
    [InlineData(6000)]
    public void AJointProjectIsNeverMuchSlowerThanAlone(double cost)
    {
        foreach (double speed in new[] { 0.5, 1.0, 2.0 })
            foreach (double hoursAway in new[] { 6.0, 12.0, 30.0 })
            {
                JointWorkPlan plan = JointWorkRule.Plan(cost, 0, 0, 0, Normal * speed, 8, work => hoursAway + JointWorkRule.PartnerHours(work, cost, Figures), Figures)!.Value;
                Assert.True(plan.HoursTogether <= plan.HoursAlone + 4, $"{cost} at {speed}, {hoursAway} h: {plan}");
                Assert.True(plan.PartnerPoints <= 0.4 * cost + 1e-6, plan.ToString());
            }
    }

    [Fact]
    public void ALargeProjectIsDoneWellSooner()
    {
        JointWorkPlan plan = JointWorkRule.Plan(3000, 0, 0, 0, Normal, 8, work => 12 + JointWorkRule.PartnerHours(work, 3000, Figures), Figures)!.Value;
        Assert.InRange(plan.Saves, 0.15, 0.4);
        Assert.InRange(plan.Rounds, 2, 9);
    }

    [Fact]
    public void WithNoWayThroughItTakesAsLongAsAlone()
    {
        JointWorkPlan plan = JointWorkRule.Plan(1000, 0, 0, 1, Normal, 8, _ => null, Figures)!.Value;
        Assert.Equal(plan.HoursAlone, plan.HoursTogether, 3);
        Assert.Equal(0, plan.Rounds);
    }

    [Fact]
    public void WithNobodyAtTheBenchThereIsNothingToPlan() => Assert.Null(JointWorkRule.Plan(1000, 0, 0, 0, 0, 8, _ => 10, Figures));
}
