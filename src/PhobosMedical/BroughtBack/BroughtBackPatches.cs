using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Health;
using Phobos.Framework.Identity;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Medical.BroughtBack;

/// <summary>What starts with the mod: the one list of promises is asked, a mind that moves is heard of, and the operation is checked as it starts.</summary>
static class BroughtBackPart
{
    internal static void Start(Harmony harmony)
    {
        if (!Gestators.Work) return;
        PromisedBodies.Register(GameComponent_PhobosReturns.PromisedTo);
        Persons.Moved += static _ => GameComponent_PhobosReturns.Moved();
        harmony.Patch(Gestators.Operation, prefix: new HarmonyMethod(typeof(BroughtBackPart), nameof(CheckAgain)) { priority = Priority.First });
    }

    /// <summary>
    /// Altered Carbon's own operation, just before it puts a mind in a body: one ordered here is looked at once more (SV173), for somebody already in that body would be killed by it.
    /// By name, as that mod has no place to ask. Any other operation goes on untouched.
    /// </summary>
    static bool CheckAgain(Pawn __0, List<Thing> __3, Bill __4)
    {
        if (GameComponent_PhobosReturns.Current?.WhyStop(__0, __4, __3) is not { } why) return true;
        Messages.Message(why, __0, MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("medical.back-guard", __0)) Seen.Note("medical.back-guard", __0, why);
        return false;
    }
}

/// <summary>
/// The moment of a death: what is kept of somebody is read before the game clears it, and kept once it is sure that they died. No event of the game's comes early enough: work and the
/// bed are cleared inside this method. Anybody with no stack costs one look at their conditions.
/// </summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill), typeof(DamageInfo?), typeof(Hediff))]
static class DeathNotedPatch
{
    [HarmonyPriority(Priority.First)]
    static void Prefix(Pawn __instance, out ReturnNote? __state)
    {
        __state = null;
        try { __state = GameComponent_PhobosReturns.Before(__instance); }
        // A fault of ours must never stop a death, which would leave a pawn neither living nor dead.
        catch (Exception error) { Log.ErrorOnce(MedicalMod.LogPrefix + " What is kept of " + __instance.LabelShort + " at their death could not be read: " + error, 0x4241434C); }
    }

    static void Postfix(Pawn __instance, DamageInfo? dinfo, ReturnNote? __state)
    {
        if (__state != null && __instance.Dead) GameComponent_PhobosReturns.Current?.Died(__state, __instance, dinfo);
    }
}

/// <summary>A promised body is not buried or hung in a cage (SV170): a grave and its like answer no to it, so no hauler brings it. Only a yes is ever turned into a no.</summary>
[HarmonyPatch]
static class NotBuriedPatch
{
    static IEnumerable<MethodBase> TargetMethods() => Overrides.Of(typeof(Building_Casket), nameof(Building_Casket.Accepts), typeof(Thing));

    static void Postfix(Thing thing, ref bool __result)
    {
        if (__result && thing is Corpse && PromisedBodies.For(thing) != null) __result = false;
    }
}

/// <summary>Nor is it butchered, burned or used up by any other bill.</summary>
[HarmonyPatch]
static class NotUsedByABillPatch
{
    static IEnumerable<MethodBase> TargetMethods() => Overrides.Of(typeof(Bill), nameof(Bill.IsFixedOrAllowedIngredient), typeof(Thing));

    static void Postfix(Thing thing, ref bool __result)
    {
        if (!__result || thing is not Corpse || PromisedBodies.For(thing) is not { } whom) return;
        __result = false;
        if (Seen.Wants("medical.back-kept", thing)) Seen.Note("medical.back-kept", thing, whom);
    }
}

/// <summary>A promised body that lies in the cold stays there, and one on its way there is left to our own haulers, so nobody tidies it back into the warm.</summary>
[HarmonyPatch(typeof(HaulAIUtility), nameof(HaulAIUtility.PawnCanAutomaticallyHaulFast_NewTemp))]
static class NotTidiedAwayPatch
{
    static void Postfix(Thing t, bool forced, ref bool __result)
    {
        if (!__result || forced || t is not Corpse || PromisedBodies.For(t) == null || !t.Spawned) return;
        if (GameComponent_PhobosReturns.IsCold(t.Position, t.Map) || GameComponent_PhobosReturns.Current?.ToCarry(t.Map).Contains(t) == true) __result = false;
    }
}

/// <summary>The game's alert of a colonist left unburied does not ask for a grave for somebody who is coming back.</summary>
[HarmonyPatch(typeof(Alert_ColonistLeftUnburied), nameof(Alert_ColonistLeftUnburied.IsCorpseOfColonist))]
static class NoGraveAskedPatch
{
    static void Postfix(Corpse corpse, ref bool __result)
    {
        if (__result && PromisedBodies.For(corpse) != null) __result = false;
    }
}

/// <summary>A promised body says who it is kept for, and what its quick order would cost them.</summary>
[HarmonyPatch(typeof(Corpse), nameof(Corpse.GetInspectString))]
static class KeptForLinePatch
{
    static void Postfix(Corpse __instance, ref string __result)
    {
        if (PromisedBodies.For(__instance) is not { } whom) return;
        bool warm = GameComponent_PhobosReturns.Current?.NoCold.Contains(__instance) == true;
        string line = (warm ? "PhobosBack_KeptWarm" : "PhobosBack_Kept").Translate(whom.Named("NAME"));
        __result = __result.NullOrEmpty() ? line : __result + "\n" + line;
    }
}

/// <summary>A method and every override of it in the game and in the other mods, each patched by itself: a patch on the first is never run where an override does not call it.</summary>
static class Overrides
{
    internal static IEnumerable<MethodBase> Of(Type root, string name, params Type[] takes) =>
        root.AllSubclasses().Prepend(root).Select(type => AccessTools.DeclaredMethod(type, name, takes)).Where(static method => method is { IsAbstract: false });
}
