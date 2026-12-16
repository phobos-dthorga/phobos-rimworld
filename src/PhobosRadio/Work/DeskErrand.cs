using Phobos.Framework.Interface;
using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A colonist called to a radio desk for a feature's step (Radio 0.346.0, MD18 slice A; <see cref="RadioDeskCall"/>): they walk to a seat,
/// sit, and the step runs once. Never seated (interrupted, the desk gone), a message says so and nothing was done.
/// </summary>
public class JobDriver_PhobosDeskErrand : JobDriver_PhobosAtDesk
{
    DeskErrand? errand;
    bool done;

    /// <summary>The errand while it is still to be done, the colonist on the way or sitting down; null once done (E9).</summary>
    internal DeskErrand? Waiting => done ? null : errand ?? RadioDeskCall.Peek(job);

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        errand ??= RadioDeskCall.Take(job);
        return base.TryMakePreToilReservations(errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        errand ??= RadioDeskCall.Take(job);
        this.FailOn(() => !NetworkDesks.Works(Desk));
        AddFinishAction(_ =>
        {
            if (!done && errand != null) Messages.Message(errand.Interrupted(pawn), new LookTargets(pawn), MessageTypeDefOf.RejectInput, historical: false);
        });
        yield return GoToDesk();
        Toil sit = Seated("PhobosRadio_DeskErrand", () =>
        {
            done = true;
            if (errand?.Run(pawn, Desk) is { } why) Messages.Message(why, new LookTargets(pawn), MessageTypeDefOf.RejectInput, historical: false);
        });
        sit.defaultCompleteMode = ToilCompleteMode.Delay;
        sit.defaultDuration = FactionCallOnTheGo.OnTheLineTicks;
        sit.WithDelayBar();
        yield return sit;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref errand, "PhobosRadio_Errand");
        Scribe_Values.Look(ref done, "PhobosRadio_ErrandDone");
    }
}
