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

/// <summary>One ore deep under a tile, and what is left of it (Framework 0.1062.0, PR23).</summary>
/// <param name="Share">Its share of all there is deep down, before anybody took any.</param>
/// <param name="Size">How large its lumps are here, 0 to 1 of the ore's own range.</param>
/// <param name="Store">Units there were.</param>
/// <param name="Taken">Units found of them.</param>
public readonly record struct DeepLayer(ThingDef Ore, DeepKind Kind, double Share, double Size, double Store, double Taken)
{
    public double Left => GroundStoreRule.Left(Store, Taken);
    /// <summary>How readily it is still found, 1 for as in new ground.</summary>
    public double Gives => GroundStoreRule.Gives(Kind, Left);
    /// <summary>How large a lump of it can be now, beside an ordinary one.</summary>
    public double LumpSize => GroundStoreRule.LumpSize(Store - Taken, DeepGround.Ordinary(Ore));
}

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

    /// <summary>What the colony has read of a tile, and never more than is left of it since (0.1062.0); null where nobody has read it.</summary>
    public static DeepReading? Known(PlanetTile tile) => reader?.At(tile) is not { } read ? null
        : read.Ore is { } ore && WorldComponent_PhobosGroundStock.Keeps(tile) && WorldComponent_PhobosGroundStock.Current?.Of(tile)?.taken.ContainsKey(ore.defName) == true && LayerOf(tile, ore) is { } layer
            ? read with { Units = (int)Math.Round(read.Units * layer.LumpSize) } : read;

    public static IEnumerable<PlanetTile> KnownTiles => reader?.Tiles ?? Enumerable.Empty<PlanetTile>();

    /// <summary>Every ore the game puts deep down, by the thing drilled.</summary>
    public static IEnumerable<ThingDef> Ores => All.Select(static one => DefDatabase<ThingDef>.GetNamedSilentFail(one.Ore)).OfType<ThingDef>();

    static List<GroundOre> All => ores ??= DefDatabase<ThingDef>.AllDefsListForReading.Where(static def => def.deepCommonality > 0f)
        .Select(static def => new GroundOre(def.defName, def.deepCommonality)).OrderBy(static one => one.Ore, StringComparer.Ordinal).ToList();

    /// <summary>What lies under a tile, whoever knows: the ore there is most of, and how much of it one lump holds.</summary>
    public static DeepReading Of(PlanetTile tile)
    {
        // By what is still there since 0.1062.0: a tile whose silver is gone reads as what it has most of now.
        DeepLayer? most = null;
        foreach (DeepLayer layer in Layers(tile))
            if (most is not { } best || layer.Share * layer.Gives > best.Share * best.Gives) most = layer;
        return most is { } lies ? new DeepReading(lies.Ore, Math.Max(1, (int)Math.Round(lies.LumpSize
            * GroundSheetRule.DeepUnits(lies.Ore.deepLumpSizeRange.min, lies.Ore.deepLumpSizeRange.max, lies.Size, lies.Ore.deepCountPerCell)))) : default;
    }

    /// <summary>Every ore deep under a tile with what there was and what was taken (PR23), the most first. Nothing is ever taken with Realistic Ore Generation, which keeps its own account.</summary>
    public static IEnumerable<DeepLayer> Layers(PlanetTile tile)
    {
        double richness = GroundSheets.RichnessOf(tile), commonest = All.Count > 0 ? All.Max(static one => one.Commonality) : 0.0;
        GroundStock? stock = WorldComponent_PhobosGroundStock.Keeps(tile) ? WorldComponent_PhobosGroundStock.Current?.Of(tile) : null;
        foreach ((string name, double share, double size) in GroundSheets.DeepOf(tile, All))
        {
            if (share <= 0.0 || DefDatabase<ThingDef>.GetNamedSilentFail(name) is not { deepCommonality: > 0f } ore) continue;
            DeepKind kind = PhobosGroundSheetDef.DeepKindOf(name) ?? GroundStoreRule.KindOf(ore.deepCommonality, commonest);
            yield return new DeepLayer(ore, kind, share, size, GroundStoreRule.Store(kind, share, richness, Ordinary(ore)), stock != null && stock.taken.TryGetValue(name, out double taken) ? taken : 0.0);
        }
    }

    public static DeepLayer? LayerOf(PlanetTile tile, ThingDef ore)
    {
        foreach (DeepLayer layer in Layers(tile))
            if (layer.Ore == ore) return layer;
        return null;
    }

    /// <summary>How many times as long a find takes under a tile as in new ground (PR24).</summary>
    public static double Slower(PlanetTile tile)
    {
        double gives = 0.0, all = 0.0;
        foreach (DeepLayer layer in Layers(tile)) (gives, all) = (gives + layer.Share * layer.Gives, all + layer.Share);
        return all <= 0.0 ? 1.0 : GroundStoreRule.Slower(gives / all);
    }

    /// <summary>What is left of each ore that was found under a tile, in words: "steel 60% left, silver only traces left"; empty where nothing was found. It names no ore nobody has found.</summary>
    public static string Says(PlanetTile tile)
    {
        var said = new List<string>();
        foreach (DeepLayer layer in Layers(tile))
            if (layer.Taken > 0.0) said.Add(LeftSays(layer.Ore.label, layer.Left));
        return said.ToCommaList();
    }

    /// <summary>How much is left of something in the ground, in words.</summary>
    public static string LeftSays(string what, double left) => left >= 0.01
        ? "PhobosGround_Left".Translate(what.Named("WHAT"), ((float)left).ToStringPercent("F0").Named("SHARE")).Resolve() : "PhobosGround_Traces".Translate(what.Named("WHAT")).Resolve();

    /// <summary>What an ordinary lump of an ore deep down comes to: what a find is measured against.</summary>
    public static double Ordinary(ThingDef ore) => Math.Max(1.0, ore.deepLumpSizeRange.Average * Math.Max(1, ore.deepCountPerCell));

    /// <summary>How likely a lump found under a tile's map is to be each ore: all together as likely as the game makes them, and each by the tile's own share and by what is left of it. Empty where nothing is known to lie there.</summary>
    public static Dictionary<ThingDef, float> Weights(PlanetTile tile)
    {
        var weights = new Dictionary<ThingDef, float>();
        double all = All.Sum(static one => one.Commonality);
        foreach (DeepLayer layer in Layers(tile)) weights[layer.Ore] = (float)(layer.Share * layer.Gives * all);
        return weights;
    }
}
