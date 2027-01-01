using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>What a world tile's ground is used for: dug, grown, powered, salvaged, or what it does for carriage.</summary>
public enum GroundUse
{
    Dig,
    Grow,
    Power,
    Salvage,
    Carry,
}

/// <summary>Where a figure on the ground sheet came from, so a reader can tell the game's own from an added layer's.</summary>
public enum GroundSource
{
    /// <summary>The base game's figures for the tile, or our fallback sum from them.</summary>
    Game,
    /// <summary>A tile feature (an Odyssey one, or any mod's), matched by name.</summary>
    Feature,
    /// <summary>A rock type of the tile, matched by name.</summary>
    Rock,
    /// <summary>The smooth ore field fixed by the world's seed (IN26).</summary>
    WorldSeed,
    /// <summary>Planetsmith's climate figures for a world it made.</summary>
    Planetsmith,
    /// <summary>[SR]Realistic Ore Generation's shares for the tile.</summary>
    RealisticOres,
}

/// <summary>One figure and where it came from.</summary>
public readonly record struct GroundFigure(double Value, GroundSource Source);

/// <summary>Something the ground gives: what for, a plain key (Lime, Salt, Salvage...), how much (0 to about 1), and which rock, feature or sum says so.</summary>
public sealed record GroundYield(GroundUse Use, string Yield, double Share, string From);

/// <summary>An ore and its share of the tile's ore, the shares summing to 1.</summary>
public sealed record GroundOreShare(string Ore, double Share);

/// <summary>An ore the world has, by name, and how common the game makes it (its scatter commonality).</summary>
public sealed record GroundOre(string Ore, double Commonality);

/// <summary>What a rock or a feature, by name, adds to a tile: what it gives, how it leans the ore, and how much it raises digging.</summary>
public sealed record GroundListing(string Name, IReadOnlyList<(GroundUse Use, string Yield, double Share)> Gives, IReadOnlyDictionary<string, double> OreLean, double Digging = 1);

/// <summary>The base game's facts for one tile (layer 1), read by the game side.</summary>
public sealed class GroundTileFacts
{
    /// <summary>The tile's rock types, as the game answers for the map you would land on (IN31: never our own copy of its sum).</summary>
    public IReadOnlyList<string> Rocks = Array.Empty<string>();
    /// <summary>The game's hilliness for ore, as its enum's number: 1 flat to 5 impassable, 0 undefined.</summary>
    public int Hills;
    public bool River, Coast, Caves;
    public double RainfallMm, AverageTempC, Swampiness, ElevationM, LatitudeDeg;
    /// <summary>The coldest and warmest of the year, by the game's seasonal curve.</summary>
    public double WinterMinC, SummerMaxC;
    /// <summary>The tile's centre on the planet; only its direction counts.</summary>
    public double X, Y, Z;
    public int WorldSeed;
    /// <summary>The tile's features by defName (layer 2); empty without Odyssey or a mod that adds them.</summary>
    public IReadOnlyList<string> Features = Array.Empty<string>();
}

/// <summary>Planetsmith's figures for one tile (layer 3), each null where it is missing; each falls back alone.</summary>
public sealed class GroundClimate
{
    public double? Aridity, Flow, Continentality, Monsoon, WinterMinC, SummerMaxC;
    /// <summary>The bearing the prevailing wind blows from, degrees clockwise from north.</summary>
    public double? WindFromDeg;

    public static readonly GroundClimate None = new();
}

