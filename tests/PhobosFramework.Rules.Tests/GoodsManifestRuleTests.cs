using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Parties and ships carry real goods (world industry slice 2, piece 4, IN19).</summary>
public class GoodsManifestRuleTests
{
    static readonly GoodsManifestFigures F = new();

    static IndustryDeal Deal(string family, double kg, double landed) =>
        new() { buyer = "t2", seller = "t1", family = family, kilograms = kg, landedPerKg = landed };

    [Fact]
    public void ADealsLoadIsOneTripsShareOfItsQuadrumAtItsLandedPrice()
    {
        GoodsManifest m = GoodsManifestRule.FromDeal(new[] { Deal("Metals", 40, 3), Deal("Food", 20, 1) }, F);
        Assert.True(m.ForDeal);
        // Two trips a quadrum: 20 kg of metals at 3, 10 kg of food at 1.
        Assert.Equal(60 + 10, m.Silver, 6);
        Assert.Equal(30, m.Kilograms, 6);
        Assert.Equal(new[] { "Food", "Metals" }, m.Loads.Select(static l => l.Family));
    }

    [Fact]
    public void ALoadIsHeldToTheMostSilverAndKilogramsEveryFamilyAlike()
    {
        GoodsManifest rich = GoodsManifestRule.FromDeal(new[] { Deal("Metals", 400, 3), Deal("Food", 400, 1) }, F);
        Assert.Equal(F.mostSilver, rich.Silver, 6);
        // Shrunk by one share: metals stay three times the food's worth.
        Assert.Equal(3.0, rich.Loads.Single(l => l.Family == "Metals").Silver / rich.Loads.Single(l => l.Family == "Food").Silver, 6);
        GoodsManifest heavy = GoodsManifestRule.FromDeal(new[] { Deal("Stone", 4000, 0.05) }, F);
        Assert.Equal(F.mostKilograms, heavy.Kilograms, 6);
    }

    [Fact]
    public void ALoadWithNoDealComesFromWhatTheTownSparesLessWhatIsOnTheRoad()
    {
        var town = new IndustryTown { key = "t1" };
        town.spare["Metals"] = 100;
        town.spare["Food"] = 50;
        town.price["Metals"] = 0.9;
        var worth = new Dictionary<string, double> { ["Metals"] = 2, ["Food"] = 1 };
        GoodsManifest m = GoodsManifestRule.FromSpare(town, worth, null, F);
        Assert.False(m.ForDeal);
        Assert.Equal(10, m.Loads.Single(l => l.Family == "Metals").Kilograms, 6);
        Assert.Equal(10 * 2 * 0.9, m.Loads.Single(l => l.Family == "Metals").Silver, 6);
        // What its parties already carry is not there to load again.
        GoodsManifest after = GoodsManifestRule.FromSpare(town, worth, new Dictionary<string, double> { ["Metals"] = 100 }, F);
        Assert.DoesNotContain(after.Loads, l => l.Family == "Metals");
        // Nothing made from nothing: a town with nothing spare loads nothing.
        Assert.True(GoodsManifestRule.FromSpare(new IndustryTown(), worth, null, F).Empty);
    }

    [Fact]
    public void ADealsLostLoadIsMissingAtItsBuyerAndASpareLoadAtNobody()
    {
        GoodsManifest deal = GoodsManifestRule.FromDeal(new[] { Deal("Metals", 40, 3) }, F);
        List<IndustryShortfall> lost = GoodsManifestRule.Lost(deal, "t2", 7);
        Assert.Equal(new IndustryShortfall("t2", "Metals", 20, 7), lost.Single());
        var spare = new GoodsManifest(false, new[] { new GoodsLoad("Metals", 40, 20) });
        Assert.Empty(GoodsManifestRule.Lost(spare, "t2", 7));
    }

    [Fact]
    public void LostLoadsJoinTheShortagesPassedOn()
    {
        var deals = new IndustryDeals();
        Assert.Equal(1, deals.PassOn(new[] { new IndustryShortfall("t2", "Metals", 20, 7), new IndustryShortfall("t2", "Food", 0, 7) }));
        Assert.Empty(deals.Arriving(6));
        Assert.Equal(20, deals.Arriving(7).Single().Kilograms, 6);
    }

