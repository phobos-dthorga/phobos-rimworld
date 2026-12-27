using HarmonyLib;
using Phobos.Factory.Rules;
using PipeSystem;
using Verse;

namespace Phobos.Factory;

/// <summary>
/// Stands in for Pipe System's output step (Process.TrySpawnAtCell) in the two cases it does not cover, and says when a machine waits.
/// Until its build of 12 Dec 2026 that step lost or repeated what did not fit; it keeps count now, and everything else is left to it
/// (row 24 of docs/development/temporary-patches.md). Skipping the original is the reason for a prefix: there is no other point between
/// choosing where a batch goes and putting it there. Owner's go-ahead, 29 Oct 2026.
/// <list type="bullet">
/// <item>A deep hopper: the step only ever joins the first matching stack, so it stopped at one stack with three places empty.</item>
/// <item>A hopper with no room at all: the game's direct placement still puts a thing that never stacks into a full cell, and
/// throws out what was there, onto a belt if one is near (GenPlace.TryPlaceDirect and GenSpawn.Spawn, read 27 Dec 2026). And a stack that is
/// full to the last item takes on the ingredients of a batch it takes nothing of.</item>
/// </list>
/// </summary>
[HarmonyPatch(typeof(Process), "TrySpawnAtCell",
    new[] { typeof(ProcessDef.Result), typeof(IntVec3), typeof(Map), typeof(Thing) },
    new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out })]
public static class TrySpawnAtCellPatch
{
    public static bool Prefix(Process __instance, ProcessDef.Result result, IntVec3 cell, Map map, ref Thing? outThing, ref bool __result)
    {
        var step = OutputGuard.NextStep(__instance, result, cell, map, out var output, out int count);
        if (step == OutputStep.PipeSystemPlaces)
        {
            if (Seen.On && output != null) NoteRaisedLimit(__instance, output, cell, map);
            return true;
        }
        outThing = null;
        __result = step == OutputStep.FillHopper && OutputGuard.FillHopper(__instance, output!, count, cell, map, out outThing);
        return false;
    }

    /// <summary>
    /// Says that the output hopper is too full whenever some of a batch still waits for it. Pipe System says so only for a stack above the
    /// bill's limit, and most limits equal the stack limit, so its machines stood still at a full hopper without a word.
    /// <see cref="ProcessResetPatch"/> takes the words back.
    /// </summary>
    public static void Postfix(Process __instance, ProcessDef.Result result, IntVec3 cell, Map map, bool __result)
    {
        if (__result || !__instance.Def.onlyGrabAndOutputToFactoryHoppers || __instance.Def.maxOutputCount == 0f) return;
        __instance.outputFactoryHopperTooFull = true;
        __instance.tickLeft = 1;
        if (Seen.On) OutputGuard.NoteWaiting(__instance, result, cell, map);
    }

    /// <summary>
    /// Notes a machining bay adding to a stack that VFE Factory's own limit would have left waiting (Factory Additions 0.16.0, test row 752):
    /// the stack already holds more than VFE's limit and Pipe System is about to merge into it, which it does only while the stack is within ours.
    /// </summary>
    private static void NoteRaisedLimit(Process process, ThingDef output, IntVec3 cell, Map map)
    {
        var mark = process.Def.GetModExtension<RaisedOutputLimitExtension>();
        if (mark == null) return;
        foreach (var thing in cell.GetThingList(map))
        {
            if (thing.def != output || thing.stackCount <= mark.vfeLimit || thing.stackCount > process.Def.maxOutputCount) continue;
            if (Seen.On) Seen.Note("factory.machining-fills-stack", cell.GetEdifice(map), thing.stackCount + " " + output.label + " in the hopper, adding to it");
            return;
        }
    }
}
