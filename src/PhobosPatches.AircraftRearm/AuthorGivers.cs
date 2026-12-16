using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.AircraftRearmPatches;

/// <summary>
/// Our Rearm and refuel copies of the authors' work givers take the class the author's own Def carries once loading is done (Patches,
/// NF2 in docs/development/new-mods-review-2026-12-07.md). Supplemental Framework for VTOL Vehicle swaps the Hind's and the Mongoose's
/// rearm and Transport Helicopters' flare loading for its own classes at start, in the authors' Defs only; ours named the old classes,
/// so armourers ran the author's giver into the framework's job driver. Following the author's Def keeps ours right with each takeover
/// on or off, as the owner sets it in that mod. Runs once, after the framework's takeover (which it queues from a static constructor
/// to run when loading finishes: this queues one step later still). Cost: three Def lookups at start.
/// <para>Then it says which of the authors' classes our patches read are loaded but used by no Def (NF6): a sign another mod has
/// taken them over, as that framework did unseen on 7 Dec 2026, so our fixes there stand idle. One pass over the work givers and the
/// things' comps, once at start; a log line, no change.</para>
/// </summary>
[StaticConstructorOnStartup]
internal static class AuthorGivers
{
    /// <summary>Ours, then the author's WorkGiverDef it copies (read from each mod's Defs, 8 Dec 2026).</summary>
    static readonly (string Ours, string Authors)[] Pairs =
    {
        ("PhobosRearmRefuel_RearmHind", "Hind_RearmVehicle"),
        ("PhobosRearmRefuel_RearmMongoose", "Mongoose_RearmVehicle"),
        ("PhobosRearmRefuel_LoadFlaresTransportHelicopters", "Heli_LoadFlares"),
    };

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

    static readonly AccessTools.FieldRef<WorkGiverDef, WorkGiver> worker = AccessTools.FieldRefAccess<WorkGiverDef, WorkGiver>("workerInt");

    static AuthorGivers() => LongEventHandler.ExecuteWhenFinished(() => LongEventHandler.ExecuteWhenFinished(Follow));

    static void Follow()
    {
        foreach ((string ours, string authors) in Pairs)
        {
            WorkGiverDef? mine = DefDatabase<WorkGiverDef>.GetNamedSilentFail(ours);
            WorkGiverDef? theirs = DefDatabase<WorkGiverDef>.GetNamedSilentFail(authors);
            if (mine == null || theirs?.giverClass == null || mine.giverClass == theirs.giverClass) continue;
            Type old = mine.giverClass;
            mine.giverClass = theirs.giverClass;
            worker(mine) = null!;
            Logger.Info($"{mine.label}: follows {authors}, now {theirs.giverClass.FullName} (was {old.FullName}).");
        }
        ReportUnused();
    }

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