    [Fact]
    public void TheLineReadsBackAndAnOlderPartyHasNone()
    {
        GoodsManifest m = GoodsManifestRule.FromDeal(new[] { Deal("Metals", 40, 3.1), Deal("Food", 20, 1) }, F);
        GoodsManifest back = GoodsManifest.FromLine(m.ToLine())!;
        Assert.True(back.ForDeal);
        Assert.Equal(m.Silver, back.Silver, 9);
        Assert.Equal(m.Kilograms, back.Kilograms, 9);
        Assert.Null(GoodsManifest.FromLine(""));
        Assert.Null(GoodsManifest.FromLine(null));
        Assert.Null(GoodsManifest.FromLine("rubbish;Metals=1:1"));
        // A damaged part costs only itself.
        Assert.Single(GoodsManifest.FromLine("spare;Metals=x:1;Food=10:5")!.Loads);
    }

    [Fact]
    public void ShipsHoldsAreTheFamiliesSummedByTheirShipKind()
    {
        var families = new List<GoodsFamilyFigures>
        {
            new() { Key = "Food", Cargo = CargoKind.Food }, new() { Key = "Grain", Cargo = CargoKind.Food }, new() { Key = "Metals", Cargo = CargoKind.Raw },
        };
        var m = new GoodsManifest(false, new[] { new GoodsLoad("Food", 10, 5), new GoodsLoad("Grain", 5, 5), new GoodsLoad("Metals", 20, 5), new GoodsLoad("Odd", 7, 1) });
        CargoManifest cargo = GoodsManifestRule.ToCargo(m, families);
        Assert.Equal(15, cargo[CargoKind.Food], 6);
        Assert.Equal(20, cargo[CargoKind.Raw], 6);
        Assert.Equal(7, cargo[CargoKind.Made], 6);
        // In the port's mix, the hold keeps its size.
        CargoManifest hold = CargoRule.Load(150, 0, 1f, cargo);
        Assert.Equal(150, hold.Total, 6);
        Assert.Equal(150 * 20 / 42.0, hold[CargoKind.Raw], 6);
        Assert.Equal(CargoRule.Load(150, 0, 1f)[CargoKind.Food], CargoRule.Load(150, 0, 1f, new CargoManifest())[CargoKind.Food], 6);
    }

    [Fact]
    public void APartyCarryingMetalsSellsMetals()
    {
        var m = new GoodsManifest(true, new[] { new GoodsLoad("Metals", 80, 20), new GoodsLoad("Food", 20, 20) });
        var stock = new Dictionary<string, double> { ["Metals"] = 500, ["Food"] = 500, ["Cloth"] = 1000 };
        Dictionary<string, double> w = GoodsManifestRule.StockWeights(m, stock, F);
        Assert.Equal(F.mostStock, w["Metals"], 6);
        Assert.Equal(0.8, w["Food"], 6);
        Assert.Equal(F.leastStock, w["Cloth"], 6);
        Assert.Equal(1, GoodsManifestRule.Weighed(1, 0.5));
        Assert.Equal(20, GoodsManifestRule.Weighed(10, 2));
        // No load: the stock as the game makes it.
        Assert.All(GoodsManifestRule.StockWeights(new GoodsManifest(false, new GoodsLoad[0]), stock, F).Values, v => Assert.Equal(1, v));
    }

    [Fact]
    public void APanelNamesTheLeadingFamilies()
    {
        var m = new GoodsManifest(false, new[] { new GoodsLoad("A", 10, 1), new GoodsLoad("B", 60, 1), new GoodsLoad("C", 30, 1) });
        Assert.Equal(new[] { "B", "C" }, GoodsManifestRule.Leading(m));
        var even = new GoodsManifest(false, Enumerable.Range(0, 8).Select(i => new GoodsLoad("F" + i, 10 + i, 1)));
        Assert.Equal(new[] { "F7" }, GoodsManifestRule.Leading(even));
    }
}
