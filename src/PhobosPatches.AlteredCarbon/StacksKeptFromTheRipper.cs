using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Health;
using Phobos.Framework.Persistence;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.AlteredCarbonPatches;

/// <summary>
/// Implants Ripper's necro-ripper no longer destroys the person in a neural stack (Patches 0.75.0; temporary, docs/development/temporary-patches.md
/// row 37).
/// <para>
/// The fault, proven in the owner's saves of 31 Dec 2026: the machine makes a new item for each implant in a body (Building_NecroRipper.FinishCorpseProcessing,
/// from HediffDef.spawnThingOnRemoved) and then destroys the body. For a neural stack the new item is an active stack with nobody in it, which
/// Altered Carbon fills with a made-up stranger as it lands; and four times in ten there is no item at all. The person goes with the body either way.
/// The living ripper has the same fault, and kills whoever it takes a stack from.
/// </para>
/// <para>
/// What it does: before the machine finishes, the stack is taken out by Altered Carbon's own way and laid beside it. Where that fails, the body is put back out,
/// never used up. A Def in Mods/ImplantsRipper tells both machines that a stack is not theirs to take, through Implants Ripper's own list, so no stranger is ever
/// made and the living keep theirs. A body with only a stack still counts as one with something in it.
/// </para>
/// <para>And for those already lost: the game keeps the dead who had ties here, their stack still in them, so the first look in a game lists the colony's
/// own whose body is gone, and a button on the machine gives each one's stack back, once. That list is all that is saved.</para>
/// </summary>
public static class StacksKeptFromTheRipper
{
    const string MachineType = "ImplantsRipper.Building_NecroRipper";
    const string RecordKey = "PhobosPatches.RipperStacks";

    /// <summary>Whether Implants Ripper is in the list at all: without it there is nothing to say.</summary>
    public static bool Wanted => OptionalMods.TypeNamed(MachineType) != null;

    /// <summary>Puts the patches in. Returns why it could not, or null.</summary>
    public static string? Apply(Harmony harmony)
    {
        if (OptionalMods.TypeNamed(MachineType) is not { } machine) return "Implants Ripper is not there";
        MethodInfo? finish = AccessTools.Method(machine, "FinishCorpseProcessing", Type.EmptyTypes);
        MethodInfo? worth = AccessTools.Method(machine, "HasExtractableImplants", new[] { typeof(Corpse) });
        MethodInfo? buttons = AccessTools.Method(machine, "GetGizmos", Type.EmptyTypes);
        if (finish == null || worth == null || buttons == null) return "the necro-ripper's code has changed";
        if (NeuralStacks.WhyNot is { } why) return why;
        try
        {
            harmony.Patch(finish, prefix: Ours(nameof(TakeStackFirst)));
            harmony.Patch(worth, postfix: Ours(nameof(StackIsWorthIt)));
            harmony.Patch(buttons, postfix: Ours(nameof(WithLost)));
        }
        catch (Exception error)
        {
            return "the patch did not go in: " + error.GetType().Name + ", " + error.Message;
        }
        GameComponent_PhobosPartStore.Every(GenDate.TicksPerHour, "D'thorga Patches (lost neural stacks)", LookOnce);
        return null;
    }

    static HarmonyMethod Ours(string name) => new(AccessTools.Method(typeof(StacksKeptFromTheRipper), name));

    /// <summary>Before the body is used up: its stack comes out. False, leaving the machine's own work undone, only where a sound stack would not come out.</summary>
    static bool TakeStackFirst(object __instance)
    {
        if (__instance is not Building { Map: { } map } ripper || (ripper as IThingHolder)?.GetDirectlyHeldThings() is not { } held) return true;
        if (held.OfType<Corpse>().FirstOrDefault() is not { InnerPawn: { } dead } corpse || NeuralStacks.In(dead) is not { } stack) return true;
        IntVec3 beside = Beside(ripper);
        if (NeuralStacks.KeepFrom(dead, map, beside, "necro-ripper") != null || !NeuralStacks.Sound(stack)) return true;
        held.TryDrop(corpse, beside, map, ThingPlaceMode.Near, out Thing _);
        corpse.SetForbidden(true, warnOnFail: false);
        Messages.Message("PhobosPatches_RipperStackStuck".Translate(dead.LabelShort.Named("DEAD")), corpse, MessageTypeDefOf.NegativeEvent);
        return false;
    }

