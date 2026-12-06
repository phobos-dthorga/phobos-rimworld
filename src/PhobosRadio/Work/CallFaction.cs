using System.Collections.Generic;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A colonist calling another faction from a radio station's desk (Radio 0.53.0; docs/development/radio-comms-console.md): they take a
/// seat, and once seated, with a channel free and the faction still in reach, the call opens; the call holds the channel a moment after.
/// Target A is the desk; the faction is the job's comms target, as the game's console job keeps it. Since Radio 0.137.0 they first wait while
/// the beam the call goes through turns, and while a call by Morse is keyed (<see cref="RadioCallSetup"/>).
/// </summary>
public class JobDriver_PhobosCallFaction : JobDriver_PhobosAtDesk, IRadioDeskCall
{
    /// <summary>How long the colonist stays on the line once the call opens, holding the channel (authored: a game minute or so).</summary>
    const int OnTheLineTicks = FactionCallOnTheGo.OnTheLineTicks;

    private bool calling;
    /// <summary>What it waits for and how far it has come, as the bar and the job's line show it.</summary>
    readonly CallProgress progress = new();

    public Thing? CallingFrom => calling ? job.targetA.Thing : null;

    Faction? Faction => job.commTarget as Faction;

    public override string GetReport() => progress.Report(Faction, job.targetA.Thing) ?? base.GetReport();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !Phobos.Radio.Services.RadioFlare.Works(job.targetA.Thing));
        AddFinishAction(_ => RadioOnAir.Release(pawn));
        yield return GoToDesk();
        Toil setUp = Seated("PhobosRadio_CallSetup", () =>
        {
            Thing desk = job.targetA.Thing;
            if (!RadioNet.For(pawn.Map).DeskHasRoom(desk))
            {
                Messages.Message("PhobosRadio_DeskCallBusy".Translate(pawn.LabelShort.Named("PAWN"), desk.LabelShort.Named("DESK")).Resolve(),
                    new LookTargets(pawn), MessageTypeDefOf.RejectInput, historical: false);
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            if (Link() is not { } link) return;
            calling = true;
            progress.Begin(pawn, link);
        }, _ =>
        {
            if (Link() is { } link && progress.Answered(link)) ReadyForNextToil();
        });
        setUp.defaultCompleteMode = ToilCompleteMode.Never;
        setUp.AddFinishAction(() => calling = false);
        yield return progress.Show(setUp);
        Toil call = Seated("PhobosRadio_CallFaction", () =>
        {
            if (Link() is not { } link) return;
            calling = true;
            RadioCallDialog.Open(pawn, link.Faction, link);
        });
        call.defaultCompleteMode = ToilCompleteMode.Delay;
        call.defaultDuration = OnTheLineTicks;
        call.AddFinishAction(() => calling = false);
        yield return call;
    }

    /// <summary>The stations this desk's call may go out from (Radio 0.250.1, MC11): the desk and those it passes calls to; not saved.</summary>
    List<Thing>? through;

    /// <summary>The line to the faction now, or null with the job ended and the player told: they went out of reach. Since Radio 0.250.1 (MC11),
    /// only from this desk or a station it passes calls to, as its menu said.</summary>
    FactionDoctorLink? Link()
    {
        through ??= RadioRoutes.Carriers(job.targetA.Thing);
        if (Faction is { } faction && RadioDiplomacy.RequestReachThrough(pawn.Map, faction, pawn, through) is { } link) return link;
        Messages.Message("PhobosRadioCall_LostTouch".Translate(pawn.LabelShort.Named("PAWN"), (Faction?.Name ?? "?").Named("FACTION")).Resolve(),
            new LookTargets(pawn), MessageTypeDefOf.RejectInput, historical: false);
        EndJobWith(JobCondition.Incompletable);
        return null;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref calling, "PhobosRadio_Calling");
        progress.ExposeData();
    }
}

/// <summary>
/// The station's right-click options for a selected colonist (Radio 0.53.0): one call for each faction its radio reaches, each refused with
/// its reason when it cannot be made now. Presentation only: reach is the service's; the order is the colonist's job.
/// </summary>
public static class CallFactionMenu
{
    public static IEnumerable<FloatMenuOption> For(Thing desk, Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || desk.Map != pawn.Map) yield break;
        string? refused = Refusal(desk, pawn);
        var reached = new HashSet<Faction>();
        // Radio 0.250.1 (MC11): a call goes out from this desk or a station it passes calls to, and the line says which where it is not the desk.
        List<Thing> through = RadioRoutes.Carriers(desk);
        foreach (Faction faction in Find.FactionManager.AllFactionsVisibleInViewOrder)
        {
            if (faction.IsPlayer || RadioDiplomacy.RequestReach(desk.Map, faction, pawn) is not { } best) continue;
            reached.Add(faction);
            if (RadioDiplomacy.RequestReachThrough(desk.Map, faction, pawn, through) is not { } link)
            {
                string why = RadioRoutes.NotThrough(desk, best.Our!.Thing, RadioCallNeeds.FactionCall);
                yield return new FloatMenuOption("PhobosRadioCall_MenuCannot".Translate(faction.Name.Named("FACTION"), why.Named("WHY")).Resolve(), null);
                continue;
            }
            string label = FactionCallText.Call(link, desk.Map.Tile);
            if (link.Our?.Thing is { } station && station != desk)
                label += " " + "PhobosRadioGo_Through".Translate(station.LabelShort.Named("STATION")).Resolve();
            if (refused != null)
            {
                yield return new FloatMenuOption(label + ": " + refused, null);
                continue;
            }
            Faction called = faction;
            yield return new FloatMenuOption(label, () =>
            {
                Job job = JobMaker.MakeJob(RadioDiplomacyDefOf.PhobosRadio_CallFaction, desk);
                job.commTarget = called;
                pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            });
        }
        if (reached.Count == 0) yield return new FloatMenuOption("PhobosRadioCall_MenuNone".Translate(), null);
        foreach (FloatMenuOption cannot in FactionCallText.Unreached(desk.Map, pawn, reached)) yield return cannot;
    }

    /// <summary>Why this colonist cannot call from this desk now, or null: the route's answer (Radio 0.135.0), the same a hand-held gets.</summary>
    static string? Refusal(Thing desk, Pawn pawn) => RadioRoutes.AtDesk(pawn, desk, RadioCallNeeds.FactionCall);
}
