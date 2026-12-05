using HarmonyLib;
using Phobos.Framework;
using Verse;

namespace Phobos.AircraftRearmPatches;

/// <summary>D'thorga Patches' part for one author's aircraft (potemkinvillager's Harrier, Hind, Mongoose, Close Air Support and Prowler),
/// switched on only while one of them is active (this assembly lives in a load folder for them). It began with rearming and from 0.41.0 also
/// holds the fixed-wing jets' sortie over a home map, both fixes reached by name in the authors' code. No settings: each fixes a fault.</summary>
public class AircraftRearmPatchesMod : Mod
{

    public AircraftRearmPatchesMod(ModContentPack content) : base(content)
    {
        var report = new LoadReport(PatchesPart.LogPrefix, PatchesPart.ModVersion, "Aircraft rearming and sorties");
        var harmony = new Harmony(PatchesPart.PackageId);
        RearmOneKind.Apply(harmony, report);
        // The fixed-wing framework is in play with the Harrier, Close Air Support or the Prowler (each its own copy since 26 Nov 2026);
        // the helicopters have none. SortieFuel reads which jets SortieOverHome found, so it comes second.
        if (FixedWingCopies.AnyActive)
        {
            JetClasses.Register(report);
            SortieOverHome.Apply(harmony, report);
            SortieFuel.Apply(harmony, report);
        }
        LongEventHandler.ExecuteWhenFinished(report.Log);
    }
}
