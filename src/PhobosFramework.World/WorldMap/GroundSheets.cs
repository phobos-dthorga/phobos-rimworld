using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// A world tile's ground sheet: what can be dug, grown, powered or salvaged there (Framework 0.770.0; docs/development/world-industry.md, Part D, IN25 to
/// IN27, IN30, IN31), from four layers, each working without the next: the base game; tile features by name (<see cref="PhobosGroundSheetDef"/>);
/// Planetsmith's climate (<see cref="PlanetsmithClimate"/>); and [SR]Realistic Ore Generation's ore (<see cref="RealisticOres"/>). The sums are
/// <see cref="GroundSheetRule"/>'s.
/// <para>**Who acts on it**: towns choosing where to open a place (D'thorga Industry). **Cost**: worked out for a tile when first asked and kept for the session; nothing saved, and never
/// for all tiles. A new world clears it.</para>
/// <para>**Rocks are the game's answer** (IN31): <c>World.NaturalRockTypesIn</c>, which Worldbuilder may replace, so the sheet never disagrees with the map
/// you land on. **A mine founded later saves what it digs by name** (IN30): an ore's name here is the defName of the thing mined (Steel, Silver), which a
/// new ore mod cannot move, though it may change a tile's shares.</para>
/// </summary>
public static class GroundSheets
{
    static readonly Dictionary<PlanetTile, GroundSheet> sheets = new();
    static World? world;
    static List<GroundOre>? ores;
    static Dictionary<string, string>? oreNames;

    static void SameWorld()
    {
        if (world == Find.World) return;
        world = Find.World;
        planetsmith = null;
        sheets.Clear();
    }

    // Whether Planetsmith made this world, asked once for the quick reading of many tiles; null until then.
    static bool? planetsmith;
    // The one set of facts the quick reading fills again for each tile. Not saved.
    static readonly GroundTileFacts quick = new();
    static readonly List<string> quickFeatures = new();

    /// <summary>A tile's sheet where it is worked out already; null where it is not, and none is worked out for asking (Framework 0.875.0).</summary>
    public static GroundSheet? Known(PlanetTile tile)
    {
        SameWorld();
        return sheets.TryGetValue(tile, out GroundSheet? known) ? known : null;
    }

    /// <summary>
    /// What a surface tile's ground gives, near enough to choose between many (Framework 0.875.0; <see cref="GroundSheetRule.Rough"/>): from figures the game
    /// holds in memory, with no sheet worked out and nothing kept. Its rocks are never asked for, which is what makes a sheet dear.
    /// </summary>
    /// <param name="into">Yield name to share: added to.</param>
    public static void Quick(PlanetTile tile, IDictionary<string, double> into)
    {
        if (!tile.Valid || Find.WorldGrid?.Surface is not { } surface || tile.Layer != surface) return;
        SameWorld();
        planetsmith ??= PlanetsmithClimate.Valid;
        Tile data = surface[tile.tileId];
        quickFeatures.Clear();
        foreach (TileMutatorDef feature in data.Mutators) quickFeatures.Add(feature.defName);
        quick.Features = quickFeatures;
        quick.Hills = (int)data.HillinessForOreGeneration;
        quick.River = data is SurfaceTile { Rivers.Count: > 0 };
        quick.RainfallMm = data.rainfall;
        quick.AverageTempC = data.temperature;
        quick.Swampiness = data.swampiness;
        quick.ElevationM = data.elevation;
        // The year's warmest by the season's swing alone: the sheet's own reading takes 134 samples of the year.
        quick.SummerMaxC = data.temperature + System.Math.Abs(GenTemperature.SeasonalShiftAmplitudeAt(tile));
        GroundSheetRule.Rough(quick, PhobosGroundSheetDef.Features, PlanetsmithClimate.Quick(tile.tileId, surface.TilesCount, planetsmith.Value), into);
    }

