using System;
using System.Collections.Generic;
using Phobos.Framework.Computing;
using Phobos.Framework.Machines;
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

/// <summary>
/// Reading a recon picture at a computer (Radio 0.427.0; the computers kit's CK15, the owner's card of 13 Dec 2026: "Read anywhere"): a desktop on the
/// network of its home's store reads a picture on the store as a research bench reads any, by eye, at the reader's own speed. A picture still at the
/// station (no store, or none room) is read at a bench as before.
/// <para>Cost: with no store at the home, or no picture on it, one look at the home's store when a researcher looks for work.</para>
/// </summary>
public class WorkGiver_PhobosReadReconAtComputer : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);
    public override bool Prioritized => true;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) =>
        ReconPictures.Waiting.Count == 0 || pawn.Map.GetComponent<MapComponent_PhobosDataStore>() is not { Works: true } || ReconPictures.Next(pawn.Map, onStoreOnly: true) == null;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        if (pawn.Map.GetComponent<MapComponent_PhobosDataStore>() is not { } store) yield break;
        foreach (CompPhobosDataPort port in pawn.Map.GetComponent<MapComponent_PhobosDataNet>().Ports)
            if (port.Props.kind == DataDeviceKind.Machine && port.parent.def.hasInteractionCell && store.Reaches(port.parent)) yield return port.parent;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (!ReconJobs.ComputerWorks(t) || ReconPictures.Next(t.Map, onStoreOnly: true) == null) return false;
        if (!pawn.CanReserve(t, 1, -1, null, forced) || !pawn.CanReserveSittableOrSpot(t.InteractionCell, forced)) return false;
        return new HistoryEvent(HistoryEventDefOf.Researching, pawn.Named(HistoryEventArgsNames.Doer)).Notify_PawnAboutToDo_Job();
    }

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (ReconPictures.Next(pawn.Map, onStoreOnly: true) is not { } picture) return null;
        Job job = JobMaker.MakeJob(ReconDefOf.PhobosRadio_ReadReconPicture, t);
        job.count = ReconPictures.JobKey(picture);
        return job;
    }
}

/// <summary>What reading at a computer needs (Radio 0.427.0).</summary>
public static class ReconJobs
{
    /// <summary>A computer that runs, and reaches its home's store.</summary>
    public static bool ComputerWorks(Thing computer) =>
        computer.TryGetComp<CompPhobosMachine>() is { Running: true, Shed: false } && computer.Map?.GetComponent<MapComponent_PhobosDataStore>() is { } store && store.Reaches(computer);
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
        // Radio 0.427.0: at a computer, the picture must stay on the store and the computer reach it.
        yield return AtBench("PhobosRadio_ReadReconPicture", () => Picture is not { } open || Bench == null && (!ReconJobs.ComputerWorks(Seat!) || !DataFiles.OnStore(Seat!.Map, open)), delta =>
        {
            done += delta * pawn.GetStatValue(StatDefOf.ResearchSpeed) * (Bench?.GetStatValue(StatDefOf.ResearchSpeedFactor) ?? 1f);
            if (done < Ticks || Picture is not { } picture) return;
            ReconPictures.Read(picture, pawn);
            if (Bench == null && Seen.Wants("radio.recon-read-computer", pawn)) Seen.Note("radio.recon-read-computer", pawn, picture.place + " at " + Seat?.LabelShort);
            EndJobWith(JobCondition.Succeeded);
        }, () => done / Ticks);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref done, "PhobosRadio_ReconPictureRead");
    }
}
