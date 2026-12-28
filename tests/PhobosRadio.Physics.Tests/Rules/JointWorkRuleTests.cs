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

    /// <summary>A log asked for never holds the next round up: it is ready by the time there is work enough to send.</summary>
    [Theory]
    [InlineData(600)]
    [InlineData(3000)]
    [InlineData(10000)]
    public void ALogIsKeptNoLongerThanTheNextRoundTakesToGather(double cost)
    {
        double gather = JointWorkRule.GatherHours(cost, 0, Normal, 8, Figures), kept = JointWorkRule.WatchHours(48, gather, Figures);
        Assert.Equal(JointWorkRule.LeastWork(cost, Figures) / (Normal * 8 / 24), gather, 6);
        Assert.InRange(kept, Figures.watchLeastHours, Math.Max(Figures.watchLeastHours, gather));
        Assert.InRange(kept, 0, 48);
    }

    [Fact]
    public void ALogIsKeptForItsWholeTimeWhenNoRoundWaits()
    {
        Assert.Equal(48, JointWorkRule.WatchHours(48, null, Figures), 6);
        Assert.Equal(6, JointWorkRule.WatchHours(48, 0, Figures), 6);
        // A log shorter than the least stays as short as it is.
        Assert.Equal(3, JointWorkRule.WatchHours(3, 0, Figures), 6);
    }

    [Fact]
    public void WorkGatheredAlreadyBringsTheNextRoundNearer()
    {
        Assert.Equal(0, JointWorkRule.GatherHours(1000, 100, Normal, 8, Figures), 6);
        Assert.True(JointWorkRule.GatherHours(1000, 50, Normal, 8, Figures) < JointWorkRule.GatherHours(1000, 0, Normal, 8, Figures));
        Assert.Equal(0, JointWorkRule.GatherHours(1000, 0, 0, 8, Figures), 6);
    }

    [Theory]
    [InlineData(200, 1.1, 25)]   // rice: 36 would be worth it, 25 is the most
    [InlineData(200, 4.0, 10)]
    [InlineData(200, 18.0, 2)]
    [InlineData(200, 40.0, 1)]
    [InlineData(200, 41.0, 0)]   // a single one is worth more than a sample
    [InlineData(49, 1.1, 0)]     // more than half of what there is
    [InlineData(50, 1.1, 25)]
    [InlineData(0, 1.1, 0)]
    public void ASampleIsAFewAndNeverMoreThanHalf(int have, double price, int count) => Assert.Equal(count, JointWorkRule.SampleCount(have, price, 40, 25));

    [Fact]
    public void TheirOwnPeopleGetBetterUpToAPoint()
    {
        Assert.Equal(0, JointWorkRule.HelperLevels(0, Figures));
        Assert.Equal(2, JointWorkRule.HelperLevels(1, Figures));
        Assert.Equal(4, JointWorkRule.HelperLevels(2, Figures));
        Assert.Equal(4, JointWorkRule.HelperLevels(9, Figures));
    }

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

    [Fact]
    public void ReadOutByVoiceARoundHoldsAsMuchAsSomebodyCanRead()
    {
        Assert.Equal(400, JointWorkRule.RoundWork(5000, Figures, Figures.voiceMostWork));
        Assert.Equal(150, JointWorkRule.RoundWork(150, Figures, Figures.voiceMostWork));
        // A big project never needs a round too big to be read.
        Assert.Equal(400, JointWorkRule.LeastWork(20000, Figures, Figures.voiceMostWork));
        Assert.Equal(60, JointWorkRule.LeastWork(600, Figures, Figures.voiceMostWork), 3);
    }

    [Fact]
    public void ReadingOutTakesLongerForMoreAndNeverLessThanAnHour()
    {
        Assert.Equal(4, JointWorkRule.VoiceHours(400, Figures), 6);
        Assert.Equal(1, JointWorkRule.VoiceHours(10, Figures), 6);
        Assert.Equal(1, JointWorkRule.VoiceHours(0, Figures), 6);
    }

    [Fact]
    public void AVisitorWhoStaysMakesAProjectFaster()
    {
        double Away(double work) => 2 * JointWorkRule.VoiceHours(work, Figures) + JointWorkRule.PartnerHours(work, 1200, Figures);
        JointWorkPlan plan = JointWorkRule.Plan(1200, 0, 0, 0, 20.6, 8, work => Away(work), Figures, Figures.fieldShare, Figures.voiceMostWork)!.Value;
        Assert.True(plan.Rounds > 0);
        Assert.True(plan.Saves > 0);
    }

    [Fact]
    public void FiguresDisagreeNowAndThenAndOnlyWhereItCouldHelp()
    {
        Assert.True(JointWorkRule.Disagrees(2, false, 100, 0.1, Figures));
        Assert.False(JointWorkRule.Disagrees(2, false, 100, 0.2, Figures));
        // Not in the first round, not twice running, and not when they have done their part.
        Assert.False(JointWorkRule.Disagrees(1, false, 100, 0, Figures));
        Assert.False(JointWorkRule.Disagrees(5, true, 100, 0, Figures));
        Assert.False(JointWorkRule.Disagrees(5, false, 0, 0, Figures));
    }

    [Fact]
    public void RunningTheWorkAgainGivesMoreThanItCosts()
    {
        // The same round twice over: what the check takes at the bench, and what the next one gains by it.
        double work = 100, cost = JointWorkRule.Ask(work * JointWorkRule.Share(1, Figures, JointWorkRule.Extra(true, true, Figures)), Figures);
        Assert.True(work * Figures.nextShare > cost, $"{work * Figures.nextShare} for {cost}");
        Assert.True(JointWorkRule.Share(1, Figures, JointWorkRule.Extra(true, true, Figures) + Figures.nextShare) < 1);
    }

    [Fact]
    public void APartnerAsksBeforeTheyCloseTheFile()
    {
        Assert.Equal(JointQuiet.Waits, JointWorkRule.Quiet(14.9, null, false, Figures));
        Assert.Equal(JointQuiet.Asks, JointWorkRule.Quiet(15, null, false, Figures));
        // However long it has been, they ask first.
        Assert.Equal(JointQuiet.Asks, JointWorkRule.Quiet(400, null, false, Figures));
        Assert.Equal(JointQuiet.Waits, JointWorkRule.Quiet(400, 9.9, false, Figures));
        Assert.Equal(JointQuiet.Closes, JointWorkRule.Quiet(25, 10, false, Figures));
    }

    [Fact]
    public void OneUsedToSlowRoadsWaitsTwiceAsLong()
    {
        Assert.Equal(JointQuiet.Waits, JointWorkRule.Quiet(29, null, true, Figures));
        Assert.Equal(JointQuiet.Asks, JointWorkRule.Quiet(30, null, true, Figures));
        Assert.Equal(JointQuiet.Waits, JointWorkRule.Quiet(45, 15, true, Figures));
        Assert.Equal(JointQuiet.Closes, JointWorkRule.Quiet(50, 20, true, Figures));
        Assert.Equal(5, JointWorkRule.QuietLeft(15, true, Figures), 6);
        Assert.Equal(0, JointWorkRule.QuietLeft(15, false, Figures), 6);
    }

    [Fact]
    public void AClosedFileCostsALittleTrustAndNeverAllOfIt()
    {
        Assert.Equal(2.75, JointWorkRule.AfterQuiet(12, Figures), 6);
        Assert.Equal(0.75, JointWorkRule.AfterQuiet(1, Figures), 6);
        Assert.Equal(0, JointWorkRule.AfterQuiet(0.1, Figures), 6);
        Assert.True(JointWorkRule.Trust(JointWorkRule.AfterQuiet(12, Figures), Figures) > 0.9);
    }
}