/// <summary>A tile's ground sheet: what can be dug, grown, powered or salvaged there, each figure with its source.</summary>
public sealed class GroundSheet
{
    public IReadOnlyList<string> Rocks = Array.Empty<string>();
    public int Hills;
    /// <summary>How much ore: the game's own ore lumps for every 10,000 cells of a map at these hills, raised by a feature.</summary>
    public GroundFigure OreRichness;
    /// <summary>Which ore, largest share first; empty when the world has no ore.</summary>
    public IReadOnlyList<GroundOreShare> Ores = Array.Empty<GroundOreShare>();
    public GroundSource OreSource;
    /// <summary>[SR]Realistic Ore Generation's deep ore, for its deep drills, largest share first; empty without it.</summary>
    public IReadOnlyList<GroundOreShare> DeepOres = Array.Empty<GroundOreShare>();
    public string? LeadingOre => Ores.Count > 0 ? Ores[0].Ore : null;
    /// <summary>Dryness as Planetsmith's aridity: rain against what the warmth would dry, below 0.2 arid, 0.65 humid, at most 3.</summary>
    public GroundFigure Dryness;
    /// <summary>Water drained through, as Planetsmith's flow: about 0.3 on a ridge, 1 along a major river.</summary>
    public GroundFigure Water;
    public GroundFigure WindFrom;
    /// <summary>How far inland, 0 at the coast to 1 deep inland.</summary>
    public GroundFigure Inland;
    public GroundFigure WinterMinC, SummerMaxC;
    /// <summary>Planetsmith's summer monsoon, 1 for 1,400 mm of rain a year; null without it.</summary>
    public double? Monsoon;
    /// <summary>Everything the ground gives, one line for each use and key, the largest share kept.</summary>
    public IReadOnlyList<GroundYield> Yields = Array.Empty<GroundYield>();
}

/// <summary>
/// A tile's ore and nothing else (Framework 0.1057.0; PR5 to PR7 in docs/development/world/prospecting.md): the sheet's own ore, without the climate and the year's
/// temperatures that make a sheet dear, for whoever asks of thousands of tiles.
/// </summary>
/// <param name="Lumps">Ore lumps for every 10,000 cells of a map, by the hills and the features alone: what anybody can see.</param>
/// <param name="Shares">Which ore is there now, largest share first.</param>
/// <param name="Rocks">The tile's rocks, by name.</param>
/// <param name="Leans">How the rocks lean each ore they lean at all: what anybody can tell from the rock, with no survey.</param>
public sealed record GroundOreReading(double Lumps, IReadOnlyList<GroundOreShare> Shares, IReadOnlyList<string> Rocks, IReadOnlyDictionary<string, double> Leans)
{
    /// <summary>How much beside what the hills usually hold (Framework 0.1062.0; PR20): 1 for ordinary, and what only a look at the ground can tell.</summary>
    public double Richness { get; init; } = 1.0;

    /// <summary>How much of all the ore that ever lay here is there still, 0 to 1 (PR22).</summary>
    public double Held { get; init; } = 1.0;

    /// <summary>How much is left of each ore that was mined here, 0 to 1; an ore not named is whole.</summary>
    public IReadOnlyDictionary<string, double> Left { get; init; } = Nothing;

    static readonly IReadOnlyDictionary<string, double> Nothing = new Dictionary<string, double>();

    /// <summary>The ore lumps a map made here now would hold for every 10,000 cells.</summary>
    public double Present => Lumps * Richness * Held;

    /// <summary>How much is left of an ore, 0 to 1.</summary>
    public double LeftOf(string ore) => Left.TryGetValue(ore, out double left) ? left : 1.0;

    /// <summary>An ore's share of the tile's ore, 0 where it has none.</summary>
    public double ShareOf(string ore)
    {
        foreach (GroundOreShare each in Shares)
            if (each.Ore == ore) return each.Share;
        return 0.0;
    }

    /// <summary>How the rocks lean an ore: 1 where they say nothing of it.</summary>
    public double LeanOf(string ore) => Leans.TryGetValue(ore, out double lean) ? lean : 1.0;
}

/// <summary>
/// The ground sheet of one world tile (Framework 0.770.0; docs/development/world-industry.md, Part D, IN25 to IN27, IN30, IN31), game-free. Four layers,
/// each adding to the last and each working without the next: the base game's facts; tile features by name; Planetsmith's climate, each figure
/// falling back alone; and [SR]Realistic Ore Generation's ore shares, which win over the seed's field where they are present.
/// <para>**Hills set how much** (IN25), by the game's own ore lumps for every 10,000 cells of a map (flat 4, small hills 8, large hills 11, mountains 15,
/// impassable 16, read in <c>GenStep_RocksFromGrid</c>); **rock and the seed's field set what** (IN26).</para>
/// <para>Every fallback below is a simplification for the game and is marked as authored [A].</para>
/// </summary>
public static class GroundSheetRule
{
    /// <summary>The game's hilliness numbers.</summary>
    public const int Flat = 1, SmallHills = 2, LargeHills = 3, Mountainous = 4, Impassable = 5;

