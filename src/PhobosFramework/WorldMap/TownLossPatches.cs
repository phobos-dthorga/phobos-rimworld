using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// A raid's people are noted against its home town once they have arrived (Framework 0.477.0, LM3). A postfix on the one method every raid makes and
/// lands its people through, read only when it succeeded and was not the game's own test run. Changes nothing about the raid.
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_Raid), nameof(IncidentWorker_Raid.TryGenerateRaidInfo))]
internal static class Patch_IncidentWorker_Raid_TryGenerateRaidInfo_TownLosses
{
    static void Postfix(bool __result, IncidentParms parms, ref List<Pawn> pawns, bool debugTest)
    {
        if (__result && !debugTest) TownLosses.Arrived(parms, pawns);
    }
}

/// <summary>
/// One of a raid's people left its group (Framework 0.477.0, LM3): the game's own word for why, read after the game has dealt with it. The game counts
/// downed, killed and taken prisoner as lost violently, and so do we. A postfix that only reads; the group has no event others can hear.
/// </summary>
[HarmonyPatch(typeof(Lord), nameof(Lord.Notify_PawnLost))]
internal static class Patch_Lord_Notify_PawnLost_TownLosses
{
    static void Postfix(Lord __instance, Pawn pawn, PawnLostCondition cond)
    {
        TownLosses.Left(pawn, cond);
        // Framework 0.543.0 (VR13): a VehicleRaid raid vehicle lost counts against its home town too.
        TownLosses.VehicleLeft(pawn, __instance, cond);
    }
}

/// <summary>
/// A weakened town has fewer defenders when its map is made (Framework 0.477.0, LM3; docs/development/location-matters-lessons.md, "Before LM3"). Every
/// builder of towns (the game's, Vanilla Expanded Framework's custom towns, Custom Base Framework) makes the town's people through this one method,
/// with its points. A prefix that lowers them only while that town's own map is being made, and only for its own faction and its own people; it
/// never skips the method, so each builder still picks its own kinds and arms, and the other mods' patches here run as before.
/// </summary>
[HarmonyPatch(typeof(PawnGroupMakerUtility), nameof(PawnGroupMakerUtility.GeneratePawns))]
internal static class Patch_PawnGroupMakerUtility_GeneratePawns_TownLosses
{
    static void Prefix(PawnGroupMakerParms parms)
    {
        if (MapGenerator.mapBeingGenerated is { Parent: Settlement town } && parms != null) TownLosses.ThinDefenders(town, parms);
    }
}
