using HarmonyLib;
using Phobos.Framework;
using Phobos.Shared;
using Verse;

namespace Phobos.NiceResearchTabPatches;

/// <summary>
/// D'thorga Patches' Nice Research Tab part (from 0.38.0), switched on only while that mod is active (this assembly lives in its load
/// folder). <b>Temporary</b>: it holds one guard, so a blank entry in a research project's unlock list cannot stop the research tab opening
/// (ResearchUnlocksGuard). How to take it out: docs/development/temporary-patches.md, row 23. <b>To stay</b> (0.73.0): the D'thorga Guide's "?" on
/// a chosen project (ResearchGuideMark). It references no assembly of the mod. No settings, no save data.
/// </summary>
public class NiceResearchTabPatchesMod : Mod
{
    public static readonly Phobos.Logging.PhobosLog Logger = Phobos.Framework.Logging.Logs.For("D'thorga Patches", "Nice Research Tab");
    const string Feature = "temporary guard: research projects' unlock lists are read one at a time and kept free of blanks";

    public NiceResearchTabPatchesMod(ModContentPack content) : base(content)
    {
        HarmonyPatchApplier.ApplyEach(new Harmony(PatchesPart.PackageId), typeof(NiceResearchTabPatchesMod).Assembly, PatchesPart.LogPrefix);
        LongEventHandler.ExecuteWhenFinished(LogLoaded);
    }

    static void LogLoaded()
    {
        var report = new LoadReport(PatchesPart.LogPrefix, PatchesPart.ModVersion, "Nice Research Tab").On(Feature);
        (ResearchGuideMark.Found ? report.On(ResearchGuideMark.Feature) : report.Off(ResearchGuideMark.Feature, "Nice Research Tab has changed")).Log();
    }
}
