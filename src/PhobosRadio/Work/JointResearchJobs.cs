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
    /// <summary>Where it sits: a research bench, or (Radio 0.427.0, the computers kit's "Read anywhere") a computer with a seat.</summary>
    protected Thing? Seat => job.GetTarget(TargetIndex.A).Thing;
    protected JointPartner? Partner => JointResearch.ById(job.count);

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        Seat is { } seat && pawn.Reserve(seat, job, 1, -1, null, errorOnFailed) && (!seat.def.hasInteractionCell || pawn.ReserveSittableOrSpot(seat.InteractionCell, job, errorOnFailed));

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

/// <summary>
/// The strips of the sky a telescope in orbit has sent down, worked out at a bench (Radio 0.185.0; docs/development/radio-hydrogen-line.md, HL18).
/// <para>Cost: with no strip at home, one count read when a researcher looks for work.</para>
/// </summary>
public class WorkGiver_PhobosChartSky : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.ResearchBench);
    public override bool Prioritized => true;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => SkySurvey.Waiting.Count == 0 || SkySurvey.Strip(pawn.Map) == null;

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_ResearchBench bench || bench.GetComp<CompPowerTrader>() is { PowerOn: false } || SkySurvey.Strip(bench.Map) == null) return false;
        if (!pawn.CanReserve(t, 1, -1, null, forced) || t.def.hasInteractionCell && !pawn.CanReserveSittableOrSpot(t.InteractionCell, forced)) return false;
        return new HistoryEvent(HistoryEventDefOf.Researching, pawn.Named(HistoryEventArgsNames.Doer)).Notify_PawnAboutToDo_Job();
    }

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (SkySurvey.Strip(pawn.Map) is not { } strip) return null;
        Job job = JobMaker.MakeJob(SkySurveyDefOf.PhobosRadio_ChartSky, t);
        // Which strip it is: the job carries the number it is kept under.
        job.count = strip.id;
        return job;
    }

    public override float GetPriority(Pawn pawn, TargetInfo t) => t.Thing.GetStatValue(StatDefOf.ResearchSpeedFactor);
}

/// <summary>Working one strip out: half an hour or so at a bench, sooner for a quick researcher at a good one.</summary>
public class JobDriver_PhobosChartSky : JobDriver_PhobosAtResearchBench
{
    float done;

    static float Ticks => Math.Max(1f, RadioRulesDef.Current.skyChartHours * GenDate.TicksPerHour);

    public override string GetReport() => job.def.reportString;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
        yield return AtBench("PhobosRadio_ChartSky", () => SkySurvey.ById(job.count) == null || Bench?.GetComp<CompPowerTrader>() is { PowerOn: false }, delta =>
        {
            done += delta * pawn.GetStatValue(StatDefOf.ResearchSpeed) * (Bench?.GetStatValue(StatDefOf.ResearchSpeedFactor) ?? 1f);
            if (done < Ticks || SkySurvey.ById(job.count) is not { } strip) return;
            SkySurvey.Chart(strip, pawn);
            EndJobWith(JobCondition.Succeeded);
        }, () => done / Ticks);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref done, "PhobosRadio_StripWorked");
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
        yield return AtBench("PhobosRadio_WorkOnTownsProblem", () => Partner is not { } owed || !JointResearch.AtBench(owed) || Bench?.GetComp<CompPowerTrader>() is { PowerOn: false }, delta =>
        {
            if (Partner is not { } partner || JointResearch.WorkOnProblem(partner, pawn, Bench!, delta)) EndJobWith(JobCondition.Succeeded);
        }, () => Partner?.ask?.Part ?? 1f);
    }
}

/// <summary>
/// The picture a town asked for (Radio 0.165.0; docs/development/radio-data-links.md, DL67): a researcher goes to the thing and takes it, also of an animal that wanders.
/// <para>Cost: with no joint research, one count read when a researcher looks for work; with some, each town's ask.</para>
/// </summary>
public class WorkGiver_PhobosJointPicture : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override bool ShouldSkip(Pawn pawn, bool forced = false) => JointResearch.Partners.Count == 0 || JointAsks.Picture(pawn.Map) == null;
    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => JointAsks.Subjects(pawn.Map);

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (JointAsks.Picture(pawn.Map, t) is not { } partner || t.IsForbidden(pawn) || !pawn.CanReach(t, PathEndMode.Touch, pawn.NormalMaxDanger())) return null;
        // Not reserved, as the thing itself may be in use; but one goes, not two.
        foreach (Pawn other in pawn.Map.mapPawns.FreeColonistsSpawned)
            if (other != pawn && other.CurJobDef == JointResearchDefOf.PhobosRadio_TakeJointPicture && other.CurJob.count == partner.id) return null;
        Job job = JobMaker.MakeJob(JointResearchDefOf.PhobosRadio_TakeJointPicture, t);
        job.count = partner.id;
        return job;
    }
}

/// <summary>Taking that picture: some minutes to find the light and stand still.</summary>
public class JobDriver_PhobosTakeJointPicture : JobDriver
{
    const int Ticks = 400;

    JointPartner? Partner => JointResearch.ById(job.count);

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    public override string GetReport() => job.def.reportString.Formatted((Partner?.researcher ?? "?").Named("RESEARCHER"), (Partner?.townName ?? "?").Named("TOWN"), (TargetThingA?.LabelShort ?? "?").Named("THING")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => JointAsks.Picture(pawn.Map, TargetThingA) == null);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil take = Toils_General.WaitWith(TargetIndex.A, Ticks, useProgressBar: true, maintainPosture: true, face: TargetIndex.A);
        yield return take;
        yield return Toils_General.Do(() =>
        {
            if (JointAsks.Picture(pawn.Map, TargetThingA) is not { } partner) return;
            JointThanks.Note(partner, pawn, JointDeed.Picture);
            JointAsks.Met(partner, pawn.LabelShort, pawn);
        });
    }
}
