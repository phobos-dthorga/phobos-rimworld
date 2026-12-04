using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// An hour on the radio for a neighbour who asked (Radio 0.32.0; docs/development/radio-friends-school-medevac.md): at the station's desk
/// (target A), for the job's count in ticks. On a hand-held it is a call on the go since Radio 0.135.0 (<see cref="NeighbourCallOnTheGo"/>). Done in full, the neighbour's goodwill rises.
/// </summary>
public class JobDriver_PhobosNeighbourCall : JobDriver_PhobosAtDesk, IRadioDeskCall
{
    private int talked;
    private bool talking;

    /// <summary>Radio 0.51.0: talking at a desk takes a channel there.</summary>
    public Thing? CallingFrom => talking && job.targetA.HasThing ? job.targetA.Thing : null;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        // Saved mid-call on a hand-held before Radio 0.135.0: the rest of the call goes on beside the colonist's work.
        if (!job.targetA.HasThing)
        {
            yield return Toils_General.Do(() => RadioCallsOnTheGo.Start(new NeighbourCallOnTheGo(), pawn, RadioRoutes.LocalCarrier(pawn),
                System.Math.Max(60, job.count) - talked));
            yield break;
        }
        // Radio 0.159.0: the call ends with the job however it ends, the walk to the desk too; before, one drafted on the way stayed on a call for ever.
        this.FailOn(() => RadioNeighbours.CallOf(pawn) == null);
        AddFinishAction(_ =>
        {
            talking = false;
            RadioNeighbours.Ended(pawn, done: talked >= job.count - 1);
        });
        yield return GoToDesk();
        Toil talk = Seated("PhobosRadio_NeighbourCall", () => talking = true, delta =>
        {
            talked += delta;
            RadioNeighbours.Talking(pawn, delta);
        }, hangsUpBusy: true);
        talk.defaultCompleteMode = ToilCompleteMode.Delay;
        talk.defaultDuration = System.Math.Max(60, job.count);
        talk.WithProgressBarToilDelay(TargetIndex.A);
        talk.socialMode = RandomSocialMode.Off;
        yield return talk;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref talked, "PhobosRadio_Talked");
        Scribe_Values.Look(ref talking, "PhobosRadio_Talking");
    }
}