    /// <summary>
    /// The bearing the wind mostly blows from at a tile, degrees clockwise from north (Framework 0.912.0): the sheet's own answer, by the same two layers, with
    /// no sheet worked out for asking. Planetsmith's where it has one; else the belt of the tile's latitude.
    /// </summary>
    public static double WindFrom(PlanetTile tile) => Known(tile)?.WindFrom.Value ?? PlanetsmithClimate.WindAt(tile) ?? PrevailingWindRule.PrevailingFrom(Find.WorldGrid.LongLatOf(tile).y);

    /// <summary>
    /// A surface tile's ore alone, as its sheet says it (Framework 0.1057.0; docs/development/world/prospecting.md), with no sheet worked out and nothing kept: for a list or a
    /// picture of many tiles, a few microseconds each. Null where there is no ground. With Realistic Ore Generation it is as dear as that mod's own answer, so ask of few.
    /// </summary>
    /// <remarks>Since 0.1062.0 with how rich the ground is and less what was mined of it (PR20, PR22), but with Realistic Ore Generation, whose word stands alone.</remarks>
    public static GroundOreReading? OresOf(PlanetTile tile)
    {
        if (FactsOf(tile) is not { } facts) return null;
        GroundOreReading ground = GroundSheetRule.OresOnly(facts, PhobosGroundSheetDef.Rocks, PhobosGroundSheetDef.Features, Ores, RealisticOres.At(tile).Surface);
        return RealisticOres.Active ? ground : GroundStoreRule.With(ground, Richness(facts), WorldComponent_PhobosGroundStock.LeftIn(tile));
    }

    /// <summary>
    /// What anybody can tell of a surface tile's ore from the map alone (Framework 0.1062.0, PR27): its hills, its rocks and how they lean. Never the shares, so Realistic Ore Generation is
    /// not asked, whose first answer for a tile walks the whole world. For looking over thousands of tiles.
    /// </summary>
    public static (double Lumps, IReadOnlyList<string> Rocks, IReadOnlyDictionary<string, double> Leans)? RockOf(PlanetTile tile) => FactsOf(tile) is { } facts
        && GroundSheetRule.OresOnly(facts, PhobosGroundSheetDef.Rocks, PhobosGroundSheetDef.Features, NoOres) is { } rock ? (rock.Lumps, rock.Rocks, rock.Leans) : null;

    static readonly IReadOnlyList<GroundOre> NoOres = new List<GroundOre>();

    static double Richness(GroundTileFacts facts) => GroundStoreRule.Richness(facts.WorldSeed, facts.X, facts.Y, facts.Z);

    /// <summary>How rich a surface tile's ground is beside what its hills usually hold, half to double; 1 where that is not ours to say.</summary>
    internal static double RichnessOf(PlanetTile tile) => !RealisticOres.Active && FactsOf(tile) is { } facts ? Richness(facts) : 1.0;

    /// <summary>
    /// What lies deep under a surface tile (Framework 0.1061.0; PR14 in docs/development/world/prospecting.md): each deep ore's share, the most first, and how large its lumps are
    /// there, 0 to 1 of the ore's own range. By the ores' own fields and the tile's rock, as the ore in its hills is, so a silver range has silver under it too; with Realistic Ore
    /// Generation, that mod's own deep shares. Never rolled. Empty where there is no ground.
    /// </summary>
    /// <param name="ores">Every ore there is deep down, with how common the game makes it.</param>
    internal static List<(string Ore, double Share, double Size)> DeepOf(PlanetTile tile, IReadOnlyList<GroundOre> ores) => FactsOf(tile) is not { } facts ? new()
        : GroundSheetRule.OresOnly(facts, PhobosGroundSheetDef.Rocks, PhobosGroundSheetDef.Features, ores, RealisticOres.At(tile).Deep, GroundSheetRule.DeepSharpness).Shares
            .Select(one => (one.Ore, one.Share, GroundSheetRule.DeepSize(OreFieldRule.Value(facts.WorldSeed, one.Ore, facts.X, facts.Y, facts.Z)))).ToList();

