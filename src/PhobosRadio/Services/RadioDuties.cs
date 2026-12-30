using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Trade;
using Phobos.Framework.Work;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>
/// One list of what vehicles need someone on the radio for (Radio 0.136.0; the owner's card of 1 Dec 2026, "One duty list": the calling, its
/// reasons and its letters written once, so later needs join with no new calling code). Three kinds now:
/// <list type="bullet">
/// <item><b>Trade</b> (<see cref="TradeDuty"/>): a vehicle with nobody aboard at a friendly town. The colony's best negotiator who can reach it is
/// called at once, as a doctor is to a patient (the owner's card: anyone, whatever their work settings; never from sleep, starvation, a fight or
/// the draft).</item>
/// <item><b>Order</b> (Radio 0.146.0): a convoy with nobody aboard that the player ordered somewhere on the world map. Any free colonist sends one with
/// a route kit on its way, and is free again at once; one without it has an operator until it arrives (0.148.0).</item>
/// <item><b>Drive</b>: a station serving a vehicle with nobody working it (Radio 0.12.0), read here by the "Remote operation" work, which still
/// calls by its own work type and priorities.</item>
/// </list>
/// <para>For the first two, whoever is called speaks on their hand-held where they stand, when a station it reaches carries it on (Radio 0.146.0,
/// <see cref="RadioRoutes.OnTheGo"/>, the one gate for calls on the go); else they walk to a station on their map whose radio reaches; or they
/// answer from a caravan whose radio does.</para>
/// <para>Cost: nothing while nothing waits. A waiting duty is looked at every 250 ticks: its called colonist's few checks, and their reach again each
/// game hour. A new choice walks the player's colonists and caravans (cheap checks first), then one relay search per station or caravan with
/// someone able to come, kept a game hour; nothing is allocated otherwise.</para>
/// </summary>
public static class RadioDuties
{
    public const int LookTicks = 250;

    /// <summary>How long a called colonist's reach is trusted before it is worked out again (the agent's figure: a game hour).</summary>
    const int ReachKeepTicks = GenDate.TicksPerHour;

    static readonly List<RadioDuty> duties = new();
    static readonly Dictionary<Pawn, RadioDuty> calledTo = new();

    public static void Clear()
    {
        duties.Clear();
        calledTo.Clear();
    }

    // ---- Drive ----

    /// <summary>The stations on this map serving a vehicle with nobody working them: the drive duties the "Remote operation" work answers.</summary>
    public static IReadOnlyList<Thing> StationsToDrive(Map map) => RadioNet.For(map).StationsWantingOperator;

    /// <summary>Whether this station has a drive duty now.</summary>
    public static bool WantsDriver(Thing station) => RadioNet.For(station.Map).WantsOperator(station);

    // ---- Trades and orders ----

    /// <summary>Why nobody can be called for a trade or an order now, or null: the setting.</summary>
    public static string? TradeRefusal() => RadioMod.Settings.tradeByRadio ? null : "PhobosRadioTrade_SettingOff".Translate().Resolve();

    /// <summary>Takes a trade ask: null when it is on the list (and a colonist is looked for at once), else why not.</summary>
    public static string? Ask(RemoteTradeAsk ask, Func<IReadOnlyList<RelayNode>> farEnds) => Ask(new TradeDuty(ask, farEnds));

    /// <summary>Takes a duty of any kind: null when it is on the list (and a colonist is looked for at once; one on a hand-held may have done it already),
    /// else why not.</summary>
    public static string? Ask(RadioDuty duty)
    {
        if (TradeRefusal() is { } off) return off;
        foreach (RadioDuty old in duties.Where(d => d.Vehicle == duty.Vehicle && d.GetType() == duty.GetType()).ToList())
        {
            if (old is TradeDuty before && duty is TradeDuty after)
            {
                // Radio 0.140.0: a new ask for the same vehicle at the same town (its run begins while the player's own call is open) keeps the
                // colonist already called, who would not sit down again for it.
                before.Ask.Withdrawn = true;
                if (before.Ask.Place == after.Ask.Place && before.Called != null)
                {
                    HandOver(before, after);
                    after.Lettered = before.Lettered;
                }
            }
            Drop(old);
        }
        duties.Add(duty);
        Keep(duty);
        return null;
    }

