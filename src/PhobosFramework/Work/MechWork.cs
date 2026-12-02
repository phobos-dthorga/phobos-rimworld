using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Work;

/// <summary>
/// On a WorkGiverDef whose class is <see cref="WorkGiver_PhobosMechWork"/>: the work it passes on to mechanoids (Framework 0.406.0).
/// </summary>
public class PhobosMechWork : DefModExtension
{
    /// <summary>The WorkGiverDef whose work this is: what needs doing, who may, and the job all come from it.</summary>
    public WorkGiverDef sameAs = null!;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (sameAs == null) yield return "PhobosMechWork names no sameAs work giver";
        else if (!typeof(WorkGiver_Scanner).IsAssignableFrom(sameAs.giverClass) || typeof(WorkGiver_PhobosMechWork).IsAssignableFrom(sameAs.giverClass))
            yield return "PhobosMechWork's sameAs (" + sameAs.defName + ") must be work that looks for things or places, and not itself passed on";
    }
}

/// <summary>
/// Lets mechanoids of one work type do a job that belongs to another, and nobody else (Framework 0.406.0; the owner's report of 3 Dec 2026
/// that no mechanoid used Rimefeller's autoclaves, whose loading is Hauling, which crafting mechanoids do not do). A mechanoid's work types
/// are fixed, so the job is offered a second time under theirs: a WorkGiverDef with this class, its own workType and priority, and a
/// <see cref="PhobosMechWork"/> naming the original. Every question goes to the original work giver, so the two can never disagree, and
/// reservations keep two workers off one thing. Colonists are skipped here and keep the original work, under its own work type.
/// </summary>
public class WorkGiver_PhobosMechWork : WorkGiver_Scanner
{
    WorkGiver_Scanner? original;

    WorkGiver_Scanner Original => original ??= (WorkGiver_Scanner)def.GetModExtension<PhobosMechWork>().sameAs.Worker;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !pawn.IsColonyMech || Original.ShouldSkip(pawn, forced);

    public override ThingRequest PotentialWorkThingRequest => Original.PotentialWorkThingRequest;

    public override int MaxRegionsToScanBeforeGlobalSearch => Original.MaxRegionsToScanBeforeGlobalSearch;

    public override bool Prioritized => Original.Prioritized;

    public override bool AllowUnreachable => Original.AllowUnreachable;

    public override PathEndMode PathEndMode => Original.PathEndMode;

    public override IEnumerable<IntVec3> PotentialWorkCellsGlobal(Pawn pawn) => Original.PotentialWorkCellsGlobal(pawn);

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => Original.PotentialWorkThingsGlobal(pawn);

    public override Danger MaxPathDanger(Pawn pawn) => Original.MaxPathDanger(pawn);

    public override float GetPriority(Pawn pawn, TargetInfo t) => Original.GetPriority(pawn, t);

    public override string PostProcessedGerund(Job job) => Original.PostProcessedGerund(job);

    public override string JobInfo(Pawn pawn, Job job) => Original.JobInfo(pawn, job);

    public override ReservationLayerDef GetReservationLayer(Pawn pawn, LocalTargetInfo target) => Original.GetReservationLayer(pawn, target);

    public override Job? NonScanJob(Pawn pawn) => Noted(Original.NonScanJob(pawn), pawn);

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) => Original.HasJobOnThing(pawn, t, forced);

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false) => Noted(Original.JobOnThing(pawn, t, forced), pawn);

    public override bool HasJobOnCell(Pawn pawn, IntVec3 c, bool forced = false) => Original.HasJobOnCell(pawn, c, forced);

    public override Job? JobOnCell(Pawn pawn, IntVec3 cell, bool forced = false) => Noted(Original.JobOnCell(pawn, cell, forced), pawn);

    Job? Noted(Job? job, Pawn pawn)
    {
        if (job != null && Seen.Wants("framework.mech-work", pawn, def.defName)) Seen.Note("framework.mech-work", pawn, def.label, def.defName);
        return job;
    }
}
