using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A colonist sits at an HF station calling a DX expedition through its pile-up (Radio 0.117.0; docs/development/radio-contests-and-
/// expeditions.md): up to four hours, a try each half hour (<see cref="RadioExpeditions.Try"/>), ending once through.
/// </summary>
public class JobDriver_PhobosWorkExpedition : JobDriver
{
    private IntVec3 seat = IntVec3.Invalid;
    private int nextTry;
    private bool through;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => RadioSeats.Claim(pawn, job, job.targetA.Thing, ref seat, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => !RadioFlare.Works(job.targetA.Thing) || RadioExpeditions.Current is not { OnAir: true });
        yield return RadioSeats.GoTo(job.targetA.Thing, () => seat);
        Toil call = ToilMaker.MakeToil("PhobosRadio_WorkExpedition");
        call.initAction = () =>
        {
            RadioSeats.NoteSeated(pawn, job.targetA.Thing);
            nextTry = Find.TickManager.TicksGame + RadioExpeditions.TryTicks;
        };
        call.tickIntervalAction = delta =>
        {
            RadioSeats.AtDesk(pawn, job.targetA.Thing, delta);
            if (Find.TickManager.TicksGame < nextTry) return;
            nextTry = Find.TickManager.TicksGame + RadioExpeditions.TryTicks;
            if (job.targetA.Thing.TryGetComp<CompRadio>() is { } station && RadioExpeditions.Try(station, pawn))
            {
                through = true;
                EndJobWith(JobCondition.Succeeded);
            }
        };
        call.handlingFacing = true;
        call.defaultCompleteMode = ToilCompleteMode.Delay;
        call.defaultDuration = RadioExpeditions.SittingTicks;
        call.AddFinishAction(() =>
        {
            if (!through) RadioExpeditions.NoLuck(pawn);
        });
        yield return call;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref seat, "PhobosRadio_Seat", IntVec3.Invalid);
        Scribe_Values.Look(ref nextTry, "PhobosRadio_DxNextTry");
        Scribe_Values.Look(ref through, "PhobosRadio_DxThrough");
    }
}

/// <summary>The HF station's right-click option for a selected colonist (Radio 0.117.0): call the expedition, or why not. Presentation only.</summary>
public static class WorkExpeditionMenu
{
    public static IEnumerable<FloatMenuOption> For(CompRadio station, Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || station.parent.Map != pawn.Map || RadioExpeditions.Current is not { } dx) yield break;
        string label = "PhobosRadioDx_Menu".Translate(dx.Call.Named("CALL"), dx.Place.Named("PLACE")).Resolve();
        // Radio 0.135.0: the route's answer, the same a hand-held gets.
        string? refused = RadioRoutes.AtDesk(pawn, station.parent, RadioCallNeeds.Expedition);
        if (refused != null)
        {
            yield return new FloatMenuOption(label + ": " + refused, null);
            yield break;
        }
        Thing desk = station.parent;
        yield return new FloatMenuOption(label, () =>
        {
            if (DefDatabase<JobDef>.GetNamedSilentFail("PhobosRadio_WorkExpedition") is { } def)
                pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(def, desk), JobTag.Misc);
        });
    }
}
