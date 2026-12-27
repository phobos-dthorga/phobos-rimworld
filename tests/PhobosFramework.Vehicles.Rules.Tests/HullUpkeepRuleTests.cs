using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Keeping a hull (Part three of docs/development/strategic-submarine-yard.md, YD17 to YD23).</summary>
public class HullUpkeepRuleTests
{
    [Fact]
    public void DeepDivesWeighFarMoreThanShallowOnes()
    {
        Assert.Equal(0, HullUpkeepRule.DiveWeight(0));
        Assert.Equal(0, HullUpkeepRule.DiveWeight(double.NaN));
        Assert.Equal(1, HullUpkeepRule.DiveWeight(1), 6);
        Assert.Equal(1, HullUpkeepRule.DiveWeight(3), 6);
        Assert.InRange(HullUpkeepRule.DiveWeight(0.045), 0.25, 0.26);
        Assert.True(HullUpkeepRule.DiveWeight(0.5) < 0.5);
    }

    [Fact]
    public void OneDiveIsOneCycleHoweverManyStepsItTakes()
    {
        double atOnce = HullUpkeepRule.CycleCost(0, 0.5, 25);
        double inSteps = HullUpkeepRule.CycleCost(0, 0.045, 25) + HullUpkeepRule.CycleCost(0.045, 0.125, 25) + HullUpkeepRule.CycleCost(0.125, 0.5, 25);
        Assert.Equal(atOnce, inSteps, 9);
        // Coming up adds nothing, and a hull with no count of cycles never tires.
        Assert.Equal(0, HullUpkeepRule.CycleCost(0.5, 0, 25));
        Assert.Equal(0, HullUpkeepRule.CycleCost(0, 1, 0));
    }

    [Fact]
    public void ItsCountOfDivesToTestDepthMakesOne() => Assert.Equal(1, 25 * HullUpkeepRule.CycleCost(0, 1, 25), 9);

    [Fact]
    public void ARefitTakesAsLongAsItsSystemIsWorn()
    {
        Assert.Equal(500, HullUpkeepRule.RefitWork(1000, 0.5));
        Assert.Equal(100, HullUpkeepRule.RefitWork(1000, 0));
        Assert.Equal(1000, HullUpkeepRule.RefitWork(1000, 2));
        Assert.Equal(1000, HullUpkeepRule.RefitWork(1000, double.NaN));
    }

    [Fact]
    public void AnOldHullKeepsSomeOfItsWear()
    {
        Assert.Equal(0, HullUpkeepRule.RestoredTo(0.8, 0, 0, 0.4));
        Assert.Equal(0.4, HullUpkeepRule.RestoredTo(0.8, 0, 1, 0.4), 9);
        Assert.Equal(0.1, HullUpkeepRule.RestoredTo(0.8, 0.1, 0.1, 0.4), 9);
    }

    [Fact]
    public void ARefitNeverWearsASystem()
    {
        // Nine tenths of her life gone, a refit leaves 0.36: pumps 0.2 worn stay 0.2 worn.
        Assert.Equal(0.2, HullUpkeepRule.RestoredTo(0.2, 0, 0.9, 0.4), 9);
        for (double age = 0; age <= 1; age += 0.1)
            for (double wear = 0; wear <= 1; wear += 0.1)
                Assert.InRange(HullUpkeepRule.RestoredTo(wear, 0, age, 0.4), 0, wear);
    }

    [Fact]
    public void ASystemJustRefittedIsNotWorthAnother()
    {
        for (double age = 0; age <= 1; age += 0.05)
            Assert.False(HullUpkeepRule.WorthRefit(HullUpkeepRule.RestoredTo(1, 0, age, 0.4), 0.1, 0, age, 0.4));
        Assert.True(HullUpkeepRule.WorthRefit(0.1, 0.1, 0, 0, 0.4));
        Assert.False(HullUpkeepRule.WorthRefit(0.09, 0.1, 0, 0, 0.4));
        // The oldest hull's systems are still worth it at the half worn they are due by themselves.
        Assert.True(HullUpkeepRule.WorthRefit(0.5, 0.1, 0, 1, 0.4));
        Assert.False(HullUpkeepRule.WorthRefit(0.45, 0.1, 0, 1, 0.4));
    }

    [Fact]
    public void WornSealsNeverKeepHerOnTheSurface()
    {
        Assert.Equal(3, HullUpkeepRule.DeepestAfterLoss(3, 0));
        Assert.Equal(2, HullUpkeepRule.DeepestAfterLoss(3, 1));
        Assert.Equal(1, HullUpkeepRule.DeepestAfterLoss(3, 5));
        Assert.Equal(0, HullUpkeepRule.DeepestAfterLoss(0, 1));
        Assert.Equal(3, HullUpkeepRule.DeepestAfterLoss(3, -2));
    }

    [Fact]
    public void ShorePowerLeavesTheGridItsHalf()
    {
        // Two hours at ten kilowatts: 833 watt-days, all of it spare.
        Assert.Equal(10000 * 2 / 24.0, HullUpkeepRule.ShoreTake(2, 10000, 5000, 20000, 600, 1200, 0.5), 6);
        // Nothing made to spare and the batteries at half: nothing.
        Assert.Equal(0, HullUpkeepRule.ShoreTake(2, 10000, 5000, -500, 600, 1200, 0.5));
        // Only what stands above the half.
        Assert.Equal(300, HullUpkeepRule.ShoreTake(2, 10000, 5000, 0, 900, 1200, 0.5), 6);
        // Never more than her own batteries have room for.
        Assert.Equal(50, HullUpkeepRule.ShoreTake(2, 10000, 50, 20000, 900, 1200, 0.5), 6);
    }

    [Fact]
    public void WhatAFullGridWouldHaveWastedCostsItsBatteriesNothing()
    {
        Assert.Equal(0, HullUpkeepRule.FromGridBatteries(100, 24, 100, 1200, 1200), 6);
        Assert.Equal(40, HullUpkeepRule.FromGridBatteries(140, 24, 100, 1200, 1200), 6);
        Assert.Equal(140, HullUpkeepRule.FromGridBatteries(140, 24, 100, 900, 1200), 6);
        Assert.Equal(0, HullUpkeepRule.FromGridBatteries(140, 24, 100, 0, 0), 6);
    }

    [Fact]
    public void AKeptBoatsWearClimbsAtSeaAndFallsInRefit()
    {
        Assert.Equal(0, HullUpkeepRule.KeptWear(0, 30, 60));
        Assert.Equal(0.5, HullUpkeepRule.KeptWear(30, 30, 60), 6);
        Assert.Equal(0.25, HullUpkeepRule.KeptWear(37.5, 30, 60), 6);
        Assert.Equal(0.25, HullUpkeepRule.KeptWear(60, 30, 60), 6);
        Assert.Equal(1, HullUpkeepRule.KeptWear(30, 30, 20), 6);
        Assert.Equal(20, HullUpkeepRule.SeaDays(30), 6);
    }
}
