using Phobos.Submarines.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>A vessel built to order: her days, stages, the parts of her price, what stops work, goods toward it and what comes back (slice sub-so-s2).</summary>
public class VesselOrderRuleTests
{
    const int Day = 60000, Price = 105000;
    static readonly double[] Work = { 10, 50, 40, 40, 30 };
    static readonly double[] Shares = { 0, 0.2, 0.2, 0, 0.3 };
    static readonly long[] Ends = VesselOrderRule.StageEnds(60L * Day, Work);
    static readonly int[] Parts = VesselOrderRule.Parts(Price, 0.3, Shares);

    [Theory]
    [InlineData(0.0, 60)]
    [InlineData(0.1, 54)]
    [InlineData(0.2, 48)]
    [InlineData(0.3, 42)]
    [InlineData(5.0, 6)]
    [InlineData(double.NaN, 60)]
    public void AShipyardHallSavesItsShareOfTheDays(double saves, int days) => Assert.Equal(days, VesselOrderRule.BuildDays(60, saves));

    [Fact]
    public void HerStagesEndOnTheDaysTheRecordGives()
    {
        Assert.Equal(new long[] { 3, 21, 35, 49, 60 }, System.Array.ConvertAll(Ends, static end => end / Day));
        Assert.Equal(60L * Day, Ends[4]);
    }

    [Fact]
    public void WithALargeHallEveryStageIsShorterByTheSameShare()
    {
        long[] ends = VesselOrderRule.StageEnds(42L * Day, Work);
        Assert.Equal(new long[] { 2, 14, 24, 34, 42 }, System.Array.ConvertAll(ends, static end => end / Day));
    }

    [Fact]
    public void ThePriceIsPaidInFourPartsThatAddUp()
    {
        Assert.Equal(new[] { 31500, 0, 21000, 21000, 0, 31500 }, Parts);
        Assert.Equal(new[] { 33, 0, 22, 22, 0, 34 }, VesselOrderRule.Parts(111, 0.3, Shares));
    }

    [Theory]
    [InlineData(-1, 31500)]
    [InlineData(0, 31500)]
    [InlineData(1, 52500)]
    [InlineData(2, 73500)]
    [InlineData(3, 73500)]
    [InlineData(4, 105000)]
    public void WhatMustBePaidBeforeWorkPassesAStage(int stage, int due) => Assert.Equal(due, VesselOrderRule.DueBy(Parts, stage));

    [Fact]
    public void TheNextPaymentIsTheFirstNotCovered()
    {
        Assert.Equal((31500, 0L, -1), VesselOrderRule.NextPayment(Ends, Parts, 0));
        Assert.Equal((21000, Ends[1], 1), VesselOrderRule.NextPayment(Ends, Parts, 31500));
        // Goods brought early count toward the parts still to pay.
        Assert.Equal((11000, Ends[1], 1), VesselOrderRule.NextPayment(Ends, Parts, 41500));
        Assert.Equal((31500, Ends[4], 4), VesselOrderRule.NextPayment(Ends, Parts, 73500));
        Assert.Null(VesselOrderRule.NextPayment(Ends, Parts, Price));
    }

    [Fact]
    public void WorkStopsAtTheStageWhosePartIsNotPaid()
    {
        long gate = VesselOrderRule.Gate(Ends, Parts, 31500);
        Assert.Equal(Ends[1], gate);
        Assert.Equal(Ends[1], VesselOrderRule.Advance(Ends[1] - 100, 2500, gate, held: false));
        Assert.Equal(Ends[1] - 100, VesselOrderRule.Advance(Ends[1] - 100, 2500, gate, held: true));
        Assert.Equal(Ends[4], VesselOrderRule.Gate(Ends, Parts, Price));
        Assert.Equal(5000, VesselOrderRule.Advance(2500, 2500, gate, held: false));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5 * Day, 1)]
    [InlineData(22 * Day, 2)]
    [InlineData(59 * Day, 4)]
    [InlineData(60 * Day, 5)]
    public void TheStageInWork(int worked, int stage) => Assert.Equal(stage, VesselOrderRule.StageAt(Ends, worked));

    [Fact]
    public void HowAnOrderStands()
    {
        Assert.Equal(OrderStanding.Working, VesselOrderRule.Standing(Ends, Parts, 10 * Day, 31500, enemies: false));
        Assert.Equal(OrderStanding.Held, VesselOrderRule.Standing(Ends, Parts, 10 * Day, 31500, enemies: true));
        Assert.Equal(OrderStanding.PaymentDue, VesselOrderRule.Standing(Ends, Parts, Ends[1], 31500, enemies: false));
        Assert.Equal(OrderStanding.Working, VesselOrderRule.Standing(Ends, Parts, Ends[1], 52500, enemies: false));
        // Built, and the last part not paid: she is not handed over.
        Assert.Equal(OrderStanding.PaymentDue, VesselOrderRule.Standing(Ends, Parts, Ends[4], 73500, enemies: false));
        Assert.Equal(OrderStanding.Ready, VesselOrderRule.Standing(Ends, Parts, Ends[4], Price, enemies: false));
        // Paid in full early: still in work until she is built.
        Assert.Equal(OrderStanding.Working, VesselOrderRule.Standing(Ends, Parts, 30 * Day, Price, enemies: false));
    }

    [Theory]
    [InlineData(0, 31500, 52500)]
    [InlineData(40000, 71500, 12500)]
    [InlineData(52500, 84000, 0)]
    [InlineData(0, 100000, 5000)]
    [InlineData(0, 105000, 0)]
    public void GoodsPayUpToHalfAndNeverMoreThanIsOwed(int goodsPaid, int paid, int room) =>
        Assert.Equal(room, VesselOrderRule.GoodsRoom(Price, 0.5, goodsPaid, paid));

    [Theory]
    [InlineData(1900.9, 52500, 1900)]
    [InlineData(60000.0, 52500, 52500)]
    [InlineData(-5.0, 52500, 0)]
    public void GoodsCountForTheirWorthUpToTheRoom(double worth, int room, int credit) => Assert.Equal(credit, VesselOrderRule.GoodsCredit(worth, room));

    [Fact]
    public void AWaitRunsOutAfterItsDays()
    {
        Assert.False(VesselOrderRule.Over(-1, 100 * Day, 15, Day));
        Assert.False(VesselOrderRule.Over(10 * Day, 24 * Day, 15, Day));
        Assert.True(VesselOrderRule.Over(10 * Day, 25 * Day, 15, Day));
        Assert.Equal(15, VesselOrderRule.DaysLeft(-1, 0, 15, Day));
        Assert.Equal(1, VesselOrderRule.DaysLeft(10 * Day, 24 * Day + 1, 15, Day));
        Assert.Equal(0, VesselOrderRule.DaysLeft(10 * Day, 30 * Day, 15, Day));
    }

    [Theory]
    // In the first stage, 160 of 170 parts of the work are not begun: more than was paid, so all of it comes back.
    [InlineData(0, 31500, 31500)]
    // In the third, 70 of 170: 43,235.
    [InlineData(2, 73500, 43235)]
    [InlineData(4, 73500, 0)]
    [InlineData(5, 105000, 0)]
    public void WhatComesBackWhenHerYardIsLost(int stage, int paid, int back) => Assert.Equal(back, VesselOrderRule.Refund(Price, Work, stage, paid));
}
