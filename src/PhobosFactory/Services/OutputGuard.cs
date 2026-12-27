using System;
using System.Reflection;
using HarmonyLib;
using Phobos.Factory.Rules;
using PipeSystem;
using RimWorld;
using Verse;

namespace Phobos.Factory;

/// <summary>
/// What Pipe System's output step does not do for a finished batch (cut back in Factory Additions 0.23.2, once Pipe System's build of
/// 12 Dec 2026 kept the part of a batch it could not place): fill every place of a deep hopper, and leave a full hopper alone. The part
/// still to come is counted in Pipe System's own field, so its output step, its push to a pipe network and ours all take from one number.
/// </summary>
public static class OutputGuard
{
    /// <summary>Pipe System's count of what is still to come of a batch, saved by it with the process. Null in a build without it.</summary>
    private static readonly AccessTools.FieldRef<Process, int>? StillToCome = FindStillToCome();

    /// <summary>Pipe System's own step that gives a new item its quality and ingredients, without forgetting them.</summary>
    private static readonly Action<Process, Thing>? ApplyIngredientsAndQuality = MakeApplyIngredientsAndQuality();

    public static OutputStep NextStep(Process process, ProcessDef.Result result, IntVec3 cell, Map map, out ThingDef? output, out int count)
    {
        output = null;
        count = 0;
        var def = process.Def;
        if (StillToCome == null || !def.onlyGrabAndOutputToFactoryHoppers || !cell.Walkable(map)) return OutputStep.PipeSystemPlaces;
        int left = StillToCome(process);
        // Nothing left to come: the part was taken by a pipe network, and what is asked for now is another result.
        if (left <= 0) BatchInParts.Forget(process);
        bool ours = BatchInParts.TryGet(process, out output);
        // Some result workers pick the item or the amount at random (VFE Factory's drill and fish farm), and
        // Pipe System asks them again right after this; saving and restoring the generator makes both answers
        // the same.
        Rand.PushState();
        try
        {
            if (!ours) output = result.GetOutput(process);
            if (output == null) return OutputStep.PipeSystemPlaces;
            count = left > 0 ? left : result.GetCount(process);
        }
        finally
        {
            Rand.PopState();
        }
        return OutputRule.NextStep(cell.GetItemStackSpaceLeftFor(map, output), ours, def.useFirstIngredientAsOutputStuff || output.MadeFromStuff,
            cell.GetMaxItemsAllowedInCell(map));
    }

    /// <summary>
    /// Puts down as much of a batch as the cell will take and leaves the rest in Pipe System's own count, so the batch comes out exactly
    /// once. True when none is left. The game's direct placement fills the stacks on the cell, starts new ones up to the cell's
    /// item limit, and leaves what didn't fit on the thing it was given.
    /// </summary>
    public static bool FillHopper(Process process, ThingDef output, int count, IntVec3 cell, Map map, out Thing? placed)
    {
        var batch = ThingMaker.MakeThing(output);
        batch.stackCount = count;
        ApplyIngredientsAndQuality?.Invoke(process, batch);
        bool whole = GenPlace.TryPlaceThing(batch, cell, map, ThingPlaceMode.Direct, out placed);
        if (Seen.On) NoteSeveralStacks(output, cell, map);
        StillToCome!(process) = whole ? 0 : batch.stackCount;
        if (!whole)
        {
            BatchInParts.Remember(process, output);
            return false;
        }
        BatchInParts.Forget(process);
        // The one public way to clear the batch's ingredients and forced quality. It also applies them to the item it
        // is given, so it gets a throwaway one rather than the placed stack, which could be rolled for dirty water twice.
        process.HandleIngredientsAndQuality(ThingMaker.MakeThing(output));
        return true;
    }

    /// <summary>
    /// Gives Pipe System the count of a batch a version before 0.23.2 was part-way through putting out. Ours is the true one: while it was
    /// held, Pipe System's step never ran, so a count of its own is from before.
    /// </summary>
    public static void HandOver(Process process, ThingDef? output, int oldCount)
    {
        if (oldCount <= 0) return;
        string what = oldCount + " " + (output?.label ?? "of a thing that no longer exists");
        if (StillToCome == null)
        {
            Log.Warning("[D'thorga Factory Additions] A machine was part-way through putting out a batch (" + what + "), and there is nowhere to keep the count.");
            return;
        }
        StillToCome(process) = OutputRule.CarriedOver(StillToCome(process), oldCount);
        Log.Message("[D'thorga Factory Additions] A machine goes on putting out what was left of a batch: " + what + ".");
    }

    /// <summary>Notes what a full output cell shows: a stack filled to the last item with the rest waiting (test row 3155), or a thing that never stacks left in peace (3156).</summary>
    public static void NoteWaiting(Process process, ProcessDef.Result result, IntVec3 cell, Map map)
    {
        int left = StillToCome == null ? 0 : StillToCome(process);
        var hopper = cell.GetEdifice(map);
        foreach (var thing in cell.GetThingList(map))
        {
            if (thing.def.category != ThingCategory.Item || result.thing == null) continue;
            if (left > 0 && thing.def == result.thing && thing.def.stackLimit > 1 && thing.stackCount == thing.def.stackLimit)
            {
                if (Seen.Wants("factory.hopper-filled-rest-waits", hopper))
                    Seen.Note("factory.hopper-filled-rest-waits", hopper, thing.stackCount + " " + thing.def.label + " in the hopper, " + left + " still to come");
            }
            else if (result.thing.stackLimit == 1 && thing.def != result.thing && Seen.Wants("factory.full-hopper-left-alone", hopper))
            {
                Seen.Note("factory.full-hopper-left-alone", hopper, thing.LabelCap + " stays in the hopper while " + result.thing.label + " waits");
            }
        }
    }

    /// <summary>Notes a machine's output seen in a second stack on one cell (test row 194).</summary>
    private static void NoteSeveralStacks(ThingDef output, IntVec3 cell, Map map)
    {
        int stacks = 0;
        foreach (var thing in cell.GetThingList(map))
        {
            if (thing.def == output) stacks++;
        }
        if (stacks > 1 && Seen.On) Seen.Note("factory.deep-hopper-output-stacks", cell.GetEdifice(map), stacks + " stacks of " + output.label);
    }

    private static AccessTools.FieldRef<Process, int>? FindStillToCome()
    {
        FieldInfo? field = AccessTools.Field(typeof(Process), "unplacedResultCount");
        if (field != null && field.FieldType == typeof(int)) return AccessTools.FieldRefAccess<Process, int>(field);
        Log.Warning("[D'thorga Factory Additions] This build of Vanilla Expanded Framework does not say what is left of a batch (its builds since " +
                    "12 December 2026 do), so its machines put out their goods without our help: a deep hopper takes one stack of them. Update that mod.");
        return null;
    }

    private static Action<Process, Thing>? MakeApplyIngredientsAndQuality()
    {
        var method = AccessTools.Method(typeof(Process), "ApplyIngredientsAndQuality", new[] { typeof(Thing) });
        if (method != null) return AccessTools.MethodDelegate<Action<Process, Thing>>(method);
        Log.Warning("[D'thorga Factory Additions] Pipe System's ApplyIngredientsAndQuality is gone; goods put into a deep hopper " +
                    "come out without the quality and ingredients their bill set.");
        return null;
    }
}
