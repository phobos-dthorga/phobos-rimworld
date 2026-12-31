using HarmonyLib;
using Phobos.Framework;
using Verse;

namespace Phobos.AlteredCarbonPatches;

/// <summary>
/// D'thorga Patches' Altered Carbon part (from 0.69.0), switched on only while Altered Carbon 2: ReSleeved is active (this assembly lives in its
/// load folder). <b>Temporary</b>, both parts: a needlecast under way when the game was saved is not ended while that save loads
/// (<see cref="CastsKeptWhileLoading"/>), and Implants Ripper's machines leave the person in a neural stack whole (<see cref="StacksKeptFromTheRipper"/>, 0.75.0).
/// It finds the mods' methods by name and references no assembly of them. No settings; how to take each out: docs/development/temporary-patches.md, rows 36 and 37.
/// </summary>
public class AlteredCarbonPatchesMod : Mod
{
    public static readonly Phobos.Logging.PhobosLog Logger = Phobos.Framework.Logging.Logs.For("D'thorga Patches", "Altered Carbon");

    const string Feature = "temporary: a needlecast under way in a save is not ended while that save loads";

    const string RipperFeature = "temporary: a neural stack comes out of a body whole before the necro-ripper uses it up";

    static string? notReady, ripperNotReady;

    public AlteredCarbonPatchesMod(ModContentPack content) : base(content)
    {
        var harmony = new Harmony(PatchesPart.PackageId);
        notReady = CastsKeptWhileLoading.Apply(harmony);
        if (StacksKeptFromTheRipper.Wanted) ripperNotReady = StacksKeptFromTheRipper.Apply(harmony);
        LongEventHandler.ExecuteWhenFinished(LogLoaded);
    }

    static void LogLoaded()
    {
        var report = new LoadReport(PatchesPart.LogPrefix, PatchesPart.ModVersion, "Altered Carbon");
        if (notReady != null) report.Off(Feature, notReady);
        else report.On(Feature);
        if (StacksKeptFromTheRipper.Wanted)
        {
            if (ripperNotReady != null) report.Off(RipperFeature, ripperNotReady);
            else report.On(RipperFeature);
        }
        report.Log();
    }
}
