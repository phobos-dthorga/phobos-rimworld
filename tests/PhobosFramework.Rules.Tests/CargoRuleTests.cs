using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Real cargo: what a ship loads, where she sails for, and what her food does there (living region LR47 to LR49).</summary>
public class CargoRuleTests
{
    [Fact]
    public void AnOrdinaryPortLoadsAnOrdinaryHoldInTheOrdinaryMix()
    {
        CargoManifest cargo = CargoRule.Load(150, 0, 1f);
        Assert.Equal(150, cargo.Total, 6);
        Assert.Equal(150 * CargoRule.OrdinaryMix[(int)CargoKind.Food], cargo[CargoKind.Food], 6);
        Assert.Equal(150 * CargoRule.OrdinaryMix[(int)CargoKind.Weapons], cargo[CargoKind.Weapons], 6);
        // A harvest not measured counts as ordinary.
        Assert.Equal(cargo[CargoKind.Food], CargoRule.Load(150, 0, -1f)[CargoKind.Food], 6);
    }

    [Fact]
    public void GoodTimesLoadMoreAndHardTimesLess()
    {
        Assert.Equal(150 * 0.8, CargoRule.Load(150, -0.1, 1f).Total, 6);
        Assert.Equal(150 * 1.1, CargoRule.Load(150, 0.05, 1f).Total, 6);
        Assert.Equal(150 * CargoRule.LeastLoad, CargoRule.Load(150, -0.9, 1f).Total, 6);
        Assert.Equal(150 * CargoRule.MostLoad, CargoRule.Load(150, 5, 1f).Total, 6);
    }

    [Fact]
    public void AFailedHarvestSparesLittleFood()
    {
        CargoManifest poor = CargoRule.Load(150, 0, 0.4f), good = CargoRule.Load(150, 0, 1.5f);
        Assert.True(poor[CargoKind.Food] < CargoRule.Load(150, 0, 1f)[CargoKind.Food]);
        Assert.True(good[CargoKind.Food] > CargoRule.Load(150, 0, 1f)[CargoKind.Food]);
        // The hold is the same size: the rest of it is other goods.
        Assert.Equal(150, poor.Total, 6);
        Assert.Equal(0, CargoRule.Load(150, 0, 0f)[CargoKind.Food], 6);
    }

    [Fact]
    public void APortNeedsFoodByItsHarvestAndEverythingByItsHardship()
    {
        CargoManifest cargo = CargoRule.Load(150, 0, 1f);
        Assert.Equal(0, CargoRule.Need(cargo, CargoRule.FoodNeed(1f), 1f), 6);
        Assert.Equal(cargo[CargoKind.Food] * 0.5, CargoRule.Need(cargo, CargoRule.FoodNeed(0.5f), 1f), 6);
        Assert.Equal(cargo.Total * 0.3, CargoRule.Need(cargo, 0, 1.3f), 4);
        // A boom wants nothing extra.
        Assert.Equal(0, CargoRule.Need(cargo, 0, 0.85f), 6);
        Assert.Equal(0, CargoRule.FoodNeed(-1f));
    }

    [Fact]
    public void SheSailsForTheNeediestAndOtherwiseSpreadsHerTrade()
    {
        var ports = new[]
        {
            new CargoRule.PortOfCall(1, 0, 400, 10),
            new CargoRule.PortOfCall(2, 30, 900, 40),
            new CargoRule.PortOfCall(3, 0, 50, 30),
        };
        Assert.Equal(new[] { 2, 3, 1 }, CargoRule.Order(ports).Select(static p => p.Id));
        // With nobody in need: the least traded with, then the nearest, then by id.
        var quiet = new[] { new CargoRule.PortOfCall(5, 0, 0, 20), new CargoRule.PortOfCall(4, 0, 0, 20), new CargoRule.PortOfCall(6, 0, 0, 10) };
        Assert.Equal(new[] { 6, 4, 5 }, CargoRule.Order(quiet).Select(static p => p.Id));
    }

    [Fact]
    public void FoodLandedEasesOnlyWhatTheHarvestLost()
    {
        var f = new EconomyFigures();
        // 50 people, 4 silver of harvest each, half lost: 100 silver short; 60 of food landed, half of it counted.
        Assert.Equal(30, CargoRule.FoodRecovery(60, 0.5f, 50, f), 6);
        // Never more than the shortfall.
        Assert.Equal(50, CargoRule.FoodRecovery(500, 0.5f, 50, f), 6);
        Assert.Equal(0, CargoRule.FoodRecovery(60, 1f, 50, f), 6);
    }

    [Fact]
    public void AManifestKeepsItsFiguresThroughASave()
    {
        CargoManifest cargo = CargoRule.Load(150, 0, 0.7f);
        CargoManifest back = CargoManifest.FromList(cargo.ToList());
        foreach (CargoKind kind in System.Enum.GetValues(typeof(CargoKind))) Assert.Equal(cargo[kind], back[kind], 6);
        Assert.True(CargoManifest.FromList(null).Empty);
        Assert.Equal(7, CargoManifest.FromList(new[] { 7.0 })[CargoKind.Food]);
    }

    [Fact]
    public void FoodLandedIsSavedWithTheTown()
    {
        var place = new EconomyPlace { key = "t1" };
        place.now.fedBySea = 42.5;
        EconomyPlace? back = EconomyPlace.Parse(place.ToLine());
        Assert.NotNull(back);
        Assert.Equal(42.5, back!.now.fedBySea, 6);
    }
}
