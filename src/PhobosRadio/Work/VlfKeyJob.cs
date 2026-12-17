using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A colonist keying a VLF item by hand at a station (Radio 0.498.0, <see cref="VlfKey"/>): they walk to the station, key it for as long as it takes at
/// their speed, and it goes out. The item to key is the job's count, its id on the timetable. Interrupted, nothing is sent, and the tape takes it the next
/// hour. One pair of hands: a station has one key.
/// </summary>
public class JobDriver_PhobosVlfKey : JobDriver
{
    CompVlfStation? Station => job.targetA.Thing?.TryGetComp<CompVlfStation>();

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => Station is not { OnAir: true });
        yield return Toils_Goto.GotoThing(TargetIndex.A, VlfKey.KeyEnd(job.targetA.Thing));
        double wpm = VlfKey.WordsPerMinute(pawn);
        VlfItem? item = VlfTimetable.Items.FirstOrDefault(i => i.id == job.count);
        double seconds = item == null ? 0 : Physics.VlfRule.AirSeconds(item.Bytes, Physics.VlfRule.MorseBitsPerSecond(wpm));
        // A game hour is 2,500 ticks for 3,600 seconds of the clock.
        int ticks = System.Math.Max(GenTicks.TicksPerRealSecond, (int)(seconds * GenDate.TicksPerHour / 3600.0));
        Toil key = ToilMaker.MakeToil("PhobosRadio_VlfKey");
        key.defaultCompleteMode = ToilCompleteMode.Delay;
        key.defaultDuration = ticks;
        key.handlingFacing = true;
        key.tickIntervalAction = delta =>
        {
            pawn.rotationTracker.FaceTarget(job.targetA);
            pawn.skills?.Learn(SkillDefOf.Intellectual, 0.02f * delta);
        };
        key.WithProgressBarToilDelay(TargetIndex.A);
        key.AddFinishAction(() =>
        {
            if (ticksLeftThisToil > 0 || Station is not { } station) return;
            if (!VlfTimetable.Keyed(job.count, station, pawn, wpm))
                Messages.Message("PhobosVlf_KeyNothing".Translate(pawn.LabelShort.Named("PAWN")), new LookTargets(pawn), MessageTypeDefOf.RejectInput, historical: false);
        });
        yield return key;
    }
}
