using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Patching;

/// <summary>
/// Takes the lock out of the game's busiest question (Framework 0.442.2; the owner's recording of 4 Dec 2026,
/// docs/development/performance-savings.md). RimWorld 1.7's ThingWithComps.GetComp asks GenTypes.IsSealedWithCache each time a thing with three
/// or more comps has not got the one asked for, and that method takes a lock and looks in a dictionary to learn what the runtime answers at
/// once. Here its body asks the runtime instead, with nothing shared between threads.
/// <para>Since 0.453.1 it also answers yes for a comp class that <b>no loaded class is built on</b> (<see cref="UnextendedRule"/>). Nobody else
/// asks that method anything, and what GetComp wants to know of it is exactly this: having not found the class itself among the thing's comps,
/// could one built on it be there? Where the answer is no, it gives up at once; where yes, it tries every comp in turn. So GetComp's answers stay
/// the same, and only the trying goes. A class others build on (a power connection, a switch, a fuel tank) is still searched for in full.</para>
/// <para>The setting puts it in and takes it out at once (<see cref="SwitchedPatch"/>), so a recording can be made with and without. It stands
/// down by itself where the method is gone or no longer takes a lock, as an update of the game may do the same.</para>
/// </summary>
public static class CompLookupLock
{
    static readonly SwitchedPatch patch = new(new Harmony(FrameworkMod.PackageId + ".CompLookupLock"),
        () => AccessTools.Method("Verse.GenTypes:IsSealedWithCache"),
        transpiler: AccessTools.Method(typeof(CompLookupLock), nameof(AskTheRuntime)));

    /// <summary>The comp classes nothing is built on. Empty until the start-up's end, and again should a mod load more code later; a set that is
    /// replaced whole and never changed, as the game's other threads read it.</summary>
    static volatile FrozenSet<Type> unextended = FrozenSet<Type>.Empty;
    static int kinds;
    static string? notSorted;

    static bool looked;
    static string? notNeeded;

    /// <summary>Puts the patch in or takes it out, as the setting says. Run at start-up and when the setting changes.</summary>
    public static void Apply() => patch.Set(FrameworkMod.Settings.quickCompLookups && Needed());

