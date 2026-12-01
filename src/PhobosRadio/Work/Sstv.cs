using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// Sending an SSTV picture from a station's desk (Radio 0.133.0; docs/development/radio-eme-sstv-propaganda.md, SS5): a few minutes (a Martin 1
/// picture is about two minutes; ours and theirs, and the talk around them), then the swap. Whom to is handed over as the job starts and saved
/// with it.
/// </summary>
public class JobDriver_PhobosSendSstv : JobDriver
{
    internal static (Settlement Settlement, Pawn? Friend)? Pending;

    private Settlement? settlement;
    private Pawn? friend;
    private IntVec3 seat = IntVec3.Invalid;

    public override void Notify_Starting()
    {
        base.Notify_Starting();
        if (Pending is not { } pending) return;
        settlement = pending.Settlement;
        friend = pending.Friend;
        Pending = null;
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed) => RadioSeats.Claim(pawn, job, job.targetA.Thing, ref seat, errorOnFailed);

    public override string GetReport() =>
        "PhobosRadioSstv_Report".Translate((friend?.LabelShort ?? settlement?.LabelCap.ToString() ?? "?").Named("OTHER")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => settlement == null || settlement.Destroyed || !RadioFlare.Works(job.targetA.Thing));
        yield return RadioSeats.GoTo(job.targetA.Thing, () => seat);
        Toil send = ToilMaker.MakeToil("PhobosRadio_SendSstv");
        send.initAction = () => RadioSeats.NoteSeated(pawn, job.targetA.Thing);
        send.tickIntervalAction = delta => RadioSeats.AtDesk(pawn, job.targetA.Thing, delta);
        send.handlingFacing = true;
        send.defaultCompleteMode = ToilCompleteMode.Delay;
        send.defaultDuration = RadioRulesDef.Current.sstvSendTicks;
        send.WithProgressBarToilDelay(TargetIndex.A);
        yield return send;
        yield return Toils_General.Do(() =>
        {
            if (settlement?.Faction is not { } faction) return;
            Map map = job.targetA.Thing.Map;
            FactionDoctorLink? link = FactionDoctors.ReachToTalk(map, map.Tile, () => FactionDoctors.StationEnds(map), faction);
            if (link == null || link.Settlement != settlement)
            {
                Messages.Message("PhobosRadioSstv_Lost".Translate(pawn.LabelShort.Named("NAME")).Resolve(), new LookTargets(pawn), MessageTypeDefOf.NeutralEvent,
                    historical: false);
                return;
            }
            RadioSstv.Swapped(pawn, job.targetA.Thing, settlement, friend, (float)link.MarginDb);
        });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref settlement, "PhobosRadio_SstvSettlement");
        Scribe_References.Look(ref friend, "PhobosRadio_SstvFriend");
        Scribe_Values.Look(ref seat, "PhobosRadio_Seat", IntVec3.Invalid);
    }
}

/// <summary>The station's right-click options to send an SSTV picture: to the colonist's radio friend, and to each settlement in reach.</summary>
public static class SendSstvMenu
{
    public static IEnumerable<FloatMenuOption> For(CompRadio station, Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || station.parent.Map != pawn.Map || !station.Props.isStation) yield break;
        Map map = pawn.Map;
        var targets = new List<(string Label, Settlement Settlement, Pawn? Friend)>();
        if (RadioFriends.Of(pawn)?.Friend is { Dead: false, Faction: { } faction } friend
            && FactionDoctors.ReachToTalk(map, map.Tile, () => FactionDoctors.StationEnds(map), faction) is { } friendLink)
            targets.Add(("PhobosRadioSstv_MenuFriend".Translate(friend.LabelShort.Named("FRIEND")).Resolve(), friendLink.Settlement, friend));
        foreach (FactionDoctorLink link in RadioDiplomacy.InReach(map).Take(6))
            targets.Add(("PhobosRadioSstv_MenuSettlement".Translate(link.Settlement.LabelCap.Named("SETTLEMENT"), link.Faction.Name.Named("FACTION")).Resolve(),
                link.Settlement, null));
        if (targets.Count == 0) yield break;
        string? refused = (!RadioSstv.CanSend(station.parent) ? "PhobosRadioSstv_NeedsInterface".Translate().Resolve() : null)
            ?? (!RadioFlare.Works(station.parent) ? "CannotUseNoPower".Translate().Resolve() : null)
            ?? (!RadioSeats.CanSit(pawn, station.parent) ? "PhobosRadioCall_NoSeat".Translate().Resolve() : null);
        Thing desk = station.parent;
        foreach (var target in targets)
        {
            if (refused != null)
            {
                yield return new FloatMenuOption(target.Label + ": " + refused, null);
                continue;
            }
            yield return new FloatMenuOption(target.Label, () =>
            {
                JobDriver_PhobosSendSstv.Pending = (target.Settlement, target.Friend);
                pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(RadioSstvDefOf.PhobosRadio_SendSstv, desk), JobTag.Misc);
                JobDriver_PhobosSendSstv.Pending = null;
            });
        }
    }
}

/// <summary>
/// Printing a picture the player marked in the album (Radio 0.133.0, SS6): Radio watch work at a station's desk, an hour, then a framed print,
/// packed, beside it.
/// </summary>
public class WorkGiver_PhobosPrintSstv : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => RadioSstv.NextToPrint == null || RadioNet.For(pawn.Map).Stations.Count == 0;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        if (RadioAdvice.NearestDesk(pawn, RadioNet.For(pawn.Map)) is { } desk && RadioSstv.CanSend(desk)) yield return desk;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) => !t.IsForbidden(pawn) && RadioSeats.CanSit(pawn, t);

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false) => JobMaker.MakeJob(RadioSstvDefOf.PhobosRadio_PrintSstv, t);
}

public class JobDriver_PhobosPrintSstv : JobDriver
{
    private IntVec3 seat = IntVec3.Invalid;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => RadioSeats.Claim(pawn, job, job.targetA.Thing, ref seat, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => RadioSstv.NextToPrint == null);
        yield return RadioSeats.GoTo(job.targetA.Thing, () => seat);
        Toil print = ToilMaker.MakeToil("PhobosRadio_PrintSstv");
        print.initAction = () => RadioSeats.NoteSeated(pawn, job.targetA.Thing);
        print.tickIntervalAction = delta => RadioSeats.AtDesk(pawn, job.targetA.Thing, delta);
        print.handlingFacing = true;
        print.defaultCompleteMode = ToilCompleteMode.Delay;
        print.defaultDuration = GenDate.TicksPerHour;
        print.WithProgressBarToilDelay(TargetIndex.A);
        yield return print;
        yield return Toils_General.Do(() => RadioSstv.Printed(pawn, job.targetA.Thing));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref seat, "PhobosRadio_Seat", IntVec3.Invalid);
    }
}
