using System;
using System.Collections.Generic;
using System.Reflection;
using Phobos.Framework.Logging;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>
/// What our mods note about themselves for the test list (Framework 0.877.0; docs/development/accepting-tests.md, TA5): an error that came
/// from our code, with the methods it passed through, and each session's start, with every mod of ours and its version. phobos-modkit's
/// test-pass takes a row back when an error came through the code it stands on, and says "no error in so many sessions" only of sessions
/// that noted their start. Behind the seen-in-play setting (<see cref="SeenInPlay.On"/>), so with it off one boolean is read for an error.
/// <para>Errors come from the engine's log stream, which <see cref="GameLogKeeper"/> already reads. A storm costs one look in a set for each
/// line: a kind of error (its signature) is read once a session, at most OurErrorRule.MaxLookedAt kinds. An error past the game's message limit
/// is not heard until the log is turned back on, and one before the first frame of play is noted then.</para>
/// </summary>
public static class OwnErrors
{
    /// <summary>The keys config/test-evidence.json names under "watch".</summary>
    public const string ErrorKey = "framework.own-error", SessionKey = "framework.session-started";

    static readonly object gate = new();
    static readonly HashSet<string> lookedAt = new();
    static readonly List<(OurError Error, string Quote)> queue = new();
    static volatile bool waiting;
    static int noted;
    static bool sessionNoted;

    /// <summary>Reads one error from the log stream, ours or anyone's. Any thread.</summary>
    public static void Consider(string message, string? stackTrace, string signature)
    {
        if (!SeenInPlay.On) return;
        lock (gate)
        {
            if (lookedAt.Count >= OurErrorRule.MaxLookedAt || !lookedAt.Add(signature)) return;
        }
        OurError? error = OurErrorRule.Find(message, stackTrace);
        if (error == null) return;
        lock (gate) queue.Add((error, ErrorAttributionRule.Quote(message)));
        waiting = true;
    }

    /// <summary>Notes the session's start and the errors waiting. Main thread, once a frame of play; two fields are read when there is nothing.</summary>
    public static void Update()
    {
        if (sessionNoted && !waiting || !SeenInPlay.On) return;
        // Only a session that can hear errors says it started: a silent one proves nothing.
        if (!sessionNoted && GameLogKeeper.NotListening == null)
        {
            sessionNoted = true;
            NoteSession();
        }
        if (!waiting) return;
        List<(OurError Error, string Quote)> due;
        lock (gate)
        {
            due = new List<(OurError, string)>(queue);
            queue.Clear();
            waiting = false;
        }
        foreach ((OurError error, string quote) in due)
        {
            if (noted >= OurErrorRule.MaxNoted) return;
            noted++;
            (string mod, string version) = ModOf(error.Type);
            SeenInPlay.Write(mod, version, ErrorKey, quote, onId: error.Method, through: error.Methods);
        }
    }

    /// <summary>One line for each mod of ours that is running, with its version, so a row can count the sessions of its own mod.</summary>
    static void NoteSession()
    {
        foreach (ModContentPack pack in LoadedModManager.RunningModsListForReading)
        {
            if (!pack.PackageIdPlayerFacing.StartsWith(ErrorAttributionRule.OurHarmonyId, StringComparison.OrdinalIgnoreCase)) continue;
            SeenInPlay.Write(pack.Name, VersionOf(pack), SessionKey, null);
        }
    }

    /// <summary>The version a mod's notes carry: its first assembly's of ours, or its About file's when it ships none.</summary>
    static string VersionOf(ModContentPack pack)
    {
        foreach (Assembly assembly in pack.assemblies.loadedAssemblies)
        {
            string? name = assembly.GetName().Name;
            if (name != null && name.StartsWith("Phobos", StringComparison.Ordinal)) return BuiltVersionRule.Of(assembly);
        }
        return pack.ModMetaData?.ModVersion ?? "";
    }

    /// <summary>The mod whose assembly holds a type, and the version that assembly was built as; no names when it cannot be found.</summary>
    static (string Mod, string Version) ModOf(string typeName)
    {
        try
        {
            Type? type = GenTypes.GetTypeInAnyAssembly(typeName) ?? GenTypes.GetTypeInAnyAssembly(ErrorAttributionRule.TypeOf(typeName));
            if (type != null)
                foreach (ModContentPack pack in LoadedModManager.RunningModsListForReading)
                    if (pack.assemblies.loadedAssemblies.Contains(type.Assembly)) return (pack.Name, BuiltVersionRule.Of(type.Assembly));
        }
        catch (Exception)
        {
            // A name that cannot be looked up is no reason to lose the note.
        }
        return ("", "");
    }
}
