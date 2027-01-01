using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Finding ore deep under a map takes it from the tile's own store (Framework 0.1062.0; PR23 to PR26 in docs/development/world/prospecting.md; the owner, by card: "Bodies, veins and traces,
/// and trace metals everywhere"). The one door for the game's ground scanner and for the Datum survey truck. With Realistic Ore Generation it stands down.
/// </summary>
public static class DeepStock
{
    // The last map asked of and its part, for a scanner asks each tick. Not saved; let go of when the map goes.
    static (Map Map, MapComponent_PhobosGroundStock Part)? last;

    internal static void Forget() => last = null;

    static MapComponent_PhobosGroundStock? Of(Map? map)
    {
        if (map == null || map.IsPocketMap || !WorldComponent_PhobosGroundStock.Keeps(map.Tile)) return null;
        if (last is { } kept && kept.Map == map) return kept.Part;
        if (map.GetComponent<MapComponent_PhobosGroundStock>() is not { } part) return null;
        last = (map, part);
        return part;
    }

    /// <summary>How many times as long a find takes here as in new ground; 1 where nothing is kept.</summary>
    public static float Slower(Map map) => Of(map)?.Slower ?? 1f;

    /// <summary>What is left of what was found here, for whoever works a scanner; empty where nothing was.</summary>
    public static string Line(Map map)
    {
        if (Of(map) is not { Says.Length: > 0 } ground) return "";
        string left = "PhobosGround_DeepLeft".Translate(ground.Says.Named("ORES")).Resolve();
        return ground.Slower > 1.05f ? left + "\n" + "PhobosGround_Slower".Translate(ground.Slower.ToString("0.#").Named("TIMES")).Resolve() : left;
    }

    /// <summary>How large a lump of an ore may be here, beside the game's own; 1 where nothing is kept.</summary>
    public static float LumpSize(Map map, ThingDef ore) => Of(map) != null && DeepGround.LayerOf(map.Tile, ore) is { } layer ? (float)layer.LumpSize : 1f;

    /// <summary>Units of an ore under a map that were found and not drilled.</summary>
    public static double Under(Map map, ThingDef ore) => Of(map)?.Under(ore) ?? 0.0;

    /// <summary>Takes what a find put under the map from the tile's store.</summary>
    /// <param name="before"><see cref="Under"/> as it was before.</param>
    public static void Found(Map map, ThingDef ore, double before)
    {
        if (Of(map) is { } ground) ground.Found(ore, ground.Under(ore) - before);
    }

    // ---- Trace metals in a great body (PR26) ----

    /// <summary>
    /// A portion of ore was drilled: where it came from a great body of a metal, the other metals of this ground come up with it, a little at a time, as silver and gold come out of copper
    /// mines. Gathered by the map and put down in small piles by the drill; never by chance.
    /// </summary>
    public static void Drilled(Map map, ThingDef ore, double units, IntVec3 at)
    {
        if (units <= 0.0 || !ore.IsMetal || Of(map) is not { } ground || DeepGround.LayerOf(map.Tile, ore) is not { Kind: DeepKind.Body } || GroundSheets.OresOf(map.Tile) is not { } hills) return;
        var metals = hills.Shares.Select(static one => (Metal: DefDatabase<ThingDef>.GetNamedSilentFail(one.Ore), one.Share)).Where(one => one.Metal is { IsMetal: true } && one.Metal != ore).ToList();
        double all = metals.Sum(static one => one.Share);
        foreach ((ThingDef? metal, double share) in metals)
        {
            double has = (ground.traces.TryGetValue(metal!.defName, out double had) ? had : 0.0) + GroundStoreRule.TraceIn(units * ore.BaseMarketValue, share / all, metal.BaseMarketValue);
            if (has >= GroundStoreRule.TracePile)
            {
                Thing pile = ThingMaker.MakeThing(metal);
                pile.stackCount = Math.Min((int)has, metal.stackLimit);
                has -= pile.stackCount;
                if (Seen.Wants("framework.trace-metals", null, metal.defName))
                    Seen.Note("framework.trace-metals", null, map.Tile + ": out of " + ore.defName, metal.defName, new[] { new KeyValuePair<string, double>("units", pile.stackCount) });
                GenPlace.TryPlaceThing(pile, at, map, ThingPlaceMode.Near);
            }
            ground.traces[metal.defName] = has;
        }
    }
}

