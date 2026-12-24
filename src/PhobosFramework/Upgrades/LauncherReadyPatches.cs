using HarmonyLib;
using Phobos.Framework.Space;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Upgrades;

/// <summary>
/// Passes over a payload that is still being fitted out when a colonist looks for something to load a launcher with, and searches again for one that is
/// ready. Every other building keeps the game's answer. Runs first, so a mod's own choice of kind (the satellite silo's) works from its answer.
/// <para>Cost: one comp lookup each time a hauler looks for fuel for a building, and a second search only where the nearest payload is not ready.</para>
/// </summary>
[HarmonyPatch(typeof(RefuelWorkGiverUtility), "FindBestFuel")]
public static class LauncherReadyPayloadPatch
{
    [HarmonyPriority(Priority.First)]
    static void Postfix(Pawn pawn, Thing refuelable, ref Thing? __result)
    {
        LauncherLoading.Held = null;
        if (__result == null || refuelable.TryGetComp<CompPhobosLauncher>() == null || LauncherLoading.NotReady(__result) is not { } why) return;
        ThingFilter filter = refuelable.TryGetComp<CompRefuelable>().Props.fuelFilter;
        if (Seen.Wants("framework.launcher-waits-upgrades", refuelable)) Seen.Note("framework.launcher-waits-upgrades", refuelable, __result.def.label);
        __result = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, filter.BestThingRequest, PathEndMode.ClosestTouch, TraverseParms.For(pawn), 9999f,
            one => !one.IsForbidden(pawn) && pawn.CanReserve(one) && filter.Allows(one) && LauncherLoading.MayLoad(one));
        if (__result == null) LauncherLoading.Held = (refuelable, why);
    }
}

/// <summary>Says that a launcher waits for its payload's upgrades, where the game would say there is nothing to load it with. Changes only the words.</summary>
[HarmonyPatch(typeof(RefuelWorkGiverUtility), nameof(RefuelWorkGiverUtility.CanRefuel), new[] { typeof(Pawn), typeof(Thing), typeof(bool) })]
public static class LauncherHeldReasonPatch
{
    static void Postfix(Thing t, bool __result)
    {
        if (LauncherLoading.Held is not { } held) return;
        if (!__result && held.launcher == t) JobFailReason.Is(held.why);
        LauncherLoading.Held = null;
    }
}
