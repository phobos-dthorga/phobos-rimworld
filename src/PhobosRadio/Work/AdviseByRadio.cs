using System.Collections.Generic;
using Phobos.Radio.Services;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A colonist talking another through their work by radio (Radio 0.23.0; docs/development/radio-advice-and-relays.md) at a radio station's
/// desk they walk to first; on a hand-held it is a call on the go since Radio 0.135.0 (<see cref="Services.AdviceOnTheGo"/>). Target A is the person talked through (who may be away in a convoy); target
/// B the desk, when there is one. A call for a job on a map lasts until <see cref="RadioAdvice"/> ends it; a booked call (help given on the
/// road or in trade talks, which have no job of their own) lasts the Def's booked time, carried on the job's count.
/// </summary>
public class JobDriver_AdviseByRadio : JobDriver, IRadioDeskCall
{
    private bool talking;
    private IntVec3 seat = IntVec3.Invalid;

    /// <summary>Radio 0.51.0: talking at a desk takes a channel there.</summary>
    public Thing? CallingFrom => talking && job.targetB.HasThing ? job.targetB.Thing : null;

    /// <summary>Whether they are at the radio and talking, not still walking to the desk.</summary>
    public bool Talking => talking;

    public bool Booked => job.def == RadioAdviceDefOf.PhobosRadio_AdviseByRadioBooked;

    public Pawn? Carer => job.targetA.Thing as Pawn;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => !job.targetB.HasThing || RadioSeats.Claim(pawn, job, job.targetB.Thing, ref seat, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        // Saved on a hand-held before Radio 0.135.0: advice's calls are never saved, so there is nothing to go on with.
        if (!job.targetB.HasThing) yield break;
        this.FailOnDespawnedOrNull(TargetIndex.B);
        yield return RadioSeats.GoTo(job.targetB.Thing, () => seat);
        var talk = ToilMaker.MakeToil("PhobosRadio_AdviseByRadio");
        talk.initAction = () =>
        {
            talking = true;
            RadioSeats.NoteSeated(pawn, job.targetB.Thing);
            if (!Booked && Carer != null) RadioAdvice.Arrived(pawn, Carer);
        };
        talk.handlingFacing = true;
        talk.tickIntervalAction = delta =>
        {
            if (RadioSeats.HungUpBusy(this, pawn, job.targetB.Thing, delta)) return;
            RadioSeats.AtDesk(pawn, job.targetB.Thing, delta);
        };
        if (Booked)
        {
            talk.defaultCompleteMode = ToilCompleteMode.Delay;
            talk.defaultDuration = System.Math.Max(60, job.count);
        }
        else talk.defaultCompleteMode = ToilCompleteMode.Never;
        talk.AddFinishAction(() =>
        {
            talking = false;
            if (!Booked) RadioAdvice.Stopped(pawn);
        });
        yield return talk;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref talking, "PhobosRadio_Talking");
        Scribe_Values.Look(ref seat, "PhobosRadio_Seat", IntVec3.Invalid);
    }
}
