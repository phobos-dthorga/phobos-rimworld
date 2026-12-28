using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The kinds of place D'thorga Industry ships (0.3.0; docs/development/world-industry-slice-4.md, piece 2), read from their XML and put through the real rule:
/// what each opens for on real ground, and what may never change once a save names it.
/// </summary>
public class ShippedPlaceKindsTests
{
    static readonly XElement Defs = XDocument.Load(Path.Combine(Root(), "mods", "PhobosIndustry", "Common", "Defs", "Phobos", "Industry", "PlaceKinds.xml")).Root!;
    static readonly XElement Base = Defs.Elements().Single(static d => (string?)d.Attribute("Name") == "PhobosPlaceKindBase");
    static readonly List<XElement> Kinds = Defs.Elements("Phobos.Industry.PhobosPlaceKindDef").Where(static d => d != Base).ToList();
    static readonly IndustryPlaceFigures F = Figures();

    static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

    static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    static XElement? Field(XElement kind, string name) => kind.Element(name) ?? (kind.Attribute("ParentName") != null ? Base.Element(name) : null);

    static XElement Named(string name) => Kinds.Single(d => (string?)d.Element("defName") == "PhobosPlace_" + name);

    static IndustryPlaceFigures Figures()
    {
        var figures = new IndustryPlaceFigures();
        foreach (XElement one in Defs.Element("Phobos.Industry.PhobosIndustryPlaceRulesDef")!.Element("figures")!.Elements())
        {
            System.Reflection.FieldInfo field = typeof(IndustryPlaceFigures).GetField(one.Name.LocalName)!;
            field.SetValue(figures, Convert.ChangeType(one.Value, field.FieldType, CultureInfo.InvariantCulture));
        }
        return figures;
    }

    static PlaceKindFigures Kind(string name)
    {
        XElement def = Named(name);
        double[] years = (Field(def, "years")?.Value ?? "0~0").Split('~').Select(Number).ToArray();
        return new PlaceKindFigures
        {
            Key = "PhobosPlace_" + name, MovesMost = Number(Field(def, "movesMost")!.Value), LeastYears = years[0], MostYears = years[1],
            Smoke = Number(Field(def, "smoke")?.Value ?? "0"),
            Wants = def.Element("works")!.Elements("li").Select(static work => new PlaceWant(work.Element("family")!.Value,
                (work.Element("yields")?.Elements("li") ?? Enumerable.Empty<XElement>()).ToDictionary(static y => y.Element("yield")!.Value, static y => Number(y.Element("counts")?.Value ?? "1")),
                Number(work.Element("metalsShare")?.Value ?? "0"))).ToList(),
        };
    }

    static PlaceSite On(string kind, double trees, double grazing, params (string Yield, double Share)[] sheet) =>
        IndustryPlaceRule.Site(Kind(kind), new[] { new PlaceTile(1, 0, IndustryPlaceRule.Yields(sheet.Select(static y => new GroundYield(GroundUse.Dig, y.Yield, y.Share, "")), trees, grazing, F)) }, F);

    static string? FamilyOn(string kind, double trees, double grazing, params (string Yield, double Share)[] sheet) =>
        On(kind, trees, grazing, sheet) is { Why: PlaceSiting.Found } site ? site.Family.Replace("PhobosGoods_", "") : null;

    // ---- What a save names ----

    [Fact]
    public void TheKindsAndStagesASaveWillNameAreStillThere()
    {
        // Industry 0.3.0. A new kind is added here; one released is never taken out or renamed.
        Assert.Equal(new[] { "PhobosPlace_Abandoned", "PhobosPlace_Farm", "PhobosPlace_Mill", "PhobosPlace_Mine", "PhobosPlace_SalvageYard" },
            Kinds.Select(static d => d.Element("defName")!.Value).OrderBy(static n => n, StringComparer.Ordinal));
        foreach (XElement kind in Kinds.Where(static k => k.Element("abandoned") == null))
            Assert.Equal(new[] { "surveys", "builds", "opens" }, Field(kind, "stages")!.Elements("li").Select(static s => s.Element("key")!.Value));
    }

    // ---- What the Defs say, against the code ----

    [Fact]
    public void TheRulesDefGivesEveryFigureAndTheSameAsTheCode()
    {
        foreach (System.Reflection.FieldInfo field in typeof(IndustryPlaceFigures).GetFields().Where(static f => !f.IsStatic))
        {
            Assert.NotNull(Defs.Element("Phobos.Industry.PhobosIndustryPlaceRulesDef")!.Element("figures")!.Element(field.Name));
            Assert.Equal(field.GetValue(new IndustryPlaceFigures()), field.GetValue(F));
        }
    }

    [Fact]
    public void EveryFamilyAndYieldNamedIsReal()
    {
        string industry = Path.Combine(Root(), "mods", "PhobosFramework", "Mods", "World", "Common", "Defs", "Phobos", "WorldIndustry");
        var families = XDocument.Load(Path.Combine(industry, "GoodsFamilies.xml")).Descendants("defName").Select(static d => d.Value).ToHashSet();
        var yields = XDocument.Load(Path.Combine(industry, "GroundSheet.xml")).Descendants("yield").Select(static y => y.Value).ToHashSet();
        // The three the sheet's own sums give, and the biome's two.
        yields.UnionWith(new[] { "Ore", "Fields", "Water power", IndustryPlaceRule.ForestYield, IndustryPlaceRule.GrasslandYield });
        foreach (XElement kind in Kinds)
        {
            Assert.All(kind.Descendants("family"), f => Assert.Contains(f.Value, families));
            Assert.All(kind.Descendants("yield"), y => Assert.Contains(y.Value, yields));
        }
    }

    // ---- What each opens for ----

