using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// The ore on a new map is what its ground sheet says (Framework 0.1057.0; PR7 in docs/development/world/prospecting.md; the owner, by card: "Yes, on new maps"). The game draws each
/// lump's kind by one table for the whole world; here the same draw is weighed by the tile's own shares, so ground surveyed as silver country holds silver. How many lumps there are, how
/// large each is and where it lies stay the game's. A map already made is not touched, nor is one in space or underground. With Realistic Ore Generation that mod lays the ore, and this stands down.
/// <para>Cost: one reading of the tile and one walk over the rocks for each map made; nothing after.</para>
/// </summary>
static class OreTruth
{
    static readonly Dictionary<ThingDef, float> weights = new();
    static readonly Dictionary<string, int> laid = new();
    static Map? weighed;
    static GroundOreReading? reading;

    /// <summary>The map being made, where its ore is ours to weigh.</summary>
    static Map? Making => MapGenerator.mapBeingGenerated is { IsPocketMap: false } map && !RealisticOres.Active ? map : null;

    /// <summary>What a lump on the map being made is to be; null to leave it to the game.</summary>
    public static ThingDef? Choose(float maxValue)
    {
        if (Making is not { } map) return null;
        if (map != weighed) Weigh(map);
        if (weights.Count == 0) return null;
        KeyValuePair<ThingDef, float> drawn = weights.RandomElementByWeightWithFallback(one => one.Key.building.mineableThing is { } ore && ore.BaseMarketValue > maxValue ? 0f : one.Value);
        if (drawn.Key?.building.mineableThing is { } got) laid[got.defName] = laid.TryGetValue(got.defName, out int had) ? had + 1 : 1;
        return drawn.Key;
    }

    static void Weigh(Map map)
    {
        weights.Clear();
        laid.Clear();
        (weighed, reading) = (map, GroundSheets.OresOf(map.Tile));
        if (reading is not { Shares.Count: > 0 }) return;
        var ores = GroundSheets.WorldOres.ToDictionary(static ore => ore.Ore, static ore => ore.Commonality);
        double all = ores.Values.Sum();
        foreach (ThingDef rock in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (rock.building is not { mineableScatterCommonality: > 0f and var own } building) continue;
            // A rock the sheet does not list keeps the game's own chance.
            weights[rock] = building.isResourceRock && building.mineableThing is { } ore && ores.TryGetValue(ore.defName, out double same)
                ? (float)GroundSheetRule.LumpWeight(own, same, all, reading.ShareOf(ore.defName)) : own;
        }
    }

    /// <summary>The map's lumps are laid: notes how they came out beside the sheet, and forgets the map.</summary>
    public static void Laid()
    {
        if (weighed == null) return;
        int lumps = laid.Values.Sum();
        GroundOreShare? lead = reading is { Shares: { Count: > 0 } shares } ? shares[0] : null;
        double got = lead != null && lumps > 0 && laid.TryGetValue(lead.Ore, out int had) ? had / (double)lumps : 0.0;
        if (lead != null && lumps > 0 && Seen.Wants("framework.ore-by-ground"))
            Seen.Note("framework.ore-by-ground", null, weighed.Tile + ": mostly " + lead.Ore, null, new[]
            {
                new KeyValuePair<string, double>("lumps", lumps), new KeyValuePair<string, double>("said", lead.Share), new KeyValuePair<string, double>("laid", got),
            });
        weights.Clear();
        laid.Clear();
        (weighed, reading) = (null, null);
    }
}

/// <summary>
/// Each lump of ore the game lays on a new map is drawn by the ground's own shares (Framework 0.1057.0, PR7). A prefix that skips the game's draw, for the draw is one call with nothing in
/// it to change; it runs late, so another mod's own answer stands, and leaves every step with an ore of its own (<c>forcedDefToScatter</c>) alone.
/// </summary>
[HarmonyPatch(typeof(GenStep_ScatterLumpsMineable), "ChooseThingDef")]
[HarmonyPriority(Priority.Low)]
static class Patch_GenStep_ScatterLumpsMineable_ChooseThingDef_Ground
{
    static bool Prefix(GenStep_ScatterLumpsMineable __instance, ref ThingDef __result)
    {
        if (__instance.forcedDefToScatter != null || OreTruth.Choose(__instance.maxValue) is not { } chosen) return true;
        __result = chosen;
        return false;
    }
}

/// <summary>Lets go of a map's ore once its lumps are laid, and notes how they came out. A postfix that changes nothing.</summary>
[HarmonyPatch(typeof(GenStep_ScatterLumpsMineable), nameof(GenStep_ScatterLumpsMineable.Generate))]
static class Patch_GenStep_ScatterLumpsMineable_Generate_Ground
{
    static void Postfix(GenStep_ScatterLumpsMineable __instance)
    {
        if (__instance.forcedDefToScatter == null) OreTruth.Laid();
    }
}