    /// <summary>The facts an ore reading asks for, and no others; null where there is no ground.</summary>
    static GroundTileFacts? FactsOf(PlanetTile tile)
    {
        if (!tile.Valid || Find.WorldGrid?.Surface is not { } surface || tile.Layer != surface) return null;
        Tile data = surface[tile.tileId];
        if (data.PrimaryBiome == null) return null;
        Vector3 centre = Find.WorldGrid.GetTileCenter(tile);
        return new GroundTileFacts
        {
            Rocks = Find.World.NaturalRockTypesIn(tile).Select(static rock => rock.defName).ToList(),
            Hills = (int)data.HillinessForOreGeneration,
            X = centre.x,
            Y = centre.y,
            Z = centre.z,
            WorldSeed = Find.World.info.Seed,
            Features = data.Mutators.Select(static feature => feature.defName).ToList(),
        };
    }

    /// <summary>An ore's share of all ore in ordinary ground, by how common the game makes each: what a tile's own share is measured against (PR2). 0 for one the world has none of.</summary>
    public static double OrdinaryShare(string ore)
    {
        double all = 0.0, mine = 0.0;
        foreach (GroundOre each in Ores)
        {
            all += System.Math.Max(0.0, each.Commonality);
            if (each.Ore == ore) mine = System.Math.Max(0.0, each.Commonality);
        }
        return all > 0.0 ? mine / all : 0.0;
    }

    /// <summary>The world's ores with how common each is.</summary>
    internal static IReadOnlyList<GroundOre> WorldOres => Ores;

    /// <summary>Every ore the world has, by the name of the thing mined (Framework 0.1057.0).</summary>
    public static IEnumerable<string> OreNames => Ores.Where(static ore => ore.Commonality > 0.0).Select(static ore => ore.Ore);

    /// <summary>A tile's ground sheet; null in orbit, in space, or where the tile has no biome.</summary>
    public static GroundSheet? Of(PlanetTile tile)
    {
        if (!tile.Valid || Find.World == null || Find.WorldGrid == null || tile.LayerDef == null || tile.LayerDef.isSpace) return null;
        SameWorld();
        if (sheets.TryGetValue(tile, out GroundSheet? known)) return known;
        Tile? data = Find.WorldGrid[tile];
        if (data?.PrimaryBiome == null) return null;
        var surface = data as SurfaceTile;
        Vector3 centre = Find.WorldGrid.GetTileCenter(tile);
        Vector2 longLat = Find.WorldGrid.LongLatOf(tile);
        var facts = new GroundTileFacts
        {
            Rocks = Find.World.NaturalRockTypesIn(tile).Select(rock => rock.defName).ToList(),
            Hills = (int)data.HillinessForOreGeneration,
            River = surface?.Rivers is { Count: > 0 },
            Coast = Find.World.CoastDirectionAt(tile).IsValid,
            Caves = Find.World.HasCaves(tile),
            RainfallMm = data.rainfall,
            AverageTempC = data.temperature,
            Swampiness = data.swampiness,
            ElevationM = data.elevation,
            LatitudeDeg = longLat.y,
            WinterMinC = GenTemperature.MinTemperatureAtTile(tile),
            SummerMaxC = GenTemperature.MaxTemperatureAtTile(tile),
            X = centre.x,
            Y = centre.y,
            Z = centre.z,
            WorldSeed = Find.World.info.Seed,
            Features = data.Mutators.Select(feature => feature.defName).ToList(),
        };
        (IReadOnlyDictionary<string, double>? surfaceOre, IReadOnlyDictionary<string, double>? deepOre) = RealisticOres.At(tile);
        GroundSheet sheet = GroundSheetRule.Of(facts, PhobosGroundSheetDef.Rocks, PhobosGroundSheetDef.Features, Ores, PlanetsmithClimate.At(tile), surfaceOre, deepOre);
        sheets[tile] = sheet;
        return sheet;
    }