    /// <summary>The duty this colonist is called to, or null: the job giver's one lookup.</summary>
    public static RadioDuty? CalledTo(Pawn pawn) => calledTo.Count == 0 ? null : calledTo.TryGetValue(pawn, out RadioDuty? duty) ? duty : null;

    /// <summary>The station this colonist is called to sit at, or null: not while they are on the radio by hand-held or from a caravan.</summary>
    public static Thing? DeskOf(Pawn pawn) => CalledTo(pawn) is { Way: DutyWay.Desk, Station: { } station } ? station : null;

    /// <summary>The trade duty for this vehicle, or null.</summary>
    public static TradeDuty? For(Thing? vehicle) =>
        vehicle == null ? null : duties.FirstOrDefault(d => d is TradeDuty && d.Vehicle == vehicle) as TradeDuty;

    /// <summary>Every 250 ticks: drops the duties that are over, keeps someone called for the rest.</summary>
    public static void Look()
    {
        if (duties.Count == 0) return;
        bool off = !RadioMod.Settings.tradeByRadio;
        foreach (RadioDuty duty in duties.ToList())
        {
            // One done while another was looked at is off the list already.
            if (!duties.Contains(duty)) continue;
            if (off) duty.SwitchedOff();
            else duty.Tend();
            if (off || !duty.Open) Drop(duty);
            else Keep(duty);
        }
    }

    /// <summary>The colonist is on the line (seated at the station, or at once on a hand-held or in a caravan), for this duty and those that share
    /// them; what is done at a word is off the list with it.</summary>
    public static void OnLine(RadioDuty duty, Pawn pawn)
    {
        if (duty.Called != pawn) return;
        List<RadioDuty> served = duties.Where(d => d.Follows == duty).ToList();
        served.Add(duty);
        foreach (RadioDuty each in served) Speak(each, pawn);
        foreach (RadioDuty each in served.Where(d => !d.HoldsLine && !d.Open)) Drop(each);
    }

    static void Speak(RadioDuty duty, Pawn pawn)
    {
        duty.OnLine = true;
        duty.Why = null;
        duty.Speak(pawn);
    }

    /// <summary>The colonist left the station (their job ended): off the line until they are back.</summary>
    public static void OffLine(RadioDuty duty, Pawn pawn)
    {
        if (duty.Called != pawn || duty.Way != DutyWay.Desk) return;
        foreach (RadioDuty each in duties)
        {
            if (each != duty && each.Follows != duty) continue;
            each.OnLine = false;
            each.Quiet();
        }
    }

    /// <summary>The colonist's hand-held call for a duty ended: hung up by the player, or its route broke. Someone else is found at the next look; the
    /// one the player hung up on is not taken on their hand-held for it again.</summary>
    internal static void CallEnded(RadioDuty duty, Pawn pawn, bool byPlayer)
    {
        foreach (RadioDuty each in duties.Where(d => d == duty || d.Follows == duty).ToList())
        {
            if (!byPlayer) continue;
            each.HungUp.Add(pawn);
            each.PlayerHungUp();
        }
        if (!byPlayer && duty.Open) SayCannotCome(duty, pawn);
        Release(duty);
    }

    /// <summary>Why the trade window cannot open for this vehicle now, in the player's words, or null.</summary>
    public static string? WhyNoTrade(Thing? vehicle) =>
        WhyNoLine(vehicle) ?? (For(vehicle) is { Ask.CanTrade: false } duty
            ? "PhobosRadioTrade_TownHasNothing".Translate(duty.Ask.Place.LabelCap.Named("PLACE")).Resolve() : null);

