using System;
using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// Joint research at the bench (Radio 0.160.0; docs/development/radio-data-links.md, DL60): the notes a town sent back are read in first, then the hours it asked for
/// on its own problem are worked. Both are the game's own Research work, above its ordinary research.
/// <para>Cost: with no joint project, one count read when a researcher looks for work.</para>
/// </summary>
public class WorkGiver_PhobosJointResearch : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.ResearchBench);
    public override bool Prioritized => true;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) =>
        JointResearch.Partners.Count == 0 || JointResearch.Notes(pawn.Map) == null && JointResearch.Problem(pawn.Map) == null;

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_ResearchBench bench || Next(bench) == null) return false;
        if (!pawn.CanReserve(t, 1, -1, null, forced) || t.def.hasInteractionCell && !pawn.CanReserveSittableOrSpot(t.InteractionCell, forced)) return false;
        return new HistoryEvent(HistoryEventDefOf.Researching, pawn.Named(HistoryEventArgsNames.Doer)).Notify_PawnAboutToDo_Job();
    }

    static (JobDef Job, JointPartner Partner)? Next(Building_ResearchBench bench)
    {
        if (JointResearch.Notes(bench.Map) is { } notes && JointResearch.CanRead(notes, bench)) return (JointResearchDefOf.PhobosRadio_ReadJointNotes, notes);
        bool powered = bench.GetComp<CompPowerTrader>() is null or { PowerOn: true };
        return powered && JointResearch.Problem(bench.Map) is { } problem ? (JointResearchDefOf.PhobosRadio_WorkOnTownsProblem, problem) : null;
    }

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_ResearchBench bench || Next(bench) is not { } next) return null;
        Job job = JobMaker.MakeJob(next.Job, t);
        // Which town's it is: the job carries the number it is kept under.
        job.count = next.Partner.id;
        return job;
    }

    public override float GetPriority(Pawn pawn, TargetInfo t) => t.Thing.GetStatValue(StatDefOf.ResearchSpeedFactor);
}

/// <summary>Work at a research bench that is not the project in hand: the same seat, look and practice as the game's own research.</summary>
public abstract class JobDriver_PhobosAtResearchBench : JobDriver
{
    protected Building_ResearchBench? Bench => job.GetTarget(TargetIndex.A).Thing as Building_ResearchBench;
    protected JointPartner? Partner => JointResearch.ById(job.count);

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        Bench is { } bench && pawn.Reserve(bench, job, 1, -1, null, errorOnFailed) && (!bench.def.hasInteractionCell || pawn.ReserveSittableOrSpot(bench.InteractionCell, job, errorOnFailed));

    public override string GetReport() =>
        job.def.reportString.Formatted((Partner?.researcher ?? "?").Named("RESEARCHER"), (Partner?.townName ?? "?").Named("TOWN")).Resolve();

    /// <summary>The step at the bench: <paramref name="work"/> each time, with its ticks.</summary>
    protected Toil AtBench(string name, Func<bool> fails, Action<int> work, Func<float> progress)
    {
        Toil toil = ToilMaker.MakeToil(name);
        toil.tickIntervalAction = delta =>
        {
            pawn.skills?.Learn(SkillDefOf.Intellectual, 0.1f * delta);
            pawn.GainComfortFromCellIfPossible(delta, chairsOnly: true);
            work(delta);
        };
        toil.FailOn(fails);
        toil.FailOnCannotTouch(TargetIndex.A, PathEndMode.InteractionCell);
        toil.WithEffect(EffecterDefOf.Research, TargetIndex.A);
        toil.WithProgressBar(TargetIndex.A, progress);
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        toil.activeSkill = () => SkillDefOf.Intellectual;
        return toil;
    }
}

/// <summary>Reading a town's notes in: half an hour at a bench that can research the project, and it gains their points.</summary>
public class JobDriver_PhobosReadJointNotes : JobDriver_PhobosAtResearchBench
{
    float done;

    static float Ticks => Math.Max(1f, JointResearch.Figures.readHours * GenDate.TicksPerHour);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
        yield return AtBench("PhobosRadio_ReadJointNotes", () => Partner is not { } partner || Bench is not { } bench || !JointResearch.CanRead(partner, bench), delta =>
        {
            done += delta;
            if (done < Ticks || Partner is not { } partner) return;
            JointResearch.ReadIn(partner, pawn);
            EndJobWith(JobCondition.Succeeded);
        }, () => done / Ticks);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref done, "PhobosRadio_NotesRead");
    }
}

/// <summary>The bench hours a town asked for, on its own problem. What is done is kept, so anyone may go on with it.</summary>
public class JobDriver_PhobosWorkOnTownsProblem : JobDriver_PhobosAtResearchBench
{
    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
        yield return AtBench("PhobosRadio_WorkOnTownsProblem", () => Partner is not { Owes: true } || Bench?.GetComp<CompPowerTrader>() is { PowerOn: false }, delta =>
        {
            if (Partner is not { } partner || JointResearch.WorkOnProblem(partner, pawn, Bench!, delta)) EndJobWith(JobCondition.Succeeded);
        }, () => Partner is { asked: > 0f } partner ? partner.askDone / partner.asked : 1f);
    }
}
