using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class InsuranceRuleTests
{
    static readonly EconomyFigures F = new() { insuranceLine = 0.85f, insuranceMargin = 0.25f, insuranceLeastLoss = 0.02f, insuranceHistory = 12, insuranceHistoryLeast = 4, harvestPerPerson = 4f };

    static EconomyPlace Town(params float[] shares)
    {
        var place = new EconomyPlace();
        place.shares.AddRange(shares);
        place.shareNow = shares.Length > 0 ? shares[^1] : -1f;
        return place;
    }

    [Fact]
    public void RiskIsTheShareOfQuadrumsBelowTheLineAndTheMeanLossThen()
    {
        var shares = new List<float> { 1f, 0.65f, 1.1f, 0.75f };
        Assert.Equal(0.5, InsuranceRule.Risk(shares, F), 6);
        // Shortfalls of 0.2 and 0.1 below the 0.85 line.
        Assert.Equal(0.15, InsuranceRule.MeanLoss(shares, F), 5);
        Assert.Equal(0.075, InsuranceRule.ExpectedLoss(shares, F), 5);
    }

    [Fact]
    public void APastWithNoBadHarvestStillPaysTheFloor()
    {
        var shares = new List<float> { 1f, 1.1f, 0.95f, 1.2f };
        Assert.Equal(0, InsuranceRule.Risk(shares, F));
        Assert.Equal(0.02, InsuranceRule.ExpectedLoss(shares, F), 6);
        Assert.Equal(1000 * 0.02 * 1.25, InsuranceRule.Premium(1000, shares, F), 4);
    }

    [Fact]
    public void ThePremiumIsTheExpectedLossWithTheMargin()
    {
        var shares = new List<float> { 1f, 0.65f, 1.1f, 0.75f };
        Assert.Equal(400 * 0.075 * 1.25, InsuranceRule.Premium(400, shares, F), 4);
    }

    [Fact]
    public void AClaimIsTheShortfallOnTheCover()
    {
        Assert.Equal(400 * 0.25, InsuranceRule.Claim(400, 0.6f, F), 3);
        Assert.Equal(0, InsuranceRule.Claim(400, 0.9f, F));
        Assert.Equal(0, InsuranceRule.Claim(400, -1f, F));
    }

    [Fact]
    public void AStrainedPoolPaysInPart()
    {
        Assert.Equal(1, InsuranceRule.PaidShare(500, 200));
        Assert.Equal(0.25, InsuranceRule.PaidShare(50, 200), 6);
        Assert.Equal(0, InsuranceRule.PaidShare(0, 200));
        Assert.Equal(1, InsuranceRule.PaidShare(0, 0));
    }

    [Fact]
    public void ATownIsOfferedCoverOnlyAfterAYearAndTakesItOnlyOutOfHardTimes()
    {
        var pools = new Dictionary<string, EconomyPlace>();
        EconomyPlace Pool(string key) => pools.TryGetValue(key, out var p) ? p : pools[key] = new EconomyPlace { key = key };
        var young = Town(1f, 1f, 1f, 1f);
        var hard = Town(1f, 1f, 1f, 1f, 0.5f);
        hard.run = new VerdictRun(EconomyVerdict.Recession, 2, 0);
        var ready = Town(1f, 1f, 1f, 1f, 1f);
        InsuranceRule.Towns(new[] { new InsuredTown(young, 50, "f1"), new InsuredTown(hard, 50, "f1"), new InsuredTown(ready, 50, "f1") }, Pool, F);
        Assert.False(young.insured);
        Assert.False(hard.insured);
        Assert.True(ready.insured);
        // 50 people at 4 silver: 200 of cover, at the floor's 0.02 and the margin, 5 silver.
        Assert.Equal(-5, ready.now.cover, 4);
        Assert.Equal(5, Pool("f1").reserve, 4);
    }

    [Fact]
    public void APoolPaysItsClaimsOnlyFromWhatItHoldsAndNeverCreatesSilver()
    {
        var pools = new Dictionary<string, EconomyPlace>();
        EconomyPlace Pool(string key) => pools.TryGetValue(key, out var p) ? p : pools[key] = new EconomyPlace { key = key };
        Pool("f1").reserve = 10;
        var hit = Town(1f, 1f, 1f, 1f, 0.35f);
        hit.insured = true;
        var other = Town(1f, 1f, 1f, 1f, 0.35f);
        other.insured = true;
        var turns = InsuranceRule.Towns(new[] { new InsuredTown(hit, 50, "f1"), new InsuredTown(other, 50, "f1") }, Pool, F);
        InsuranceTurn turn = turns["f1"];
        // Each claims 200 × 0.5 = 100; the pool holds its 10 and the two premiums of 5.
        Assert.Equal(200, turn.Claims, 3);
        Assert.Equal(20, turn.Paid, 3);
        Assert.Equal(0.1, turn.PaidShare, 4);
        Assert.Equal(0, Pool("f1").reserve, 6);
        Assert.Equal(hit.paidOut + other.paidOut, turn.Paid, 6);
        Assert.Equal(-5 + 10, hit.now.cover, 4);
    }

    [Fact]
    public void APoolHandsItsSurplusAboveItsReserveBackToItsPayers()
    {
        var f = new EconomyFigures { insuranceLine = 0.85f, insuranceMargin = 0.25f, insuranceLeastLoss = 0.02f, insuranceHistoryLeast = 4, insuranceReserveQuadrums = 8, harvestPerPerson = 4f };
        var pools = new Dictionary<string, EconomyPlace>();
        EconomyPlace Pool(string key) => pools.TryGetValue(key, out var p) ? p : pools[key] = new EconomyPlace { key = key };
        Pool("f1").reserve = 100;
        var big = Town(1f, 1f, 1f, 1f, 1f);
        big.insured = true;
        var small = Town(1f, 1f, 1f, 1f, 1f);
        small.insured = true;
        InsuranceTurn turn = InsuranceRule.Towns(new[] { new InsuredTown(big, 150, "f1"), new InsuredTown(small, 50, "f1") }, Pool, f)["f1"];
        // Premiums of 15 and 5; the pool keeps 8 quadrums' (160) and holds 120, so nothing goes back yet.
        Assert.Equal(0, turn.Returned);
        Pool("f1").reserve = 500;
        big.now.Clear();
        small.now.Clear();
        turn = InsuranceRule.Towns(new[] { new InsuredTown(big, 150, "f1"), new InsuredTown(small, 50, "f1") }, Pool, f)["f1"];
        // It holds 520 against 160: 360 goes back, three parts to the town that paid three times as much.
        Assert.Equal(360, turn.Returned, 3);
        Assert.Equal(160, Pool("f1").reserve, 3);
        Assert.Equal(-15 + 270, big.now.cover, 3);
        Assert.Equal(-5 + 90, small.now.cover, 3);
    }

    [Fact]
    public void OverAPastPricedFromItselfTheInsuredPayMoreThanTheyGet()
    {
        // The same past, quadrum after quadrum: what was paid in stays above what was paid out, by the margin.
        float[] year = { 1f, 0.6f, 1.1f, 0.9f };
        var pools = new Dictionary<string, EconomyPlace>();
        EconomyPlace Pool(string key) => pools.TryGetValue(key, out var p) ? p : pools[key] = new EconomyPlace { key = key };
        var town = Town(year);
        for (int quadrum = 0; quadrum < 40; quadrum++)
        {
            float share = year[quadrum % 4];
            town.shares.Add(share);
            while (town.shares.Count > F.insuranceHistory) town.shares.RemoveAt(0);
            town.shareNow = share;
            InsuranceRule.Towns(new[] { new InsuredTown(town, 50, "f1") }, Pool, F);
            town.now.Clear();
        }
        Assert.True(town.paidIn > town.paidOut, town.paidIn + " in, " + town.paidOut + " out");
        Assert.True(Pool("f1").reserve >= 0);
    }

    [Fact]
    public void APolicySurvivesTheSavedLine()
    {
        var place = Town(1f, 0.6f, 1.12f);
        place.key = "t7";
        (place.insured, place.reserve, place.paidIn, place.paidOut, place.now.cover) = (true, 12.5, 30, 20, -4.5);
        EconomyPlace back = EconomyPlace.Parse(place.ToLine())!;
        Assert.True(back.insured);
        Assert.Equal(12.5, back.reserve, 3);
        Assert.Equal(30, back.paidIn, 3);
        Assert.Equal(20, back.paidOut, 3);
        Assert.Equal(-4.5, back.now.cover, 3);
        Assert.Equal(new[] { 1f, 0.6f, 1.12f }, back.shares.ToArray());
    }

    [Fact]
    public void ALineFromBeforeInsuranceLoadsWithNoPolicy()
    {
        var place = new EconomyPlace { key = "t1" };
        string line = place.ToLine();
        string older = string.Join("|", line.Split('|').Take(12));
        EconomyPlace back = EconomyPlace.Parse(older)!;
        Assert.False(back.insured);
        Assert.Empty(back.shares);
        Assert.Equal(0, back.now.cover);
    }

    [Fact]
    public void AColonysTileKeepsItsHarvestShareWithNoOutput()
    {
        var colony = new EconomyPlace { key = "c1" };
        var f = new EconomyFigures();
        for (int day = 0; day < 15; day++)
        {
            colony.now.Day(20f, 20f, f);
            colony.now.blight += 1;
        }
        float share = colony.Harvest(-1, f);
        Assert.Equal(1f, share, 3);
        Assert.Single(colony.shares);
        Assert.Empty(colony.outputs);
        Assert.Equal(0, colony.now.days);
        Assert.Equal(-1f, colony.Harvest(-1, f));
        Assert.Single(colony.shares);
    }
}
