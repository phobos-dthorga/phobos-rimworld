using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The sort of goods into families (world industry IN10), with the trial's two faults: chemfuel among the components, and hops read as metal.</summary>
public class GoodsFamilyRuleTests
{
    static readonly Dictionary<string, string?> Parents = new()
    {
        ["Root"] = null,
        ["ResourcesRaw"] = "Root",
        ["PlantMatter"] = "ResourcesRaw",
        ["Manufactured"] = "Root",
        ["Drugs"] = "Manufactured",
        ["Foods"] = "Root",
        ["FoodRaw"] = "Foods",
        ["PlantFoodRaw"] = "FoodRaw",
        ["Weapons"] = "Root",
        ["WeaponsRanged"] = "Weapons",
        ["Buildings"] = "Root",
        ["BuildingsMisc"] = "Buildings",
        ["Oil"] = "Root",
    };

    static List<GoodsFamilyFigures> Families() => new()
    {
        new() { Key = "Crops", Cargo = CargoKind.Food, Categories = { "FoodRaw", "PlantMatter" } },
        new() { Key = "Drugs", Categories = { "Drugs" } },
        new() { Key = "Metals", Cargo = CargoKind.Raw, StuffCategories = { "Metallic" } },
        new() { Key = "Fuels", Cargo = CargoKind.Raw, Fuels = true, Claims = { "Prometheum" } },
        new() { Key = "Chemicals", Cargo = CargoKind.Raw, WeakCategories = { "ResourcesRaw" } },
        new() { Key = "Components", WeakCategories = { "Manufactured" } },
        new() { Key = "Weapons", Cargo = CargoKind.Weapons, Explosives = true, Categories = { "Weapons" } },
        new() { Key = "Machines", Buildings = true, WeakCategories = { "Buildings" } },
    };

    static GoodsSort Sort() => new(Families(), Parents);

    static GoodsFacts Good(string name, params string[] categories) => new() { Name = name, Categories = categories.ToList() };

    [Fact]
    public void PlantMatterIsACropNotAMetal()
    {
        // The trial's fault: hops sit in plant matter, under raw resources, and raw resources read as metal. The nearest category wins.
        var sorted = Sort().Sort(new[] { Good("Hops", "PlantMatter"), new GoodsFacts { Name = "Steel", Categories = { "ResourcesRaw" }, StuffCategories = { "Metallic" } } });
        Assert.Equal(new GoodsSorted("Crops", GoodsSortReason.Category), sorted["Hops"]);
        Assert.Equal(new GoodsSorted("Metals", GoodsSortReason.Stuff), sorted["Steel"]);
    }

    [Fact]
    public void ChemfuelInManufacturedIsAFuelNotAComponent()
    {
        // The trial's other fault: "manufactured" holds chemfuel beside components. A broad category places a good only when nothing firmer does.
        var sorted = Sort().Sort(new[]
        {
            new GoodsFacts { Name = "Chemfuel", Categories = { "Manufactured" }, Fuel = true },
            Good("ComponentIndustrial", "Manufactured"),
            Good("Neutroamine", "ResourcesRaw"),
        });
        Assert.Equal(new GoodsSorted("Fuels", GoodsSortReason.Fuel), sorted["Chemfuel"]);
        Assert.Equal(new GoodsSorted("Components", GoodsSortReason.WeakCategory), sorted["ComponentIndustrial"]);
        Assert.Equal(new GoodsSorted("Chemicals", GoodsSortReason.WeakCategory), sorted["Neutroamine"]);
    }

    [Fact]
    public void AnExtensionWinsOverAClaimAndAClaimOverACategory()
    {
        var sorted = Sort().Sort(new[]
        {
            new GoodsFacts { Name = "Prometheum", Categories = { "Drugs" }, Extension = "Weapons" },
            Good("Prometheum2", "Drugs"),
            new GoodsFacts { Name = "Odd", Categories = { "Drugs" }, Extension = "NoSuchFamily" },
        });
        Assert.Equal(new GoodsSorted("Weapons", GoodsSortReason.Extension), sorted["Prometheum"]);
        Assert.Equal(new GoodsSorted("Drugs", GoodsSortReason.Category), sorted["Prometheum2"]);
        // A family no Def has is passed over: the good is sorted as if it had no extension.
        Assert.Equal(new GoodsSorted("Drugs", GoodsSortReason.Category), sorted["Odd"]);

        var claimed = new GoodsSort(Families(), Parents).Sort(new[] { Good("Prometheum", "Drugs") });
        Assert.Equal(new GoodsSorted("Fuels", GoodsSortReason.Claim), claimed["Prometheum"]);
    }

