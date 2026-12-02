using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Trade;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>
/// A trade at a town that a vehicle with nobody aboard needs someone on the radio for (Radio 0.136.0; docs/development/autonomous-vehicles.md,
/// step 11): the ask, the far ends the call may reach (the town's radio, the vehicle's), and who is called, from where. Not saved: the vehicle
/// asks again after a load.
/// </summary>
public sealed class TradeDuty
{
    public TradeDuty(RemoteTradeAsk ask, Func<IReadOnlyList<RelayNode>> farEnds)
    {
        Ask = ask;
        FarEnds = farEnds;
    }

    public RemoteTradeAsk Ask { get; }

    /// <summary>The ends a negotiator's radio may reach for this trade, worked out when asked.</summary>
    public Func<IReadOnlyList<RelayNode>> FarEnds { get; }

    /// <summary>The colonist called, the station they work it from (null in a caravan), and their caravan (null on a map).</summary>
    public Pawn? Called { get; internal set; }
    public Thing? Station { get; internal set; }
    public Caravan? FromCaravan { get; internal set; }

    /// <summary>Whether the colonist is on the line now: seated at the station, or at once in a caravan.</summary>
    public bool OnLine { get; internal set; }

    /// <summary>
    /// The duty whose colonist speaks for this one too (Radio 0.140.0; docs/development/town-help-by-radio.md): one call to a town serves every
    /// vehicle standing at it. Who is called and whether they are on the line are then that one's, copied here; null for a duty with its own.
    /// </summary>
    public TradeDuty? Follows { get; internal set; }

    /// <summary>When the called colonist's reach was last worked out.</summary>
    internal int ReachTick = -1;

    /// <summary>Whether the letter for this stop has been sent.</summary>
    internal bool Lettered;

    /// <summary>Each station's or caravan's reach for this trade: kept a game hour, in the Framework's shared tick cache.</summary>
    internal readonly Phobos.Framework.Persistence.TickCache<object, bool> Reach = new(GenDate.TicksPerHour, 32);

    public Thing Vehicle => Ask.Shown;
}

/// <summary>
/// One list of what vehicles need someone on the radio for (Radio 0.136.0; the owner's card of 1 Dec 2026, "One duty list": the calling, its
/// reasons and its letters written once, so later needs join with no new calling code). Two kinds now:
/// <list type="bullet">
/// <item><b>Trade</b>: a vehicle with nobody aboard at a friendly town. The colony's best negotiator who can reach it is called at once, as a
/// doctor is to a patient (the owner's card: anyone, whatever their work settings; never from sleep, starvation, a fight or the draft), from
/// any map of the player's with a station whose radio reaches the town's radio or the vehicle's, or from a caravan whose radio does.</item>
/// <item><b>Drive</b>: a station serving a vehicle with nobody working it (Radio 0.12.0), read here by the "Remote operation" work, which still
/// calls by its own work type and priorities.</item>
/// </list>
/// <para>Cost: nothing while no trade waits. A waiting trade is looked at every 250 ticks: its called colonist's few checks, and their reach
/// again each game hour. A new choice walks the player's colonists and caravans (cheap checks first), then one relay search per station or
/// caravan with someone able to come; nothing is allocated otherwise.</para>
/// </summary>
public static class RadioDuties
{
    public const int LookTicks = 250;

    /// <summary>How long a called colonist's reach is trusted before it is worked out again (the agent's figure: a game hour).</summary>
    const int ReachKeepTicks = GenDate.TicksPerHour;

    static readonly List<TradeDuty> trades = new();
    static readonly Dictionary<Pawn, TradeDuty> calledTo = new();

    public static void Clear()
    {
        trades.Clear();
        calledTo.Clear();
    }

    public static IReadOnlyList<TradeDuty> Trades => trades;

    // ---- Drive ----

    /// <summary>The stations on this map serving a vehicle with nobody working them: the drive duties the "Remote operation" work answers.</summary>
    public static IReadOnlyList<Thing> StationsToDrive(Map map) => RadioNet.For(map).StationsWantingOperator;

    /// <summary>Whether this station has a drive duty now.</summary>
    public static bool WantsDriver(Thing station) => RadioNet.For(station.Map).WantsOperator(station);

    // ---- Trade ----

    /// <summary>Why no trade by radio can be asked for now, or null: the setting.</summary>
    public static string? TradeRefusal() => RadioMod.Settings.tradeByRadio ? null : "PhobosRadioTrade_SettingOff".Translate().Resolve();

