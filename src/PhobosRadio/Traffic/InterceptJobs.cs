using System.Collections.Generic;
using Phobos.Framework.Computing;
using Phobos.Framework.Machines;
using Phobos.Radio.Services;
using Phobos.Radio.Work;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Traffic;

/// <summary>
/// Reading a log of overheard calls at a research bench (Radio 0.609.0; docs/development/signals-intelligence-files.md; the owner's card si-desk-clear: a call in clear that nobody listened to is
/// read "by a short job"). A finished day's log with something in clear nobody heard, the oldest first; research work, below the satellites' pictures.
/// <para>Cost: with no logs at the home, one count read when a researcher looks for work.</para>
/// </summary>
public class WorkGiver_PhobosReadIntercept : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.ResearchBench);
    public override bool Prioritized => true;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => Intercepts.Next(pawn.Map) == null;

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_ResearchBench || Intercepts.Next(t.Map) == null) return false;
        return pawn.CanReserve(t, 1, -1, null, forced) && (!t.def.hasInteractionCell || pawn.CanReserveSittableOrSpot(t.InteractionCell, forced));
    }

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false) => Make(Intercepts.Next(pawn.Map), t);

    internal static Job? Make(PhobosIntercept? log, Thing seat)
    {
        if (log == null) return null;
        Job job = JobMaker.MakeJob(InterceptDefOf.PhobosRadio_ReadIntercept, seat);
        // Which log it is: the number it is kept under.
        job.count = log.id;
        return job;
    }

    public override float GetPriority(Pawn pawn, TargetInfo t) => t.Thing.GetStatValue(StatDefOf.ResearchSpeedFactor);
}

/// <summary>The same at a desktop on the network of the home's store, for a log on the store: as a satellite's picture is read there.</summary>
public class WorkGiver_PhobosReadInterceptAtComputer : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);
    public override bool Prioritized => true;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) =>
        GameComponent_PhobosIntercepts.Current is not { Logs.Count: > 0 } || pawn.Map.GetComponent<MapComponent_PhobosDataStore>() is not { Works: true } || Intercepts.Next(pawn.Map, onStoreOnly: true) == null;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => StoreComputers.Reaching(pawn.Map);

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) => StoreComputers.Works(t) && Intercepts.Next(t.Map, onStoreOnly: true) != null
        && pawn.CanReserve(t, 1, -1, null, forced) && pawn.CanReserveSittableOrSpot(t.InteractionCell, forced);

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false) => WorkGiver_PhobosReadIntercept.Make(Intercepts.Next(pawn.Map, onStoreOnly: true), t);
}

/// <summary>Reading one log: a quarter of an hour and two minutes a call, sooner for a quick researcher.</summary>
public class JobDriver_PhobosReadIntercept : JobDriver_PhobosAtResearchBench
{
    float done;

    PhobosIntercept? Open => Intercepts.ById(job.count);

    float Ticks => Open is { } log ? System.Math.Max(1f, Intercepts.ReadTicks(log)) : 1f;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
        yield return AtBench("PhobosRadio_ReadIntercept", () => Open is not { Waits: true } log || Bench == null && (!StoreComputers.Works(Seat!) || !DataFiles.OnStore(Seat!.Map, log)), delta =>
        {
            done += delta * pawn.GetStatValue(StatDefOf.ResearchSpeed) * (Bench?.GetStatValue(StatDefOf.ResearchSpeedFactor) ?? 1f);
            if (done < Ticks || Open is not { } log) return;
            Intercepts.Read(log, pawn);
            EndJobWith(JobCondition.Succeeded);
        }, () => done / Ticks);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref done, "PhobosRadio_InterceptRead");
    }
}
