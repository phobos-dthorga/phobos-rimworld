using System;
using System.Reflection;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// Whether the colony can measure radiation (Framework 0.390.0; moved from D'thorga Medical's RimatomicsDose, where it was the colony's
/// dosimeter from 22 Nov 2026). Dubs Rimatomics' "Portable radiation detectors" research (its Geigercounter, in its own research system,
/// read by name on first use) is the instrument; in god mode it always counts as done.
/// </summary>
public static class Dosimeter
{
    const string RimatomicsId = "Dubwise.Rimatomics";

    static bool looked;
    static Func<bool>? finished;

    /// <summary>Whether Dubs Rimatomics is active.</summary>
    public static bool RimatomicsActive => OptionalMods.IsActive(RimatomicsId);

    /// <summary>Whether Rimatomics' Geiger research is done (true in god mode). False without Rimatomics.</summary>
    public static bool GeigerResearched
    {
        get
        {
            Look();
            return (finished?.Invoke() ?? false) || DebugSettings.godMode;
        }
    }

    /// <summary>Whether the fallout overlay may show (the owner's card of 30 Nov 2026, "Shown once the Geiger research is done"): with
    /// Rimatomics, once its Geiger research is done; without it, always, as nothing else in the game measures radiation.</summary>
    public static bool CanSeeFallout => !RimatomicsActive || GeigerResearched;

    /// <summary>Rimatomics' research Def, read on first use: its DefOf fields are filled only once the game has loaded its Defs.</summary>
    static void Look()
    {
        if (looked) return;
        looked = true;
        (Type? _, object? research) = OptionalMods.StaticMember("Rimatomics.DubDef", "Geigercounter");
        PropertyInfo? done = research?.GetType().GetProperty("IsFinished");
        if (research != null && done != null) finished = () => done.GetValue(research) is true;
    }
}