    /// <summary>The game's ore lumps for every 10,000 cells at a hilliness, with 10 where it is undefined, as the game does.</summary>
    public static double OreLumpsAt(int hills) => hills switch
    {
        Flat => 4,
        SmallHills => 8,
        LargeHills => 11,
        Mountainous => 15,
        Impassable => 16,
        _ => 10,
    };

    /// <summary>The mountains' figure, which counts as a full share of ore for the sheet's "Ore" line.</summary>
    public const double FullOre = 15;

    /// <summary>The sheet's two lines every tile's rock and ore give, by name: a place that digs is named after what it digs by them (Framework 0.868.0).</summary>
    public const string StoneYield = "Stone", OreYield = "Ore";

    /// <summary>The two lines its climate and its water give, by name.</summary>
    public const string FieldsYield = "Fields", WaterPowerYield = "Water power";

    /// <summary>
    /// How sharply the seed's field picks a leading ore [A]: the field's value is raised to this power, so where one ore's field stands high it takes
    /// most of the share and the country reads as that ore's, while every ore keeps a little.
    /// </summary>
    public const double FieldSharpness = 3;

    /// <summary>
    /// The same for what lies deep down (Framework 0.1061.0) [A]: a deep reading names one ore, so its country must stand out from the commonest one's. At 7 the commonest of the game's
    /// deep ores leads under about as much of the world as the game's own draw would give it.
    /// </summary>
    public const double DeepSharpness = 7;

    /// <summary>
    /// The fallback for dryness [A]: rain against what the warmth would dry, in mm a year, 400 at or below 0 °C and 50 more for each degree above.
    /// A rough stand-in for evaporation, shaped so a desert of 100 mm at 25 °C reads arid (0.06) and a temperate forest of 1,000 mm at 10 °C humid (1.1).
    /// </summary>
    public const double DryingBaseMm = 400, DryingPerDegreeMm = 50;

    /// <summary>Planetsmith's cap on dryness, which the sea also has.</summary>
    public const double DrynessCap = 3;

    /// <summary>Planetsmith's arid and humid marks for dryness.</summary>
    public const double Arid = 0.2, Humid = 0.65;

    /// <summary>
    /// The fallback for water [A]: a river is a major river's 1; otherwise a ridge's 0.3, with swamp adding up to 0.35 on low ground and none at
    /// 2,000 m and above.
    /// </summary>
    public const double RidgeWater = 0.3, SwampWater = 0.35, HighGroundM = 2000;

    /// <summary>The fallback for how far inland [A]: 0 on a coast; otherwise "inland, how far not known", halfway.</summary>
    public const double InlandUnknown = 0.5;

    /// <summary>Water above this is enough to turn a mill [A]; the share rises to 1 along a major river.</summary>
    public const double MillWater = 0.6;

    /// <summary>A summer below this, in °C, is too short for fields [A]; the share rises to 1 at it.</summary>
    public const double FieldsSummerC = 10;

