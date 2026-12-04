using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace Phobos.Framework.Patching;

/// <summary>
/// Takes the lock out of the game's busiest question (Framework 0.442.2; the owner's recording of 4 Dec 2026,
/// docs/development/performance-savings.md). RimWorld 1.7's ThingWithComps.GetComp asks GenTypes.IsSealedWithCache each time a thing with three
/// or more comps has not got the one asked for, and that method takes a lock and looks in a dictionary to learn what the runtime answers at
/// once. Here its body becomes "return type.IsSealed": the same answer for every type, with nothing shared between threads.
/// <para>The setting puts it in and takes it out at once (<see cref="SwitchedPatch"/>), so a recording can be made with and without. It stands
/// down by itself where the method is gone or no longer takes a lock, as an update of the game may do the same.</para>
/// </summary>
public static class CompLookupLock
{
    static readonly SwitchedPatch patch = new(new Harmony(FrameworkMod.PackageId + ".CompLookupLock"),
        () => AccessTools.Method("Verse.GenTypes:IsSealedWithCache"),
        transpiler: AccessTools.Method(typeof(CompLookupLock), nameof(AskTheRuntime)));

    static bool looked;
    static string? notNeeded;

    /// <summary>Puts the patch in or takes it out, as the setting says. Run at start-up and when the setting changes.</summary>
    public static void Apply() => patch.Set(FrameworkMod.Settings.quickCompLookups && Needed());

    /// <summary>The load line's words for this part, and why it is off, or null when it is on.</summary>
    public static (string text, string? why) Describe()
    {
        const string text = "the game's lookup of a thing's comps without its lock";
        if (!FrameworkMod.Settings.quickCompLookups) return (text, "setting");
        return (text, patch.Applied ? null : notNeeded ?? patch.Problem ?? "not applied");
    }

    /// <summary>Whether the game's method is the one this was written for: it takes one type, answers yes or no, and takes a lock to do it.</summary>
    static bool Needed()
    {
        if (looked) return notNeeded == null;
        looked = true;
        try
        {
            MethodInfo? method = AccessTools.Method("Verse.GenTypes:IsSealedWithCache");
            if (method == null) notNeeded = "the game no longer has the method";
            else if (!method.IsStatic || method.ReturnType != typeof(bool) || method.GetParameters() is not [{ } only] || only.ParameterType != typeof(Type))
                notNeeded = "the game's method has changed";
            else if (!PatchProcessor.GetOriginalInstructions(method).Exists(TakesLock)) notNeeded = "the game no longer takes the lock";
        }
        catch (Exception error)
        {
            notNeeded = "the game's method could not be read: " + error.Message;
        }
        return notNeeded == null;
    }

    static bool TakesLock(CodeInstruction code) => code.operand is MethodBase called && called.DeclaringType?.Namespace == "System.Threading";

    static IEnumerable<CodeInstruction> AskTheRuntime(IEnumerable<CodeInstruction> _)
    {
        yield return new CodeInstruction(OpCodes.Ldarg_0);
        yield return new CodeInstruction(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(Type), nameof(Type.IsSealed)));
        yield return new CodeInstruction(OpCodes.Ret);
    }
}
