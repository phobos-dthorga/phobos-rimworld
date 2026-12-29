using Phobos.Submarines.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>A bought boat sailed home by her seller's crew: where she is, what the crew does next, what it costs and how long the way back takes (slice sub-so-s3).</summary>
public class VesselBringRuleTests
{
    const int Day = 60000, Hour = 2500, Wait = 10 * Day;

    [Theory]
    [InlineData(-1, -1, false, false, BringStage.None)]
    [InlineData(5000, -1, false, false, BringStage.Coming)]
    [InlineData(5000, 6000, false, false, BringStage.LyingOff)]
    [InlineData(5000, -1, true, false, BringStage.GoingBack)]
    [InlineData(5000, -1, false, true, BringStage.SailingIn)]
    public void WhereSheIsComesFromWhatIsKept(int arrives, int lyingSince, bool goingBack, bool onTheMap, BringStage stage) =>
        Assert.Equal(stage, VesselBringRule.Stage(arrives, lyingSince, goingBack, onTheMap));

    static BringStep Next(BringStage stage, int now, int arrives = 6 * Day, int lyingSince = -1, bool enemies = false, bool takes = true, bool town = true) =>
        VesselBringRule.Next(stage, now, arrives, lyingSince, Wait, enemies, takes, town);

    [Fact]
    public void SheSailsOnUntilHerDayAndThenComesIn()
    {
        Assert.Equal(BringStep.Wait, Next(BringStage.Coming, (6 * Day) - 1));
        Assert.Equal(BringStep.ComeIn, Next(BringStage.Coming, 6 * Day));
    }

    [Fact]
    public void AHarbourThatCannotTakeHerHasHerLieOff() => Assert.Equal(BringStep.LieOff, Next(BringStage.Coming, 6 * Day, takes: false));

    [Fact]
    public void LyingOffSheComesInAsSoonAsAMooringIsFree() =>
        Assert.Equal(BringStep.ComeIn, Next(BringStage.LyingOff, 6 * Day + Wait + Hour, lyingSince: 6 * Day));

    [Fact]
    public void LyingOffForAllHerDaysSheIsTakenBack()
    {
        Assert.Equal(BringStep.Wait, Next(BringStage.LyingOff, 6 * Day + Wait - Hour, lyingSince: 6 * Day, takes: false));
        Assert.Equal(BringStep.GiveUp, Next(BringStage.LyingOff, 6 * Day + Wait, lyingSince: 6 * Day, takes: false));
    }

    [Fact]
    public void WithNoTownToGoBackToTheyWaitForAsLongAsItTakes() =>
        Assert.Equal(BringStep.Wait, Next(BringStage.LyingOff, 6 * Day + 5 * Wait, lyingSince: 6 * Day, takes: false, town: false));

    [Theory]
    [InlineData(BringStage.Coming, -1)]
    [InlineData(BringStage.LyingOff, 6 * Day)]
    public void EnemiesTurnHerBackWhereverSheIsAtSea(BringStage stage, int lyingSince) =>
        Assert.Equal(BringStep.TurnBack, Next(stage, 6 * Day, lyingSince: lyingSince, enemies: true));

    [Fact]
    public void OnTheWayBackNothingChangesUntilSheIsThere()
    {
        Assert.Equal(BringStep.Wait, Next(BringStage.GoingBack, 6 * Day - 1, enemies: true));
        Assert.Equal(BringStep.BackAtTown, Next(BringStage.GoingBack, 6 * Day, enemies: true));
    }

    [Theory]
    [InlineData(BringStage.None)]
    [InlineData(BringStage.SailingIn)]
    public void AtTheTownOrInTheHarbourNoHourlyStepIsHers(BringStage stage) => Assert.Equal(BringStep.Wait, Next(stage, 60 * Day, enemies: true));

    [Theory]
    [InlineData(true, false, true, true, true, BringRefusal.None)]
    [InlineData(false, true, false, false, false, BringRefusal.NotWaiting)]
    [InlineData(true, true, false, false, false, BringRefusal.Held)]
    [InlineData(true, false, false, false, false, BringRefusal.NoHarbour)]
    [InlineData(true, false, true, false, false, BringRefusal.NoSeaWay)]
    [InlineData(true, false, true, true, false, BringRefusal.Silver)]
    public void TheFirstReasonIsTheOneSaid(bool waiting, bool held, bool harbour, bool seaWay, bool silver, BringRefusal refusal) =>
        Assert.Equal(refusal, VesselBringRule.Refusal(waiting, held, harbour, seaWay, silver));

    [Theory]
    [InlineData(2000, 0, 2000)]
    [InlineData(2000, 2000, 0)]
    [InlineData(2000, 3000, 0)]
    [InlineData(2500, 2000, 500)]
    [InlineData(0, 0, 0)]
    public void WhatEnemiesTurnedBackCountsTowardTheNext(int fee, int paid, int owed) => Assert.Equal(owed, VesselBringRule.Owed(fee, paid));

    [Fact]
    public void TheWayBackIsAsLongAsSheHasSailed()
    {
        // Two days out of six: two days back. Off the harbour: all six. Turned back in her first minutes: an hour.
        Assert.Equal(2 * Day, VesselBringRule.WayBack(6 * Day, arrives: 6 * Day, now: 2 * Day, Hour));
        Assert.Equal(6 * Day, VesselBringRule.WayBack(6 * Day, arrives: 6 * Day, now: 9 * Day, Hour));
        Assert.Equal(Hour, VesselBringRule.WayBack(6 * Day, arrives: 6 * Day, now: 100, Hour));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(60000, 1)]
    [InlineData(60001, 2)]
    [InlineData(330000, 6)]
    public void AVoyageIsSaidInWholeDaysRoundedUp(int ticks, int days) => Assert.Equal(days, VesselBringRule.Days(ticks, Day));
}