    /// <summary>Why nobody is on the line for this vehicle now, in the player's words, or null with someone on it (Radio 0.140.0).</summary>
    public static string? WhyNoLine(Thing? vehicle)
    {
        if (For(vehicle) is not { } duty || !duty.Ask.Open) return "PhobosRadioTrade_NoLongerWaiting".Translate().Resolve();
        if (!duty.OnLine || duty.Called == null)
            return duty.Called != null ? "PhobosRadioTrade_NotYetOnLine".Translate(duty.Called.LabelShort.Named("PAWN")).Resolve()
                : duty.Ask.Why ?? "PhobosRadioTrade_NobodyOnLine".Translate().Resolve();
        return null;
    }

    /// <summary>
    /// Opens the game's own trade window for this vehicle with the colonist on the line as negotiator (the letter's button). Where the town
    /// keeps a shop beside its own trader (D'thorga Framework's town shops; Radio 0.477.0, the owner's card of 15 Dec 2026), a menu asks
    /// whom to trade with, each greyed with its reason when it has nothing to trade.
    /// </summary>
    public static void OpenTrade(Thing? vehicle)
    {
        if (WhyNoTrade(vehicle) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, false);
            return;
        }
        TradeDuty duty = For(vehicle)!;
        // A trader place that is no town (a travelling guild; Radio 0.504.0) sells by itself, with no shops beside it.
        List<Settlement_TraderTracker> sellers = duty.Ask.Town is { } town ? TownSellers.At(town) : new List<Settlement_TraderTracker>();
        if (sellers.Count <= 1)
        {
            OpenTradeWith(duty, null);
            return;
        }
        var options = new List<FloatMenuOption>();
        foreach (Settlement_TraderTracker seller in sellers)
        {
            string label = "PhobosRadioTrade_TradeWith".Translate(TownSellers.Name(seller).Named("SELLER")).Resolve();
            options.Add(seller.CanTradeNow
                ? new FloatMenuOption(label, () => OpenTradeWith(duty, seller))
                : new FloatMenuOption(label + ": " + "PhobosRadioTrade_SellerHasNothing".Translate(TownSellers.Name(seller).Named("SELLER")).Resolve(), null));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    /// <summary>The trade window on one seller at the town (null: its own trader), if the line is still open.</summary>
    static void OpenTradeWith(TradeDuty duty, Settlement_TraderTracker? seller)
    {
        string? why = WhyNoTrade(duty.Ask.Shown);
        if (why == null && seller is { CanTradeNow: false })
            why = "PhobosRadioTrade_SellerHasNothing".Translate(TownSellers.Name(seller).Named("SELLER")).Resolve().CapitalizeFirst();
        if (why != null)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, false);
            return;
        }
        Find.WindowStack.Add(new Dialog_Trade(duty.Called!, duty.Ask.Trader(seller)));
        if (Seen.Wants("radio.trade-window", duty.Called)) Seen.Note("radio.trade-window", duty.Called, duty.Ask.Place.LabelCap);
        if (TownSellers.ShopOf(seller) is { } shop && Seen.Wants("radio.trade-window-shop", duty.Called, shop.defName))
            Seen.Note("radio.trade-window-shop", duty.Called, duty.Ask.Place.LabelCap, shop.defName);
    }

    // ---- Choosing and keeping the colonist ----

    /// <summary>Off the list; a colonist who speaks for another duty too stays on the line for that one.</summary>
    static void Drop(RadioDuty duty)
    {
        duties.Remove(duty);
        if (duty.Called != null && duty.Follows == null && duties.FirstOrDefault(d => d.Follows == duty) is { } next) HandOver(duty, next);
        Release(duty);
    }

    /// <summary>The colonist called for one duty goes on for another, from the same place, with the others they speak for.</summary>
    static void HandOver(RadioDuty from, RadioDuty to)
    {
        to.Follows = from.Follows;
        (to.Called, to.Station, to.FromCaravan, to.Way, to.OnLine, to.ReachTick) =
            (from.Called, from.Station, from.FromCaravan, from.Way, from.OnLine, from.ReachTick);
        if (to is TradeDuty trade) trade.Ask.OnTheLine = to.OnLine ? to.Called : null;
        to.Why = null;
        if (to.Follows == null) calledTo[to.Called!] = to;
        if (CallFor(from) is { } call) call.duty = to;
        foreach (RadioDuty other in duties)
            if (other != to && other.Follows == from) other.Follows = to;
    }

    /// <summary>The hand-held call held for this duty, or null.</summary>
    static DutyCallOnTheGo? CallFor(RadioDuty duty) =>
        duty.Called is { } pawn && RadioCallsOnTheGo.Of(pawn) is DutyCallOnTheGo call && call.duty == duty ? call : null;

    /// <summary>This duty shares the colonist already called for another (Radio 0.140.0).</summary>
    static void Join(RadioDuty duty, RadioDuty lead)
    {
        Pawn pawn = lead.Called!;
        duty.Follows = lead;
        (duty.Called, duty.Station, duty.FromCaravan, duty.Way, duty.ReachTick) =
            (pawn, lead.Station, lead.FromCaravan, lead.Way, Find.TickManager.TicksGame);
        duty.Why = null;
        // Done at a word by someone on the line already: that says it.
        if (!lead.OnLine || duty.HoldsLine) Messages.Message(duty.JoinedText(pawn), new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, false);
        if (!lead.OnLine) return;
        Speak(duty, pawn);
        if (!duty.HoldsLine && !duty.Open) Drop(duty);
    }

    static void Release(RadioDuty duty)
    {
        // Whoever shared the colonist chooses again at their next look.
        foreach (RadioDuty other in duties.Where(d => d.Follows == duty).ToList()) Release(other);
        DutyCallOnTheGo? call = CallFor(duty);
        duty.Follows = null;
        Pawn? pawn = duty.Called;
        if (pawn != null && calledTo.TryGetValue(pawn, out RadioDuty? held) && held == duty) calledTo.Remove(pawn);
        duty.Called = null;
        duty.Station = null;
        duty.FromCaravan = null;
        duty.Way = DutyWay.Desk;
        duty.OnLine = false;
        duty.Quiet();
        // Last, once the duty no longer names them: the call's own ending then has nothing to undo.
        if (call != null) RadioCallsOnTheGo.Release(pawn!);
    }

    static void SayCannotCome(RadioDuty duty, Pawn pawn) =>
        Messages.Message("PhobosRadioTrade_CannotCome".Translate(pawn.LabelShort.Named("PAWN"), duty.Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, false);

    static void Keep(RadioDuty duty)
    {
        int now = Find.TickManager.TicksGame;
        if (duty.Follows is { } lead)
        {
            // The one it shares a colonist with looks after them, and lets this one go with them. Only its own reach is looked at here: two convoys
            // driven by one operator part ways (Radio 0.148.0).
            if (!duty.Moves || now - duty.ReachTick < ReachKeepTicks) return;
            duty.ReachTick = now;
            duty.Reach.Forget((object?)lead.FromCaravan ?? lead.Station!);
            if (ReachesFromPlaceOf(lead, duty)) return;
            Release(duty);
        }
        if (duty.Called is { } pawn)
        {
            bool still = duty.Way switch
            {
                DutyWay.Caravan => duty.FromCaravan is { Spawned: true } caravan && pawn.GetCaravan() == caravan && duty.Suits(pawn) && duty.Able(pawn)
                  && duty.StillIn(caravan, pawn),
                // The call itself is looked at with every call on the go, its route and its reach with it.
                DutyWay.Handheld => CallFor(duty) != null,
                _ => duty.Station is { Spawned: true } station && pawn.Spawned && pawn.Map == station.Map && RadioFlare.Works(station)
                  && (duty.OnLine ? !MustLeave(duty, pawn) : AbleOnMap(duty, pawn) && AbleToWalk(pawn)),
            };
            if (still && duty.Way != DutyWay.Handheld && now - duty.ReachTick >= ReachKeepTicks)
            {
                duty.Reach.Forget((object?)duty.FromCaravan ?? duty.Station!);
                still = duty.FromCaravan != null ? CaravanReaches(duty, duty.FromCaravan) : StationReaches(duty, duty.Station!, duty.Way);
                duty.ReachTick = now;
            }
            if (still) return;
            SayCannotCome(duty, pawn);
            Release(duty);
        }
        Choose(duty, now);
    }

    /// <summary>
    /// The best colonist who can be on the radio for it now, by the duty's own score: on a hand-held that a station carries on, at a desk on a map
    /// with a station that reaches, or in a caravan whose radio does; called, or the reason nobody can be passed on.
    /// </summary>
    static void Choose(RadioDuty duty, int now)
    {
        if (duties.FirstOrDefault(d => d != duty && d.Called != null && d.Follows == null && duty.MayJoin(d)) is { } lead)
        {
            Join(duty, lead);
            return;
        }
        Pawn? best = null;
        Thing? bestStation = null;
        Caravan? bestCaravan = null;
        DutyWay bestWay = DutyWay.Desk;
        float bestScore = float.MinValue;
        bool anyAble = false;
        foreach (Map map in Find.Maps)
        {
            List<Pawn> able = map.mapPawns.FreeColonistsSpawned.Where(p => !calledTo.ContainsKey(p) && AbleOnMap(duty, p)).ToList();
            if (able.Count == 0) continue;
            anyAble = true;
            // Radio 0.146.0 (the owner's word of 3 Dec 2026): on their hand-held where they are, with no walk to a station.
            foreach (Pawn pawn in able)
            {
                if (!duty.MayUse(DutyWay.Handheld)) break;
                float score = duty.Score(pawn, DutyWay.Handheld, null);
                if (score <= bestScore || duty.HungUp.Contains(pawn) || RadioRoutes.OnTheGo(pawn, duty.GoNeeds, out Thing? carrier) != null || carrier == null) continue;
                (best, bestStation, bestCaravan, bestWay, bestScore) = (pawn, carrier, null, DutyWay.Handheld, score);
            }
            able.RemoveAll(p => !AbleToWalk(p));
            if (able.Count == 0) continue;
            foreach (CompRadio radio in RadioNet.For(map).Stations)
            {
                Thing station = radio.parent;
                if (!RadioFlare.Works(station) || !RadioNet.For(map).DeskHasRoom(station) || !StationReaches(duty, station, DutyWay.Desk)) continue;
                foreach (Pawn pawn in able)
                {
                    float score = duty.Score(pawn, DutyWay.Desk, station);
                    if (score <= bestScore || station.IsForbidden(pawn) || !DeskSeats.CanSit(pawn, station)
                        || !pawn.CanReach(station, Verse.AI.PathEndMode.Touch, Danger.Some)) continue;
                    (best, bestStation, bestCaravan, bestWay, bestScore) = (pawn, station, null, DutyWay.Desk, score);
                }
            }
        }
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan.Faction != Faction.OfPlayer) continue;
            Pawn? pawn = duty.BestIn(caravan);
            if (pawn == null || calledTo.ContainsKey(pawn) || !duty.Suits(pawn) || !duty.Able(pawn)) continue;
            anyAble = true;
            float score = duty.Score(pawn, DutyWay.Caravan, null);
            if (score <= bestScore || !CaravanReaches(duty, caravan)) continue;
            (best, bestStation, bestCaravan, bestWay, bestScore) = (pawn, null, caravan, DutyWay.Caravan, score);
        }
        if (best == null)
        {
            duty.Why = anyAble ? duty.WhyNoReach : duty.WhyNobodyFree;
            return;
        }
        (duty.Called, duty.Station, duty.FromCaravan, duty.Way, duty.ReachTick) = (best, bestStation, bestCaravan, bestWay, now);
        duty.Why = null;
        calledTo[best] = duty;
        if (duty.CalledText(best) is { } told)
            Messages.Message(told, new LookTargets(best.Spawned ? best : (WorldObject)bestCaravan!), MessageTypeDefOf.NeutralEvent, false);
        if (bestWay == DutyWay.Desk) return;
        if (bestWay == DutyWay.Handheld && duty.HoldsLine)
            RadioCallsOnTheGo.Start(new DutyCallOnTheGo { duty = duty }, best, bestStation, int.MaxValue);
        OnLine(duty, best);
    }

    /// <summary>A colonist of the player's own: neither a slave nor a lodger.</summary>
    internal static bool Free(Pawn pawn) => pawn.Faction == Faction.OfPlayer && !pawn.IsSlave && !pawn.IsQuestLodger();

    /// <summary>Whether a colonist on a map can be on the radio for it now: theirs to do, free, awake, able to talk and hear, not starving, and not in a
    /// group's plan (a caravan forming, a ritual).</summary>
    static bool AbleOnMap(RadioDuty duty, Pawn pawn) =>
        pawn.IsColonistPlayerControlled && duty.Suits(pawn) && !MustLeave(duty, pawn) && pawn.GetLord() == null;

    /// <summary>Whether they may be sent to a desk: nobody who needs bed rest is (the owner's rule on beds; on their hand-held they may still answer).</summary>
    static bool AbleToWalk(Pawn pawn) => !HealthAIUtility.ShouldSeekMedicalRest(pawn);

    /// <summary>What sends a colonist on the line away, as the card promised (never kept from sleep, food, a fight or the draft): drafted,
    /// no longer able to use a radio for it (downed, asleep, in a mental state), starving or very tired.</summary>
    static bool MustLeave(RadioDuty duty, Pawn pawn) => pawn.Drafted || !duty.Able(pawn) || Spent(pawn);

    /// <summary>Starving or very tired.</summary>
    public static bool Spent(Pawn pawn) =>
        (pawn.needs?.food?.Starving ?? false) || (pawn.needs?.rest is { } rest && rest.CurCategory >= RestCategory.VeryTired);

    /// <summary>Whether any of this station's ends reaches any far end of the duty, through any relays, by the one link budget; or the duty's own other way.</summary>
    internal static bool StationReaches(RadioDuty duty, Thing station, DutyWay way) => duty.AlsoReaches(station, way) || Kept(duty, station, () =>
    {
        if (station.TryGetComp<CompRadio>() is not { } radio || duty.FarEnds() is not { Count: > 0 } targets) return false;
        Map map = station.Map;
        List<RelayNode> relays = RelayNodes.All().ToList();
        foreach (RadioEndpoint end in RadioNet.StationEndpoints(radio, RadioMod.Settings.metresPerCell))
        {
            var from = new RelayNode(end, map.Tile, map.Parent.LabelCap, station, SiteMetres: RelayNode.SiteOf(map.Tile));
            if (RelayNodes.BestChain(new[] { from }, targets, relays, (duty, "PhobosRadioTrade"), duty.ByFaint) != null) return true;
        }
        return false;
    });

    /// <summary>How many duties the colonist called for this one serves, itself among them.</summary>
    public static int SharedBy(RadioDuty lead) => 1 + duties.Count(d => d.Follows == lead);

    /// <summary>Whether someone already called for another duty reaches this one's far end from where they are on the radio.</summary>
    public static bool ReachesFromPlaceOf(RadioDuty lead, RadioDuty duty) =>
        lead.FromCaravan != null ? CaravanReaches(duty, lead.FromCaravan) : lead.Station is { Spawned: true } station && StationReaches(duty, station, lead.Way);

    /// <summary>A reach kept for a game hour, else worked out now and kept.</summary>
    static bool Kept(RadioDuty duty, object from, Func<bool> work) => duty.Reach.Get(from, _ => work());

    /// <summary>The caravan's radio ends, from the vehicles tie-in when it is loaded (its vehicles' sets), else its people's own radios.</summary>
    public static Func<Caravan, IReadOnlyList<RelayNode>> CaravanEnds = caravan => CaravanRadios.Ends(caravan, atRest: caravan.pather is not { MovingNow: true });

    static bool CaravanReaches(RadioDuty duty, Caravan caravan) => Kept(duty, caravan, () =>
    {
        if (CaravanEnds(caravan) is not { Count: > 0 } from || duty.FarEnds() is not { Count: > 0 } targets
            || RelayNodes.BestChain(from, targets, RelayNodes.All().ToList(), (duty, "PhobosRadioTrade"), duty.ByFaint) is not { } found) return false;
        if (found.chain.WorstMarginDb >= duty.CaravanMarginDb) return true;
        // Heard, but not clearly enough for it: its places at the relays go back.
        RelayNodes.LetGo((duty, "PhobosRadioTrade"));
        return false;
    });
}