    /// <summary>The ground sheet of a tile.</summary>
    /// <param name="facts">The base game's facts (layer 1).</param>
    /// <param name="rocks">What each rock type adds, by name; a rock not listed still gives building stone.</param>
    /// <param name="features">What each feature adds, by name (layer 2); a feature not listed adds nothing.</param>
    /// <param name="ores">The world's ores and how common each is.</param>
    /// <param name="climate">Planetsmith's figures (layer 3), or <see cref="GroundClimate.None"/>.</param>
    /// <param name="oreShares">[SR]Realistic Ore Generation's shares of surface ore for the tile (layer 4), ore name to share, or null.</param>
    /// <param name="deepShares">Its shares of deep ore, or null.</param>
    public static GroundSheet Of(GroundTileFacts facts, IReadOnlyDictionary<string, GroundListing> rocks, IReadOnlyDictionary<string, GroundListing> features,
        IReadOnlyList<GroundOre> ores, GroundClimate? climate = null, IReadOnlyDictionary<string, double>? oreShares = null,
        IReadOnlyDictionary<string, double>? deepShares = null)
    {
        climate ??= GroundClimate.None;
        List<GroundListing> rockListings = facts.Rocks.Select(name => rocks.TryGetValue(name, out GroundListing? listing) ? listing : null).OfType<GroundListing>().ToList();
        List<GroundListing> featureListings = facts.Features.Select(name => features.TryGetValue(name, out GroundListing? listing) ? listing : null).OfType<GroundListing>().ToList();

        double digging = Digging(featureListings);
        var sheet = new GroundSheet
        {
            Rocks = facts.Rocks,
            Hills = facts.Hills,
            OreRichness = new GroundFigure(OreLumpsAt(facts.Hills) * digging, digging > 1 ? GroundSource.Feature : GroundSource.Game),
            Dryness = climate.Aridity is { } aridity ? new(aridity, GroundSource.Planetsmith) : new(Dryness(facts.RainfallMm, facts.AverageTempC), GroundSource.Game),
            Water = climate.Flow is { } flow ? new(flow, GroundSource.Planetsmith) : new(Water(facts.River, facts.Swampiness, facts.ElevationM), GroundSource.Game),
            WindFrom = climate.WindFromDeg is { } wind ? new(wind, GroundSource.Planetsmith) : new(PrevailingWindRule.PrevailingFrom(facts.LatitudeDeg), GroundSource.Game),
            Inland = climate.Continentality is { } inland ? new(inland, GroundSource.Planetsmith) : new(facts.Coast ? 0 : InlandUnknown, GroundSource.Game),
            WinterMinC = climate.WinterMinC is { } winter ? new(winter, GroundSource.Planetsmith) : new(facts.WinterMinC, GroundSource.Game),
            SummerMaxC = climate.SummerMaxC is { } summer ? new(summer, GroundSource.Planetsmith) : new(facts.SummerMaxC, GroundSource.Game),
            Monsoon = climate.Monsoon,
        };

        (sheet.Ores, sheet.OreSource) = Shares(facts, ores, rockListings, oreShares);
        if (deepShares is { Count: > 0 }) sheet.DeepOres = Normalised(deepShares.Select(pair => (pair.Key, pair.Value)));

        var yields = new List<GroundYield>();
        foreach (string rock in facts.Rocks) yields.Add(new GroundYield(GroundUse.Dig, StoneYield, 1, rock));
        foreach (GroundListing listing in rockListings.Concat(featureListings))
            foreach ((GroundUse use, string yield, double share) in listing.Gives) yields.Add(new GroundYield(use, yield, share, listing.Name));
        if (sheet.LeadingOre != null) yields.Add(new GroundYield(GroundUse.Dig, OreYield, OreShare(sheet.OreRichness.Value), "hills"));
        if (FieldsShare(sheet.Dryness.Value, sheet.SummerMaxC.Value) is var fields and > 0) yields.Add(new GroundYield(GroundUse.Grow, FieldsYield, fields, "climate"));
        if (MillShare(sheet.Water.Value) is var mill and > 0) yields.Add(new GroundYield(GroundUse.Power, WaterPowerYield, mill, "water"));
        sheet.Yields = Merged(yields);
        return sheet;
    }

    static double Digging(IReadOnlyList<GroundListing> features) => features.Count == 0 ? 1 : Math.Max(1, features.Max(listing => listing.Digging));

    static (IReadOnlyList<GroundOreShare>, GroundSource) Shares(GroundTileFacts facts, IReadOnlyList<GroundOre> ores, IReadOnlyList<GroundListing> rocks, IReadOnlyDictionary<string, double>? given,
        double sharpness = FieldSharpness) =>
        given is { Count: > 0 } && given.Values.Sum() > 0
            ? (Normalised(given.Select(pair => (pair.Key, pair.Value))), GroundSource.RealisticOres)
            : (SeedShares(facts, ores, rocks, sharpness), GroundSource.WorldSeed);

    /// <summary>A tile's ore by the sheet's own sums, and nothing else (Framework 0.1057.0). Of the facts it reads the rocks, the hills, the features, the place and the seed.</summary>
    public static GroundOreReading OresOnly(GroundTileFacts facts, IReadOnlyDictionary<string, GroundListing> rocks, IReadOnlyDictionary<string, GroundListing> features,
        IReadOnlyList<GroundOre> ores, IReadOnlyDictionary<string, double>? oreShares = null, double sharpness = FieldSharpness)
    {
        List<GroundListing> rockListings = facts.Rocks.Select(name => rocks.TryGetValue(name, out GroundListing? listing) ? listing : null).OfType<GroundListing>().ToList();
        List<GroundListing> featureListings = facts.Features.Select(name => features.TryGetValue(name, out GroundListing? listing) ? listing : null).OfType<GroundListing>().ToList();
        var leans = new Dictionary<string, double>();
        foreach (GroundListing rock in rockListings)
            foreach ((string ore, double by) in rock.OreLean) leans[ore] = leans.TryGetValue(ore, out double had) ? had * by : by;
        return new GroundOreReading(OreLumpsAt(facts.Hills) * Digging(featureListings), Shares(facts, ores, rockListings, oreShares, sharpness).Item1, facts.Rocks, leans);
    }

