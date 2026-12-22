using System;
using RimWorld;
using Verse;

namespace Phobos.AircraftRearmPatches;

/// <summary>
/// Says which of the authors' classes our patches read are loaded but used by no Def (NF6 in
/// docs/development/new-mods-review-2026-12-07.md): a sign another mod has taken them over, as Supplemental Framework for VTOL Vehicle did
/// unseen on 7 Dec 2026, so our fixes there stand idle. Runs once, after that framework's takeover (which it queues from a static
/// constructor to run when loading finishes: this queues one step later still): one pass over the work givers and the things' comps; a log
/// line, no change. Until Patches 0.66.0 it also moved our Rearm and refuel copies onto the class the author's Def carried by then; they
/// now ask that Def itself (<see cref="WorkGiver_FollowsAuthor"/>).
/// </summary>
[StaticConstructorOnStartup]
internal static class AuthorGivers
{
    /// <summary>The authors' classes our fixes read by name (RearmOneKind, this class, and D'thorga Framework's AuthorFlares), whose
    /// Defs another mod might swap away from them.</summary>
    static readonly string[] Watched =
    {
        "Mi24HindHelicopter.WorkGiver_RearmVehicle",
        "MongooseAttackHelicopter.WorkGiver_RearmVehicle",
        "TransportHelicopters.WorkGiver_LoadFlares",
        "Mi24HindHelicopter.CompFlareDispenser",
        "MongooseAttackHelicopter.CompFlareDispenser",
        "EA6BProwler.CompFlareDispenser",
        "TransportHelicopters.CompFlareDispenser",
        "AV8BHarrier.CompFlareDispenser",
        "A10Warthog.CompFlareDispenser",
        "C130Hercules.CompFlareDispenser",
    };

    static readonly Phobos.Logging.PhobosLog Logger = Phobos.Framework.Logging.Logs.For("D'thorga Patches", "Aircraft rearming");

    static AuthorGivers() => LongEventHandler.ExecuteWhenFinished(() => LongEventHandler.ExecuteWhenFinished(ReportUnused));

    /// <summary>Logs each watched class that is loaded but named by no work giver and no thing's comps (NF6).</summary>
    static void ReportUnused()
    {
        var loaded = new System.Collections.Generic.List<Type>();
        foreach (string name in Watched)
            if (GenTypes.GetTypeInAnyAssembly(name) is { } type) loaded.Add(type);
        if (loaded.Count == 0) return;
        var used = new System.Collections.Generic.HashSet<Type>();
        foreach (WorkGiverDef giver in DefDatabase<WorkGiverDef>.AllDefsListForReading)
            if (giver.giverClass != null) used.Add(giver.giverClass);
        foreach (ThingDef thing in DefDatabase<ThingDef>.AllDefsListForReading)
            if (thing.comps != null)
                foreach (CompProperties comp in thing.comps)
                    if (comp?.compClass != null) used.Add(comp.compClass);
        foreach (Type type in loaded)
            if (!used.Contains(type))
                Logger.Info($"{type.FullName} is loaded but no Def uses it (taken over by another mod?): our fixes that read it stand idle.");
    }
}
