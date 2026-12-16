using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.Trade;
using Phobos.Radio.Work;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>How a called colonist is on the radio for a duty.</summary>
public enum DutyWay
{
    /// <summary>They walk to a station and sit at it.</summary>
    Desk,
    /// <summary>On their hand-held where they are, carried on by a station it reaches (Radio 0.146.0).</summary>
    Handheld,
    /// <summary>From their caravan's radio on the world map.</summary>
    Caravan,
}

/// <summary>
/// Something a vehicle with nobody aboard needs someone on the radio for (Radio 0.136.0; docs/development/autonomous-vehicles.md, step 11; a kind
/// of its own for each since 0.146.0): the ends their radio may reach, who suits it, and what happens once they are on the line.
/// <see cref="RadioDuties"/> finds, calls and keeps them, the same for every kind. Not saved: whoever posted it asks again after a load.
/// </summary>
public abstract class RadioDuty
{
    protected RadioDuty(Func<IReadOnlyList<RelayNode>> farEnds) => FarEnds = farEnds;

    /// <summary>The ends the radio may reach for this duty, worked out when asked.</summary>
    public Func<IReadOnlyList<RelayNode>> FarEnds { get; }

    /// <summary>The colonist called; the station they are called to, or whose channel carries their hand-held (null in a caravan); their caravan (null
    /// on a map); and how they are on the radio.</summary>
    public Pawn? Called { get; internal set; }
    public Thing? Station { get; internal set; }
    public Caravan? FromCaravan { get; internal set; }
    public DutyWay Way { get; internal set; }

    /// <summary>Whether the colonist is on the line now: seated at the station, or at once on a hand-held or in a caravan.</summary>
    public bool OnLine { get; internal set; }

    /// <summary>
    /// The duty whose colonist speaks for this one too (Radio 0.140.0; docs/development/town-help-by-radio.md): one call to a town serves every
    /// vehicle standing at it, and one colonist sends every vehicle waiting for its order. Who is called and whether they are on the line are
    /// then that one's, copied here; null for a duty with its own.
    /// </summary>
    public RadioDuty? Follows { get; internal set; }

    /// <summary>When the called colonist's reach was last worked out.</summary>
    internal int ReachTick = -1;

    /// <summary>Who hung up on it: not taken on their hand-held for it again.</summary>
    internal readonly HashSet<Pawn> HungUp = new();

    /// <summary>Each station's or caravan's reach for this duty: kept a game hour, in the Framework's shared tick cache.</summary>
    internal readonly TickCache<object, bool> Reach = new(GenDate.TicksPerHour, 32);

    CallNeeds? goNeeds;

    /// <summary>What the duty asks of a hand-held's route (Radio 0.146.0): a station it reaches, at home for a colonist a vehicle's radio passes on,
    /// with a channel free and a radio that reaches the far end.</summary>
    internal CallNeeds GoNeeds => goNeeds ??= new CallNeeds
    {
        Afar = true,
        ThroughHome = true,
        TakesChannel = true,
        Carrier = station => RadioDuties.StationReaches(this, station, DutyWay.Handheld) ? null : WhyNoReach,
    };

    /// <summary>Where they are on the radio from, for the player: the station, "their hand-held, through" it, or the caravan.</summary>
    public string From => Way == DutyWay.Handheld ? "PhobosRadioDuty_FromHandheld".Translate((Station?.LabelShort ?? "?").Named("STATION")).Resolve()
        : Station?.LabelShort ?? FromCaravan?.LabelCap ?? "";

    /// <summary>The case noted when seen working.</summary>
    public string WayKind => Way switch { DutyWay.Handheld => "handheld", DutyWay.Caravan => "caravan", _ => "station" };

    // ---- What each kind says ----

    /// <summary>The vehicle that messages name and point at.</summary>
    public abstract Thing Vehicle { get; }

    /// <summary>Whether someone is still wanted for it.</summary>
    public abstract bool Open { get; }

    /// <summary>Why nobody is called for it now, in the player's words; null while someone is. Passed on to whoever posted it.</summary>
    protected internal abstract string? Why { set; }

    /// <summary>Whether a faint spoken line will do, where words are counted (Radio 0.178.0): for talk, never for orders to a machine.</summary>
    protected internal virtual bool ByFaint => true;

    /// <summary>The job of a colonist called to a desk for it.</summary>
    public abstract JobDef Job { get; }

    public abstract string WhyNoReach { get; }
    public abstract string WhyNobodyFree { get; }

    /// <summary>The message as a colonist is called, or null where what they do at once says it.</summary>
    protected internal abstract string? CalledText(Pawn pawn);

