using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Persistence;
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
        if (__result <= 0) return;
        VehicleCaravan? caravan = __0 is List<VehiclePawn> { Count: > 0 } vehicles ? vehicles[0].GetVehicleCaravan() : null;
        Faction? faction = caravan != null ? caravan.Faction : __0 is List<VehicleDef> ? Faction.OfPlayer : null;
        if (WayFinding.On) __result = WayFinding.Ticks(__result, caravan, faction, data.tile, data.nextTile, data.ticksAbs);
        // Crossing another's land without passage (the passage treaty): a convoy or a boat on their land or coastal water, as a caravan on foot.
        __result = Crossing.Ticks(__result, faction, data.tile, data.nextTile);
    }
}

/// <summary>A convoy's pane says while it is losing pace in the dark (way-finding), or crossing another's land (<see cref="Crossing"/>). Vehicle Framework's convoy has a pane of its own, so the caravan's patch does not reach it.</summary>
[HarmonyPatch(typeof(VehicleCaravan), nameof(VehicleCaravan.GetInspectString))]
internal static class WayFindingConvoyInspect
{
    static void Postfix(VehicleCaravan __instance, ref string __result)
    {
        if (__instance.vehiclePather is not { Moving: true } pather) return;
        if (WayFinding.InspectLine(__instance, pather.NextTile) is { } line) __result = __result.NullOrEmpty() ? line : __result + "\n" + line;
        if (Crossing.InspectLine(__instance, pather.NextTile) is { } crossing) __result = __result.NullOrEmpty() ? crossing : __result + "\n" + crossing;
    }
}

/// <summary>
/// A convoy of the player's starting a step marks the ground it has just entered as known (G14), and, losing pace in the dark, writes it in its
/// logbook, once a night (way-finding). Written from the step
/// itself since the fault-read of 16 Dec 2026 (G3): it was written from the pane, so only a convoy someone had selected wrote it, dated when the pane
/// was looked at. A postfix on Vehicle Framework's own start of a step, which has no extension point; it reads the step and changes nothing.
/// </summary>
[HarmonyPatch(typeof(VehicleCaravan_PathFollower), "SetupMoveIntoNextTile")]
internal static class WayFindingConvoyLog
{
    /// <summary>The least time between two such lines for one convoy: half a day, so once a night.</summary>
    const int LogGapTicks = GenDate.TicksPerDay / 2;

    // When each convoy last wrote the line, by its ID: a cache, never saved, emptied in each new game. After a load a convoy may write once more.
    static readonly Dictionary<int, int> loggedAt = new();
    static readonly PerGame game = new(static () => loggedAt.Clear());

    static readonly AccessTools.FieldRef<VehicleCaravan_PathFollower, VehicleCaravan> CaravanOf =
        AccessTools.FieldRefAccess<VehicleCaravan_PathFollower, VehicleCaravan>("caravan");

    static void Postfix(VehicleCaravan_PathFollower __instance)
    {
        if (!WayFinding.On || CaravanOf(__instance) is not { } caravan || caravan.Faction != Faction.OfPlayer) return;
        // The ground it has just entered is known from now (G14), as a caravan on foot's is.
        KnownGround.Entered(caravan, caravan.Tile);
        // A step stopped before it began (a boat at the edge of thick ice, SubmersibleStopsAtIce) is no step to log.
        if (!__instance.Moving || !__instance.NextTile.Valid) return;
        game.Check();
        int now = Find.TickManager.TicksGame;
        if (loggedAt.TryGetValue(caravan.ID, out int last) && now - last < LogGapTicks && now >= last) return;
        if (WayFinding.LossShare(caravan, caravan.Faction, caravan.Tile, __instance.NextTile, GenTicks.TicksAbs) <= 0) return;
        loggedAt[caravan.ID] = now;
        VehicleStory.Convoy(caravan, VehicleStoryDefOf.PhobosLog_LostWay);
    }
}
