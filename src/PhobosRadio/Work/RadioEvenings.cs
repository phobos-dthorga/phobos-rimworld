using System.Collections.Generic;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

// Evenings on the air (life on the air, slice 4, Radio 0.80.0; docs/development/radio-life-on-the-air.md, RN11 and RN12): listening to the
// gossip hour at a station or on a hand-held, going on the air for the colony from a desk, and listening to that broadcast on a hand-held.
// All three are the game's own recreation picks, so they cost nothing until a colonist looks for recreation.

/// <summary>Recreation in the gossip hour (RN11): on a hand-held in touch where the colonist is (in bed too), else at the nearest working
/// station's speaker.</summary>
public class JoyGiver_PhobosGossipHour : JoyGiver
{
    public override Job? TryGiveJob(Pawn pawn) => Give(pawn, inBed: false);

    public override Job? TryGiveJobWhileInBed(Pawn pawn) => Give(pawn, inBed: true);

    private Job? Give(Pawn pawn, bool inBed)
    {
        if (!pawn.Spawned || !pawn.IsColonist || pawn.Map is not { } map || !RadioGossipHour.Open(map)) return null;
        if (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Hearing)) return null;
        if (RadioAdvice.InTouch(pawn))
            return JobMaker.MakeJob(def.jobDef, LocalTargetInfo.Invalid, LocalTargetInfo.Invalid, inBed && pawn.CurrentBed() is { } bed ? bed : LocalTargetInfo.Invalid);
        if (inBed || RadioAdvice.NearestDesk(pawn, RadioNet.For(map)) is not { } desk) return null;
        return JobMaker.MakeJob(def.jobDef, desk);
    }
}

/// <summary>Recreation while a colonist broadcasts (RN12): listening on a hand-held in touch, where the colonist is, in bed too.</summary>
public class JoyGiver_PhobosListenBroadcast : JoyGiver
{
    public override Job? TryGiveJob(Pawn pawn) => Give(pawn, inBed: false);

    public override Job? TryGiveJobWhileInBed(Pawn pawn) => Give(pawn, inBed: true);

    private Job? Give(Pawn pawn, bool inBed)
    {
        if (!pawn.Spawned || !pawn.IsColonist || pawn.Map is not { } map || RadioBroadcast.Live(map) is not { } on || on == pawn) return null;
        if (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Hearing) || !RadioAdvice.InTouch(pawn)) return null;
        return JobMaker.MakeJob(def.jobDef, LocalTargetInfo.Invalid, LocalTargetInfo.Invalid, inBed && pawn.CurrentBed() is { } bed ? bed : LocalTargetInfo.Invalid);
    }
}

/// <summary>Recreation for a colonist with a voice (RN12): going on the air for the colony from a station's desk, in the evening, once a day
/// per map.</summary>
public class JoyGiver_PhobosBroadcast : JoyGiver
{
    public override Job? TryGiveJob(Pawn pawn)
    {
        if (!RadioAir.Live || !pawn.Spawned || !pawn.IsColonist || pawn.Map is not { } map) return null;
        if (!WorldRule.BroadcastHours(GenLocalDate.HourOfDay(map)) || RadioBroadcast.DoneToday(map) || RadioBroadcast.Live(map) != null) return null;
        if (RadioBroadcast.Voice(pawn) < WorldRule.BroadcastSkill || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Talking)) return null;
        if (RadioAdvice.NearestDesk(pawn, RadioNet.For(map)) is not { } desk) return null;
        return JobMaker.MakeJob(def.jobDef, desk);
    }
}

/// <summary>
/// Listening to the gossip hour or a broadcast (RN11, RN12). Target A is the station when the colonist listens at its speaker; target C their
/// bed when they listen lying down. It ends when recreation is full, after the job's time, or when the air goes quiet.
/// </summary>
public class JobDriver_PhobosRadioListen : JobDriver
{
    private int listened;

