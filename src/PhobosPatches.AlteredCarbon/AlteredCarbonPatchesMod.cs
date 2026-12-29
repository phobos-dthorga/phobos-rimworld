using HarmonyLib;
using Phobos.Framework;
using Verse;

namespace Phobos.AlteredCarbonPatches;

/// <summary>
/// D'thorga Patches' Altered Carbon part (from 0.69.0), switched on only while Altered Carbon 2: ReSleeved is active (this assembly lives in its
/// load folder). <b>Temporary</b>: it holds one fix, so a needlecast under way when the game was saved is not ended while that save loads
/// (<see cref="CastsKeptWhileLoading"/>). It finds the mod's method by name and references no assembly of it. No settings, no save data.
/// How to take it out: docs/development/temporary-patches.md, row 36.
/// </summary>
public class AlteredCarbonPatchesMod : Mod
{
    public static readonly Phobos.Logging.PhobosLog Logger = Phobos.Framework.Logging.Logs.For("D'thorga Patches", "Altered Carbon");

    const string Feature = "temporary: a needlecast under way in a save is not ended while that save loads";

    static string? notReady;

    public AlteredCarbonPatchesMod(ModContentPack content) : base(content)
    {
        notReady = CastsKeptWhileLoading.Apply(new Harmony(PatchesPart.PackageId));
        LongEventHandler.ExecuteWhenFinished(LogLoaded);
    }

    static void LogLoaded()
    {
        var report = new LoadReport(PatchesPart.LogPrefix, PatchesPart.ModVersion, "Altered Carbon");
        if (notReady != null) report.Off(Feature, notReady);
        else report.On(Feature);
        report.Log();
    }
}