    /// <summary>
    /// Where in the range of its own lump sizes a deep lump of an ore lies, 0 to 1, by how strong the ore's field is there (Framework 0.1061.0; PR14): the heart of its country holds the
    /// largest. The field keeps mostly between a fifth and four fifths, so that is the range spread over all sizes [A].
    /// </summary>
    public static double DeepSize(double field) => Math.Clamp((field - 0.2) / 0.6, 0, 1);

    /// <summary>
    /// How much of an ore one deep lump holds, in units (moved here from the road work's rules in 0.1061.0): the lump's cells, by <paramref name="size"/> (0 to 1) within the game's own
    /// range, times the game's units a cell.
    /// </summary>
    public static int DeepUnits(double lumpMin, double lumpMax, double size, int perCell) =>
        Math.Max(1, (int)Math.Ceiling(lumpMin + (Math.Max(lumpMax, lumpMin) - lumpMin) * Math.Clamp(size, 0, 1))) * Math.Max(1, perCell);

    /// <summary>
    /// How likely a lump on a new map is to be one rock, so the ore there follows the tile's sheet (Framework 0.1057.0; PR7): its ore's share of what all the sheet's ores together weigh
    /// in the game's own draw, split among the rocks that hold the same ore as the game splits it. All the ores together keep the weight they had, so what is no ore is as likely as before.
    /// </summary>
    /// <param name="own">The rock's own commonness.</param>
    /// <param name="sameOre">The commonness of every rock with the same ore.</param>
    /// <param name="all">The commonness of every ore on the sheet.</param>
    /// <param name="share">The ore's share on the sheet.</param>
    public static double LumpWeight(double own, double sameOre, double all, double share) => own <= 0 || sameOre <= 0 ? 0 : Math.Max(0, share) * all * own / sameOre;

    /// <summary>
    /// What a tile gives, near enough to choose between many tiles without a sheet for each (Framework 0.875.0): the sheet's own sums from its hills, climate,
    /// water and features. It leaves out only what needs the tile's rocks or its ores by name: a rock's own gifts (lime, oil), and which ore it holds.
    /// </summary>
    /// <param name="facts">The tile's facts; its rocks, coast, place and winter are not read.</param>
    /// <param name="into">Yield name to share: added to, the larger share kept. The caller clears it.</param>
    public static void Rough(GroundTileFacts facts, IReadOnlyDictionary<string, GroundListing> features, GroundClimate climate, IDictionary<string, double> into)
    {
        void Give(string name, double share)
        {
            if (share > 0 && (!into.TryGetValue(name, out double had) || share > had)) into[name] = share;
        }
        double digging = 1;
        foreach (string name in facts.Features)
        {
            if (!features.TryGetValue(name, out GroundListing? listing)) continue;
            digging = Math.Max(digging, listing.Digging);
            foreach ((_, string yield, double share) in listing.Gives) Give(yield, share);
        }
        Give(StoneYield, 1);
        Give(OreYield, OreShare(OreLumpsAt(facts.Hills) * digging));
        Give(FieldsYield, FieldsShare(climate.Aridity ?? Dryness(facts.RainfallMm, facts.AverageTempC), climate.SummerMaxC ?? facts.SummerMaxC));
        Give(WaterPowerYield, MillShare(climate.Flow ?? Water(facts.River, facts.Swampiness, facts.ElevationM)));
    }

    /// <summary>The ore line's share, from the lumps for every 10,000 cells: full at the mountains' figure.</summary>
    static double OreShare(double lumps) => Math.Min(1, lumps / FullOre);