    private bool Broadcast => job.def == RadioWorldDefOf.PhobosRadio_ListenBroadcast;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    public override string GetReport() => Broadcast && RadioBroadcast.Live(pawn.Map) is { } on
        ? "PhobosRadioWorld_ReportListenBroadcast".Translate(on.LabelShort.Named("NAME")).Resolve()
        : "PhobosRadioWorld_ReportGossip".Translate().Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        Toil listen;
        if (job.targetC.Thing is Building_Bed)
        {
            this.KeepLyingDown(TargetIndex.C);
            yield return Toils_Bed.ClaimBedIfNonMedical(TargetIndex.C);
            yield return Toils_Bed.GotoBed(TargetIndex.C);
            listen = Toils_LayDown.LayDown(TargetIndex.C, hasBed: true, lookForOtherJobs: false);
            listen.AddFailCondition(() => !listen.actor.Awake());
        }
        else
        {
            if (job.targetA.HasThing)
            {
                this.FailOnDespawnedOrNull(TargetIndex.A);
                yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            }
            listen = ToilMaker.MakeToil("PhobosRadio_Listen");
            if (job.targetA.HasThing)
            {
                listen.handlingFacing = true;
                listen.AddPreTickIntervalAction(_ => pawn.rotationTracker.FaceTarget(job.targetA));
            }
        }
        listen.AddPreTickIntervalAction(delta =>
        {
            listened += delta;
            if (pawn.IsHashIntervalTick(250, delta) && !StillOn())
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }
            JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.EndJob, Factor());
        });
        listen.AddFinishAction(Finished);
        listen.defaultCompleteMode = ToilCompleteMode.Delay;
        listen.defaultDuration = job.def.joyDuration;
        // At a station's speaker the listeners talk among themselves, as a gathering does; on a hand-held each listens alone.
        listen.socialMode = job.targetA.HasThing ? RandomSocialMode.SuperActive : RandomSocialMode.Off;
        yield return listen;
    }

    private bool StillOn()
    {
        if (pawn.Map is not { } map) return false;
        if (Broadcast) return RadioBroadcast.Live(map) is { } on && on != pawn && RadioAdvice.InTouch(pawn);
        if (!RadioGossipHour.Open(map)) return false;
        return job.targetA.Thing is { } station ? station.Spawned && RadioFlare.Works(station) : RadioAdvice.InTouch(pawn);
    }

    private float Factor() => Broadcast && pawn.Map is { } map && RadioBroadcast.Live(map) is { } on ? WorldRule.ListenFactor(RadioBroadcast.Voice(on)) : 1f;

    private void Finished()
    {
        if (listened < 600) return;
        if (Broadcast)
        {
            if (Seen.Wants("radio.broadcast-heard", pawn)) Seen.Note("radio.broadcast-heard", pawn, Factor().ToString("0.00"));
            // Radio 0.134.0 (PP4): our own broadcast, heard on a day a foreign station is on the air, steadies the listener's belief.
            RadioPropaganda.HeardOurBroadcast(pawn);
            return;
        }
        string variant = job.targetA.HasThing ? "station" : "handheld";
        if (Seen.Wants("radio.gossip-listened", pawn, variant)) Seen.Note("radio.gossip-listened", pawn, listened + " ticks", variant);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref listened, "PhobosRadio_Listened");
    }
}

/// <summary>
/// Going on the air for the colony (RN12) from a station's desk, where the call takes a channel as any desk call does. The broadcast is live
/// for the map while the colonist sits at the desk; those away in reach hear it when it ends.
/// </summary>
public class JobDriver_PhobosRadioBroadcast : JobDriver, IRadioDeskCall
{
    private int broadcast;
    private bool onAir;
    private IntVec3 seat = IntVec3.Invalid;

    public Thing? CallingFrom => onAir && job.targetA.HasThing ? job.targetA.Thing : null;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => RadioSeats.Claim(pawn, job, job.targetA.Thing, ref seat, errorOnFailed);

    public override string GetReport() => "PhobosRadioWorld_ReportBroadcast".Translate().Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        yield return RadioSeats.GoTo(job.targetA.Thing, () => seat);
        Map? map = null;
        Toil air = ToilMaker.MakeToil("PhobosRadio_Broadcast");
        air.handlingFacing = true;
        air.AddPreInitAction(() =>
        {
            onAir = true;
            map = pawn.Map;
            RadioSeats.NoteSeated(pawn, job.targetA.Thing);
            RadioBroadcast.Begin(pawn);
        });
        air.AddPreTickIntervalAction(delta =>
        {
            if (RadioSeats.HungUpBusy(this, pawn, job.targetA.Thing, delta)) return;
            RadioSeats.AtDesk(pawn, job.targetA.Thing, delta);
            broadcast += delta;
            if (pawn.IsHashIntervalTick(250, delta))
            {
                if (!RadioFlare.Works(job.targetA.Thing))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                // After a load the live broadcast is not remembered (never saved): the broadcaster takes the air again.
                RadioBroadcast.Resume(pawn);
            }
            JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None);
        });
        air.AddFinishAction(() =>
        {
            if (!onAir) return;
            onAir = false;
            RadioBroadcast.End(pawn, map ?? pawn.MapHeld, broadcast);
            broadcast = 0;
        });
        air.defaultCompleteMode = ToilCompleteMode.Delay;
        air.defaultDuration = job.def.joyDuration;
        air.socialMode = RandomSocialMode.Off;
        yield return air;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref broadcast, "PhobosRadio_Broadcast");
        Scribe_Values.Look(ref onAir, "PhobosRadio_OnAir");
        Scribe_Values.Look(ref seat, "PhobosRadio_Seat", IntVec3.Invalid);
    }
}