    /// <summary>The load line's words for this part, and why it is off, or null when it is on.</summary>
    public static (string text, string? why) Describe()
    {
        string text = "the game's lookup of a thing's comps without its lock"
            + (notSorted != null ? " (every lookup still tries each comp: " + notSorted + ")"
                : ", and at once for " + unextended.Count + " of " + kinds + " comp classes, which nothing is built on");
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
        yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(CompLookupLock), nameof(NothingBuiltOn)));
        yield return new CodeInstruction(OpCodes.Ret);
    }

    /// <summary>The method's new body: whether nothing can be built on this class, or nothing is.</summary>
    public static bool NothingBuiltOn(Type type) => unextended.Contains(type) || type.IsSealed;

    // ---- Which comp classes nothing is built on ----

    /// <summary>
    /// Sorts every comp class loaded, once, when every mod's code is in (run at the end of start-up). It reads all the code in the game's memory
    /// that could hold one, rather than the game's own list of types, so a mod that loads a file of its own by hand is counted too. Should such
    /// a file come later still, the set is emptied: lookups are then as they were without it.
    /// </summary>
    public static void Sort()
    {
        try
        {
            AppDomain.CurrentDomain.AssemblyLoad += Loaded;
            List<Type> classes = AppDomain.CurrentDomain.GetAssemblies().Where(CouldHoldComps).SelectMany(TypesOf)
                .Where(static type => type.IsSubclassOf(typeof(ThingComp))).ToList();
            kinds = classes.Count;
            // One whose own type is still open (Comp<T>) is never what a thing holds: a filled-in one is, which the runtime's answer covers.
            unextended = UnextendedRule.Of(classes, static type => type.BaseType).Where(static type => !type.ContainsGenericParameters).ToFrozenSet();
        }
        catch (Exception error)
        {
            GiveUp("the comp classes could not be read: " + error.GetType().Name + ", " + error.Message);
        }
    }

    static bool CouldHoldComps(Assembly assembly)
    {
        Assembly game = typeof(ThingComp).Assembly;
        if (assembly == game || assembly.IsDynamic) return true;
        string? name = game.GetName().Name;
        return assembly.GetReferencedAssemblies().Any(used => used.Name == name);
    }

    /// <summary>An assembly's types; where some cannot load (a tie-in's, without its mod), the rest, as those can never be made either.</summary>
    static IEnumerable<Type> TypesOf(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException some)
        {
            return some.Types.Where(static type => type != null)!;
        }
        catch (NotSupportedException) when (assembly.IsDynamic)
        {
            return Type.EmptyTypes;
        }
    }

    static void Loaded(object? sender, AssemblyLoadEventArgs loaded)
    {
        // Harmony makes small assemblies of its own all the time, and none holds a comp.
        if (loaded.LoadedAssembly.IsDynamic || notSorted != null) return;
        try
        {
            if (CouldHoldComps(loaded.LoadedAssembly)) GiveUp("a mod loaded more code after the start, " + loaded.LoadedAssembly.GetName().Name);
        }
        catch (Exception error)
        {
            GiveUp("code loaded after the start could not be read: " + error.Message);
        }
    }

    static void GiveUp(string why)
    {
        unextended = FrozenSet<Type>.Empty;
        notSorted = why;
        FrameworkMod.Logger.Info("the quicker comp lookups try every comp from now on: " + why + ". Nothing is wrong with it; it only saves less time.");
    }

    // ---- A check of the promise, for a dev action ----

    static readonly AccessTools.FieldRef<ThingWithComps, Dictionary<Type, ThingComp[]>>? byType =
        AccessTools.Field(typeof(ThingWithComps), "compsByType") is { } field && field.FieldType == typeof(Dictionary<Type, ThingComp[]>)
            ? AccessTools.FieldRefAccess<ThingWithComps, Dictionary<Type, ThingComp[]>>(field) : null;

    /// <summary>
    /// Goes through every thing on every map and looks for one whose comps would be answered wrongly: a comp built on a class that was counted as
    /// having nothing built on it, or a comp the game's own table of the thing does not hold (a mod swapped it in place). Reads only.
    /// </summary>
    public static string Check()
    {
        int things = 0, comps = 0;
        var wrong = new List<string>();
        foreach (ThingWithComps thing in Find.Maps.SelectMany(static map => map.listerThings.AllThings).OfType<ThingWithComps>())
        {
            if (thing.AllComps.Count < 3) continue;
            things++;
            thing.GetComp<RimWorld.CompQuality>(); // any question at all: the game first brings its table up to date where it knows it is behind
            Dictionary<Type, ThingComp[]>? table = byType?.Invoke(thing);
            foreach (ThingComp comp in thing.AllComps)
            {
                comps++;
                Type own = comp.GetType();
                for (Type? above = own.BaseType; above != null && above != typeof(object); above = above.BaseType)
                {
                    if (NothingBuiltOn(above)) wrong.Add(thing + ": " + own.FullName + " is built on " + above.FullName);
                }
                if (table != null && !table.ContainsKey(own)) wrong.Add(thing + ": the game's table lacks " + own.FullName);
            }
        }
        string text = things + " things with three comps or more, " + comps + " comps, " + unextended.Count + " of " + kinds + " comp classes with nothing built on them";
        if (wrong.Count == 0 && Seen.Wants("patching.comp-lookups-checked")) Seen.Note("patching.comp-lookups-checked", null, text);
        return wrong.Count == 0 ? text + ": every lookup is answered as the game would." : text + ": " + wrong.Count + " would be answered wrongly.\n" + wrong.Take(40).ToLineList();
    }
}