/// <summary>
/// The game's ground scanner takes longer as the ground runs down (PR24): less of each moment's work counts, both toward its own chance and toward the find it is promised. A prefix that
/// skips nothing. Cost: one kept figure read each tick somebody scans.
/// </summary>
[HarmonyPatch(typeof(CompScanner), "TickDoesFind")]
static class Patch_CompScanner_TickDoesFind_Stock
{
    static void Prefix(CompScanner __instance, ref float scanSpeed, ref float ___daysWorkingSinceLastFinding)
    {
        if (__instance is not CompDeepScanner || __instance.parent.Map is not { } map || DeepStock.Slower(map) is not (> 1f and var slower)) return;
        ___daysWorkingSinceLastFinding = Mathf.Max(0f, ___daysWorkingSinceLastFinding - scanSpeed / GenDate.TicksPerDay * (1f - 1f / slower));
        scanSpeed /= slower;
    }
}

/// <summary>
/// What the game's ground scanner finds is what lies under the tile (PR23), as the survey truck's finds are since 0.1061.0, and no larger than what is left. The ore's range of sizes is lowered
/// for the one find and put back by the patch below, for the game reads it straight from the ore's Def.
/// </summary>
[HarmonyPatch(typeof(CompDeepScanner), "ChooseLumpThingDef")]
static class Patch_CompDeepScanner_ChooseLumpThingDef_Stock
{
    // The find being made. Not saved: it begins and ends within one call of the game's.
    internal static (Map Map, ThingDef Ore, IntRange Sizes, double Before)? making;

    static void Postfix(CompDeepScanner __instance, ref ThingDef __result)
    {
        if (__instance.parent.Map is not { } map || !WorldComponent_PhobosGroundStock.Keeps(map.Tile)) return;
        Dictionary<ThingDef, float> under = DeepGround.Weights(map.Tile);
        if (under.Count == 0) return;
        __result = under.RandomElementByWeight(static one => one.Value).Key;
        making = (map, __result, __result.deepLumpSizeRange, DeepStock.Under(map, __result));
        float size = DeepStock.LumpSize(map, __result);
        __result.deepLumpSizeRange = new IntRange(Mathf.Max(1, Mathf.CeilToInt(__result.deepLumpSizeRange.min * size)), Mathf.Max(1, Mathf.CeilToInt(__result.deepLumpSizeRange.max * size)));
    }
}

/// <summary>The find is made: the ore's own sizes are put back, whatever happened, and what was found is taken from the tile's store. A finalizer, so a fault in the find leaves no Def changed.</summary>
[HarmonyPatch(typeof(CompDeepScanner), "DoFind")]
static class Patch_CompDeepScanner_DoFind_Stock
{
    static void Finalizer()
    {
        if (Patch_CompDeepScanner_ChooseLumpThingDef_Stock.making is not { } made) return;
        Patch_CompDeepScanner_ChooseLumpThingDef_Stock.making = null;
        made.Ore.deepLumpSizeRange = made.Sizes;
        DeepStock.Found(made.Map, made.Ore, made.Before);
    }
}

/// <summary>A selected ground scanner says what is left of what was found here, and how much longer finds take. The line is kept until something is found.</summary>
[HarmonyPatch(typeof(CompScanner), nameof(CompScanner.CompInspectStringExtra))]
static class Patch_CompScanner_CompInspectStringExtra_Stock
{
    static void Postfix(CompScanner __instance, ref string __result)
    {
        if (__instance is not CompDeepScanner || __instance.parent.Map is not { } map || DeepStock.Line(map) is not { Length: > 0 } line) return;
        __result = __result.NullOrEmpty() ? line : __result + "\n" + line;
    }
}

/// <summary>A deep drill in a great body brings up a little of the ground's other metals (PR26). The prefix only notes what is about to be drilled; the postfix counts it.</summary>
[HarmonyPatch(typeof(CompDeepDrill), "TryProducePortion")]
static class Patch_CompDeepDrill_TryProducePortion_Traces
{
    static void Prefix(CompDeepDrill __instance, out (ThingDef Ore, int Units)? __state) =>
        __state = DeepDrillUtility.GetNextResource(__instance.parent.Position, __instance.parent.Map, out ThingDef ore, out int there, out _) ? (ore, Mathf.Min(there, ore.deepCountPerPortion)) : null;

    static void Postfix(CompDeepDrill __instance, float yieldPct, (ThingDef Ore, int Units)? __state)
    {
        if (__state is { } drilled && __instance.parent.Map is { } map) DeepStock.Drilled(map, drilled.Ore, drilled.Units * yieldPct, __instance.parent.InteractionCell);
    }
}
