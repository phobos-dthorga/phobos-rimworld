using System;
using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// Working out a telescope's tapes at a research bench (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT1). The game's own Research work, above its ordinary research.
/// <para>Cost: with no tape waiting, one count read when a researcher looks for work.</para>
/// </summary>
public class WorkGiver_PhobosReadTape : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.ResearchBench);
    public override bool Prioritized => true;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => Telescopes.Waiting.Count == 0 || Telescopes.Tape(pawn.Map) == null;

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_ResearchBench bench || bench.GetComp<CompPowerTrader>() is { PowerOn: false } || Telescopes.Tape(bench.Map) == null) return false;
        if (!pawn.CanReserve(t, 1, -1, null, forced) || t.def.hasInteractionCell && !pawn.CanReserveSittableOrSpot(t.InteractionCell, forced)) return false;
        return new HistoryEvent(HistoryEventDefOf.Researching, pawn.Named(HistoryEventArgsNames.Doer)).Notify_PawnAboutToDo_Job();
    }

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (Telescopes.Tape(pawn.Map) is not { } tape) return null;
        Job job = JobMaker.MakeJob(TelescopeDefOf.PhobosRadio_ReadTape, t);
        // Which tape it is: the job carries the number it is kept under.
        job.count = tape.id;
        return job;
    }

    public override float GetPriority(Pawn pawn, TargetInfo t) => t.Thing.GetStatValue(StatDefOf.ResearchSpeedFactor);
}

/// <summary>Working one tape out: half an hour or so at a bench, sooner for a quick researcher at a good one.</summary>
public class JobDriver_PhobosReadTape : JobDriver_PhobosAtResearchBench
{
    float done;

    static float Ticks => Math.Max(1f, TelescopeRulesDef.Current.readHours * GenDate.TicksPerHour);

    public override string GetReport() => Telescopes.ById(job.count) is { } tape
        ? "PhobosRadioTelescope_Reading".Translate(TelescopeSky.JobText(tape.Job).Named("WHAT")).Resolve() : job.def.reportString;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
        yield return AtBench("PhobosRadio_ReadTape", () => Telescopes.ById(job.count) == null || Bench?.GetComp<CompPowerTrader>() is { PowerOn: false }, delta =>
        {
            done += delta * pawn.GetStatValue(StatDefOf.ResearchSpeed) * pawn.GetStatValue(TelescopeDefOf.PhobosRadio_TapeSpeed) * (Bench?.GetStatValue(StatDefOf.ResearchSpeedFactor) ?? 1f);
            if (done < Ticks || Telescopes.ById(job.count) is not { } tape) return;
            Telescopes.Done(tape, pawn);
            EndJobWith(JobCondition.Succeeded);
        }, () => Mathf.Clamp01(done / Ticks));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref done, "PhobosRadio_TapeWorked");
    }
}
