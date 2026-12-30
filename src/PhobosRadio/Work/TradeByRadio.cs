using System.Collections.Generic;
using Phobos.Framework.Work;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

[DefOf]
public static class TradeByRadioDefOf
{
    public static JobDef PhobosRadio_TradeByRadio = null!;
    /// <summary>Sending a convoy with nobody aboard on its way (Radio 0.146.0): the same job at the desk, its own words.</summary>
    public static JobDef PhobosRadio_SendByRadio = null!;
    /// <summary>Driving one that has no route kit, until it arrives (Radio 0.148.0).</summary>
    public static JobDef PhobosRadio_DriveByRadio = null!;
    /// <summary>The work type whose people drive vehicles by radio, on a map and across the world.</summary>
    public static WorkTypeDef PhobosRadio_RemoteOperation = null!;

    static TradeByRadioDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(TradeByRadioDefOf));
}

/// <summary>
/// Calls the colonist the duty list chose to the station for a trade by radio, or to send a vehicle on its way (Radio 0.136.0, 0.146.0; docs/development/autonomous-vehicles.md, step
/// 11; the owner's card of 1 Dec 2026: "as a doctor to a patient"). It sits right after the game's emergency work in the colonist think tree
/// (Patches/TradeByRadio.xml), so ordinary work gives way, while sleep, starvation, a fight and the draft come first.
/// <para>Cost: one dictionary lookup a think pass, nothing allocated, while nobody is called.</para>
/// </summary>
public class JobGiver_PhobosRadioTrade : ThinkNode_JobGiver
{
    /// <summary>How long one stint on the line lasts before the colonist looks at what else needs them, then comes back if still called.</summary>
    const int StintTicks = 2000;

    protected override Job? TryGiveJob(Pawn pawn)
    {
        if (RadioDuties.DeskOf(pawn) is not { Spawned: true } station || station.Map != pawn.Map) return null;
        if (station.IsForbidden(pawn) || !DeskSeats.CanSit(pawn, station)) return null;
        Job job = JobMaker.MakeJob(RadioDuties.CalledTo(pawn)!.Job, station);
        job.expiryInterval = StintTicks;
        job.checkOverrideOnExpire = true;
        return job;
    }
}

/// <summary>
/// A colonist on the line for a trade by radio (Radio 0.136.0), sending a vehicle on its way, which is over at a word, or driving one (0.148.0): they walk to the station, sit, take a channel, and hold the line while the
/// vehicle waits at the town; seated, the duty list counts them on the line and sends its letter once. The job ends when the trade is over
/// or someone else is called; leaving takes them off the line until they are back.
/// </summary>
public class JobDriver_PhobosRadioTrade : JobDriver_PhobosAtDesk, IRadioDeskCall
{
    private bool onLine;

    public Thing? CallingFrom => onLine ? job.targetA.Thing : null;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !RadioFlare.Works(job.targetA.Thing) || RadioDuties.DeskOf(pawn) != job.targetA.Thing);
        yield return GoToDesk();
        Toil line = Seated("PhobosRadio_TradeByRadio", () =>
        {
            if (!RadioNet.For(pawn.Map).DeskHasRoom(job.targetA.Thing))
            {
                Messages.Message("PhobosRadio_DeskCallBusy".Translate(pawn.LabelShort.Named("PAWN"), job.targetA.Thing.LabelShort.Named("DESK")).Resolve(),
                    new LookTargets(pawn), MessageTypeDefOf.RejectInput, historical: false);
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            onLine = true;
            if (RadioDuties.CalledTo(pawn) is { } duty) RadioDuties.OnLine(duty, pawn);
        });
        line.defaultCompleteMode = ToilCompleteMode.Never;
        line.AddFinishAction(() =>
        {
            onLine = false;
            if (RadioDuties.CalledTo(pawn) is { } duty) RadioDuties.OffLine(duty, pawn);
        });
        yield return line;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref onLine, "PhobosRadio_TradeOnLine");
    }
}
