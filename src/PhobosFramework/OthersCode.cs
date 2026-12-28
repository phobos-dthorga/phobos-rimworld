using System;
using System.Diagnostics;
using Phobos.Framework.Debug;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework;

/// <summary>
/// Asking a Def's worker, which may be another mod's (Framework 0.471.0). One that throws is named once in the log with its mod, and rests until a save is loaded again; whatever asked goes on
/// with the answer it gave for that. In dev mode each is timed by name, and one that is slow again and again is named once.
/// <para>Cost: a read of an empty set, and in dev mode the clock twice.</para>
/// </summary>
public static class OthersCode
{
    static readonly AskedCodeRule<Def> asked = new(
        static (def, error) => FrameworkMod.Logger.Error(NameOf(def) + " has a fault and is left alone until a save is loaded again. The rest goes on. " + error),
        static (def, took) => FrameworkMod.Logger.Warn(NameOf(def) + " is slow: " + took.ToString("0.0") + " ms, and not for the first time. Its author may want to know."),
        static () => Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency);

    static string NameOf(Def def) => def.GetType().Name + " " + def.defName + " (from " + (def.modContentPack?.Name ?? "?") + ")";

    public static bool Rests(Def def) => asked.Rests(def);

    /// <summary>What a Def's worker answers, or <paramref name="otherwise"/>. One that gives a list must make it whole in <paramref name="what"/>, or its fault comes later, when nobody looks.</summary>
    public static T Ask<T>(Def def, Func<T> what, T otherwise)
    {
        // The label is made only while something measures (Framework 0.958.3): it was a new string on every call.
        if (!PhobosTiming.Measuring) return asked.Ask(def, what, otherwise, Prefs.DevMode);
        using (PhobosTiming.Measure("Def: " + def.defName)) return asked.Ask(def, what, otherwise, Prefs.DevMode);
    }

    /// <summary>The same for something to be done. Whether it was.</summary>
    public static bool Run(Def def, Action what) => Ask(def, () =>
    {
        what();
        return true;
    }, false);

    internal static void Clear() => asked.Clear();
}
