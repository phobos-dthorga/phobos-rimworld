using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class QuarryRuleTests
{
    // The Fossor's figures as its Def writes them [A]: 17.4 t of machine, 3.9 t of counterweight 2.6 m behind, edges 2.2 m ahead and 1.5 m aside,
    // 6 t of hydraulic lift.
    static readonly BalanceSpec Fossor = new(17.4, 1.8, 1.2, 3.9, 2.6, 6.0, 2.7);

    [Fact]
    public void AMachineHitsAsAnOrdinaryMinerTimesItsGround()
    {
        // One tick at rate 1 by an ordinary hand, full power, sharp: a pick's 0.8 on natural rock, 0.4 on anything else.
        Assert.Equal(0.8, QuarryRule.MiningDamage(1, 1, 1, 1, 1, naturalRock: true), 9);
        Assert.Equal(0.4, QuarryRule.MiningDamage(1, 1, 1, 1, 1, naturalRock: false), 9);
        // A breaker in granite (5) for a second (60 ticks): five miners' worth.
        Assert.Equal(0.8 * 60 * 5, QuarryRule.MiningDamage(60, 5, 1, 1, 1, true), 9);
        // Half power and half sharp: a quarter; more than full never hits harder.
        Assert.Equal(0.8 * 60 * 5 * 0.25, QuarryRule.MiningDamage(60, 5, 1, 0.5, 0.5, true), 9);
        Assert.Equal(QuarryRule.MiningDamage(60, 5, 1, 1, 1, true), QuarryRule.MiningDamage(60, 5, 1, 4, 3, true), 9);
    }

    [Fact]
    public void NoTicksRatePacePowerOrEdgeIsNoDamage()
    {
        Assert.Equal(0, QuarryRule.MiningDamage(0, 5, 1, 1, 1, true));
        Assert.Equal(0, QuarryRule.MiningDamage(60, 0, 1, 1, 1, true));
        Assert.Equal(0, QuarryRule.MiningDamage(60, 5, 0, 1, 1, true));
        Assert.Equal(0, QuarryRule.MiningDamage(60, 5, 1, 0, 1, true));
        Assert.Equal(0, QuarryRule.MiningDamage(60, 5, 1, 1, 0, true));
    }

    [Fact]
    public void TheYieldIsTheDriversLessTheMachinesLoss()
    {
        // A blow inside the face: 0.9 of it counts towards the yield.
        Assert.Equal(90, QuarryRule.YieldDamage(100, 500), 9);
        // The last blow counts only what the face had left, so a whole face sums to 0.9 of its health, however it is cut.
        Assert.Equal(27, QuarryRule.YieldDamage(100, 30), 9);
        double total = 0, left = 1000;
        while (left > 0)
        {
            total += QuarryRule.YieldDamage(240, left);
            left -= 240;
        }
        Assert.Equal(900, total, 9);
        Assert.Equal(0, QuarryRule.YieldDamage(0, 30));
        Assert.Equal(0, QuarryRule.YieldDamage(50, 0));
    }

    [Fact]
    public void ABlowFinishesAFaceOnlyWhenItIsEnough()
    {
        Assert.True(QuarryRule.Finishes(100, 100));
        Assert.True(QuarryRule.Finishes(100, 40));
        Assert.False(QuarryRule.Finishes(100, 101));
        Assert.False(QuarryRule.Finishes(0, 0));
    }

    [Fact]
    public void TheHousesDirectionIsCountedFromTheTracksFrontEitherWay()
    {
        Assert.Equal(0, QuarryRule.DegreesFromFront(90, 90), 9);
        Assert.Equal(90, QuarryRule.DegreesFromFront(0, 90), 9);
        Assert.Equal(90, QuarryRule.DegreesFromFront(180, 90), 9);
        Assert.Equal(180, QuarryRule.DegreesFromFront(270, 90), 9);
        Assert.Equal(20, QuarryRule.DegreesFromFront(350, 10), 9);
    }

    [Fact]
    public void SoftGroundIsLessFirm()
    {
        Assert.Equal(1, QuarryRule.Firmness(0), 9);
        Assert.Equal(1, QuarryRule.Firmness(10), 9);
        Assert.Equal(0.9, QuarryRule.Firmness(25), 9);
        Assert.Equal(0.8, QuarryRule.Firmness(40), 9);
        Assert.Equal(0.8, QuarryRule.Firmness(300), 9);
    }

    [Fact]
    public void TheArmLiftsLessOverTheSideAndFarOutThanOverTheFront()
    {
        double front = QuarryRule.SafeLiftKilograms(Fossor, 7, 0, 90);
        double side = QuarryRule.SafeLiftKilograms(Fossor, 7, 90, 90);
        double near = QuarryRule.SafeLiftKilograms(Fossor, 3, 90, 90);
        Assert.True(side < front);
        Assert.True(near >= side);
        // Its hydraulics cap it close in: 87 % of 6 t, less the 90 kg bucket.
        Assert.Equal(0.87 * 6000 - 90, near, 6);
        // Over the side at 7 m the tipping chart rules: 75 % of what would tip it, the boom and arm pulling halfway out, less the bucket.
        double tipping = (17.4 * 1.2 + 3.9 * (2.6 + 1.2) - 2.7 * (3.5 - 1.2)) / (7 - 1.2);
        Assert.Equal(0.75 * tipping * 1000 - 90, side, 6);
        // Soft ground draws the edge in and lifts less.
        Assert.True(QuarryRule.SafeLiftKilograms(Fossor, 7, 90, 90, firmness: 0.8) < side);
    }

    [Fact]
    public void ABucketfulIsJudgedWithItsTool()
    {
        Assert.Equal(BalanceVerdict.CanLift, QuarryRule.Judge(Fossor, 5, 90, 90, 25));
        double safeKg = BalanceRule.SafeLoad(Fossor, 5, 90) * 1000;
        Assert.Equal(BalanceVerdict.AtLimit, QuarryRule.Judge(Fossor, 5, 90, 90, 0.95 * safeKg - 90));
        Assert.Equal(BalanceVerdict.CannotLift, QuarryRule.Judge(Fossor, 5, 90, 90, safeKg));
    }

    [Fact]
    public void WhatGoesIntoTheTruckIsBoundByTheLiftAndTheRoom()
    {
        // Forty steel at half a kilo, room for 12 kg: 24 go in, the rest stays where it fell.
        Assert.Equal(24, QuarryRule.CountIntoTruck(40, 0.5, 5000, 12));
        // A chunk heavier than the room: none.
        Assert.Equal(0, QuarryRule.CountIntoTruck(1, 25, 5000, 20));
        // Plenty of room and lift: the whole yield.
        Assert.Equal(1, QuarryRule.CountIntoTruck(1, 25, 5000, 2000));
        // Nothing liftable at that reach: none, whatever the room.
        Assert.Equal(0, QuarryRule.CountIntoTruck(40, 0.5, 0, 2000));
    }
}
