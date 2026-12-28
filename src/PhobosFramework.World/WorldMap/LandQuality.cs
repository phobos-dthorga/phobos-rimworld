using System.Collections.Generic;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// How good each world tile's land is for a town, 0 to 100 (Framework 0.499.0; docs/development/location-matters-lessons.md, LM7, the idea from
/// Location Matters by Black Phoenix), read from what the game already holds for the tile: its growing season, rain, warmth, the biome's plants,
/// rivers, coast, roads, hills, caves and pollution, weighed by <see cref="LandQualityRule"/>. Where it applies (<see cref="ShapesTowns"/>), the towns
/// <see cref="TownKinds"/> draws lean bigger on good land and smaller on poor; a town another mod gives a plan keeps its plan's size.
/// <para>Each planet layer: only the ground of a planet's surface has land. In orbit and in space there is none, and towns there are drawn as before
/// (the lesson of Location Matters' tiny orbital bases).</para>
/// <para>Cost: once per tile when first asked, kept for the world; nothing saved but whether the world was made with it.</para>
/// </summary>
public static class LandQuality
{
    static readonly Dictionary<PlanetTile, double> scores = new();
    static readonly KeptWorldPart<WorldComponent_PhobosLand> part = new();
    static World? world;

    /// <summary>The land's score at a tile, 0 to 100; null in orbit, in space, or where the tile has no biome.</summary>
    public static double? Of(PlanetTile tile)
    {
        if (!tile.Valid || Find.WorldGrid == null || tile.LayerDef == null || tile.LayerDef.isSpace) return null;
        if (world != Find.World)
        {
            world = Find.World;
            scores.Clear();
        }
        if (scores.TryGetValue(tile, out double known)) return known;
        Tile? data = Find.WorldGrid[tile];
        if (data?.PrimaryBiome is not { } biome) return null;
        var surface = data as SurfaceTile;
        var land = new LandInputs(
            GrowingTwelfths: GenTemperature.TwelfthsInAverageTemperatureRange(tile, 6f, 42f)?.Count ?? 0,
            RainfallMm: data.rainfall,
            AverageTempC: data.temperature,
            PlantDensity: biome.plantDensity,
            River: surface?.Rivers is { Count: > 0 },
            Coast: Find.World.CoastDirectionAt(tile).IsValid,
            Hills: (int)data.hilliness,
            Caves: Find.World.HasCaves(tile),
            Pollution: data.pollution,
            Road: surface?.Roads is { Count: > 0 });
        double score = LandQualityRule.Score(land);
        scores[tile] = score;
        return score;
    }

    /// <summary>
    /// Whether the land shapes the towns drawn in this world: with the setting "Land shapes town sizes" on, in a world made with it on; in a world
    /// already under way when it came, only with "Also in worlds already under way" on too (the owner's answer, 6 Dec 2026: new worlds only, unless
    /// the player chooses otherwise, with a plain caution).
    /// </summary>
    public static bool ShapesTowns
    {
        get
        {
            FrameworkSettings settings = FrameworkMod.Settings;
            return settings.landShapesTowns && (settings.landShapesRunningWorlds || part.Get()?.madeWithIt == true);
        }
    }

    /// <summary>The land under a town in words, for its pane, while the land shapes towns here; empty otherwise, and in orbit.</summary>
    /// <summary>Whether this world was made with the land shaping its towns, rather than shaped only by the second setting.</summary>
    public static bool MadeWithIt => part.Get()?.madeWithIt == true;

    public static string PaneLine(Settlement town)
    {
        if (!ShapesTowns || Of(town.Tile) is not double score) return "";
        string grade = LandQualityRule.Grade(score) switch
        {
            0 => "PhobosLand_Poor".Translate(),
            1 => "PhobosLand_Meagre".Translate(),
            2 => "PhobosLand_Fair".Translate(),
            3 => "PhobosLand_Good".Translate(),
            _ => "PhobosLand_Rich".Translate(),
        };
        return "PhobosLand_Pane".Translate(grade.Named("GRADE")).Resolve();
    }
}

/// <summary>Whether this world was made with "Land shapes town sizes" on (Framework 0.499.0, LM7). Saved; a world from before it reads false.</summary>
public class WorldComponent_PhobosLand : WorldComponent
{
    public bool madeWithIt;

    public WorldComponent_PhobosLand(World world) : base(world) { }

    public override void FinalizeInit(bool fromLoad)
    {
        base.FinalizeInit(fromLoad);
        if (!fromLoad && FrameworkMod.Settings.landShapesTowns) madeWithIt = true;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref madeWithIt, "PhobosFramework_LandMadeWithIt");
    }
}

public class WorldObjectCompProperties_PhobosLand : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosLand() => compClass = typeof(WorldObjectComp_PhobosLand);
}

/// <summary>A town's line on its pane saying how good its land is, while the land shapes towns (Framework 0.499.0, LM7). Saves nothing, does nothing each tick.</summary>
public class WorldObjectComp_PhobosLand : WorldObjectComp
{
    public override string CompInspectStringExtra()
    {
        if (parent is not Settlement { Faction.IsPlayer: false } town || TownKinds.Of(town) == null) return "";
        string line = LandQuality.PaneLine(town);
        if (line.Length > 0 && Seen.Wants("world.land-pane", null)) Seen.Note("world.land-pane", null, town.LabelCap + ": " + line);
        return line;
    }
}

/// <summary>Puts the land's line on every kind of town. Once, at start-up.</summary>
[StaticConstructorOnStartup]
public static class LandQualityStartup
{
    static LandQualityStartup()
    {
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
            if (def.worldObjectClass != null && typeof(Settlement).IsAssignableFrom(def.worldObjectClass)
                && !def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosLand))
                def.comps.Add(new WorldObjectCompProperties_PhobosLand());
    }
}
