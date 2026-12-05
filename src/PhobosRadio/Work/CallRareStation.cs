using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A colonist sits at an HF station calling a rare station (Radio 0.230.0; docs/development/radio-menus-clear.md, MC1, the owner's card of
/// 5 Dec 2026): a try at once and then each half hour (<see cref="RareStations.Try"/>), up to four hours or until it goes off the air, ending
/// once it answers. With no answer, the colonist says when a band should open.
/// </summary>
public class JobDriver_PhobosCallRareStation : JobDriver_PhobosAtDesk
{
    private int nextTry;
    private bool through;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !RadioFlare.Works(job.targetA.Thing) || RareStations.OnAir == null);
        yield return GoToDesk();
        Toil call = Seated("PhobosRadio_CallRareStation", () => nextTry = Find.TickManager.TicksGame, delta =>
        {
            if (Find.TickManager.TicksGame < nextTry) return;
            nextTry = Find.TickManager.TicksGame + RareStations.TryTicks;
            if (job.targetA.Thing.TryGetComp<CompRadio>() is { } station && RareStations.Try(station, pawn, "Desk"))
            {
                through = true;
                EndJobWith(JobCondition.Succeeded);
            }
        });
        call.defaultCompleteMode = ToilCompleteMode.Delay;
        call.defaultDuration = System.Math.Max(RareStations.TryTicks, System.Math.Min(RareStations.SittingTicks, RareStations.OnAir?.TicksLeft ?? 0));
        call.WithProgressBarToilDelay(TargetIndex.A);
        call.AddFinishAction(() =>
        {
            RadioOnAir.Release(pawn);
            if (!through) RareStations.NoLuck(pawn);
        });
        yield return call;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref nextTry, "PhobosRadio_RareNextTry");
        Scribe_Values.Look(ref through, "PhobosRadio_RareThrough");
    }
}

/// <summary>The HF station's right-click option for a selected colonist (Radio 0.230.0): call the rare station, or why not. Presentation only.</summary>
public static class CallRareStationMenu
{
    public static IEnumerable<FloatMenuOption> For(CompRadio station, Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || station.parent.Map != pawn.Map || RareStations.OnAir is not { } rare) yield break;
        string label = RareStations.MenuLabel(rare);
        string? refused = RadioRoutes.AtDesk(pawn, station.parent, RadioCallNeeds.Rare);
        if (refused != null)
        {
            yield return new FloatMenuOption(label + ": " + refused, null);
            yield break;
        }
        Thing desk = station.parent;
        yield return new FloatMenuOption(label, () =>
        {
            if (RareStations.CallJob is { } def) pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(def, desk), JobTag.Misc);
        });
    }
}
