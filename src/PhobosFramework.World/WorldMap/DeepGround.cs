using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>What a reading of a tile found deep under it.</summary>
/// <param name="Ore">The ore there is most of; null where there is none.</param>
/// <param name="Units">About how much of it.</param>
public readonly record struct DeepReading(ThingDef? Ore, int Units);

/// <summary>Who keeps what the colony has read deep under the ground: the part with the machine that reads it registers one.</summary>
public interface IDeepReader
{
    /// <summary>What was read of a tile; null where nobody has.</summary>
    DeepReading? At(PlanetTile tile);
    IEnumerable<PlanetTile> Tiles { get; }
}

/// <summary>
/// What lies deep under a world tile, and what the colony has read of it (Framework 0.1061.0; PR14 in docs/development/world/prospecting.md). The ground is
/// <see cref="GroundSheets.DeepOf"/>'s to say and never rolled; a reading is only what the player has been told.
/// <para>Used by the vehicle part (the survey truck, which reads it) and D'thorga Industry (which lists it). Cost: nothing until asked; then a few microseconds a tile.</para>
/// </summary>
public static class DeepGround
{
    // The registered reader, or null. Not saved: registered at start-up.
    static IDeepReader? reader;
    static List<GroundOre>? ores;

    /// <summary>A tile was read, once it is written down.</summary>
    public static event Action<PlanetTile>? Read;

    public static void Register(IDeepReader keeps) => reader = keeps;

    /// <summary>To be called by the reader when it has written a tile down.</summary>
    public static void Made(PlanetTile tile) => Read?.Invoke(tile);

    /// <summary>What the colony has read of a tile; null where nobody has.</summary>
    public static DeepReading? Known(PlanetTile tile) => reader?.At(tile);

    public static IEnumerable<PlanetTile> KnownTiles => reader?.Tiles ?? Enumerable.Empty<PlanetTile>();

    /// <summary>Every ore the game puts deep down, by the thing drilled.</summary>
    public static IEnumerable<ThingDef> Ores => All.Select(static one => DefDatabase<ThingDef>.GetNamedSilentFail(one.Ore)).OfType<ThingDef>();

    static List<GroundOre> All => ores ??= DefDatabase<ThingDef>.AllDefsListForReading.Where(static def => def.deepCommonality > 0f)
        .Select(static def => new GroundOre(def.defName, def.deepCommonality)).OrderBy(static one => one.Ore, StringComparer.Ordinal).ToList();

    /// <summary>What lies under a tile, whoever knows: the ore there is most of, and how much of it one lump holds.</summary>
    public static DeepReading Of(PlanetTile tile)
    {
        foreach ((string name, _, double size) in GroundSheets.DeepOf(tile, All))
        {
            if (DefDatabase<ThingDef>.GetNamedSilentFail(name) is not { deepCommonality: > 0f } ore) continue;
            return new DeepReading(ore, GroundSheetRule.DeepUnits(ore.deepLumpSizeRange.min, ore.deepLumpSizeRange.max, size, ore.deepCountPerCell));
        }
        return default;
    }

    /// <summary>What an ordinary lump of an ore deep down comes to: what a find is measured against.</summary>
    public static double Ordinary(ThingDef ore) => Math.Max(1.0, ore.deepLumpSizeRange.Average * Math.Max(1, ore.deepCountPerCell));

    /// <summary>How likely a lump found under a tile's map is to be each ore: all together as likely as the game makes them, and each by the tile's own share. Empty where nothing is known to lie there.</summary>
    public static Dictionary<ThingDef, float> Weights(PlanetTile tile)
    {
        var weights = new Dictionary<ThingDef, float>();
        double all = All.Sum(static one => one.Commonality);
        foreach ((string name, double share, _) in GroundSheets.DeepOf(tile, All))
            if (share > 0.0 && DefDatabase<ThingDef>.GetNamedSilentFail(name) is { deepCommonality: > 0f } ore) weights[ore] = (float)(share * all);
        return weights;
    }
}
