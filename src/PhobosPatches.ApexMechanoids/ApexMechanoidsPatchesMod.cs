using HarmonyLib;
using Phobos.Framework;
using Verse;

namespace Phobos.ApexMechanoidsPatches;

/// <summary>
/// D'thorga Patches' Apex Mechanoids part (from 0.57.0), switched on only while that mod is active (this assembly lives in its load folder).
/// <b>Temporary</b>: it holds one patch, so its search for a mech's repair station no longer goes through every building on the map
/// (<see cref="RepairStationSearch"/>). It finds the mod's method by name and references no assembly of it. No settings, no save data.
/// How to take it out: docs/development/temporary-patches.md, row 30.
/// </summary>
public class ApexMechanoidsPatchesMod : Mod
{
    const string Feature = "temporary: the search for a mech's repair station looks at the repair stations, not at every building";

    static string? notReady;

    public ApexMechanoidsPatchesMod(ModContentPack content) : base(content)
    {
        notReady = RepairStationSearch.Apply(new Harmony(PatchesPart.PackageId));
        LongEventHandler.ExecuteWhenFinished(LogLoaded);
    }

    static void LogLoaded()
    {
        var report = new LoadReport(PatchesPart.LogPrefix, PatchesPart.ModVersion, "Apex Mechanoids");
        if (notReady != null) report.Off(Feature, notReady);
        else report.On(Feature + " (" + RepairStationSearch.FindKinds() + " kinds of station)");
        report.Log();
    }
}
