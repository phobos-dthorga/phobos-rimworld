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
    }
}