    /// <summary>What the water is worth to a mill, 0 to 1: nothing up to <see cref="MillWater"/>, all along a major river.</summary>
    static double MillShare(double water) => water > MillWater ? Math.Min(1, (water - MillWater) / (1 - MillWater)) : 0;

    /// <summary>The fallback for dryness: rain against what the warmth would dry, at most <see cref="DrynessCap"/>.</summary>
    public static double Dryness(double rainfallMm, double averageTempC) =>
        Math.Min(DrynessCap, Math.Max(0, rainfallMm) / (DryingBaseMm + DryingPerDegreeMm * Math.Max(0, averageTempC)));

    /// <summary>The fallback for water drained through.</summary>
    public static double Water(bool river, double swampiness, double elevationM) =>
        river ? 1 : RidgeWater + SwampWater * Math.Clamp(swampiness, 0, 1) * (1 - Math.Clamp(elevationM / HighGroundM, 0, 1));

    /// <summary>How well fields grow, 0 to 1: nothing when arid, all when humid, scaled down by a short summer [A].</summary>
    public static double FieldsShare(double dryness, double summerMaxC) =>
        Math.Clamp((dryness - Arid) / (Humid - Arid), 0, 1) * Math.Clamp(summerMaxC / FieldsSummerC, 0, 1);

    /// <summary>The seed's shares (IN26): each ore's commonality, leaned by the tile's rocks, times its field raised to <see cref="FieldSharpness"/>.</summary>
    static IReadOnlyList<GroundOreShare> SeedShares(GroundTileFacts facts, IReadOnlyList<GroundOre> ores, IReadOnlyList<GroundListing> rocks, double sharpness) =>
        Normalised(ores.Select(ore =>
        {
            double lean = rocks.Aggregate(1.0, (product, rock) => product * (rock.OreLean.TryGetValue(ore.Ore, out double by) ? by : 1));
            double field = OreFieldRule.Value(facts.WorldSeed, ore.Ore, facts.X, facts.Y, facts.Z);
            return (ore.Ore, Math.Max(0, ore.Commonality) * lean * Math.Pow(field, sharpness));
        }));

    static IReadOnlyList<GroundOreShare> Normalised(IEnumerable<(string Ore, double Weight)> weights)
    {
        var list = weights.Where(one => one.Weight > 0).ToList();
        double total = list.Sum(one => one.Weight);
        if (total <= 0) return Array.Empty<GroundOreShare>();
        return list.Select(one => new GroundOreShare(one.Ore, one.Weight / total)).OrderByDescending(one => one.Share).ThenBy(one => one.Ore, StringComparer.Ordinal).ToList();
    }

    /// <summary>One line for each use and key: the largest share, with every source that gives it named.</summary>
    static IReadOnlyList<GroundYield> Merged(IEnumerable<GroundYield> yields) =>
        yields.GroupBy(one => (one.Use, one.Yield))
            .Select(group => new GroundYield(group.Key.Use, group.Key.Yield, group.Max(one => one.Share), string.Join(", ", group.Select(one => one.From).Distinct())))
            .OrderBy(one => one.Use).ThenByDescending(one => one.Share).ThenBy(one => one.Yield, StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// The bearing a wind blows from, degrees clockwise from north, from the direction it moves at a tile, given as a vector in the game's world
    /// space, at the tile's longitude and latitude. The game's world has north up its y axis and longitude <c>atan2(x, -z)</c>, so at a tile east
    /// is (cos lon, 0, sin lon) and north (-sin lat sin lon, cos lat, sin lat cos lon). Null for a still or vertical wind.
    /// </summary>
    public static double? WindFromBearing(double moveX, double moveY, double moveZ, double longitudeDeg, double latitudeDeg)
    {
        double lon = longitudeDeg * Math.PI / 180, lat = latitudeDeg * Math.PI / 180;
        double east = moveX * Math.Cos(lon) + moveZ * Math.Sin(lon);
        double north = -moveX * Math.Sin(lat) * Math.Sin(lon) + moveY * Math.Cos(lat) + moveZ * Math.Sin(lat) * Math.Cos(lon);
        if (Math.Abs(east) < 1e-9 && Math.Abs(north) < 1e-9) return null;
        double towards = Math.Atan2(east, north) * 180 / Math.PI;
        return ((towards + 180) % 360 + 360) % 360;
    }
}
