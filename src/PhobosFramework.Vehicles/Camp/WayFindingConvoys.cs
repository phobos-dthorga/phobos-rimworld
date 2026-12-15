using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Way-finding for Vehicle Framework's convoys (Framework 0.715.0; docs/development/way-finding.md). Vehicle Framework works a convoy's step out
/// in its own two places, by its vehicles and by vehicle kinds (route planning, forming, and its arrival estimates); both take the same loss as
/// a caravan on foot (<see cref="WayFinding"/>). Every other overload of its step cost ends in one of these two, so the loss is counted once.
/// A step worked out by vehicle kinds has no convoy yet: it is the player's planning, so the player's known ground counts [agent default].
/// </summary>
[HarmonyPatch]
internal static class WayFindingConvoyStep
{
    static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(VehicleCaravan_PathFollower), nameof(VehicleCaravan_PathFollower.CostToMove),
            new[] { typeof(List<VehiclePawn>), typeof(TicksPerMoveData).MakeByRefType() });
        yield return AccessTools.Method(typeof(VehicleCaravan_PathFollower), nameof(VehicleCaravan_PathFollower.CostToMove),
            new[] { typeof(List<VehicleDef>), typeof(TicksPerMoveData).MakeByRefType() });
    }

    static void Postfix(object __0, in TicksPerMoveData data, ref int __result)
    {
        if (!WayFinding.On || __result <= 0) return;
        VehicleCaravan? caravan = __0 is List<VehiclePawn> { Count: > 0 } vehicles ? vehicles[0].GetVehicleCaravan() : null;
        Faction? faction = caravan != null ? caravan.Faction : __0 is List<VehicleDef> ? Faction.OfPlayer : null;
        __result = WayFinding.Ticks(__result, caravan, faction, data.tile, data.nextTile, data.ticksAbs);
    }
}

/// <summary>
/// A convoy that starts a step losing pace in the dark writes it in its logbook once a night, and its pane says so while it lasts
/// (way-finding). Vehicle Framework's convoy has a pane of its own, so the caravan's patch does not reach it.
/// </summary>
[HarmonyPatch(typeof(VehicleCaravan), nameof(VehicleCaravan.GetInspectString))]
internal static class WayFindingConvoyInspect
{
    const int LogGapTicks = GenDate.TicksPerDay / 2;
    static readonly Dictionary<int, int> loggedAt = new();

    static void Postfix(VehicleCaravan __instance, ref string __result)
    {
        if (!WayFinding.On || __instance.vehiclePather is not { Moving: true } pather) return;
        if (WayFinding.InspectLine(__instance, pather.NextTile) is not { } line) return;
        __result = __result.NullOrEmpty() ? line : __result + "\n" + line;
        Log(__instance);
    }

    /// <summary>Once a night for each convoy of the player's: the pane is what asks, so a convoy nobody looks at writes nothing.</summary>
    static void Log(VehicleCaravan caravan)
    {
        if (caravan.Faction != Faction.OfPlayer) return;
        int now = Find.TickManager.TicksGame;
        if (loggedAt.TryGetValue(caravan.ID, out int last) && now - last < LogGapTicks && now >= last) return;
        loggedAt[caravan.ID] = now;
        VehicleStory.Convoy(caravan, VehicleStoryDefOf.PhobosLog_LostWay);
    }
}