    /// <summary>The message as a colonist called already takes this one on too.</summary>
    protected internal abstract string JoinedText(Pawn pawn);

    /// <summary>Whether this colonist may do it at all.</summary>
    protected internal abstract bool Suits(Pawn pawn);

    /// <summary>How good a choice this colonist is, by this way; the highest is called.</summary>
    protected internal abstract float Score(Pawn pawn, DutyWay way, Thing? station);

    /// <summary>Who in this caravan would do it, or null: never the vehicle's own convoy.</summary>
    protected internal abstract Pawn? BestIn(Caravan caravan);

    /// <summary>Whether the colonist called for <paramref name="lead"/> can do this one too.</summary>
    protected internal abstract bool MayJoin(RadioDuty lead);

    /// <summary>Whether its far end may drive out of reach of a colonist it shares with another duty.</summary>
    protected internal virtual bool Moves => false;

    /// <summary>Whether it can be done this way at all.</summary>
    protected internal virtual bool MayUse(DutyWay way) => true;

    /// <summary>What the weakest hop from a caravan must have to spare, in dB (Radio 0.149.0): any contact at all, unless the duty needs more.</summary>
    protected internal virtual double CaravanMarginDb => double.NegativeInfinity;

    /// <summary>Whether this person in a caravan can go on with it (Radio 0.149.0): beyond being able to use a radio, where they sit.</summary>
    protected internal virtual bool StillIn(Caravan caravan, Pawn pawn) => true;

    /// <summary>Whether this person can use a radio for it now: by voice, unless the duty needs none.</summary>
    protected internal virtual bool Able(Pawn pawn) => RadioUsers.Able(pawn);

    /// <summary>A station that reaches it some way other than by voice to its far ends.</summary>
    protected internal virtual bool AlsoReaches(Thing station, DutyWay way) => false;

    /// <summary>Whether the colonist is kept on the line until it is over, so a hand-held call is held for it; else it is done at a word.</summary>
    protected internal virtual bool HoldsLine => false;

    /// <summary>The colonist is on the line.</summary>
    protected internal abstract void Speak(Pawn pawn);

    /// <summary>The colonist is off the line, for now or for good.</summary>
    protected internal virtual void Quiet() { }

    /// <summary>The player hung up the colonist's hand-held call for it.</summary>
    protected internal virtual void PlayerHungUp() { }

    /// <summary>Looked at every 250 ticks, before it is kept: a chance to end by itself.</summary>
    protected internal virtual void Tend() { }

    /// <summary>The setting that calls colonists was switched off while it waited.</summary>
    protected internal virtual void SwitchedOff() { }
}

/// <summary>A trade at a town that a vehicle with nobody aboard needs someone on the radio for (Radio 0.136.0): the colony's best negotiator holds the
/// line while the vehicle waits, and the player gets a letter that opens the trade.</summary>
public sealed class TradeDuty : RadioDuty
{
    /// <summary>What being on a hand-held is worth against a desk: only enough to settle which way the same colonist takes the call.</summary>
    const float HandheldEdge = 0.0001f;

    public TradeDuty(RemoteTradeAsk ask, Func<IReadOnlyList<RelayNode>> farEnds) : base(farEnds) => Ask = ask;

    public RemoteTradeAsk Ask { get; }

    /// <summary>Whether the letter for this stop has been sent.</summary>
    internal bool Lettered;

    public override Thing Vehicle => Ask.Shown;
    public override bool Open => Ask.Open;
    protected internal override string? Why { set => Ask.Why = value; }
    public override JobDef Job => TradeByRadioDefOf.PhobosRadio_TradeByRadio;
    protected internal override bool HoldsLine => true;

    public override string WhyNoReach => "PhobosRadioTrade_WhyNoReach".Translate().Resolve();
    public override string WhyNobodyFree => "PhobosRadioTrade_WhyNobodyFree".Translate().Resolve();

    protected internal override string? CalledText(Pawn pawn) =>
        Way == DutyWay.Handheld
            ? "PhobosRadioTrade_CalledHandheld".Translate(pawn.LabelShort.Named("PAWN"), (Station?.LabelShort ?? "?").Named("STATION"), Vehicle.LabelShort.Named("VEHICLE"),
                Ask.Place.LabelCap.Named("PLACE")).Resolve()
            : "PhobosRadioTrade_Called".Translate(pawn.LabelShort.Named("PAWN"), From.Named("STATION"), Vehicle.LabelShort.Named("VEHICLE"),
                Ask.Place.LabelCap.Named("PLACE")).Resolve();

