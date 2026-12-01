using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A colonist at a station working a bounce off an object in orbit (Radio 0.132.0; docs/development/radio-eme-sstv-propaganda.md, EM4): an hour
/// at the desk, sending and listening in weak-signal digital, then the contact.
/// </summary>
public class JobDriver_PhobosWorkBounce : JobDriver
{
    private const int Ticks = 2500;
    private IntVec3 seat = IntVec3.Invalid;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => RadioSeats.Claim(pawn, job, job.targetA.Thing, ref seat, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => !RadioFlare.Works(job.targetA.Thing));
        yield return RadioSeats.GoTo(job.targetA.Thing, () => seat);
        Toil work = ToilMaker.MakeToil("PhobosRadio_WorkBounce");
        work.initAction = () => RadioSeats.NoteSeated(pawn, job.targetA.Thing);
        work.tickIntervalAction = delta => RadioSeats.AtDesk(pawn, job.targetA.Thing, delta);
        work.handlingFacing = true;
        work.defaultCompleteMode = ToilCompleteMode.Delay;
        work.defaultDuration = Ticks;
        work.WithProgressBarToilDelay(TargetIndex.A);
        yield return work;
        yield return Toils_General.Do(() =>
        {
            if (!RadioEme.Work(job.targetA.Thing, pawn))
                Messages.Message("PhobosRadioEme_Gone".Translate(pawn.LabelShort.Named("NAME")).Resolve(), new LookTargets(pawn), MessageTypeDefOf.NeutralEvent,
                    historical: false);
        });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref seat, "PhobosRadio_Seat", IntVec3.Invalid);
    }
}

/// <summary>The station's right-click option to work a bounce (EM4).</summary>
public static class WorkBounceMenu
{
    public static IEnumerable<FloatMenuOption> For(CompRadio station, Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || station.parent.Map != pawn.Map || !station.Props.isStation) yield break;
        var open = RadioEme.From(station.parent).Where(l => l.Settlement != null).ToList();
        if (open.Count == 0) yield break;
        EmeLink best = open[0];
        string label = "PhobosRadioEme_Menu".Translate(best.Reflector.Label.Named("OBJECT"), open.Count.Named("COUNT")).Resolve();
        string? refused = (!RadioFlare.Works(station.parent) ? "CannotUseNoPower".Translate().Resolve() : null)
            ?? (!RadioSeats.CanSit(pawn, station.parent) ? "PhobosRadioCall_NoSeat".Translate().Resolve() : null);
        if (refused != null)
        {
            yield return new FloatMenuOption(label + ": " + refused, null);
            yield break;
        }
        Thing desk = station.parent;
        yield return new FloatMenuOption(label, () => pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(RadioEmeDefOf.PhobosRadio_WorkBounce, desk), JobTag.Misc));
    }
}
