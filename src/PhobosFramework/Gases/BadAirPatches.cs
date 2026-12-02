using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Framework.Gases;

/// <summary>
/// The game's "how dangerous is this region for this pawn" (heat, cold and vacuum) also counts smoke and carbon monoxide, so hauling,
/// work, meals and beds in bad air are passed over as they are in a burning-hot room (Framework 0.403.0, <see cref="BadAir"/>). A postfix:
/// it only ever makes the answer worse. The game has no extension point for a region's danger. One comparison with no bad air about.
/// </summary>
[HarmonyPatch(typeof(Region), nameof(Region.DangerFor))]
public static class RegionDangerPatch
{
    public static void Postfix(Region __instance, Pawn p, ref Danger __result)
    {
        if (!BadAir.Any || __result == Danger.Deadly || p == null || !BadAir.KeepsOut(p, __instance)) return;
        __result = Danger.Deadly;
        if (p.IsColonist) Seen.Note("framework.bad-air-kept-out", p);
    }
}

/// <summary>
/// Some of the game's ordinary work (mining, hauling, building, repairing, cutting plants) looks for its targets through any danger, and
/// would lead people into the bad air <see cref="RegionDangerPatch"/> keeps them out of. While there is bad air on the map, such work goes
/// only where the danger is no more than "some", as the game's other work always does; fires, patients and emergencies still go anywhere,
/// and so does an order. Postfixes on the game's own overrides only. The game has no extension point for it.
/// </summary>
[HarmonyPatch]
public static class WorkDangerPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        foreach (Type type in typeof(WorkGiver_Scanner).AllSubclasses())
        {
            if (type.Assembly != typeof(WorkGiver_Scanner).Assembly) continue;
            MethodInfo? own = AccessTools.DeclaredMethod(type, nameof(WorkGiver_Scanner.MaxPathDanger), new[] { typeof(Pawn) });
            if (own != null && !own.IsAbstract) yield return own;
        }
    }

    public static void Postfix(WorkGiver_Scanner __instance, Pawn pawn, ref Danger __result)
    {
        if (!BadAir.Any || __result != Danger.Deadly || pawn == null || BadAir.WorthTheRisk(__instance.def)) return;
        if (MapComponent_PhobosBadAir.For(pawn.MapHeld) is not { HasBadAir: true }) return;
        if (pawn.NormalMaxDanger() != Danger.Deadly) __result = Danger.Some;
    }
}

/// <summary>
/// A fire in a closed room runs out of air (Framework 0.403.0; the owner's question of 2 Dec 2026, "should fire starve itself when there's too
/// much smoke?"). The game already starves fires in vacuum: they grow less, then shrink and go out. The room's used-up air
/// (<see cref="FireAir"/>) is given to that same answer. A postfix; the thinner of the two airs counts. The game has no extension point here.
/// </summary>
[HarmonyPatch(typeof(FireUtility), nameof(FireUtility.GetEffectiveVacuumForFire))]
public static class FireAirPatch
{
    public static void Postfix(IntVec3 c, Map map, ref float __result)
    {
        if (__result >= 1f || map == null || !FrameworkMod.Settings.firesNeedAir) return;
        float starved = FireAir.StarvedAt(c, map);
        if (starved <= __result) return;
        __result = starved;
        if (Seen.Wants("framework.fire-starved")) Seen.Note("framework.fire-starved", null, (starved * 100f).ToString("0") + "% short of air at " + c);
    }
}

/// <summary>
/// A door that may set off a flare-up when opened says so in its inspect text (Framework 0.405.0, <see cref="MapComponent_PhobosFlareUps"/>).
/// A postfix that only adds a line, asked for the selected door alone. The game's other way, a comp on every door, would cost every door.
/// </summary>
[HarmonyPatch(typeof(Building_Door), nameof(Building_Door.GetInspectString))]
public static class DoorFlareUpInspectPatch
{
    public static void Postfix(Building_Door __instance, ref string __result)
    {
        if (!__instance.Spawned || MapComponent_PhobosFlareUps.For(__instance.Map)?.Warns(__instance) != true) return;
        string line = "PhobosFramework_FlareUpInspect".Translate().Colorize(ColorLibrary.RedReadable);
        __result = __result.NullOrEmpty() ? line : __result + "\n" + line;
    }
}
