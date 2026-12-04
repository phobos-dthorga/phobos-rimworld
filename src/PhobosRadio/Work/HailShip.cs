using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A colonist hailing a ship overhead from a radio station's desk (Radio 0.182.0; docs/development/radio-orbit-gear.md, SG14): seated, with a channel free and the ship
/// still there, they call, and the trade opens once she has answered, which a weak line makes a longer business. Target A is the desk; the ship is the job's comms target,
/// as the game's console job keeps her.
/// </summary>
public class JobDriver_PhobosHailShip : JobDriver_PhobosAtDesk, IRadioDeskCall
{
    /// <summary>How long a hail and its answer take on a clear line, in ticks (authored: a few seconds).</summary>
    public const int HailTicks = 180;

    private bool calling;
    private int begun = -1;

    public Thing? CallingFrom => calling ? job.targetA.Thing : null;

    PassingShip? Ship => job.commTarget as PassingShip;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !RadioFlare.Works(job.targetA.Thing));
        yield return GoToDesk();
        Toil hail = Seated("PhobosRadio_HailShip", () =>
        {
            if (!StillThere()) return;
            calling = true;
            begun = Find.TickManager.TicksGame;
        }, _ =>
        {
            if (Find.TickManager.TicksGame - begun >= HailTicks + OrbitShips.WaitTicks(job.targetA.Thing) && StillThere()) ReadyForNextToil();
        }, hangsUpBusy: true);
        hail.defaultCompleteMode = ToilCompleteMode.Never;
        hail.AddFinishAction(() => calling = false);
        yield return hail;
        Toil talk = Seated("PhobosRadio_HailShipTalk", () =>
        {
            if (!StillThere()) return;
            calling = true;
            OrbitShips.Open(Ship!, pawn, job.targetA.Thing, handheld: false);
        });
        talk.defaultCompleteMode = ToilCompleteMode.Delay;
        talk.defaultDuration = FactionCallOnTheGo.OnTheLineTicks;
        talk.AddFinishAction(() => calling = false);
        yield return talk;
    }

    /// <summary>Whether the ship can still be reached; when not, the player is told and the job ends.</summary>
    bool StillThere()
    {
        string? lost = Ship is not { } ship ? "PhobosRadioShips_Gone".Translate().Resolve() : OrbitShips.TradeRefusal(ship, pawn) ?? OrbitShips.Refusal(job.targetA.Thing);
        if (lost == null) return true;
        HailShipMenu.SayLost(pawn, lost);
        EndJobWith(JobCondition.Incompletable);
        return false;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref calling, "PhobosRadio_Calling");
        Scribe_Values.Look(ref begun, "PhobosRadio_CallBegun", -1);
    }
}

/// <summary>
/// A child asking a ship's crew questions from a radio station's desk (Radio 0.182.0, SG15): an hour at the radio, taking a channel, learning as at radio school, and at
/// its end what <see cref="ShipTalk.Done"/> gives.
/// </summary>
public class JobDriver_PhobosAskShip : JobDriver_PhobosAtDesk, IRadioDeskCall
{
    private bool talking;

    public Thing? CallingFrom => talking ? job.targetA.Thing : null;

    PassingShip? Ship => job.commTarget as PassingShip;

    public override string GetReport() => Ship is { } ship ? "PhobosRadioShips_AskReport".Translate(ship.name.Named("SHIP")).Resolve() : base.GetReport();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !RadioFlare.Works(job.targetA.Thing) || OrbitShips.Gone(Ship, pawn.Map) || !ShipTalk.IsChild(pawn));
        yield return GoToDesk();
        Toil talk = Seated("PhobosRadio_AskShip", () =>
        {
            // Another child may have asked while this one was on the way.
            if (Lost(ShipTalk.Refusal(pawn, Ship!))) return;
            talking = true;
        }, delta =>
        {
            if (pawn.IsHashIntervalTick(GenTicks.TickRareInterval, delta) && Lost(OrbitShips.Refusal(job.targetA.Thing))) return;
            LearningUtility.LearningTickCheckEnd(pawn, delta, forced: true);
        }, hangsUpBusy: true);
        talk.defaultCompleteMode = ToilCompleteMode.Delay;
        talk.defaultDuration = RadioRulesDef.Current.shipTalkTicks;
        talk.socialMode = RandomSocialMode.Off;
        talk.WithProgressBarToilDelay(TargetIndex.A);
        if (DefDatabase<EffecterDef>.GetNamedSilentFail("Radiotalking") is { } effect) talk.WithEffect(effect, TargetIndex.A);
        talk.AddFinishAction(() => talking = false);
        yield return talk;
        yield return Toils_General.Do(() => ShipTalk.Done(pawn, Ship!, job.targetA.Thing));
    }

    /// <summary>Ends the job, saying why, when there is a reason to.</summary>
    bool Lost(string? why)
    {
        if (why == null) return false;
        HailShipMenu.SayLost(pawn, why);
        EndJobWith(JobCondition.Incompletable);
        return true;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref talking, "PhobosRadio_Calling");
    }
}

/// <summary>The station's right-click options for the ships overhead (Radio 0.182.0): hail one to trade, and for a child, ask her crew questions. A ship that this station does
/// not hear and nobody announced is not listed, as nobody knows of her.</summary>
public static class HailShipMenu
{
    public static IEnumerable<FloatMenuOption> For(Thing desk, Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || desk.Map != pawn.Map) yield break;
        foreach (PassingShip passing in OrbitShips.Over(desk.Map))
        {
            PassingShip ship = passing;
            if (ship is TradeShip { WasAnnounced: false } && OrbitShips.Refusal(desk) != null) continue;
            yield return Option(Label(ship), OrbitShips.TradeRefusal(ship, pawn), () =>
            {
                Job job = JobMaker.MakeJob(OrbitShipDefOf.PhobosRadio_HailShip, desk);
                job.commTarget = ship;
                return job;
            });
            if (ShipTalk.IsChild(pawn))
                yield return Option("PhobosRadioShips_MenuAsk".Translate(ship.name.Named("SHIP")).Resolve(), ShipTalk.Refusal(pawn, ship), () => ShipTalk.Make(desk, ship));
        }

        FloatMenuOption Option(string label, string? refused, System.Func<Job> job) =>
            (refused ?? RadioRoutes.AtDesk(pawn, desk, RadioCallNeeds.Ship)) is { } why ? new FloatMenuOption(label + ": " + why, null)
                : new FloatMenuOption(label, () => pawn.jobs.TryTakeOrderedJob(job(), JobTag.Misc));
    }

    public static string Label(PassingShip ship) => "PhobosRadioShips_MenuHail".Translate(ship.GetCallLabel().Named("SHIP")).Resolve();

    /// <summary>A call to a ship came to nothing.</summary>
    internal static void SayLost(Pawn pawn, string why) =>
        Messages.Message("PhobosRadioShips_HailLost".Translate(pawn.LabelShort.Named("PAWN"), why.Named("WHY")).Resolve(), new LookTargets(pawn), MessageTypeDefOf.NeutralEvent,
            historical: false);
}
