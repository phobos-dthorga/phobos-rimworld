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
/// with it. Radio 0.173.0: as long as its way takes (<see cref="RadioSstv.WayTo"/>), settled as the sending starts.
/// </summary>
public class JobDriver_PhobosSendSstv : JobDriver_PhobosAtDesk
{
    internal static (Settlement Settlement, Pawn? Friend)? Pending;

    private Settlement? settlement;
    private Pawn? friend;
    private int sendTicks;
    private bool asData;

    public override void Notify_Starting()
    {
        base.Notify_Starting();
        if (Pending is not { } pending) return;
        settlement = pending.Settlement;
        friend = pending.Friend;
        Pending = null;
    }

    public override string GetReport() =>
        (asData ? "PhobosRadioSstv_ReportData" : "PhobosRadioSstv_Report").Translate((friend?.LabelShort ?? settlement?.LabelCap.ToString() ?? "?").Named("OTHER")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => settlement == null || settlement.Destroyed || !RadioFlare.Works(job.targetA.Thing));
        yield return GoToDesk();
        Toil send = Seated("PhobosRadio_SendSstv", begin: () =>
        {
            SstvWay way = settlement == null ? RadioSstv.WayOf(null, pawn.Map) : RadioSstv.WayTo(pawn.Map, settlement);
            (sendTicks, asData) = (way.Ticks, way.Data);
            ticksLeftThisToil = sendTicks;
            RadioSstv.NoteWay(pawn, way);
        });
        send.defaultCompleteMode = ToilCompleteMode.Delay;
        send.defaultDuration = RadioRulesDef.Current.sstvSendTicks;
        send.WithProgressBar(TargetIndex.A, () => 1f - (float)ticksLeftThisToil / System.Math.Max(1, sendTicks));
        yield return send;
        yield return Toils_General.Do(() =>
        {
            if (settlement != null) RadioSstv.SendDone(pawn, job.targetA.Thing, settlement, friend, asData);
        });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref settlement, "PhobosRadio_SstvSettlement");
        Scribe_References.Look(ref friend, "PhobosRadio_SstvFriend");
        Scribe_Values.Look(ref sendTicks, "PhobosRadio_SstvTicks", RadioRulesDef.Current.sstvSendTicks);
        Scribe_Values.Look(ref asData, "PhobosRadio_SstvData");
    }
}

/// <summary>The station's right-click options to send an SSTV picture: to the colonist's radio friend, and to each settlement in reach.</summary>
public static class SendSstvMenu
{
    public static IEnumerable<FloatMenuOption> For(CompRadio station, Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || station.parent.Map != pawn.Map || !station.Props.isStation) yield break;
        var targets = Targets(pawn, pawn.Map);
        if (targets.Count == 0) yield break;
        // Radio 0.135.0: the route's answer, the same a hand-held gets.
        string? refused = RadioRoutes.AtDesk(pawn, station.parent, RadioCallNeeds.Sstv);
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

    /// <summary>Whom a colonist can send a picture to from this map: their radio friend, and the settlements the stations reach (up to six).
    /// The desk's menu and the hand-held's ask the same list (Radio 0.135.0).</summary>
    public static List<(string Label, Settlement Settlement, Pawn? Friend)> Targets(Pawn pawn, Map map)
    {
        var targets = new List<(string Label, Settlement Settlement, Pawn? Friend)>();
        if (RadioFriends.Of(pawn)?.Friend is { Dead: false, Faction: { } faction } friend
            && FactionDoctors.ReachToTalk(map, map.Tile, () => FactionDoctors.CallEnds(map), faction) is { } friendLink)
            targets.Add(("PhobosRadioSstv_MenuFriend".Translate(friend.LabelShort.Named("FRIEND")).Resolve() + HowLong(friendLink, map), friendLink.Settlement, friend));
        foreach (FactionDoctorLink link in RadioDiplomacy.InReach(map).Take(6))
            // Radio 0.252.0 (MC13): each place once, the radio friend's first.
            if (!targets.Any(target => target.Settlement == link.Settlement)) targets.Add(("PhobosRadioSstv_MenuSettlement".Translate(link.Settlement.LabelCap.Named("SETTLEMENT"), link.Faction.Name.Named("FACTION")).Resolve()
                + HowLong(link, map), link.Settlement, null));
        return targets;
    }

    /// <summary>"(as data, about 6 minutes)" after a target a data modem reaches (Radio 0.173.0); nothing for slow-scan.</summary>
    static string HowLong(FactionDoctorLink link, Map map) => RadioSstv.WayOf(link, map) is { Data: true } way
        ? " " + "PhobosRadioSstv_MenuData".Translate(UnityEngine.Mathf.RoundToInt(way.Ticks * 60f / GenDate.TicksPerHour).Named("MINUTES")).Resolve() : "";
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

public class JobDriver_PhobosPrintSstv : JobDriver_PhobosAtDesk
{

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => RadioSstv.NextToPrint == null);
        yield return GoToDesk(forbiddenFails: true);
        Toil print = Seated("PhobosRadio_PrintSstv");
        print.defaultCompleteMode = ToilCompleteMode.Delay;
        print.defaultDuration = GenDate.TicksPerHour;
        print.WithProgressBarToilDelay(TargetIndex.A);
        yield return print;
        yield return Toils_General.Do(() => RadioSstv.Printed(pawn, job.targetA.Thing));
    }

}
