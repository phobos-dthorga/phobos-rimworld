using System;
using System.Collections.Generic;
using Phobos.Radio.Physics;
using Phobos.Radio.Work;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Recon;

/// <summary>
/// Reading a recon picture by eye at a research bench (Radio 0.398.0; docs/development/recon-satellites.md, RS9): no computer, slow, and only the
/// plain things found. Research work, Intellectual its skill [A], above the game's own research and below the sky's strips.
/// <para>Cost: with no picture at home, one count read when a researcher looks for work.</para>
/// </summary>
public class WorkGiver_PhobosReadReconPicture : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.ResearchBench);
    public override bool Prioritized => true;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => ReconPictures.Waiting.Count == 0 || ReconPictures.Next(pawn.Map) == null;

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_ResearchBench || ReconPictures.Next(t.Map) == null) return false;
        if (!pawn.CanReserve(t, 1, -1, null, forced) || t.def.hasInteractionCell && !pawn.CanReserveSittableOrSpot(t.InteractionCell, forced)) return false;
        return new HistoryEvent(HistoryEventDefOf.Researching, pawn.Named(HistoryEventArgsNames.Doer)).Notify_PawnAboutToDo_Job();
    }

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (ReconPictures.Next(pawn.Map) is not { } picture) return null;
        Job job = JobMaker.MakeJob(ReconDefOf.PhobosRadio_ReadReconPicture, t);
        // Which picture it is, and whether its quick look: the job carries the number it is kept under.
        job.count = ReconPictures.JobKey(picture);
        return job;
    }

    public override float GetPriority(Pawn pawn, TargetInfo t) => t.Thing.GetStatValue(StatDefOf.ResearchSpeedFactor);
}

/// <summary>Reading one picture: a quarter of an hour for a quick look, an hour for a wide look, two for a close one, half as long again for radar, a
/// quarter of an hour for a signals log (<see cref="ReconRule.ReadHours(ReconSense, ReconLook, bool)"/>), sooner for a quick researcher.</summary>
public class JobDriver_PhobosReadReconPicture : JobDriver_PhobosAtResearchBench
{
    float done;

    ReconPicture? Picture => ReconPictures.ByKey(job.count);

    float Ticks => Picture is { } picture ? Math.Max(1f, (float)ReconRule.ReadHours(picture.sense, picture.look, picture.quick) * GenDate.TicksPerHour) : 1f;

    /// <summary>What it is reading, by what took it (Radio 0.402.0): a picture, a heat or radar picture, or a signals log.</summary>
    public override string GetReport() => Picture is { } picture
        ? ("PhobosRadioRecon_Reading" + picture.sense).Translate(picture.place.Named("PLACE")).Resolve()
        : job.def.reportString.Formatted("?".Named("PLACE")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
        yield return AtBench("PhobosRadio_ReadReconPicture", () => Picture == null, delta =>
        {
            done += delta * pawn.GetStatValue(StatDefOf.ResearchSpeed) * (Bench?.GetStatValue(StatDefOf.ResearchSpeedFactor) ?? 1f);
            if (done < Ticks || Picture is not { } picture) return;
            ReconPictures.Read(picture, pawn);
            EndJobWith(JobCondition.Succeeded);
        }, () => done / Ticks);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref done, "PhobosRadio_ReconPictureRead");
    }
}