    protected internal override string JoinedText(Pawn pawn)
    {
        if (Seen.Wants("radio.trade-call", pawn, "shared")) Seen.Note("radio.trade-call", pawn, Ask.Place.LabelCap, "shared");
        return "PhobosRadioTrade_Joined".Translate(pawn.LabelShort.Named("PAWN"), Vehicle.LabelShort.Named("VEHICLE"), Ask.Place.LabelCap.Named("PLACE")).Resolve();
    }

    /// <summary>Who may talk trade for the colony: a free colonist (not a slave or a lodger) whose Social is not disabled, as the game's own
    /// negotiators are.</summary>
    protected internal override bool Suits(Pawn pawn) =>
        RadioDuties.Free(pawn) && pawn.skills?.GetSkill(SkillDefOf.Social) is not { TotallyDisabled: true };

    /// <summary>The game's trade price: the best negotiator, whichever way they can be on the radio.</summary>
    protected internal override float Score(Pawn pawn, DutyWay way, Thing? station) =>
        pawn.GetStatValue(StatDefOf.TradePriceImprovement) + (way == DutyWay.Handheld ? HandheldEdge : 0f);

    protected internal override Pawn? BestIn(Caravan caravan) =>
        caravan == Ask.Goods ? null : BestCaravanPawnUtility.FindBestNegotiator(caravan, Ask.Place.Faction, TradePlaces.Trader(Ask.Place)?.TraderKind);

    /// <summary>One call to a town serves every vehicle standing at it.</summary>
    protected internal override bool MayJoin(RadioDuty lead) => lead is TradeDuty trade && trade.Ask.Place == Ask.Place;

    protected internal override void Speak(Pawn pawn)
    {
        Ask.OnTheLine = pawn;
        if (Lettered) return;
        Lettered = true;
        var letter = (ChoiceLetter_PhobosRadioTrade)LetterMaker.MakeLetter(RadioDutiesDefOf.PhobosRadio_TradeByRadio);
        letter.Set(Vehicle, Ask.Place, pawn, From, Ask.UntilTick, Ask.ByHand);
        Find.LetterStack.ReceiveLetter(letter);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioLog_TradeCall".Translate(pawn.LabelShort.Named("PAWN"), Ask.Place.LabelCap.Named("PLACE"),
            Vehicle.LabelShort.Named("VEHICLE")).Resolve());
        if (Seen.Wants("radio.trade-call", pawn, WayKind)) Seen.Note("radio.trade-call", pawn, Ask.Place.LabelCap, WayKind);
    }

    protected internal override void Quiet() => Ask.OnTheLine = null;

    /// <summary>A call the player asked for themselves is over when they hang it up; a run's own stop calls someone else.</summary>
    protected internal override void PlayerHungUp()
    {
        if (Ask.ByHand) Ask.Withdrawn = true;
    }

    /// <summary>Radio 0.140.0: nothing more asked of them for a while, so they are not kept on the line.</summary>
    protected internal override void Tend()
    {
        if (!Ask.Idle || !Ask.Open || Called is not { } pawn) return;
        Ask.Withdrawn = true;
        Messages.Message("PhobosRadioTrade_LetGo".Translate(pawn.LabelShort.Named("PAWN"), Ask.Place.LabelCap.Named("PLACE"),
            Vehicle.LabelShort.Named("VEHICLE")).Resolve(), new LookTargets(pawn), MessageTypeDefOf.SilentInput, false);
    }
}

/// <summary>
/// A colonist's hand-held held open for a duty (Radio 0.146.0; the owner's word of 3 Dec 2026: "if colonists have all the kit necessary on their
/// persons and a relay is near [...] they can do what's required wherever they are"): their own work goes on, as with any call on the go, and the
/// channel on the station carrying it is taken. The duty list starts and ends it. After a load it has no duty, and ends quietly; whoever posted
/// the duty asks again.
/// </summary>
public sealed class DutyCallOnTheGo : RadioCallOnTheGo
{
    static readonly CallNeeds afterALoad = new() { Afar = true, ThroughHome = true, TakesChannel = true };

    internal RadioDuty? duty;
    bool byPlayer;

    public override CallNeeds Needs => duty?.GoNeeds ?? afterALoad;
    public override string Label => "PhobosRadioGo_LabelDuty".Translate((duty?.Vehicle.LabelShort ?? "?").Named("VEHICLE")).Resolve();
    public override bool SaysDropped => false;

    protected internal override string? Holds() => duty is { Open: true } && duty.Called == caller && !caller.Drafted ? null : "";

    protected internal override void HungUp() => byPlayer = true;

    protected internal override void Ended(bool done)
    {
        if (duty != null && duty.Called == caller) RadioDuties.CallEnded(duty, caller, byPlayer);
    }
}
