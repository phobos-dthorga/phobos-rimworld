using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Verse;

namespace Phobos.AlteredCarbonPatches;

/// <summary>
/// A needlecast under way when the game was saved is not ended while that save loads (Patches 0.69.0; temporary,
/// docs/development/temporary-patches.md row 36).
/// <para>
/// The fault, from the owner's log of 29 Dec 2026: Altered Carbon asks whether a cast still holds each time a body's health is worked out afresh
/// (its postfix on the game's HediffSet.DirtyCache), and ends the cast on any answer but yes. It asks while a save loads too, when nothing
/// stands on the map yet: the neural matrix has no links and no power, so the answer is always no. It takes another mod to set it off, one that
/// touches a body's health in the last pass of the load. In the owner's game that was Vanilla Expanded Framework, giving a sleeve its genes'
/// conditions again. The save itself holds the cast, whole, on both sides.
/// </para>
/// <para>
/// What it does: that one check is left out until the game is running. This is a prefix that skips the method, because the method does nothing
/// else and its answer means nothing before then. Their own look at every cast, every 30 ticks, is untouched, so a cast that really is cut off
/// still ends just after the load. Nothing is saved.
/// </para>
/// <para>It stands down where the method is gone, or already asks whether the game is running or a save is being read, as a fix of the author's would do.</para>
/// </summary>
public static class CastsKeptWhileLoading
{
    const string CheckType = "AlteredCarbon.HediffSet_DirtyCache_Patch";
    const string CheckMethod = "Postfix";
    const string ReceiverType = "AlteredCarbon.Hediff_RemoteStack";
    const string CastUnderWay = "Needlecasted";

    static readonly MethodInfo? programState = AccessTools.PropertyGetter(typeof(Current), nameof(Current.ProgramState));
    static readonly FieldInfo? scribeMode = AccessTools.Field(typeof(Scribe), nameof(Scribe.mode));

    /// <summary>Whether a neural receiver, their hediff on the far body, has a cast under way. Null where their names have changed: the fix still
    /// works, and only its line in the log is lost.</summary>
    static Func<Hediff, bool>? hasCast;

    /// <summary>The cast bodies whose check was held back in this load: filled on the loading thread, reported on the main one.</summary>
    static readonly List<Hediff> heldBack = new();

    /// <summary>Puts the patch in. Returns why it could not, or null.</summary>
    public static string? Apply(Harmony harmony)
    {
        Type? check = OptionalMods.TypeNamed(CheckType);
        MethodInfo? target = check == null ? null : AccessTools.Method(check, CheckMethod, new[] { typeof(HediffSet) });
        if (target == null) return "its check of a cast's connection has changed";
        if (PatchProcessor.GetOriginalInstructions(target).Any(AsksWhetherLoading))
            return "not needed any more: its own check waits for the game to be running";
        hasCast = ReadsCast();
        try
        {
            harmony.Patch(target, prefix: new HarmonyMethod(AccessTools.Method(typeof(CastsKeptWhileLoading), nameof(OnlyOnceRunning))));
            return null;
        }
        catch (Exception error)
        {
            return "the patch did not go in: " + error.GetType().Name + ", " + error.Message;
        }
    }

    static bool AsksWhetherLoading(CodeInstruction code) =>
        (programState != null && Equals(code.operand, programState)) || (scribeMode != null && Equals(code.operand, scribeMode));

    static Func<Hediff, bool>? ReadsCast()
    {
        Type? receiver = OptionalMods.TypeNamed(ReceiverType);
        PropertyInfo? underWay = receiver == null ? null : AccessTools.Property(receiver, CastUnderWay);
        if (receiver == null || underWay == null || underWay.PropertyType != typeof(bool)) return null;
        return hediff => receiver.IsInstanceOfType(hediff) && underWay.GetValue(hediff) is true;
    }

    /// <summary>Lets their check run only once the game is running. The set is their method's own argument, taken by its place because its name
    /// is one Harmony keeps for itself.</summary>
    static bool OnlyOnceRunning(HediffSet __0)
    {
        if (Current.ProgramState == ProgramState.Playing) return true;
        HoldBack(__0);
        return false;
    }

    static void HoldBack(HediffSet body)
    {
        if (hasCast == null || body?.hediffs == null) return;
        foreach (Hediff hediff in body.hediffs)
        {
            if (hediff == null || !hasCast(hediff)) continue;
            lock (heldBack)
            {
                if (heldBack.Contains(hediff)) return;
                heldBack.Add(hediff);
                if (heldBack.Count == 1) LongEventHandler.ExecuteWhenFinished(Report);
            }
            return;
        }
    }

    /// <summary>Once the load is over: which casts were kept, read back from the bodies themselves.</summary>
    static void Report()
    {
        List<Hediff> casts;
        lock (heldBack)
        {
            casts = new List<Hediff>(heldBack);
            heldBack.Clear();
        }
        foreach (Hediff cast in casts)
        {
            bool kept = hasCast!(cast);
            AlteredCarbonPatchesMod.Logger.Info(kept
                ? "The needlecast into " + cast.pawn.LabelShort + " was kept while the save loaded. Altered Carbon's own check would have ended it before the map was there."
                : "The needlecast into " + cast.pawn.LabelShort + " ended while the save loaded, by another way than the one this part holds back.");
            if (Seen.WantsResult("patches.cast-kept-on-load", kept, cast.pawn)) Seen.Result("patches.cast-kept-on-load", kept, cast.pawn, kept ? "still under way as the load ended" : "gone as the load ended");
        }
    }
}
