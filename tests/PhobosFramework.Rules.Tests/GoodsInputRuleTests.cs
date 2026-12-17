using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The input table drawn from recipes (world industry IN12): shares by family, weight in to out, and what the work adds.</summary>
public class GoodsInputRuleTests
{
    static readonly Dictionary<string, GoodsLook> Goods = new()
    {
        ["Steel"] = new("Metals", 2.0, 0.5),
        ["Component"] = new("Components", 30.0, 0.6),
        ["Rifle"] = new("Weapons", 300.0, 4.0),
        ["Potato"] = new("Crops", 1.0, 0.03),
        ["Meal"] = new("Meals", 20.0, 0.44),
        ["Slag"] = new(null, 0.5, 2.0),
    };

    static GoodsLook? Look(string name) => Goods.TryGetValue(name, out var good) ? good : null;

    [Fact]
    public void ARecipeGivesItsFamilyItsInputSharesByWorth()
    {
        var table = GoodsInputRule.Build(new[]
        {
            new GoodsRecipe { Product = "Rifle", Inputs = { new("Steel", 60), new("Component", 4) } },
        }, Look);
        GoodsInputRow row = table["Weapons"];
        Assert.Equal(1, row.Recipes);
        // 120 silver of steel, 120 of components.
        Assert.Equal(0.5, row.Shares["Metals"], 6);
        Assert.Equal(0.5, row.Shares["Components"], 6);
        // 30 + 2.4 kg in, 4 kg out.
        Assert.Equal(32.4 / 4.0, row.WeightInOut, 6);
        // 240 of 300 silver is inputs: the work adds a fifth.
        Assert.Equal(0.2, row.WorkShare, 6);
        Assert.Equal(75.0, row.WorthPerKilogram, 6);
    }

    [Fact]
    public void MealsAreLighterThanTheirInputsAndBelongByThePeople()
    {
        var table = GoodsInputRule.Build(new[] { new GoodsRecipe { Product = "Meal", Count = 1, Inputs = { new("Potato", 10) } } }, Look);
        Assert.True(table["Meals"].WeightInOut < 1.0);
    }

    [Fact]
    public void InputsNoFamilySortsAreKeptApartAndUnknownGoodsSayNothing()
    {
        var table = GoodsInputRule.Build(new[]
        {
            new GoodsRecipe { Product = "Component", Inputs = { new("Steel", 5), new("Slag", 20), new("Unknown", 3) } },
            new GoodsRecipe { Product = "Unknown", Inputs = { new("Steel", 5) } },
            new GoodsRecipe { Product = "Slag", Inputs = { new("Steel", 5) } },
            new GoodsRecipe { Product = "Rifle", Inputs = { new("Unknown", 5) } },
        }, Look);
        Assert.Equal(new[] { "Components" }, table.Keys);
        Assert.Equal(0.5, table["Components"].Shares["Metals"], 6);
        Assert.Equal(0.5, table["Components"].Shares[GoodsInputRule.Unsorted], 6);
    }

    [Fact]
    public void TheMiddleValuesAreMediansOverRecipes()
    {
        var table = GoodsInputRule.Build(new[]
        {
            new GoodsRecipe { Product = "Rifle", Inputs = { new("Steel", 30) } },
            new GoodsRecipe { Product = "Rifle", Inputs = { new("Steel", 60) } },
            new GoodsRecipe { Product = "Rifle", Inputs = { new("Steel", 120) } },
        }, Look);
        Assert.Equal(3, table["Weapons"].Recipes);
        Assert.Equal(0.6, table["Weapons"].WorkShare, 6);
        Assert.Equal(1.0, table["Weapons"].Shares["Metals"], 6);
    }

    [Fact]
    public void EachRecipeHasOneVoteInTheShares()
    {
        // One dear rifle of components and three cheap ones of steel: a typical rifle is mostly steel.
        var table = GoodsInputRule.Build(new[]
        {
            new GoodsRecipe { Product = "Rifle", Inputs = { new("Component", 9) } },
            new GoodsRecipe { Product = "Rifle", Inputs = { new("Steel", 30) } },
            new GoodsRecipe { Product = "Rifle", Inputs = { new("Steel", 30) } },
            new GoodsRecipe { Product = "Rifle", Inputs = { new("Steel", 30) } },
        }, Look);
        Assert.Equal(0.75, table["Weapons"].Shares["Metals"], 6);
        Assert.Equal(0.25, table["Weapons"].Shares["Components"], 6);
        Assert.Equal(2.5, GoodsInputRule.Middle(new[] { 1.0, 2.0, 3.0, 4.0 }), 6);
        Assert.Equal(0.0, GoodsInputRule.Middle(new double[0]), 6);
    }

    [Fact]
    public void AChoiceIsReadAsTheGoodOfMiddleWorth()
    {
        Assert.Equal("Steel", GoodsInputRule.PickStandIn(new[] { ("Plasteel", 9.0), ("Steel", 2.0), ("Wood", 1.0) }));
        // Of an even count, the lower of the middle two.
        Assert.Equal("B", GoodsInputRule.PickStandIn(new[] { ("D", 4.0), ("A", 1.0), ("C", 3.0), ("B", 2.0) }));
        Assert.Null(GoodsInputRule.PickStandIn(new (string, double)[0]));
    }

    [Fact]
    public void AnyMetalIsReadAsTheMetalsStandInButAMixedChoiceByWorth()
    {
        var families = new List<GoodsFamilyFigures> { new() { Key = "Metals", StuffStandIns = { ["Metallic"] = "Steel" } } };
        string[] metal = { "Metallic" };
        var metals = new List<GoodsChoice> { new("Gold", 10, metal), new("Plasteel", 9, metal), new("Uranium", 6, metal), new("Steel", 2, metal) };
        Assert.Equal("Steel", GoodsInputRule.Choose(metals, families));
        var mixed = new List<GoodsChoice>(metals) { new("Wood", 1, new[] { "Woody" }) };
        Assert.Equal("Uranium", GoodsInputRule.Choose(mixed, families));
        Assert.Equal("Steel", GoodsInputRule.StandInFor(new[] { "Woody", "Metallic" }, families));
        Assert.Null(GoodsInputRule.Choose(new List<GoodsChoice>(), families));
    }
}
