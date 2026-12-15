using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class StorePlaceRuleTests
{
    static readonly StoreCount Pantry = new(10, Food: true, Fuel: false, FoodFuelValue: 900f, Value: 1000f);
    static readonly StoreCount Woodpile = new(20, Food: false, Fuel: true, FoodFuelValue: 300f, Value: 300f);
    static readonly StoreCount Vault = new(30, Food: false, Fuel: false, FoodFuelValue: 0f, Value: 9000f);
    static readonly StoreCount Shed = new(40, Food: false, Fuel: false, FoodFuelValue: 0f, Value: 50f);
    static readonly StoreCount Empty = new(50, Food: false, Fuel: false, FoodFuelValue: 0f, Value: 0f);

    [Fact]
    public void FoodAndFuelFirstThenTheRichest()
    {
        List<StorePlace> places = StorePlaceRule.Remember(new[] { Shed, Woodpile, Vault, Empty, Pantry });
        Assert.Equal(new[] { 10, 20, 30 }, places.ConvertAll(static place => place.Cell));
        Assert.Equal(StoreHeld.Food | StoreHeld.Riches, places[0].Held);
        Assert.Equal(StoreHeld.Riches | StoreHeld.Richest, places[2].Held & (StoreHeld.Riches | StoreHeld.Richest));
        Assert.Equal(StoreHeld.Fuel, places[1].Held);
    }

    [Fact]
    public void AnEmptyHomeIsRememberedAsNothing() => Assert.Empty(StorePlaceRule.Remember(new[] { Empty }));

    [Fact]
    public void TheDetailKeepsTheRichesFirstAndAnOlderFactNamesNoStore()
    {
        List<StorePlace> places = StorePlaceRule.Remember(new[] { Pantry, Vault });
        List<int> detail = StorePlaceRule.Detail(5000, 20000, places);
        Assert.Equal(25000f, StorePlaceRule.Riches(detail));
        Assert.Equal(places, StorePlaceRule.Places(detail));
        Assert.Empty(StorePlaceRule.Places(new[] { 5000, 20000 }));
        Assert.Equal(25000f, StorePlaceRule.Riches(new[] { 5000, 20000 }));
    }

    [Fact]
    public void HungerGoesForFoodOrFuelAndAPrizeForTheRichest()
    {
        List<StorePlace> places = StorePlaceRule.Remember(new[] { Woodpile, Vault });
        Assert.Equal(20, StorePlaceRule.Aim(places, hunger: true)?.Cell);
        Assert.Equal(30, StorePlaceRule.Aim(places, hunger: false)?.Cell);
        Assert.Null(StorePlaceRule.Aim(StorePlaceRule.Remember(new[] { Vault }), hunger: true));
        Assert.Null(StorePlaceRule.Aim(new List<StorePlace>(), hunger: false));
    }
}
