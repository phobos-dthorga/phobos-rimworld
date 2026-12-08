using Phobos.Framework.Interface;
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
public class JobDriver_PhobosGuestCall : JobDriver_PhobosAtDesk, IRadioDeskCall
{
    private int talked;
    private bool talking;

    public Thing? CallingFrom => talking && job.targetA.HasThing ? job.targetA.Thing : null;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !RadioFlare.Works(job.targetA.Thing));
        yield return GoToDesk();
        Toil talk = Seated("PhobosRadio_GuestCall", () => talking = true, delta => talked += delta, hangsUpBusy: true);
        talk.defaultCompleteMode = ToilCompleteMode.Delay;
        talk.defaultDuration = System.Math.Max(60, job.count);
        talk.WithDelayBar();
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
    }
}
