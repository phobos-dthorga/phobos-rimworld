using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.AircraftRearmPatches;

/// <summary>Names the author's WorkGiverDef a <see cref="WorkGiver_FollowsAuthor"/> gives the work of.</summary>
public class FollowsAuthorExtension : DefModExtension
{
    /// <summary>The author's WorkGiverDef, by defName: another mod's, so it may be missing.</summary>
    public string giver = "";

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (giver.NullOrEmpty()) yield return "a followed work giver needs the author's WorkGiverDef in giver";
    }
}

/// <summary>
/// Gives an author's work under a work type of ours: every question goes to the author's own Def's worker (Patches 0.66.0;
/// docs/development/rearm-and-refuel-work.md). Until then our copies carried the author's class under a Def of our own, and Supplemental
/// Framework for VTOL Vehicle's classes give no work under any Def but its own (its TakenOverCopy, read 22 Dec 2026 in its build of that
/// day), so our Rearm and refuel copies for the Hind, the Mongoose and the transport helicopters' flares handed out nothing while it had
/// taken them over. Asking his Def is right whichever class it carries by then, and when his guard changes.
/// <para>Cost: one more call for each question; the Def is looked up once.</para>
/// </summary>
public class WorkGiver_FollowsAuthor : WorkGiver_Scanner
{
    bool looked;
    WorkGiver_Scanner? author;

    WorkGiver_Scanner? Author
    {
        get
        {
            if (looked) return author;
            looked = true;
            string? name = def.GetModExtension<FollowsAuthorExtension>()?.giver;
            return author = name.NullOrEmpty() ? null : DefDatabase<WorkGiverDef>.GetNamedSilentFail(name)?.Worker as WorkGiver_Scanner;
        }
    }

    public override ThingRequest PotentialWorkThingRequest => Author?.PotentialWorkThingRequest ?? base.PotentialWorkThingRequest;
    public override int MaxRegionsToScanBeforeGlobalSearch => Author?.MaxRegionsToScanBeforeGlobalSearch ?? base.MaxRegionsToScanBeforeGlobalSearch;
    public override bool Prioritized => Author?.Prioritized ?? base.Prioritized;
    public override bool AllowUnreachable => Author?.AllowUnreachable ?? base.AllowUnreachable;
    public override PathEndMode PathEndMode => Author?.PathEndMode ?? base.PathEndMode;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => Author?.ShouldSkip(pawn, forced) ?? true;
    public override Job? NonScanJob(Pawn pawn) => Author?.NonScanJob(pawn);
    public override Danger MaxPathDanger(Pawn pawn) => Author?.MaxPathDanger(pawn) ?? base.MaxPathDanger(pawn);
    public override float GetPriority(Pawn pawn, TargetInfo t) => Author?.GetPriority(pawn, t) ?? 0f;

    public override IEnumerable<IntVec3> PotentialWorkCellsGlobal(Pawn pawn) => Author?.PotentialWorkCellsGlobal(pawn) ?? Enumerable.Empty<IntVec3>();
    public override IEnumerable<Thing>? PotentialWorkThingsGlobal(Pawn pawn) => Author?.PotentialWorkThingsGlobal(pawn);

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) => Author?.HasJobOnThing(pawn, t, forced) ?? false;
    public override bool HasJobOnCell(Pawn pawn, IntVec3 c, bool forced = false) => Author?.HasJobOnCell(pawn, c, forced) ?? false;
    public override Job? JobOnCell(Pawn pawn, IntVec3 cell, bool forced = false) => Author?.JobOnCell(pawn, cell, forced);

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        Job? job = Author?.JobOnThing(pawn, t, forced);
        if (job != null && Seen.Wants("patches.rearm-follows", t, def.defName)) Seen.Note("patches.rearm-follows", t, pawn.LabelShort + ": " + job.def.defName, def.defName);
        return job;
    }

    public override string JobInfo(Pawn pawn, Job job) => Author?.JobInfo(pawn, job) ?? base.JobInfo(pawn, job);
    public override string PostProcessedGerund(Job job) => Author?.PostProcessedGerund(job) ?? base.PostProcessedGerund(job);
    public override ReservationLayerDef? GetReservationLayer(Pawn pawn, LocalTargetInfo target) => Author?.GetReservationLayer(pawn, target);
}
