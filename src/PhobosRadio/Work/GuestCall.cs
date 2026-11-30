using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A guest of the colony calls home from a station's desk (Radio 0.123.0; docs/development/radio-life-on-the-air.md, RN31): to the desk
/// (target A), then the job's count in ticks on the radio, taking a channel there as every call at a desk does. Done in full, their faction
/// thinks a little better of the colony and the guest is glad of it.
/// </summary>
public class JobDriver_PhobosGuestCall : JobDriver, IRadioDeskCall
{
    private int talked;
    private bool talking;
    private IntVec3 seat = IntVec3.Invalid;

    public Thing? CallingFrom => talking && job.targetA.HasThing ? job.targetA.Thing : null;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => RadioSeats.Claim(pawn, job, job.targetA.Thing, ref seat, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => !RadioFlare.Works(job.targetA.Thing));
        yield return RadioSeats.GoTo(job.targetA.Thing, () => seat);
        Toil talk = ToilMaker.MakeToil("PhobosRadio_GuestCall");
        talk.initAction = () =>
        {
            talking = true;
            RadioSeats.NoteSeated(pawn, job.targetA.Thing);
        };
        talk.tickIntervalAction = delta =>
        {
            if (RadioSeats.HungUpBusy(this, pawn, job.targetA.Thing, delta)) return;
            RadioSeats.AtDesk(pawn, job.targetA.Thing, delta);
            talked += delta;
        };
        talk.handlingFacing = true;
        talk.defaultCompleteMode = ToilCompleteMode.Delay;
        talk.defaultDuration = System.Math.Max(60, job.count);
        talk.socialMode = RandomSocialMode.Off;
        talk.AddFinishAction(() =>
        {
            if (!talking) return;
            talking = false;
            RadioGuests.GuestCallEnded(pawn, done: talked >= System.Math.Max(60, job.count) - 1);
        });
        yield return talk;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref talked, "PhobosRadio_Talked");
        Scribe_Values.Look(ref talking, "PhobosRadio_Talking");
        Scribe_Values.Look(ref seat, "PhobosRadio_Seat", IntVec3.Invalid);
    }
}
