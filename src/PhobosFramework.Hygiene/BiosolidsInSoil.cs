using DubsBadHygiene;
using HarmonyLib;
using Phobos.Framework.Soil;
using Verse;

namespace Phobos.Framework.Hygiene;

/// <summary>
/// Biosolids feed a field's soil (Framework 0.434.0; the owner's word of 4 Dec 2026: "Can the biosolids have their own NPK ratio?"). When Dubs Bad Hygiene lays its
/// fertiliser on a square, <see cref="SoilGoods.Lay"/> hears of it, and D'thorga Farming counts their nitrogen, phosphorus, potassium and carbon. Dubs' own effect, a
/// square that grows faster for some days, is left exactly as it is. Reason for the patch: Dubs has no extension point there. A postfix; Dubs' method always runs.
/// Dubs calls it from its colonists' spreading job, which uses up ten for each square, and from its developer tool.
/// </summary>
[StaticConstructorOnStartup]
public static class BiosolidsInSoil
{
    /// <summary>What one square takes (JobDriver_PlaceFertilizer, read 4 Dec 2026).</summary>
    const int UnitsPerSquare = 10;

    static BiosolidsInSoil()
    {
        if (AccessTools.Method("DubsBadHygiene.MapComponent_Hygiene:AddFertilizer") is not { } laid)
        {
            FrameworkMod.Logger.Warn("Dubs Bad Hygiene's AddFertilizer is not where it was: biosolids feed no field's soil.");
            return;
        }
        new Harmony(FrameworkMod.PackageId + ".Hygiene.BiosolidsInSoil").Patch(laid, postfix: new HarmonyMethod(typeof(BiosolidsInSoil), nameof(Postfix)));
    }

    static void Postfix(MapComponent_Hygiene __instance, IntVec3 c) => SoilGoods.Lay(__instance.map, c, DubDef.Biosolids, UnitsPerSquare * DubDef.Biosolids.BaseMass);
}