    /// <summary>A body with a stack and nothing else is still worth bringing, as it was before. One that is kept to bring somebody back never is (Patches 0.76.0).</summary>
    static void StackIsWorthIt(Corpse __0, ref bool __result)
    {
        if (PromisedBodies.For(__0) != null) __result = false;
        else if (!__result && NeuralStacks.In(__0?.InnerPawn) != null) __result = true;
    }

    static IntVec3 Beside(Building ripper) => ripper.InteractionCell.IsValid ? ripper.InteractionCell : ripper.Position;

    // ---- Those already lost ----

    /// <summary>The first hour of a game with this patch: which of the colony's own dead have no body left and their stack still in them. Later losses are real.</summary>
    static void LookOnce()
    {
        if (GameComponent_PhobosPartStore.Record(RecordKey) is not { } record || record.Ints("looked").Count > 0) return;
        record.Ints("looked").Add(1);
        Building? ripper = Find.Maps.SelectMany(static map => map.listerBuildings.allBuildingsColonist).FirstOrDefault(static one => one.GetType().FullName == MachineType);
        if (ripper == null) return;
        List<Pawn> lost = Find.WorldPawns.AllPawnsDead.Where(static one => one is { Dead: true, Corpse: null, Faction.IsPlayer: true } && NeuralStacks.In(one) is { } stack
            && NeuralStacks.Sound(stack)).ToList();
        if (lost.Count == 0) return;
        record.Ints("lost").AddRange(lost.Select(static one => one.thingIDNumber));
        Find.LetterStack.ReceiveLetter("PhobosPatches_RipperLostTitle".Translate(),
            "PhobosPatches_RipperLostText".Translate(lost.Select(static one => one.LabelShortCap).ToLineList("  - ").Named("NAMES")), LetterDefOf.PositiveEvent, ripper);
    }

    static List<int>? LostIds => GameComponent_PhobosPartStore.Record(RecordKey)?.Ints("lost");

    static List<Pawn> Lost() => LostIds is not { Count: > 0 } ids ? new List<Pawn>()
        : Find.WorldPawns.AllPawnsDead.Where(one => ids.Contains(one.thingIDNumber) && one.Corpse == null && NeuralStacks.In(one) != null).ToList();

    static IEnumerable<Gizmo> WithLost(IEnumerable<Gizmo> __result, object __instance)
    {
        foreach (Gizmo gizmo in __result) yield return gizmo;
        // Nearly always empty: then one look at an empty list, and no button.
        if (LostIds is not { Count: > 0 } || __instance is not Building { Spawned: true } ripper) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosPatches_RipperSearch".Translate(),
            defaultDesc = "PhobosPatches_RipperSearchDesc".Translate(),
            icon = OptionalMods.ThingDefNamed("AC_ActiveNeuralStack")?.uiIcon ?? TexButton.Search,
            action = () => Find.WindowStack.Add(new FloatMenu(Choices(ripper))),
        };
    }

    static List<FloatMenuOption> Choices(Building ripper)
    {
        List<FloatMenuOption> choices = Lost().Select(one => new FloatMenuOption("PhobosPatches_RipperSearchFor".Translate(one.LabelShortCap.Named("DEAD"),
            (GenTicks.TicksAbs - one.becameWorldPawnTickAbs).ToStringTicksToPeriod().Named("AGO")), () => GiveBack(ripper, one))).ToList();
        if (choices.Count == 0) choices.Add(new FloatMenuOption("PhobosPatches_RipperSearchNone".Translate(), null));
        return choices;
    }

    static void GiveBack(Building ripper, Pawn lost)
    {
        if (ripper.Map is not { } map) return;
        Thing? stack = NeuralStacks.TakeOut(lost, map, Beside(ripper));
        if (stack != null) LostIds?.Remove(lost.thingIDNumber);
        Messages.Message((stack != null ? "PhobosPatches_RipperFound" : "PhobosPatches_RipperNotFound").Translate(lost.LabelShort.Named("DEAD")), stack ?? ripper,
            stack != null ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput);
        bool held = stack is { Spawned: true } && NeuralStacks.In(lost) == null;
        if (Seen.WantsResult("patches.ripper-stack-back", held, ripper)) Seen.Result("patches.ripper-stack-back", held, ripper, lost.LabelShort + ": " + (stack?.LabelNoCount ?? "nothing"));
    }
}