    /// <summary>Takes a trade ask: null when it is on the list (and a colonist is looked for at once), else why not.</summary>
    public static string? Ask(RemoteTradeAsk ask, Func<IReadOnlyList<RelayNode>> farEnds)
    {
        if (TradeRefusal() is { } off) return off;
        var duty = new TradeDuty(ask, farEnds);
        foreach (TradeDuty old in trades.Where(d => d.Vehicle == ask.Shown).ToList())
        {
            // Radio 0.140.0: a new ask for the same vehicle at the same town (its run begins while the player's own call is open) keeps the
            // colonist already called, who would not sit down again for it.
            old.Ask.Withdrawn = true;
            if (old.Ask.Town == ask.Town && old.Called != null)
            {
                HandOver(old, duty);
                duty.Lettered = old.Lettered;
            }
            Drop(old);
        }
        trades.Add(duty);
        Keep(duty);
        return null;
    }

    /// <summary>The trade duty this colonist is called to, or null: the job giver's one lookup.</summary>
    public static TradeDuty? CalledTo(Pawn pawn) => calledTo.Count == 0 ? null : calledTo.TryGetValue(pawn, out TradeDuty? duty) ? duty : null;

    /// <summary>The trade duty for this vehicle, or null.</summary>
    public static TradeDuty? For(Thing? vehicle) => vehicle == null ? null : trades.FirstOrDefault(d => d.Vehicle == vehicle);

    /// <summary>Every 250 ticks: drops the trades that are over, keeps someone called for the rest.</summary>
    public static void Look()
    {
        for (int i = trades.Count - 1; i >= 0; i--)
        {
            TradeDuty duty = trades[i];
            if (duty.Ask.Idle && duty.Ask.Open && duty.Called is { } pawn)
            {
                // Radio 0.140.0: nothing more asked of them for a while, so they are not kept at the desk.
                duty.Ask.Withdrawn = true;
                Messages.Message("PhobosRadioTrade_LetGo".Translate(pawn.LabelShort.Named("PAWN"), duty.Ask.Town.LabelCap.Named("PLACE"),
                    duty.Vehicle.LabelShort.Named("VEHICLE")).Resolve(), new LookTargets(pawn), MessageTypeDefOf.SilentInput, false);
            }
            if (!duty.Ask.Open || !RadioMod.Settings.tradeByRadio) Drop(duty);
            else Keep(duty);
        }
    }

    /// <summary>The colonist is seated at the station (or in a caravan, at once): they are on the line, and the letter goes out once.</summary>
    public static void OnLine(TradeDuty duty, Pawn pawn)
    {
        if (duty.Called != pawn) return;
        Speak(duty, pawn);
        foreach (TradeDuty other in trades.Where(d => d.Follows == duty).ToList()) Speak(other, pawn);
    }