    [Fact]
    public void ACategoryBelowANamedOneCountsAndTheNearestWins()
    {
        var sorted = Sort().Sort(new[] { Good("Rifle", "WeaponsRanged"), Good("Smokeleaf", "Drugs", "PlantFoodRaw") });
        Assert.Equal("Weapons", sorted["Rifle"].Family);
        // Drugs is named itself; plant food raw is a step below food raw: the nearer wins.
        Assert.Equal("Drugs", sorted["Smokeleaf"].Family);
        Assert.Equal((string?)"Crops", Sort().OfCategory("PlantFoodRaw").Family);
        Assert.True(Sort().Within("WeaponsRanged", "Weapons"));
        Assert.False(Sort().Within("Weapons", "WeaponsRanged"));
    }

    [Fact]
    public void ABenchLendsItsFamilyOnlyWhenMostOfItsGoodsAgree()
    {
        var goods = new List<GoodsFacts>
        {
            new() { Name = "Gun1", Categories = { "Weapons" }, Benches = { "Smithy" } },
            new() { Name = "Gun2", Categories = { "Weapons" }, Benches = { "Smithy" } },
            new() { Name = "Gun3", Categories = { "Weapons" }, Benches = { "Smithy" } },
            new() { Name = "Bomb", Categories = { "Oil" }, Benches = { "Smithy" } },
            new() { Name = "Pills", Categories = { "Drugs" }, Benches = { "Mixed" } },
            new() { Name = "Pick", Categories = { "Weapons" }, Benches = { "Mixed" } },
            new() { Name = "Shard", Categories = { "Manufactured" }, Benches = { "Mixed" } },
        };
        var sorted = Sort().Sort(goods);
        Assert.Equal(new GoodsSorted("Weapons", GoodsSortReason.Bench), sorted["Bomb"]);
        // A bench of two goods in two families lends nothing: the broad category places it.
        Assert.Equal(new GoodsSorted("Components", GoodsSortReason.WeakCategory), sorted["Shard"]);
        // A broad category comes before a bench: advanced components at a bench that mostly makes bionics stay components.
        goods.Add(new GoodsFacts { Name = "AdvancedComponent", Categories = { "Manufactured" }, Benches = { "Smithy" } });
        Assert.Equal(new GoodsSorted("Components", GoodsSortReason.WeakCategory), Sort().Sort(goods)["AdvancedComponent"]);
    }

    [Fact]
    public void ABombInManufacturedIsAWeaponNotAComponent()
    {
        var sorted = Sort().Sort(new[] { new GoodsFacts { Name = "Mk84", Categories = { "Manufactured" }, Explosive = true } });
        Assert.Equal(new GoodsSorted("Weapons", GoodsSortReason.Explosive), sorted["Mk84"]);
    }

    [Fact]
    public void ABuildingNothingElsePlacedGoesToTheBuildingsFamilyAndTheRestIsLeftOver()
    {
        var sorted = Sort().Sort(new[]
        {
            new GoodsFacts { Name = "Refiner", Categories = { "Oil" }, Building = true },
            new GoodsFacts { Name = "Lamp", Categories = { "BuildingsMisc" }, Building = true },
            Good("Relic", "Oil"),
            Good("Nothing"),
        });
        Assert.Equal(new GoodsSorted("Machines", GoodsSortReason.Building), sorted["Refiner"]);
        Assert.Equal(new GoodsSorted("Machines", GoodsSortReason.WeakCategory), sorted["Lamp"]);
        Assert.Equal(new GoodsSorted(null, GoodsSortReason.None), sorted["Relic"]);
        Assert.Equal(new GoodsSorted(null, GoodsSortReason.None), sorted["Nothing"]);
    }

    [Fact]
    public void TheFirstFamilyToNameACategoryKeepsIt()
    {
        var families = Families();
        families.Add(new GoodsFamilyFigures { Key = "Late", Categories = { "Drugs" } });
        var sorted = new GoodsSort(families, Parents).Sort(new[] { Good("Beer", "Drugs") });
        Assert.Equal("Drugs", sorted["Beer"].Family);
    }

    [Fact]
    public void AGoodIsWhatTradersDealInThatIsAnItemOrPacksUp()
    {
        Assert.True(GoodsSort.IsGood(tradeable: true, item: true, packs: false, corpse: false, wrapper: false));
        Assert.True(GoodsSort.IsGood(tradeable: true, item: false, packs: true, corpse: false, wrapper: false));
        Assert.False(GoodsSort.IsGood(tradeable: false, item: true, packs: false, corpse: false, wrapper: false));
        Assert.False(GoodsSort.IsGood(tradeable: true, item: false, packs: false, corpse: false, wrapper: false));
        Assert.False(GoodsSort.IsGood(tradeable: true, item: true, packs: false, corpse: true, wrapper: false));
        Assert.False(GoodsSort.IsGood(tradeable: true, item: true, packs: false, corpse: false, wrapper: true));
    }

    [Fact]
    public void ACategoryLoopEndsInsteadOfHanging()
    {
        var parents = new Dictionary<string, string?> { ["A"] = "B", ["B"] = "A" };
        var sorted = new GoodsSort(Families(), parents).Sort(new[] { Good("Odd", "A") });
        Assert.Equal(GoodsSortReason.None, sorted["Odd"].Reason);
    }
}
