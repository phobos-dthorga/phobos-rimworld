using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Environment;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// Dubs Rimatomics' nuclear strike on a map (NuclearStrike.StartStrike, read from its 1.7 code 7 Dec 2026), from its silo or an armed
/// loose warhead, brought in line with the IRBM warheads (Framework 0.504.0; docs/development/radiation-bursts.md; owner, 7 Dec 2026). Its
/// small yields (150 and under; the silo's low-yield button gives 55) deleted everything within 25 cells and set off a plain explosion: no
/// radiation, no fallout, and a base's held reserve walked out after it, untouched. Now, before its own blast: everyone a mod keeps off the
/// map is brought out (<see cref="HeldPawns"/>), then, where the strike's Def carries a <see cref="PhobosRadiationBurst"/> (D'thorga
/// Patches' Rimatomics folder), its dose and fallout, scaled by the strike's yield (<see cref="PhobosRadiationBurst.ForYield"/>). A
/// prefix that never skips: Rimatomics' blast, heat and flash stay its own. Patched by name, so nothing of ours references Rimatomics'
/// assembly; without Rimatomics nothing is patched.
/// </summary>
[HarmonyPatch]
internal static class Patch_Rimatomics_NuclearStrike_StartStrike
{
    const string TypeName = "Rimatomics.NuclearStrike";
    const string YieldField = "Yield";

    static FieldInfo? yieldField;

    static bool Prepare() => OptionalMods.IsActive(OptionalMods.Rimatomics) && TargetMethod() != null;

    static MethodBase? TargetMethod()
    {
        if (AccessTools.TypeByName(TypeName) is not { } type) return null;
        yieldField = AccessTools.Field(type, YieldField);
        return AccessTools.Method(type, "StartStrike");
    }

    static void Prefix(object __instance)
    {
        if (__instance is not Thing { Spawned: true } strike) return;
        Map map = strike.Map;
        HeldPawns.BringOut(map, "a nuclear strike (" + strike.def.defName + ")");
        float yield = yieldField?.GetValue(strike) is float value ? value : 0f;
        string source = strike.def.defName + " (yield " + yield.ToString("0") + ")";
        // Framework 0.510.0 (PU8): a large yield darkens the sky over it for HF; a small one does not (the owner's card 3, honest).
        SkyBlackouts.Tell(map.Tile, PhobosSkyBlackout.Of(strike.def)?.ForYield(yield), source);
        if (RadiationBursts.Of(strike.def) is not { } burst) return;
        RadiationBursts.Burst(map, strike.Position, burst.ForYield(yield), 0f, source);
    }
}