[DefOf]
public static class RadioDutiesDefOf
{
    public static LetterDef PhobosRadio_TradeByRadio = null!;

    static RadioDutiesDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioDutiesDefOf));
}

/// <summary>
/// The letter that a colonist is on the line for a vehicle at a town (Radio 0.136.0; the owner's card: "Letter, line held"): its button opens
/// the game's own trade window while the line holds, and says why not otherwise. Presentation only: the duty list decides.
/// </summary>
public class ChoiceLetter_PhobosRadioTrade : ChoiceLetter_PhobosOffer
{
    private Thing? vehicle;

    public void Set(Thing forVehicle, WorldObject town, Pawn negotiator, string from, int until, bool byHand)
    {
        vehicle = forVehicle;
        EndsAt(until);
        relatedFaction = town.Faction;
        lookTargets = new LookTargets(negotiator);
        radioMode = true;
        Label = "PhobosRadioTrade_LetterLabel".Translate(town.LabelCap.Named("PLACE"));
        string wait = (until - Find.TickManager.TicksGame).ToStringTicksToPeriod();
        Text = (byHand
            ? "PhobosRadioTrade_LetterTextCalled".Translate(forVehicle.LabelShort.Named("VEHICLE"), town.LabelCap.Named("PLACE"), negotiator.LabelShort.Named("PAWN"),
                from.Named("STATION"), wait.Named("WAIT"))
            : "PhobosRadioTrade_LetterText".Translate(forVehicle.LabelShort.Named("VEHICLE"), town.LabelCap.Named("PLACE"), negotiator.LabelShort.Named("PAWN"),
                from.Named("STATION"), wait.Named("WAIT"))).Resolve();
    }

    /// <summary>While its trade is on the list, the trade's own end: the stop's wait may have been changed since the letter (Radio 0.140.0).</summary>
    protected override int MovingEnd => RadioDuties.For(vehicle)?.Ask.UntilTick ?? -1;

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            // The trade window opens and the letter stays, for as long as the line holds.
            yield return Answer("PhobosRadioTrade_LetterTrade".Translate(), () => RadioDuties.OpenTrade(vehicle), RadioDuties.WhyNoTrade(vehicle), keepsLetter: true);
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref vehicle, "PhobosRadioTrade_Vehicle");
        LoadOldEnd("PhobosRadioTrade_Until");
    }
}

/// <summary>Looks at the trade duties every 250 ticks (Radio 0.136.0). Saves nothing: the vehicles ask again after a load.</summary>
public class GameComponent_PhobosRadioDuties : GameComponent
{
    public GameComponent_PhobosRadioDuties(Game game) { }

    public override void StartedNewGame() => RadioDuties.Clear();

    public override void LoadedGame() => RadioDuties.Clear();

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % RadioDuties.LookTicks == 131) RadioDuties.Look();
    }
}
