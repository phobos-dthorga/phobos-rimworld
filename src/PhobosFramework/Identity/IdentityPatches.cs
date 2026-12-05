using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Identity;

/// <summary>
/// Every way a body leaves passes here (KS2): a crematorium, a butcher, fire, an explosion, something eating it. Where its person's effects are to be
/// kept, they are made before the body is emptied. A body being brought back to life has no person in it by now (the game takes them out first), and
/// is passed by. Prefix that never skips the original; returns at once while nothing is marked.
/// </summary>
[HarmonyPatch(typeof(Corpse), nameof(Corpse.Destroy))]
public static class KeepsakeBodyDestroyed
{
    public static void Prefix(Corpse __instance)
    {
        if (Keepsakes.Idle) return;
        Keepsakes.BodyGone(__instance);
    }
}

/// <summary>
/// The mark over a body whose effects will be kept (KS1). A body draws its person and never its comps, so the mark is drawn here. Postfix; returns
/// at once while nothing is marked, so it costs one check a body a frame.
/// </summary>
[HarmonyPatch(typeof(Corpse), nameof(Corpse.DynamicDrawPhaseAt))]
public static class KeepsakeBodyMark
{
    public static void Postfix(Corpse __instance, DrawPhase phase)
    {
        if (phase != DrawPhase.Draw || Keepsakes.Idle) return;
        CompPhobosKeepsakeMark.DrawMark(__instance);
    }
}

/// <summary>A marked body put in a grave (KS2): the effects drop beside it. Postfix; nothing else changes.</summary>
[HarmonyPatch(typeof(Building_Grave), nameof(Building_Grave.TryAcceptThing))]
public static class KeepsakeBodyBuried
{
    public static void Postfix(bool __result, Building_Grave __instance, Thing thing)
    {
        if (__result && thing is Corpse corpse && !Keepsakes.Idle) Keepsakes.Buried(corpse, __instance);
    }
}

/// <summary>
/// A bench's job is made (KS4): the bodies it will take are noted with how they go and whether the bench keeps everyone's effects. The game has no
/// event for a bill taking a body. Postfix; runs as the job's toils are made, which is once a job, and again after a load.
/// </summary>
[HarmonyPatch(typeof(JobDriver_DoBill), "MakeNewToils")]
public static class KeepsakeBillBodies
{
    public static void Postfix(JobDriver_DoBill __instance)
    {
        if (__instance.job is { } job && job.targetQueueB is { Count: > 0 }) Keepsakes.BillTakes(job);
    }
}

/// <summary>A caravan at a town carrying effects (KS7): a button to hand over those of the town's people. Postfix that adds one button.</summary>
[HarmonyPatch(typeof(Settlement), nameof(Settlement.GetCaravanGizmos))]
public static class KeepsakeCaravanReturn
{
    public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Settlement __instance, Caravan caravan)
    {
        foreach (Gizmo gizmo in __result) yield return gizmo;
        if (Keepsakes.ReturnCommand(caravan, __instance) is { } command) yield return command;
    }
}

/// <summary>
/// Transport pods given as a gift to a town (KS7): the effects of the town's people among them are sent home, with their own letter, before the
/// rest is given. Prefix that never skips the original.
/// </summary>
[HarmonyPatch(typeof(FactionGiftUtility), nameof(FactionGiftUtility.GiveGift), new[] { typeof(List<ActiveTransporterInfo>), typeof(Settlement) })]
public static class KeepsakePodsReturn
{
    public static void Prefix(List<ActiveTransporterInfo> pods, Settlement giveTo) => Keepsakes.FromPods(pods, giveTo);
}

/// <summary>
/// A person is copied (DU1, DU2, DU5): the copy is noted, and settled at the next tick, once the game has decided whose side it is on. The game
/// raises no event of its own. Postfix.
/// </summary>
[HarmonyPatch(typeof(GameComponent_PawnDuplicator), nameof(GameComponent_PawnDuplicator.Duplicate))]
public static class DuplicateMade
{
    public static void Postfix(Pawn pawn, Pawn __result)
    {
        if (__result != null) Duplicates.Queue(pawn, __result);
    }
}

/// <summary>
/// One of a set of copies dies (DU7): the others of the colony lose something of themselves. Read before the game takes the person out of the set.
/// Prefix that never skips the original.
/// </summary>
[HarmonyPatch(typeof(Pawn_DuplicateTracker), nameof(Pawn_DuplicateTracker.Notify_PawnKilled))]
public static class DuplicateDied
{
    static readonly AccessTools.FieldRef<Pawn_DuplicateTracker, Pawn> PawnOf = AccessTools.FieldRefAccess<Pawn_DuplicateTracker, Pawn>("pawn");

    public static void Prefix(Pawn_DuplicateTracker __instance)
    {
        if (__instance.duplicateOf != int.MinValue && PawnOf(__instance) is { } pawn) Duplicates.Died(pawn, __instance.duplicateOf);
    }
}
