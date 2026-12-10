using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class SupplyContractRuleTests
{
    static readonly EconomyFigures F = new();

    [Fact]
    public void StrikesAskForMedicineAndLime()
    {
        var q = new EconomyQuadrum { hits = 3, days = 15 };
        Dictionary<SupplyNeed, double> needs = SupplyContractRule.Needs(q, 1f, 100, F);
        Assert.Equal(3 * F.supplyMedicinePerHit, needs[SupplyNeed.Medicine], 3);
        Assert.Equal(3 * F.supplyLimePerHit, needs[SupplyNeed.Lime], 3);
        Assert.False(needs.ContainsKey(SupplyNeed.Fertiliser));
        Assert.False(needs.ContainsKey(SupplyNeed.Fuel));
    }

    [Fact]
    public void APoorHarvestAsksForFertiliserByItsShortfall()
    {
        var q = new EconomyQuadrum { days = 15 };
        // A share of 0.55 is 0.3 below the cause's line of 0.85: 0.3 of 100 people's 4 silver, by the share asked.
        Dictionary<SupplyNeed, double> needs = SupplyContractRule.Needs(q, 0.55f, 100, F);
        Assert.Equal(0.3 * 100 * F.harvestPerPerson * F.supplyFertiliserShare, needs[SupplyNeed.Fertiliser], 3);
        Assert.Empty(SupplyContractRule.Needs(q, 0.9f, 100, F));
    }

    [Fact]
    public void WarAsksForFuelAndMedicineAndFuelIsTheWarGood()
    {
        var q = new EconomyQuadrum { warDays = 10, days = 15 };
        Dictionary<SupplyNeed, double> needs = SupplyContractRule.Needs(q, 1f, 100, F);
        Assert.Equal(10 * F.supplyFuelPerWarDay, needs[SupplyNeed.Fuel], 3);
        Assert.True(needs.ContainsKey(SupplyNeed.Medicine));
        Assert.True(SupplyContractRule.WarGood(SupplyNeed.Fuel));
        Assert.False(SupplyContractRule.WarGood(SupplyNeed.Medicine));
        Assert.False(SupplyContractRule.WarGood(SupplyNeed.Lime));
    }

    [Fact]
    public void OnlyANeedOverTheLeastIsAskedAndNeverMoreThanTheMost()
    {
        Assert.Null(SupplyContractRule.Ask(new Dictionary<SupplyNeed, double> { [SupplyNeed.Lime] = F.supplyLeast - 1 }, F));
        var ask = SupplyContractRule.Ask(new Dictionary<SupplyNeed, double> { [SupplyNeed.Lime] = F.supplyLeast + 10, [SupplyNeed.Medicine] = F.supplyMost * 3 }, F);
        Assert.Equal(SupplyNeed.Medicine, ask!.Value.Need);
        Assert.Equal(F.supplyMost, ask.Value.Worth, 3);
    }

    [Fact]
    public void ThePriceFollowsHardshipInsideItsBand()
    {
        Assert.Equal(300, SupplyContractRule.Price(300, 1f, F), 3);
        Assert.Equal(300 * 1.3, SupplyContractRule.Price(300, 1.3f, F), 3);
        Assert.Equal(300 * F.supplyPriceMost, SupplyContractRule.Price(300, 4f, F), 3);
        Assert.Equal(300 * F.supplyPriceLeast, SupplyContractRule.Price(300, 0.25f, F), 3);
    }

    [Fact]
    public void WhatWasPaidInTradeIsNotPaidTwice()
    {
        Assert.Equal(90, SupplyContractRule.StillOwed(390, 300), 3);
        Assert.Equal(0, SupplyContractRule.StillOwed(240, 300));
        Assert.Equal(390, SupplyContractRule.StillOwed(390, 0), 3);
    }

    [Fact]
    public void RecoveryIsAShareOfWhatCameUpToTheAsk()
    {
        Assert.Equal(200 * F.supplyRecovery, SupplyContractRule.Recovery(200, 300, F), 3);
        Assert.Equal(300 * F.supplyRecovery, SupplyContractRule.Recovery(900, 300, F), 3);
    }

    [Fact]
    public void SuppliesCountInTheOutputAndAreNamedTheCause()
    {
        var place = new EconomyPlace { key = "t1" };
        for (int i = 0; i < 4; i++)
        {
            place.now.days = 15;
            place.now.realGrowth = place.now.ordinaryGrowth = 15;
            place.now.blight = 15;
            place.Turn(100, F, new Dictionary<int, double>());
        }
        double before = place.Output;
        place.now.days = 15;
        place.now.realGrowth = place.now.ordinaryGrowth = 15;
        place.now.blight = 15;
        place.now.supplied = 150;
        place.Turn(100, F, new Dictionary<int, double>());
        Assert.Equal(before + 150, place.Output, 1);
        Assert.Equal(EconomyCause.Supplied, place.causes[^1]);
        Assert.Equal(0, place.now.supplied);
    }

    [Fact]
    public void SuppliesSurviveTheSavedLineAndTheNewCauseLoads()
    {
        var place = new EconomyPlace { key = "t2" };
        place.outputs.Add(500);
        place.causes.Add(EconomyCause.Supplied);
        place.verdicts.Add(EconomyVerdict.Normal);
        place.now.supplied = 42.5;
        EconomyPlace back = EconomyPlace.Parse(place.ToLine())!;
        Assert.Equal(42.5, back.now.supplied, 3);
        Assert.Equal(EconomyCause.Supplied, back.causes[0]);
    }
}