    /// <summary>
    /// The ores the world has: every resource rock's mined thing, by its defName, with how common the game makes it; the rocks the game's own
    /// mineral-rich feature leaves out (its <c>resourceBlacklist</c>) are left out here too.
    /// </summary>
    static List<GroundOre> Ores
    {
        get
        {
            if (ores != null) return ores;
            HashSet<ThingDef> left = DefDatabase<TileMutatorDef>.GetNamedSilentFail("MineralRich")?.resourceBlacklist?.ToHashSet() ?? new HashSet<ThingDef>();
            ores = DefDatabase<ThingDef>.AllDefs
                .Where(def => def.building is { isResourceRock: true, mineableThing: not null } && !left.Contains(def))
                .GroupBy(def => def.building.mineableThing.defName)
                .Select(group => new GroundOre(group.Key, group.Sum(def => def.building.mineableScatterCommonality)))
                .OrderBy(ore => ore.Ore, System.StringComparer.Ordinal)
                .ToList();
            return ores;
        }
    }

    /// <summary>An ore's name as the sheet keeps it: a resource rock's name becomes the thing it gives (MineableSteel to Steel); any other name stays.</summary>
    public static string OreNameOf(string name)
    {
        oreNames ??= DefDatabase<ThingDef>.AllDefs.Where(def => def.building is { isResourceRock: true, mineableThing: not null })
            .ToDictionary(def => def.defName, def => def.building.mineableThing.defName);
        return oreNames.TryGetValue(name, out string? mined) ? mined : name;
    }

    /// <summary>The sheet in plain English, for the dev-mode readout only: never shown in play.</summary>
    public static string Describe(PlanetTile tile, GroundSheet sheet)
    {
        static string Figure(GroundFigure figure, string format = "0.00") => $"{figure.Value.ToString(format)} ({figure.Source})";
        var text = new StringBuilder();
        text.AppendLine($"Ground sheet of tile {tile} ({Find.WorldGrid.LongLatOf(tile).y:0.0}° latitude):");
        text.AppendLine($"  Rocks: {(sheet.Rocks.Count == 0 ? "none" : string.Join(", ", sheet.Rocks))}; hills {(Hilliness)sheet.Hills}");
        text.AppendLine($"  Ore: {Figure(sheet.OreRichness, "0.#")} lumps for every 10,000 cells; which, by {sheet.OreSource}: "
            + (sheet.Ores.Count == 0 ? "none" : string.Join(", ", sheet.Ores.Take(5).Select(ore => $"{ore.Ore} {ore.Share:P0}"))));
        if (sheet.DeepOres.Count > 0) text.AppendLine("  Deep ore: " + string.Join(", ", sheet.DeepOres.Take(5).Select(ore => $"{ore.Ore} {ore.Share:P0}")));
        text.AppendLine($"  Dryness {Figure(sheet.Dryness)}; water {Figure(sheet.Water)}; inland {Figure(sheet.Inland)}");
        text.AppendLine($"  Wind from {Figure(sheet.WindFrom, "0")}°; coldest {Figure(sheet.WinterMinC, "0")} °C, warmest {Figure(sheet.SummerMaxC, "0")} °C"
            + (sheet.Monsoon is { } monsoon ? $"; monsoon {monsoon:0.00}" : ""));
        foreach (IGrouping<GroundUse, GroundYield> use in sheet.Yields.GroupBy(one => one.Use))
            text.AppendLine($"  {use.Key}: " + string.Join("; ", use.Select(one => $"{one.Yield} {one.Share:0.##} ({one.From})")));
        text.Append($"  Layers: Planetsmith {(PlanetsmithClimate.Valid ? "read" : "none in this world")}; Realistic Ore Generation {(RealisticOres.Active ? "read" : "not active")}");
        return text.ToString();
    }
}
