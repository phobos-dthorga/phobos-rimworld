using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Farming;

/// <summary>
/// Field care, patch one (docs/development/farming-soil.md, "The equations"): what a plant yields. Every harvest, by hand or by our combine, and every other mod's
/// yield patch goes through this one method of the game's, so all see the same figure. Reason for the patch: no extension point. A postfix; the game's method always
/// runs, and nothing happens outside a field whose soil is cared for or that is mulched.
/// </summary>
[HarmonyPatch(typeof(Plant), nameof(Plant.YieldNow))]
public static class Patch_Plant_YieldNow
{
    public static void Postfix(Plant __instance, ref int __result)
    {
        // With the soil rules off, a mulched field still yields more (Farming 0.14.0); a field with no record answers 1 at once.
        if (__result <= 0) return;
        float factor = SoilCare.FactorFor(__instance);
        if (factor > 1f) __result = GenMath.RoundRandom(__result * factor);
    }
}

/// <summary>
/// Field care, patch two: a plant is collected, so it takes what it used out of the field's soil. Reason for the patch: the game's own hook for a collected plant is
/// this method and nothing else. A prefix that never stops the game's, because the plant is often gone once it has run.
/// </summary>
[HarmonyPatch(typeof(Plant), nameof(Plant.PlantCollected))]
public static class Patch_Plant_PlantCollected
{
    public static void Prefix(Plant __instance) => SoilCare.Harvested(__instance);
}

/// <summary>Field care, patch three: a growing zone's Soil tab. Reason for the patch: the game gives zones no list of tabs in XML. A postfix; tabs other mods add stay.</summary>
[HarmonyPatch(typeof(Zone), nameof(Zone.GetInspectTabs))]
public static class Patch_Zone_GetInspectTabs
{
    public static void Postfix(Zone __instance, ref IEnumerable<InspectTabBase>? __result)
    {
        if (__instance is not Zone_Growing growing || !SoilCare.Covers(growing)) return;
        InspectTabBase tab = InspectTabManager.GetSharedInstance(typeof(ITab_PhobosSoil));
        __result = __result == null ? new[] { tab } : __result.Append(tab);
    }
}
