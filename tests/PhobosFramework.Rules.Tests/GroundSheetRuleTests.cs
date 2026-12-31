using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class GroundSheetRuleTests
{
    static readonly GroundOre[] Ores = { new("Steel", 1), new("Silver", 0.3), new("Gold", 0.1), new("Uranium", 0.1) };
    static readonly IReadOnlyDictionary<string, GroundListing> NoListings = new Dictionary<string, GroundListing>();
    static readonly IReadOnlyDictionary<string, double> NoLean = new Dictionary<string, double>();

    static GroundTileFacts Tile(int hills = GroundSheetRule.SmallHills, double x = 0.3, double y = 0.5, double z = -0.8, int seed = 1234, string[]? rocks = null, string[]? features = null) => new()
    {
        Rocks = rocks ?? new[] { "Granite", "Limestone" },
        Hills = hills,
        RainfallMm = 1000,
        AverageTempC = 10,
        SummerMaxC = 22,
        WinterMinC = -4,
        LatitudeDeg = 40,
        X = x, Y = y, Z = z,
        WorldSeed = seed,
        Features = features ?? Array.Empty<string>(),
    };

    static GroundSheet Sheet(GroundTileFacts facts, IReadOnlyDictionary<string, GroundListing>? rocks = null, IReadOnlyDictionary<string, GroundListing>? features = null,
        GroundClimate? climate = null, IReadOnlyDictionary<string, double>? shares = null) =>
        GroundSheetRule.Of(facts, rocks ?? NoListings, features ?? NoListings, Ores, climate, shares);

    [Theory]
    [InlineData(GroundSheetRule.Flat, 4)]
    [InlineData(GroundSheetRule.SmallHills, 8)]
    [InlineData(GroundSheetRule.LargeHills, 11)]
    [InlineData(GroundSheetRule.Mountainous, 15)]
    [InlineData(GroundSheetRule.Impassable, 16)]
    [InlineData(0, 10)]
    public void HillsSetHowMuchByTheGamesOwnOreFigures(int hills, double lumps)
    {
        GroundSheet sheet = Sheet(Tile(hills));
        Assert.Equal(lumps, sheet.OreRichness.Value);
        Assert.Equal(GroundSource.Game, sheet.OreRichness.Source);
    }

    [Fact]
    public void TheSeedsFieldIsFixedAndItsSharesSumToOne()
    {
        GroundSheet one = Sheet(Tile()), again = Sheet(Tile());
        Assert.Equal(one.Ores, again.Ores);
        Assert.Equal(GroundSource.WorldSeed, one.OreSource);
        Assert.Equal(1, one.Ores.Sum(ore => ore.Share), 9);
        Assert.True(one.Ores.Zip(one.Ores.Skip(1)).All(pair => pair.First.Share >= pair.Second.Share));
    }

    [Fact]
    public void AnotherSeedGivesAnotherField()
    {
        double here = OreFieldRule.Value(1, "Steel", 0.3, 0.5, -0.8);
        Assert.Contains(Enumerable.Range(2, 20), seed => Math.Abs(OreFieldRule.Value(seed, "Steel", 0.3, 0.5, -0.8) - here) > 0.05);
    }

    [Fact]
    public void TheFieldIsSmoothSoNeighboursShareAnOre()
    {
        // A step of 0.005 of the radius is about a tile apart on a world of full coverage.
        var rng = new Random(7);
        for (int i = 0; i < 200; i++)
        {
            double x = rng.NextDouble() * 2 - 1, y = rng.NextDouble() * 2 - 1, z = rng.NextDouble() * 2 - 1;
            double a = OreFieldRule.Value(99, "Silver", x, y, z);
            double b = OreFieldRule.Value(99, "Silver", x + 0.005, y, z);
            Assert.InRange(Math.Abs(a - b), 0, 0.2);
            Assert.InRange(a, 0, 1);
        }
    }

    [Fact]
    public void TheFieldHasOreCountryAcrossThePlanet()
    {
        // Across many points the leading ore changes: the world is not one metal.
        var leaders = new HashSet<string>();
        var rng = new Random(3);
        for (int i = 0; i < 300; i++)
        {
            double x = rng.NextDouble() * 2 - 1, y = rng.NextDouble() * 2 - 1, z = rng.NextDouble() * 2 - 1;
            if (Sheet(Tile(x: x, y: y, z: z)).LeadingOre is { } ore) leaders.Add(ore);
        }
        Assert.True(leaders.Count >= 3, string.Join(", ", leaders));
    }

    [Fact]
    public void AddingAnOreLeavesTheOtherOresFieldsAlone()
    {
        Assert.Equal(OreFieldRule.Value(5, "Steel", 1, 2, 3), OreFieldRule.Value(5, "Steel", 1, 2, 3));
        Assert.NotEqual(OreFieldRule.Value(5, "Steel", 1, 2, 3), OreFieldRule.Value(5, "Gold", 1, 2, 3));
        Assert.Equal(OreFieldRule.StableHash("Steel"), OreFieldRule.StableHash("Steel"));
        // Pinned: a changed hash would move every world's ore country.
        Assert.Equal(-1254654044, OreFieldRule.StableHash("Steel"));
    }

    [Fact]
    public void ARockLeansTheOre()
    {
        var granite = new Dictionary<string, GroundListing> { ["Granite"] = new("Granite", Array.Empty<(GroundUse, string, double)>(), new Dictionary<string, double> { ["Uranium"] = 50 }) };
        double plain = Sheet(Tile()).Ores.Single(ore => ore.Ore == "Uranium").Share;
        double leaned = Sheet(Tile(), rocks: granite).Ores.Single(ore => ore.Ore == "Uranium").Share;
        Assert.True(leaned > plain);
    }

    [Fact]
    public void RealisticOresSharesWin()
    {
        GroundSheet sheet = Sheet(Tile(), shares: new Dictionary<string, double> { ["Gold"] = 3, ["Steel"] = 1 });
        Assert.Equal(GroundSource.RealisticOres, sheet.OreSource);
        Assert.Equal("Gold", sheet.LeadingOre);
        Assert.Equal(0.75, sheet.Ores[0].Share, 9);
    }

    [Fact]
    public void EmptyRealisticOresSharesFallBackToTheSeed()
    {
        Assert.Equal(GroundSource.WorldSeed, Sheet(Tile(), shares: new Dictionary<string, double>()).OreSource);
    }

    [Fact]
    public void AFeatureNoModHasIsNothing()
    {
        GroundSheet plain = Sheet(Tile()), unknown = Sheet(Tile(features: new[] { "SomeoneElsesFeature" }));
        Assert.Equal(plain.Yields, unknown.Yields);
        Assert.Equal(plain.OreRichness, unknown.OreRichness);
    }

    [Fact]
    public void AFeatureAddsWhatItGivesAndRaisesDigging()
    {
        var features = new Dictionary<string, GroundListing>
        {
            ["MineralRich"] = new("MineralRich", Array.Empty<(GroundUse, string, double)>(), NoLean, 1.5),
            ["DryLake"] = new("DryLake", new[] { (GroundUse.Dig, "Salt", 1.0) }, NoLean),
        };
        GroundSheet sheet = Sheet(Tile(GroundSheetRule.Flat, features: new[] { "MineralRich", "DryLake" }), features: features);
        Assert.Equal(new GroundFigure(6, GroundSource.Feature), sheet.OreRichness);
        Assert.Contains(sheet.Yields, one => one is { Use: GroundUse.Dig, Yield: "Salt", From: "DryLake" });
    }

    [Fact]
    public void EveryRockGivesStoneAndTheSameKeyIsOneLine()
    {
        var limestone = new Dictionary<string, GroundListing> { ["Limestone"] = new("Limestone", new[] { (GroundUse.Dig, "Lime", 1.0), (GroundUse.Dig, "Stone", 0.5) }, NoLean) };
        GroundSheet sheet = Sheet(Tile(), rocks: limestone);
        GroundYield stone = sheet.Yields.Single(one => one.Yield == "Stone");
        Assert.Equal(1, stone.Share);
        Assert.Equal("Granite, Limestone", stone.From);
        Assert.Contains(sheet.Yields, one => one.Yield == "Lime");
    }

    [Fact]
    public void EachPlanetsmithFigureFallsBackAlone()
    {
        GroundSheet sheet = Sheet(Tile(), climate: new GroundClimate { Aridity = 0.1, WindFromDeg = 45 });
        Assert.Equal(new GroundFigure(0.1, GroundSource.Planetsmith), sheet.Dryness);
        Assert.Equal(new GroundFigure(45, GroundSource.Planetsmith), sheet.WindFrom);
        Assert.Equal(GroundSource.Game, sheet.Water.Source);
        Assert.Equal(GroundSource.Game, sheet.Inland.Source);
        Assert.Equal(new GroundFigure(22, GroundSource.Game), sheet.SummerMaxC);
        Assert.Null(sheet.Monsoon);
        Assert.DoesNotContain(sheet.Yields, one => one.Yield == "Fields");
    }

    [Fact]
    public void WithoutPlanetsmithTheGamesFiguresStandIn()
    {
        GroundSheet sheet = Sheet(Tile());
        Assert.Equal(1000 / 900.0, sheet.Dryness.Value, 9);
        Assert.Equal(270, sheet.WindFrom.Value);
        Assert.Equal(GroundSheetRule.InlandUnknown, sheet.Inland.Value);
        Assert.Contains(sheet.Yields, one => one is { Use: GroundUse.Grow, Yield: "Fields", Share: 1 });
    }

    [Theory]
    [InlineData(100, 25, 0.0606)]
    [InlineData(1000, 10, 1.1111)]
    [InlineData(5000, -10, 3)]
    public void DrynessFallsBackToRainAgainstWarmth(double rain, double warmth, double expected) =>
        Assert.Equal(expected, GroundSheetRule.Dryness(rain, warmth), 3);

    [Fact]
    public void ARiverTurnsAMill()
    {
        Assert.Equal(1, GroundSheetRule.Water(river: true, 0, 0));
        Assert.Equal(GroundSheetRule.RidgeWater, GroundSheetRule.Water(false, 1, 3000));
        Assert.Equal(GroundSheetRule.RidgeWater + GroundSheetRule.SwampWater, GroundSheetRule.Water(false, 1, 0), 9);
        GroundTileFacts riverside = Tile();
        riverside.River = true;
        Assert.Contains(Sheet(riverside).Yields, one => one is { Use: GroundUse.Power, Yield: "Water power", Share: 1 });
    }

    /// <summary>The near-enough yields (Framework 0.875.0) are the sheet's own, but for what a rock gives by its name.</summary>
    [Fact]
    public void TheRoughYieldsAreTheSheetsWithoutItsRocks()
    {
        var features = new Dictionary<string, GroundListing>
        {
            ["Rich"] = new("Rich", new[] { (GroundUse.Salvage, "Salvage", 0.75), (GroundUse.Power, GroundSheetRule.WaterPowerYield, 0.5) }, NoLean, 1.5),
        };
        foreach (int hills in new[] { GroundSheetRule.Flat, GroundSheetRule.LargeHills, GroundSheetRule.Mountainous })
            foreach (bool river in new[] { false, true })
                foreach (string[] has in new[] { Array.Empty<string>(), new[] { "Rich", "Unknown" } })
                    foreach (GroundClimate climate in new[] { GroundClimate.None, new GroundClimate { Aridity = 0.4, Flow = 0.9, SummerMaxC = 5 } })
                    {
                        GroundTileFacts facts = Tile(hills, features: has);
                        facts.River = river;
                        var rough = new Dictionary<string, double>();
                        GroundSheetRule.Rough(facts, features, climate, rough);
                        Dictionary<string, double> sheet = Sheet(facts, features: features, climate: climate).Yields.ToDictionary(static one => one.Yield, static one => one.Share);
                        Assert.Equal(sheet.OrderBy(static one => one.Key), rough.OrderBy(static one => one.Key));
                    }
    }

    [Theory]
    // Air moving east is a wind from the west, anywhere off the poles.
    [InlineData(0, 0, 270)]
    [InlineData(90, 30, 270)]
    [InlineData(-120, -45, 270)]
    public void AnEastwardWindIsFromTheWest(double lon, double lat, double from)
    {
        double l = lon * Math.PI / 180;
        Assert.Equal(from, GroundSheetRule.WindFromBearing(Math.Cos(l), 0, Math.Sin(l), lon, lat)!.Value, 6);
    }

    [Fact]
    public void ANorthwardWindIsFromTheSouth()
    {
        // At longitude 0, latitude 0, north is straight up the y axis.
        Assert.Equal(180, GroundSheetRule.WindFromBearing(0, 1, 0, 0, 0)!.Value, 6);
        Assert.Null(GroundSheetRule.WindFromBearing(0, 0, 0, 0, 0));
    }

    [Fact]
    public void A_new_maps_lumps_follow_the_sheets_shares()
    {
        // Steel in two rocks, silver in one: the sheet says 80% silver.
        double all = 1.0 + 0.5 + 0.5;
        double steelA = GroundSheetRule.LumpWeight(1.0, 1.5, all, 0.2), steelB = GroundSheetRule.LumpWeight(0.5, 1.5, all, 0.2), silver = GroundSheetRule.LumpWeight(0.5, 0.5, all, 0.8);
        Assert.Equal(all, steelA + steelB + silver, 9);
        Assert.Equal(0.8, silver / all, 9);
        Assert.Equal(2.0, steelA / steelB, 9);
        Assert.Equal(0.0, GroundSheetRule.LumpWeight(0.0, 0.0, all, 0.5));
    }

    [Theory]
    [InlineData(4, 8, 0, 300, 1200)]
    [InlineData(4, 8, 1, 300, 2400)]
    [InlineData(4, 8, 0.5, 300, 1800)]
    [InlineData(4, 8, 2, 300, 2400)]
    [InlineData(0, 0, 0.5, 0, 1)]
    public void A_deep_lump_is_its_cells_times_the_units_a_cell(double min, double max, double size, int perCell, int expected) =>
        Assert.Equal(expected, GroundSheetRule.DeepUnits(min, max, size, perCell));

    /// <summary>A reading that said the commonest ore nearly everywhere would tell nobody anything: over a made-up world, each of several ores leads somewhere, by the game's own deep commonness.</summary>
    [Fact]
    public void Several_ores_lie_deepest_somewhere_and_lumps_come_in_all_sizes()
    {
        var ores = new[] { new GroundOre("Silver", .5), new GroundOre("Gold", .5), new GroundOre("Steel", 4), new GroundOre("Plasteel", 1), new GroundOre("Uranium", 1), new GroundOre("Jade", .5) };
        var none = new Dictionary<string, GroundListing>();
        var leads = new Dictionary<string, int>();
        double least = 1, most = 0;
        for (int i = 0; i < 4000; i++)
        {
            double angle = i * 2.399963, y = 1 - 2 * (i + .5) / 4000, r = Math.Sqrt(1 - y * y);
            var facts = new GroundTileFacts { Hills = 2, X = r * Math.Cos(angle), Y = y, Z = r * Math.Sin(angle), WorldSeed = 77 };
            string lead = GroundSheetRule.OresOnly(facts, none, none, ores, sharpness: GroundSheetRule.DeepSharpness).Shares[0].Ore;
            leads[lead] = leads.GetValueOrDefault(lead) + 1;
            double size = GroundSheetRule.DeepSize(OreFieldRule.Value(77, lead, facts.X, facts.Y, facts.Z));
            (least, most) = (Math.Min(least, size), Math.Max(most, size));
        }
        Assert.True(leads.Values.Max() < 4000 * .7 && leads.Count(static one => one.Value > 4000 * .03) >= 4, string.Join(", ", leads));
        Assert.True(least < .35 && most > .9, least + " to " + most);
    }
}