    [Theory]
    [InlineData(GroundSheetRule.Flat, "Stone")]
    [InlineData(GroundSheetRule.SmallHills, "Metals")]
    [InlineData(GroundSheetRule.Mountainous, "Metals")]
    public void AMineDigsMetalWhereverTheOreIsFair(int hills, string family) =>
        Assert.Equal(family, FamilyOn("Mine", 0, 0, ("Stone", 1), ("Ore", GroundSheetRule.OreLumpsAt(hills) / GroundSheetRule.FullOre)));

    // The game's own biomes, as the owner's patched Defs of 22 Dec 2026 give them: how thick trees stand, and the other plants.
    [Theory]
    [InlineData("boreal forest", 0.106, 0.294, "Timber", null)]
    [InlineData("temperate forest", 0.066, 0.584, "Timber", "AnimalGoods")]
    [InlineData("tropical rainforest", 0.100, 0.800, "Timber", null)]
    [InlineData("grasslands", 0.003, 0.997, null, "AnimalGoods")]
    [InlineData("arid shrubland", 0.016, 0.224, null, "AnimalGoods")]
    [InlineData("desert", 0.007, 0.043, null, null)]
    [InlineData("ice sheet", 0.0, 0.0, null, null)]
    public void ForestsSawTimberAndOpenLandGrazes(string biome, double trees, double grazing, string? mill, string? farm)
    {
        Assert.True(mill == FamilyOn("Mill", trees, grazing), biome);
        Assert.True(farm == FamilyOn("Farm", trees, grazing), biome);
    }

    [Fact]
    public void AFarmGrowsCropsWhereTheWeatherIsKindAndGoodSoilAloneCountsForLess()
    {
        Assert.Equal("Crops", FamilyOn("Farm", 0.066, 0.584, ("Fields", 0.9)));
        Assert.True(On("Farm", 0, 0, ("Fields", 0.9)).Ground > On("Farm", 0, 0, ("Fertile soil", 1)).Ground);
    }

    [Fact]
    public void AMillByARiverWorksHidesUnlessThereIsForest()
    {
        Assert.Equal("FibreAndLeather", FamilyOn("Mill", 0.003, 0.997, ("Water power", 1)));
        Assert.Equal("Timber", FamilyOn("Mill", 0.066, 0.584, ("Water power", 1)));
    }

    [Fact]
    public void ASalvageYardNeedsSomethingToTakeApart()
    {
        Assert.Equal("Salvage", FamilyOn("SalvageYard", 0, 0, ("Salvage", 0.75)));
        Assert.Null(FamilyOn("SalvageYard", 0.1, 0.5, ("Stone", 1), ("Ore", 1)));
        // Where parts are what everybody is short of, it breaks for parts.
        PlaceTile tile = new(1, 0, new Dictionary<string, double> { ["Salvage"] = 1 });
        Assert.Equal("PhobosGoods_Components", IndustryPlaceRule.Site(Kind("SalvageYard"), new[] { tile }, F, new Dictionary<string, double> { ["PhobosGoods_Components"] = 1 }).Family);
    }

    // ---- How long, how dirty, and what is left ----

    [Theory]
    [InlineData("Mine", 0.0, 20)]
    [InlineData("Mine", 1.0, 60)]
    [InlineData("SalvageYard", 0.0, 12)]
    [InlineData("SalvageYard", 1.0, 32)]
    [InlineData("Farm", 1.0, 0)]
    [InlineData("Mill", 1.0, 0)]
    [InlineData("Abandoned", 0.0, 4)]
    [InlineData("Abandoned", 1.0, 4)]
    public void ItsGroundLastsAsLongAsTheRecordSays(string kind, double ground, int quadrums) => Assert.Equal(quadrums, IndustryPlaceRule.Deposit(Kind(kind), ground));

    [Fact]
    public void OnlyAMetalMinesSmokeHoldsMetalsAndFarmsHaveNone()
    {
        Assert.Equal(new[] { "Mill", "Mine", "SalvageYard" }, new[] { "Abandoned", "Farm", "Mill", "Mine", "SalvageYard" }.Where(static k => Kind(k).Smoke > 0));
        var metals = Kinds.SelectMany(static k => Kind(k.Element("defName")!.Value["PhobosPlace_".Length..]).Wants).Where(static w => w.MetalsShare > 0).ToList();
        Assert.Equal(("PhobosGoods_Metals", 0.1), (Assert.Single(metals).Family, metals[0].MetalsShare));
    }

    [Fact]
    public void AnAbandonedPlaceIsNeverOpenedGivesItsTownNothingAndIsWhatEveryOtherLeaves()
    {
        Assert.Equal(PlaceSiting.NoGround, On("Abandoned", 0.1, 1, ("Salvage", 1), ("Ore", 1)).Why);
        Assert.Equal(0, IndustryPlaceRule.Gives(Kind("Abandoned"), 1, 8000, 1, 1));
        Assert.All(Kinds.Where(static k => k.Element("abandoned") == null), static k => Assert.Equal("PhobosPlace_Abandoned", Field(k, "leaves")!.Value));
    }

    // ---- The biome's two yields ----

    [Fact]
    public void YieldsKeepTheBestOfANameAndNothingBelowOrAboveAShare()
    {
        Dictionary<string, double> yields = IndustryPlaceRule.Yields(new[]
        {
            new GroundYield(GroundUse.Dig, "Stone", 0.4, "a"), new GroundYield(GroundUse.Grow, "Stone", 0.9, "b"), new GroundYield(GroundUse.Dig, "Lime", 0, "c"),
        }, 5, double.NaN, F);
        Assert.Equal(new[] { ("Forest", 1.0), ("Stone", 0.9) }, yields.Select(static y => (y.Key, y.Value)).OrderBy(static y => y.Key, StringComparer.Ordinal));
    }
}