    static void Speak(TradeDuty duty, Pawn pawn)
    {
        duty.OnLine = true;
        duty.Ask.OnTheLine = pawn;
        duty.Ask.Why = null;
        if (duty.Lettered) return;
        duty.Lettered = true;
        string from = duty.Station?.LabelShort ?? duty.FromCaravan?.LabelCap ?? "";
        var letter = (ChoiceLetter_PhobosRadioTrade)LetterMaker.MakeLetter(RadioDutiesDefOf.PhobosRadio_TradeByRadio);
        letter.Set(duty.Vehicle, duty.Ask.Town, pawn, from, duty.Ask.UntilTick, duty.Ask.ByHand);
        Find.LetterStack.ReceiveLetter(letter);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioLog_TradeCall".Translate(pawn.LabelShort.Named("PAWN"), duty.Ask.Town.LabelCap.Named("PLACE"),
            duty.Vehicle.LabelShort.Named("VEHICLE")).Resolve());
        if (Seen.Wants("radio.trade-call", pawn, duty.Station != null ? "station" : "caravan"))
            Seen.Note("radio.trade-call", pawn, duty.Ask.Town.LabelCap, duty.Station != null ? "station" : "caravan");
    }

    /// <summary>The colonist left the station (their job ended): off the line until they are back.</summary>
    public static void OffLine(TradeDuty duty, Pawn pawn)
    {
        if (duty.Called != pawn || duty.Station == null) return;
        foreach (TradeDuty each in trades)
        {
            if (each != duty && each.Follows != duty) continue;
            each.OnLine = false;
            each.Ask.OnTheLine = null;
        }
    }

    /// <summary>Why the trade window cannot open for this vehicle now, in the player's words, or null.</summary>
    public static string? WhyNoTrade(Thing? vehicle) =>
        WhyNoLine(vehicle) ?? (For(vehicle) is { Ask.CanTrade: false } duty
            ? "PhobosRadioTrade_TownHasNothing".Translate(duty.Ask.Town.LabelCap.Named("PLACE")).Resolve() : null);

    /// <summary>Why nobody is on the line for this vehicle now, in the player's words, or null with someone on it (Radio 0.140.0).</summary>
    public static string? WhyNoLine(Thing? vehicle)
    {
        if (For(vehicle) is not { } duty || !duty.Ask.Open) return "PhobosRadioTrade_NoLongerWaiting".Translate().Resolve();
        if (!duty.OnLine || duty.Called == null)
            return duty.Called != null ? "PhobosRadioTrade_NotYetOnLine".Translate(duty.Called.LabelShort.Named("PAWN")).Resolve()
                : duty.Ask.Why ?? "PhobosRadioTrade_NobodyOnLine".Translate().Resolve();
        return null;
    }

    /// <summary>Opens the game's own trade window for this vehicle with the colonist on the line as negotiator (the letter's button).</summary>
    public static void OpenTrade(Thing? vehicle)
    {
        if (WhyNoTrade(vehicle) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, false);
            return;
        }
        TradeDuty duty = For(vehicle)!;
        Find.WindowStack.Add(new Dialog_Trade(duty.Called!, duty.Ask.Trader()));
        if (Seen.Wants("radio.trade-window", duty.Called)) Seen.Note("radio.trade-window", duty.Called, duty.Ask.Town.LabelCap);
    }

    // ---- Choosing and keeping the colonist ----

    /// <summary>Off the list; a colonist who speaks for another vehicle at the town too stays on the line for that one.</summary>
    static void Drop(TradeDuty duty)
    {
        trades.Remove(duty);
        if (duty.Called != null && duty.Follows == null && trades.FirstOrDefault(d => d.Follows == duty) is { } next) HandOver(duty, next);
        Release(duty);
    }

    /// <summary>The colonist called for one duty goes on for another at the same town, at the same desk, with the others they speak for.</summary>
    static void HandOver(TradeDuty from, TradeDuty to)
    {
        to.Follows = from.Follows;
        (to.Called, to.Station, to.FromCaravan, to.OnLine, to.ReachTick) = (from.Called, from.Station, from.FromCaravan, from.OnLine, from.ReachTick);
        to.Ask.OnTheLine = to.OnLine ? to.Called : null;
        to.Ask.Why = null;
        if (to.Follows == null) calledTo[to.Called!] = to;
        foreach (TradeDuty other in trades)
            if (other != to && other.Follows == from) other.Follows = to;
    }

    /// <summary>This duty shares the colonist already called to the town for another vehicle there (Radio 0.140.0).</summary>
    static void Join(TradeDuty duty, TradeDuty lead)
    {
        Pawn pawn = lead.Called!;
        duty.Follows = lead;
        (duty.Called, duty.Station, duty.FromCaravan) = (pawn, lead.Station, lead.FromCaravan);
        duty.Ask.Why = null;
        Messages.Message("PhobosRadioTrade_Joined".Translate(pawn.LabelShort.Named("PAWN"), duty.Vehicle.LabelShort.Named("VEHICLE"),
            duty.Ask.Town.LabelCap.Named("PLACE")).Resolve(), new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, false);
        if (Seen.Wants("radio.trade-call", pawn, "shared")) Seen.Note("radio.trade-call", pawn, duty.Ask.Town.LabelCap, "shared");
        if (lead.OnLine) Speak(duty, pawn);
    }

    static void Release(TradeDuty duty)
    {
        // Whoever shared the colonist chooses again at their next look.
        foreach (TradeDuty other in trades.Where(d => d.Follows == duty).ToList()) Release(other);
        duty.Follows = null;
        if (duty.Called != null && calledTo.TryGetValue(duty.Called, out TradeDuty? held) && held == duty) calledTo.Remove(duty.Called);
        duty.Called = null;
        duty.Station = null;
        duty.FromCaravan = null;
        duty.OnLine = false;
        duty.Ask.OnTheLine = null;
    }

    static void Keep(TradeDuty duty)
    {
        // The one it shares a colonist with looks after them, and lets this one go with them.
        if (duty.Follows != null) return;
        int now = Find.TickManager.TicksGame;
        if (duty.Called is { } pawn)
        {
            bool still = duty.FromCaravan != null
                ? duty.FromCaravan.Spawned && pawn.GetCaravan() == duty.FromCaravan && AbleInCaravan(pawn)
                : duty.Station is { Spawned: true } station && pawn.Spawned && pawn.Map == station.Map && RadioFlare.Works(station)
                  && (duty.OnLine ? !MustLeave(pawn) : AbleOnMap(pawn));
            if (still && now - duty.ReachTick >= ReachKeepTicks)
            {
                duty.Reach.Forget((object?)duty.FromCaravan ?? duty.Station!);
                still = duty.FromCaravan != null ? CaravanReaches(duty, duty.FromCaravan) : StationReaches(duty, duty.Station!);
                duty.ReachTick = now;
            }
            if (still) return;
            Messages.Message("PhobosRadioTrade_CannotCome".Translate(pawn.LabelShort.Named("PAWN"), duty.Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
                new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, false);
            Release(duty);
        }
        Choose(duty, now);
    }

    /// <summary>
    /// The best negotiator who can come now (the game's trade price), on a map with a station that reaches, or in a caravan whose radio does;
    /// called, or the reason nobody can be in the ask.
    /// </summary>
    static void Choose(TradeDuty duty, int now)
    {
        if (trades.FirstOrDefault(d => d != duty && d.Called != null && d.Follows == null && d.Ask.Town == duty.Ask.Town) is { } lead)
        {
            Join(duty, lead);
            return;
        }
        Pawn? best = null;
        Thing? bestStation = null;
        Caravan? bestCaravan = null;
        float bestPrice = float.MinValue;
        bool anyAble = false;
        foreach (Map map in Find.Maps)
        {
            List<Pawn> able = map.mapPawns.FreeColonistsSpawned.Where(p => AbleOnMap(p) && !calledTo.ContainsKey(p)).ToList();
            if (able.Count == 0) continue;
            anyAble = true;
            foreach (CompRadio radio in RadioNet.For(map).Stations)
            {
                Thing station = radio.parent;
                if (!RadioFlare.Works(station) || !RadioNet.For(map).DeskHasRoom(station) || !StationReaches(duty, station)) continue;
                foreach (Pawn pawn in able)
                {
                    float price = pawn.GetStatValue(StatDefOf.TradePriceImprovement);
                    if (price <= bestPrice || station.IsForbidden(pawn) || !RadioSeats.CanSit(pawn, station)
                        || !pawn.CanReach(station, Verse.AI.PathEndMode.Touch, Danger.Some)) continue;
                    (best, bestStation, bestCaravan, bestPrice) = (pawn, station, null, price);
                }
            }
        }
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan.Faction != Faction.OfPlayer || caravan == duty.Ask.Goods) continue;
            Pawn? pawn = BestCaravanPawnUtility.FindBestNegotiator(caravan, duty.Ask.Town.Faction, duty.Ask.Town.TraderKind);
            if (pawn == null || calledTo.ContainsKey(pawn) || !AbleInCaravan(pawn)) continue;
            anyAble = true;
            float price = pawn.GetStatValue(StatDefOf.TradePriceImprovement);
            if (price <= bestPrice || !CaravanReaches(duty, caravan)) continue;
            (best, bestStation, bestCaravan, bestPrice) = (pawn, null, caravan, price);
        }
        if (best == null)
        {
            duty.Ask.Why = (anyAble ? "PhobosRadioTrade_WhyNoReach" : "PhobosRadioTrade_WhyNobodyFree").Translate().Resolve();
            return;
        }
        duty.Called = best;
        duty.Station = bestStation;
        duty.FromCaravan = bestCaravan;
        duty.ReachTick = now;
        duty.Ask.Why = null;
        calledTo[best] = duty;
        string from = bestStation?.LabelShort ?? bestCaravan!.LabelCap;
        Messages.Message("PhobosRadioTrade_Called".Translate(best.LabelShort.Named("PAWN"), from.Named("STATION"), duty.Vehicle.LabelShort.Named("VEHICLE"),
            duty.Ask.Town.LabelCap.Named("PLACE")).Resolve(), new LookTargets(best.Spawned ? best : (WorldObject)bestCaravan!), MessageTypeDefOf.NeutralEvent, false);
        if (bestCaravan != null) OnLine(duty, best);
    }

    /// <summary>Whether a colonist on a map can be called now: free, awake, able to talk, hear and be social, not starving, not in a group's
    /// plan (a caravan forming, a ritual), not needing bed rest.</summary>
    static bool AbleOnMap(Pawn pawn) =>
        pawn.IsColonistPlayerControlled && Negotiates(pawn) && !MustLeave(pawn) && pawn.GetLord() == null && !HealthAIUtility.ShouldSeekMedicalRest(pawn);

    /// <summary>What sends a colonist on the line away, as the card promised (never kept from sleep, food, a fight or the draft): drafted,
    /// no longer able to use a radio by voice (downed, asleep, in a mental state), starving or very tired.</summary>
    static bool MustLeave(Pawn pawn) =>
        pawn.Drafted || !RadioUsers.Able(pawn) || (pawn.needs?.food?.Starving ?? false)
        || (pawn.needs?.rest is { } rest && rest.CurCategory >= RestCategory.VeryTired);

    /// <summary>Whether a colonist in a caravan can be on the line: able to talk, hear and be social.</summary>
    static bool AbleInCaravan(Pawn pawn) => pawn.Faction == Faction.OfPlayer && RadioUsers.Able(pawn) && Negotiates(pawn);

    /// <summary>Who may talk trade for the colony: a free colonist (not a slave or a lodger) whose Social is not disabled, as the game's own
    /// negotiators are.</summary>
    static bool Negotiates(Pawn pawn) =>
        !pawn.IsSlave && !pawn.IsQuestLodger() && pawn.skills?.GetSkill(SkillDefOf.Social) is not { TotallyDisabled: true };

    /// <summary>Whether any of this station's ends reaches any far end of the duty, through any relays, by the one link budget.</summary>
    static bool StationReaches(TradeDuty duty, Thing station) => Kept(duty, station, () =>
    {
        if (station.TryGetComp<CompRadio>() is not { } radio || duty.FarEnds() is not { Count: > 0 } targets) return false;
        Map map = station.Map;
        List<RelayNode> relays = RelayNodes.All().ToList();
        foreach (RadioEndpoint end in RadioNet.StationEndpoints(radio, RadioMod.Settings.metresPerCell))
        {
            var from = new RelayNode(end, map.Tile, map.Parent.LabelCap, station, SiteMetres: RelayNode.SiteOf(map.Tile));
            if (RelayNodes.BestChain(from, targets, relays, (duty, "PhobosRadioTrade")) != null) return true;
        }
        return false;
    });

    /// <summary>A reach kept for a game hour, else worked out now and kept.</summary>
    static bool Kept(TradeDuty duty, object from, Func<bool> work) => duty.Reach.Get(from, _ => work());

    /// <summary>The caravan's radio ends, from the vehicles tie-in when it is loaded (its vehicles' sets), else its best hand-held.</summary>
    public static Func<Caravan, IReadOnlyList<RelayNode>> CaravanEnds = caravan =>
        CaravanRadios.BestHandheld(caravan) is { } handheld
            ? new[] { new RelayNode(RadioEndpoint.BuiltIn(handheld.parent, IntVec3.Zero, handheld), caravan.Tile, caravan.LabelCap, caravan, SiteMetres: RelayNode.SiteOf(caravan.Tile)) }
            : Array.Empty<RelayNode>();

    static bool CaravanReaches(TradeDuty duty, Caravan caravan) => Kept(duty, caravan, () =>
        CaravanEnds(caravan) is { Count: > 0 } from && duty.FarEnds() is { Count: > 0 } targets
        && RelayNodes.BestChain(from, targets, RelayNodes.All().ToList(), (duty, "PhobosRadioTrade")) != null);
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
public class ChoiceLetter_PhobosRadioTrade : ChoiceLetter
{
    private Thing? vehicle;
    private int untilTick;

    public void Set(Thing forVehicle, Settlement town, Pawn negotiator, string from, int until, bool byHand)
    {
        vehicle = forVehicle;
        untilTick = until;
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
    private bool Expired => Find.TickManager.TicksGame >= (RadioDuties.For(vehicle)?.Ask.UntilTick ?? untilTick);

    public override bool CanShowInLetterStack => base.CanShowInLetterStack && !Expired;

    public override IEnumerable<DiaOption> Choices
    {
        get
        {
            if (ArchivedOnly || Expired)
            {
                yield return Option_Close;
                yield break;
            }
            var trade = new DiaOption("PhobosRadioTrade_LetterTrade".Translate())
            {
                action = () => RadioDuties.OpenTrade(vehicle),
                resolveTree = true,
            };
            if (RadioDuties.WhyNoTrade(vehicle) is { } why) trade.Disable(why);
            yield return trade;
            yield return Option_Postpone;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref vehicle, "PhobosRadioTrade_Vehicle");
        Scribe_Values.Look(ref untilTick, "PhobosRadioTrade_Until");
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
