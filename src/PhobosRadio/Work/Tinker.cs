using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// Tinkering (Radio 0.130.0; docs/development/radio-everyday-and-radar.md, RE10): a colonist who loves the radio (a callsign of their own,
/// Crafting not disabled) spends some recreation tuning a station up. Done in full, the station gains a little at every antenna for the rules'
/// days, shown in its pane. Radio tinkering is a recreation of its own.
/// <para>Cost: asked only when the game seeks recreation for a colonist; the nearest free desk, as for a radio friend's chat.</para>
/// </summary>
public class JoyGiver_PhobosTinker : JoyGiver
{
    public override Job? TryGiveJob(Pawn pawn)
    {
        if (!pawn.Spawned || pawn.Map is not { } map || pawn.WorkTypeIsDisabled(WorkTypeDefOf.Crafting) || RadioOperators.CallsignOf(pawn) == null) return null;
        if (RadioAdvice.NearestDesk(pawn, RadioNet.For(map)) is not { } desk || desk.TryGetComp<CompRadio>() is not { Tuned: false }) return null;
        return JobMaker.MakeJob(def.jobDef, desk);
    }
}

/// <summary>At a station's desk (target A), tuning it up for the job's time, as recreation.</summary>
public class JobDriver_PhobosTinker : JobDriver
{
    private IntVec3 seat = IntVec3.Invalid;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => RadioSeats.Claim(pawn, job, job.targetA.Thing, ref seat, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return RadioSeats.GoTo(job.targetA.Thing, () => seat);
        Toil tinker = ToilMaker.MakeToil("PhobosRadio_Tinker");
        tinker.initAction = () => RadioSeats.NoteSeated(pawn, job.targetA.Thing);
        tinker.tickIntervalAction = delta =>
        {
            RadioSeats.AtDesk(pawn, job.targetA.Thing, delta);
            JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None, 1f, job.targetA.Thing as Building);
        };
        tinker.handlingFacing = true;
        tinker.defaultCompleteMode = ToilCompleteMode.Delay;
        tinker.defaultDuration = job.def.joyDuration;
        tinker.WithProgressBarToilDelay(TargetIndex.A);
        yield return tinker;
        yield return Toils_General.Do(() =>
        {
            if (job.targetA.Thing.TryGetComp<CompRadio>() is not { } station) return;
            station.TuneUp(pawn);
            string text = "PhobosRadioTinker_Done".Translate(pawn.LabelShort.Named("NAME")).Resolve();
            RadioLog.Add(RadioLogKind.Talk, text);
            Messages.Message(text, new LookTargets(job.targetA.Thing), MessageTypeDefOf.SilentInput, historical: false);
            if (Seen.Wants("radio.tinker", job.targetA.Thing)) Seen.Note("radio.tinker", job.targetA.Thing, pawn.LabelShort);
        });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref seat, "PhobosRadio_Seat", IntVec3.Invalid);
    }
}

/// <summary>
/// Keeping the logbook (Radio 0.130.0; RE11): while the QSL bureau holds cards or certificates and the logbook has not been kept within the
/// rules' day, a colonist with Radio watch spends half an hour at a desk on it. Kept, the bureau posts by drop pod after the rules' days with no
/// visitor.
/// <para>Cost: asked when Radio watch work is looked for; the bureau's lists (a few entries).</para>
/// </summary>
public class WorkGiver_PhobosKeepLogbook : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !RadioQsl.LogbookWanted || RadioNet.For(pawn.Map).Stations.Count == 0;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        if (RadioAdvice.NearestDesk(pawn, RadioNet.For(pawn.Map)) is { } desk) yield return desk;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) => !t.IsForbidden(pawn) && RadioSeats.CanSit(pawn, t);

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false) => JobMaker.MakeJob(EverydayLogbookDefOf.PhobosRadio_KeepLogbook, t);
}

/// <summary>Half an hour at a desk (target A) with the logbook.</summary>
public class JobDriver_PhobosKeepLogbook : JobDriver
{
    private const int Ticks = 1250;
    private IntVec3 seat = IntVec3.Invalid;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => RadioSeats.Claim(pawn, job, job.targetA.Thing, ref seat, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return RadioSeats.GoTo(job.targetA.Thing, () => seat);
        Toil write = ToilMaker.MakeToil("PhobosRadio_KeepLogbook");
        write.initAction = () => RadioSeats.NoteSeated(pawn, job.targetA.Thing);
        write.tickIntervalAction = delta => RadioSeats.AtDesk(pawn, job.targetA.Thing, delta);
        write.handlingFacing = true;
        write.defaultCompleteMode = ToilCompleteMode.Delay;
        write.defaultDuration = Ticks;
        write.WithProgressBarToilDelay(TargetIndex.A);
        yield return write;
        yield return Toils_General.Do(() => RadioQsl.LogbookKept(pawn));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref seat, "PhobosRadio_Seat", IntVec3.Invalid);
    }
}

[DefOf]
public static class EverydayLogbookDefOf
{
    public static JobDef PhobosRadio_KeepLogbook = null!;

    static EverydayLogbookDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(EverydayLogbookDefOf));
}
