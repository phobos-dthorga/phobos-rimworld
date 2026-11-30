using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A colonist sits at an HF station working a radio contest (Radio 0.119.0; docs/development/radio-contests-and-expeditions.md): up to four
/// hours, a half hour's contacts at a time (<see cref="RadioContests.Try"/>); a lift in mood for any contacts made.
/// </summary>
public class JobDriver_PhobosWorkContest : JobDriver
{
    private IntVec3 seat = IntVec3.Invalid;
    private int nextTry;
    private int made;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => RadioSeats.Claim(pawn, job, job.targetA.Thing, ref seat, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => !RadioFlare.Works(job.targetA.Thing) || !RadioContests.Running);
        yield return RadioSeats.GoTo(job.targetA.Thing, () => seat);
        Toil work = ToilMaker.MakeToil("PhobosRadio_WorkContest");
        work.initAction = () =>
        {
            RadioSeats.NoteSeated(pawn, job.targetA.Thing);
            nextTry = Find.TickManager.TicksGame + RadioContests.TryTicks;
        };
        work.tickIntervalAction = delta =>
        {
            RadioSeats.AtDesk(pawn, job.targetA.Thing, delta);
            if (Find.TickManager.TicksGame < nextTry) return;
            nextTry = Find.TickManager.TicksGame + RadioContests.TryTicks;
            if (job.targetA.Thing.TryGetComp<CompRadio>() is { } station) made += RadioContests.Try(station, pawn);
        };
        work.handlingFacing = true;
        work.defaultCompleteMode = ToilCompleteMode.Delay;
        work.defaultDuration = RadioContests.SittingTicks;
        work.AddFinishAction(() =>
        {
            if (RadioContests.Current is not { } run) return;
            Messages.Message("PhobosRadioContest_Sitting".Translate(pawn.LabelShort.Named("PAWN"), made.Named("MADE"), run.Contacts.Named("TOTAL"),
                run.Areas.Count.Named("AREAS"), run.Score.Named("SCORE")).Resolve(), new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, historical: false);
            if (made > 0 && DefDatabase<ThoughtDef>.GetNamedSilentFail("PhobosRadio_WorkedContest") is { } thought)
                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(thought);
        });
        yield return work;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref seat, "PhobosRadio_Seat", IntVec3.Invalid);
        Scribe_Values.Look(ref nextTry, "PhobosRadio_ContestNextTry");
        Scribe_Values.Look(ref made, "PhobosRadio_ContestMade");
    }
}

/// <summary>The HF station's right-click option for a selected colonist (Radio 0.119.0): work the contest, or why not. Presentation only.</summary>
public static class WorkContestMenu
{
    public static IEnumerable<FloatMenuOption> For(CompRadio station, Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || station.parent.Map != pawn.Map || RadioContests.Current is not { } run) yield break;
        string label = "PhobosRadioContest_Menu".Translate(run.Label.Named("CONTEST")).Resolve();
        string? refused = RadioContests.Refusal(station)
            ?? (!RadioFlare.Works(station.parent) ? "CannotUseNoPower".Translate().Resolve() : null)
            ?? (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Talking) ? "PhobosRadioCall_CannotTalk".Translate(pawn.LabelShort.Named("PAWN")).Resolve() : null)
            ?? (!RadioSeats.CanSit(pawn, station.parent) ? "PhobosRadioCall_NoSeat".Translate().Resolve() : null);
        if (refused != null)
        {
            yield return new FloatMenuOption(label + ": " + refused, null);
            yield break;
        }
        Thing desk = station.parent;
        yield return new FloatMenuOption(label, () =>
        {
            if (DefDatabase<JobDef>.GetNamedSilentFail("PhobosRadio_WorkContest") is { } def)
                pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(def, desk), JobTag.Misc);
        });
    }
}
