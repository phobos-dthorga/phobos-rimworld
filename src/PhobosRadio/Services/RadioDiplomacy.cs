using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Framework.Trade;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Calling another faction on the radio from a station's desk (Radio 0.53.0; docs/development/radio-comms-console.md, shape S2; the owner's
/// cards of 27 Nov 2026). Only factions whose settlement the colony's stations reach, through relays, by the one link budget
/// (<see cref="FactionDoctors.ReachToTalk"/>), and only those who talk on the radio. The game's comms console is untouched and still reaches
/// every faction. What a radio call brings, the owner's picks: help from the settlement in reach comes sooner (B1); a clean line costs less
/// goodwill (B2); check-ins earn a little (B5); a QSL card for the first call (B6). What it costs: a seat and a channel; on a marginal line
/// one request in four is misheard, the goodwill spent; and a hostile settlement that hears a trader asked for may ambush it on its way.
/// The game's own cooldowns are shared, so a request by radio and one by console cannot both be made. Every figure is in the rules Def.
/// </summary>
public static class RadioDiplomacy
{
    /// <summary>What the game's console charges for these, in goodwill (FactionDialogMaker): the radio's price on any line but a clean one.</summary>
    public const int ConsoleTraderGoodwill = 15;
    public const int ConsoleAidGoodwill = 25;
    /// <summary>The game's own waits between requests to one faction, in ticks (FactionDialogMaker).</summary>
    const int TraderRequestWaitTicks = 240000;
    const int AidRequestWaitTicks = 60000;
    /// <summary>The game's fixed wait for a requested trader caravan, in ticks: the radio's is never longer.</summary>
    public const int ConsoleTraderArrivalTicks = 120000;
    /// <summary>The least a caravan takes to set out and arrive, however close the settlement (authored: an hour).</summary>
    const int LeastArrivalTicks = 2500;

    /// <summary>This faction's settlement the colony's stations reach, and how well, or null.</summary>
    public static FactionDoctorLink? Reach(Map map, Faction faction) =>
        FactionDoctors.Talks(faction) ? FactionDoctors.ReachToTalk(map, map.Tile, () => FactionDoctors.CallEnds(map), faction) : null;

    /// <summary>
    /// This faction's settlement reached for a request (Radio 0.89.0): by voice as <see cref="Reach"/>, or else directly by weak-signal digital
    /// from a station that can send it (docs/development/radio-hf-upgrades.md: requests and the logbook, never talk). The call menu and the
    /// call itself use this; everything that talks uses <see cref="Reach"/>. Radio 0.137.0: before digital, by Morse from a station with a key,
    /// when <paramref name="caller"/> is practised enough to key it.
    /// </summary>
    public static FactionDoctorLink? RequestReach(Map map, Faction faction, Pawn? caller)
    {
        // Radio 0.138.0 (HP4): a hostile faction too, to parley, where the setting allows it.
        bool talks = FactionDoctors.Talks(faction);
        if (!talks && !RadioParley.Answers(faction)) return null;
        // Radio 0.555.0 (WL18): a cable first, where one leads to them: as clear as a call can be, and nobody overhears it.
        if (CableWays.Reach(map, faction) is { } cable) return cable;
        FactionDoctorLink? link = BestReach(map, faction, caller);
        // Radio 0.138.0 (HP1): an antenna carries one call at a time, so one somebody is on is passed over for the next best.
        if (link != null && RadioOnAir.Blocking(map, link, caller) != null)
        {
            link = FactionDoctors.ReachAround(map, faction, ByFor(caller), caller);
            if (link != null && Seen.Wants("radio.next-antenna", link.Our?.Thing)) Seen.Note("radio.next-antenna", link.Our?.Thing, link.Our?.AntennaLabel);
        }
        // Radio 0.132.0 (EM5): where neither voice nor direct digital reaches, an open bounce off an object in orbit does.
        return link ?? (talks ? RadioEme.ReachFor(map, faction) : null);
    }

    /// <summary>
    /// The same, going out only through <paramref name="through"/> (Radio 0.250.1, MC11; docs/development/radio-menus-clear.md): the stations a call
    /// from a desk or a hand-held can pass into (<see cref="RadioRoutes.Carriers"/>), so that what a call menu says is the way the call goes. The
    /// colony's best line where it starts at one of them, as before (the usual case, kept a while); else the best among them; null when none of
    /// them reaches. Cost: the second search only where the best line starts elsewhere, kept as <see cref="FactionDoctors.ReachAround"/> keeps it.
    /// </summary>
    public static FactionDoctorLink? RequestReachThrough(Map map, Faction faction, Pawn? caller, ICollection<Thing> through)
    {
        FactionDoctorLink? best = RequestReach(map, faction, caller);
        if (best == null || GoesThrough(best, through)) return best;
        FactionDoctorLink? link = FactionDoctors.ReachAround(map, faction, ByFor(caller), caller, through);
        string seen = link == null ? "None" : "Other";
        if (Seen.Wants("radio.call-through", best.Our?.Thing, seen)) Seen.Note("radio.call-through", best.Our?.Thing, faction.Name, seen);
        return link;
    }

    /// <summary>Whether a line starts at one of these stations (a line with no station of ours at its start, as a bounce may be, counts).</summary>
    public static bool GoesThrough(FactionDoctorLink link, ICollection<Thing> through) => link.Our?.Thing is not { } station || through.Contains(station);

    static ReachBy ByFor(Pawn? caller) => RadioMorse.Practised(caller) ? ReachBy.MorseThenDigital : ReachBy.Digital;

    static FactionDoctorLink? BestReach(Map map, Faction faction, Pawn? caller) => FactionDoctors.Talks(faction)
        ? FactionDoctors.ReachToTalk(map, map.Tile, () => FactionDoctors.CallEnds(map), faction, ByFor(caller))
        // No bargaining by weak-signal digital: it carries a few words at a time.
        : FactionDoctors.ReachToParley(map, faction, RadioMorse.Practised(caller) ? ReachBy.MorseThenDigital : ReachBy.Voice);

    /// <summary>Who is on the one antenna that would reach this faction (Radio 0.138.0, HP1), and what it is called; null when that is not why.</summary>
    public static (Pawn Who, string Antenna)? WaitsFor(Map map, Faction faction, Pawn? caller) =>
        FactionDoctors.Talks(faction) && BestReach(map, faction, caller) is { } link && RadioOnAir.Blocking(map, link, caller) is { } who
            ? (who, link.Our!.AntennaLabel)
            : null;

    static readonly Phobos.Framework.Persistence.TickCache<Map, List<FactionDoctorLink>> inReach = new(InReachKeepTicks, 8);
    /// <summary>How long the list is kept, in ticks (Radio 0.137.0: a rare tick, as each faction's own answer is kept and refreshed in turn).</summary>
    const int InReachKeepTicks = 250;

    /// <summary>
    /// The settlement each faction that talks on the radio has in reach of this map's stations, one a faction, each worked out about once a game
    /// hour (Radio 0.54.0): what the logbook's "Settlements in reach" and the world map's contact arcs both show.
    /// </summary>
    public static IReadOnlyList<FactionDoctorLink> InReach(Map map)
    {
        if (inReach.TryGet(map, out List<FactionDoctorLink> held)) return held;
        var links = new List<FactionDoctorLink>();
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
            if (!faction.IsPlayer && Reach(map, faction) is { } link) links.Add(link);
        inReach.Set(map, links);
        return links;
    }

    /// <summary>
    /// The colony a call's requests go to (Radio 0.92.0; docs/development/radio-vehicle-hf.md, slice 2): the map the caller is on when it is a home or
    /// has a station of its own, else (on the road, in the air, at a camp) the colony nearest them; null with no colony.
    /// </summary>
    public static Map? HomeFor(Pawn negotiator)
    {
        // Radio 0.141.0: a call a colony's station carries for someone elsewhere is that colony's.
        if (RadioCallsOnTheGo.Of(negotiator)?.carrier?.MapHeld is { } carrying && WorldPlaces.PlayersPlace(carrying)) return carrying;
        if (negotiator.MapHeld is { } here && (WorldPlaces.PlayersPlace(here) || RadioNet.For(here).Stations.Count > 0)) return here;
        PlanetTile from = RemoteReach.TileOf(negotiator);
        Map? nearest = null;
        float least = float.MaxValue;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map)) continue;
            float tiles = from.Valid ? WorldPlaces.TilesApart(from, map.Tile) : 0f;
            if (nearest != null && tiles >= least) continue;
            nearest = map;
            least = tiles;
        }
        return nearest;
    }

    /// <summary>How good a line is, by the link's margin.</summary>
    public static LinkOutcome Line(FactionDoctorLink link) => RadioRulesDef.Current.MarginBands.Classify(link.MarginDb);

    /// <summary>The goodwill a request costs over this line (B2): less on a clean one, the console's price otherwise.</summary>
    public static int TraderGoodwill(FactionDoctorLink link) => SpeechLines.Goodwill(link, RadioRulesDef.Current.radioTraderGoodwillClean, ConsoleTraderGoodwill);
    public static int AidGoodwill(FactionDoctorLink link) => SpeechLines.Goodwill(link, RadioRulesDef.Current.radioAidGoodwillClean, ConsoleAidGoodwill);

    // ---- What may be asked ----

    /// <summary>Why a trader caravan cannot be asked for now, in the player's words, or null: the game's own conditions.</summary>
    public static string? TraderRefusal(Map map, Faction faction) => TraderRefusal(map, faction, null);

    /// <summary>
    /// The same for one kind of caravan (Radio 0.503.0): a merchant of ours that says a faction at peace may be asked for one
    /// (<see cref="PhobosMerchantExtension.neutralMayAsk"/>; the owner's card of 16 Dec 2026, "Request by radio") may be asked of a faction
    /// that is not at war with the colony, not only of an ally. Null asks for any kind, an ally's.
    /// </summary>
    public static string? TraderRefusal(Map map, Faction faction, TraderKindDef? kind)
    {
        if (faction.PlayerRelationKind != FactionRelationKind.Ally && !(faction.PlayerRelationKind == FactionRelationKind.Neutral && AskedAtPeace(kind)))
            return "MustBeAlly".Translate();
        if (!faction.def.allowedArrivalTemperatureRange.ExpandedBy(-4f).Includes(map.mapTemperature.SeasonalTemp)) return "BadTemperature".Translate();
        int wait = faction.lastTraderRequestTick + TraderRequestWaitTicks - Find.TickManager.TicksGame;
        return wait > 0 ? "WaitTime".Translate(wait.ToStringTicksToPeriod()) : null;
    }

    /// <summary>Whether this kind of caravan may be asked of a faction at peace, not only of an ally (Radio 0.503.0).</summary>
    public static bool AskedAtPeace(TraderKindDef? kind) => kind is { requestable: true } && PhobosMerchantExtension.Of(kind)?.neutralMayAsk == true;

    /// <summary>Why military aid cannot be asked for now, or null: the game's own conditions.</summary>
    public static string? AidRefusal(Map map, Faction faction)
    {
        if (faction.PlayerRelationKind != FactionRelationKind.Ally) return "MustBeAlly".Translate();
        if (!faction.def.allowedArrivalTemperatureRange.ExpandedBy(-4f).Includes(map.mapTemperature.SeasonalTemp)) return "BadTemperature".Translate();
        int wait = faction.lastMilitaryAidRequestTick + AidRequestWaitTicks - Find.TickManager.TicksGame;
        if (wait > 0) return "WaitTime".Translate(wait.ToStringTicksToPeriod());
        if (NeutralGroupIncidentUtility.AnyBlockingHostileLord(map, faction)) return "HostileVisitorsPresent".Translate();
        return (int)faction.def.techLevel < (int)TechLevel.Industrial ? "PhobosRadioCall_AidTooFar".Translate(faction.Name.Named("FACTION")).Resolve() : null;
    }

    /// <summary>Why a check-in would earn nothing now, or null (B5).</summary>
    public static string? CheckInRefusal(Faction faction)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        if (faction.PlayerGoodwill >= rules.radioCheckInGoodwillCap) return "PhobosRadioCall_CheckInFriends".Translate().Resolve();
        int wait = GameComponent_PhobosRadioDiplomacy.Current?.CheckInWait(faction) ?? 0;
        return wait > 0 ? "WaitTime".Translate(wait.ToStringTicksToPeriod()) : null;
    }

    // ---- The requests ----

    /// <summary>
    /// A trader caravan asked for by radio: the goodwill paid at once; misheard on a marginal line now and then; otherwise sent from the
    /// settlement in reach, arriving after the travel from there (never later than the console's) unless a hostile listener waylays it.
    /// Returns what the faction says back. Radio 0.159.0: <paramref name="asFavour"/> asks for the caravan for nothing, of a faction that owes one
    /// (<see cref="RadioFavours"/>); a favour misheard is still owed, as they never knew it was asked for.
    /// </summary>
    public static string RequestTrader(Pawn negotiator, Map map, Faction faction, TraderKindDef kind, FactionDoctorLink link, bool asFavour)
    {
        bool favour = asFavour && RadioFavours.Owed(faction) > 0;
        if (!favour)
            Faction.OfPlayer.TryAffectGoodwillWith(faction, -TraderGoodwill(link), canSendMessage: false, canSendHostilityLetter: true, HistoryEventDefOf.RequestedTrader);
        Called(negotiator, faction, link, "trader");
        if (faction.PlayerRelationKind != FactionRelationKind.Ally && Seen.Wants("radio.merchant-asked-at-peace"))
            Seen.Note("radio.merchant-asked-at-peace", negotiator, kind.defName + " of " + faction.Name);
        if (Misheard(link)) return favour ? "PhobosRadioFavour_Misheard".Translate(faction.Name.Named("FACTION")).Resolve() : MisheardReply(faction);
        if (favour) RadioFavours.Spend(faction);
        faction.lastTraderRequestTick = Find.TickManager.TicksGame;
        int arrive = Find.TickManager.TicksGame + TravelTicks(link.Settlement.Tile, map.Tile);
        (int ambush, Faction? by) = CableWays.Unheard(negotiator, link) ? (0, null) : Ambush(map);
        GameComponent_PhobosRadioDiplomacy.Current?.Order(new RadioTraderOrder(faction, map, kind, arrive, ambush, by, link.Settlement.LabelCap) { free = favour });
        return "PhobosRadioCall_TraderSent".Translate(faction.Name.Named("FACTION"), link.Settlement.LabelCap.Named("SETTLEMENT"),
            (arrive - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME")).Resolve();
    }

    /// <summary>Military aid asked for by radio: as the console's call, at the line's price, misheard now and then on a marginal line.</summary>
    public static string RequestAid(Pawn negotiator, Map map, Faction faction, FactionDoctorLink link)
    {
        Faction.OfPlayer.TryAffectGoodwillWith(faction, -AidGoodwill(link), canSendMessage: false, canSendHostilityLetter: true, HistoryEventDefOf.RequestedMilitaryAid);
        Called(negotiator, faction, link, "aid");
        if (Misheard(link)) return MisheardReply(faction);
        faction.lastMilitaryAidRequestTick = Find.TickManager.TicksGame;
        var parms = new IncidentParms
        {
            target = map,
            faction = faction,
            raidArrivalModeForQuickMilitaryAid = true,
            points = DiplomacyTuning.RequestedMilitaryAidPointsRange.RandomInRange,
        };
        IncidentDefOf.RaidFriendly.Worker.TryExecute(parms);
        return "PhobosRadioCall_AidSent".Translate(faction.Name.Named("FACTION")).Resolve();
    }

    /// <summary>A check-in (B5): a little goodwill, and a little Social for the one who called.</summary>
    public static string CheckIn(Pawn negotiator, Faction faction, FactionDoctorLink link)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        int gain = Mathf.Min(rules.radioCheckInGoodwill, Mathf.Max(0, rules.radioCheckInGoodwillCap - faction.PlayerGoodwill));
        if (gain > 0) Faction.OfPlayer.TryAffectGoodwillWith(faction, gain, canSendMessage: false, canSendHostilityLetter: false, RadioDiplomacyDefOf.PhobosRadio_CheckedInByRadio);
        negotiator.skills?.Learn(SkillDefOf.Social, rules.radioCheckInSocialXp);
        GameComponent_PhobosRadioDiplomacy.Current?.CheckedIn(faction);
        Called(negotiator, faction, link, "check-in");
        return "PhobosRadioCall_CheckedIn".Translate(faction.Name.Named("FACTION"), gain.Named("GOODWILL")).Resolve();
    }

    // ---- The pieces ----

    /// <summary>A supply drop over this line (Radio 0.54.0, B2): cheaper on a clean one, the console's price otherwise.</summary>
    /// <summary>Whether a request over this line is misheard: the named roll at the line's chance (<see cref="SpeechLines.MishearChance"/>).</summary>
    public static bool Misheard(FactionDoctorLink link)
    {
        double chance = SpeechLines.MishearChance(link);
        if (chance <= 0.0 || !Rand.Chance((float)chance)) return false;
        if (Seen.Wants("radio.call-misheard", null)) Seen.Note("radio.call-misheard", null, link.Settlement.LabelCap, null, Figures(link, chance));
        return true;
    }

    /// <summary>A voice line's figures for a sighting: what it has to spare, the share of words that get through, and the chance a request is misheard.</summary>
    internal static KeyValuePair<string, double>[] Figures(FactionDoctorLink link, double chance) => new[]
    {
        new KeyValuePair<string, double>("marginDb", link.MarginDb), new KeyValuePair<string, double>("words", SpeechRule.Words(link.MarginDb)),
        new KeyValuePair<string, double>("chance", chance),
    };

    public static string MisheardReply(Faction faction) => "PhobosRadioCall_Misheard".Translate(faction.Name.Named("FACTION")).Resolve();

    /// <summary>What every call does besides its request: the logbook, a QSL card for a first call, and the note that it was seen.</summary>
    public static void Called(Pawn negotiator, Faction faction, FactionDoctorLink link, string what)
    {
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioLog_FactionCall".Translate(negotiator.LabelShort.Named("COLONIST"), faction.Name.Named("FACTION"),
            link.Settlement.LabelCap.Named("SETTLEMENT")).Resolve(), RadioQsl.ContactOf(link));
        // Radio 0.92.0: a call from the road is worked from the caravan's own tile; from the air (0.139.0), from the tile beneath.
        RadioQsl.Worked(link, negotiator, RemoteReach.TileOf(negotiator), QslContact.FactionCall);
        if (Seen.Wants("radio.faction-call", negotiator, what)) Seen.Note("radio.faction-call", negotiator, faction.Name, what);
        if (Seen.On) HfWeek.NoteCall(link, negotiator);
        // Radio 0.177.0: a call too weak to be workable, which only counting words lets through.
        if (SpeechLines.Counts(link) && link.MarginDb < RadioRulesDef.Current.workableDb && Seen.Wants("radio.faint-call", negotiator, what))
            Seen.Note("radio.faint-call", negotiator, link.Settlement.LabelCap, what, Figures(link, SpeechLines.MishearChance(link)));
        if (RadioMorse.IsMorse(link.Mode) && Seen.Wants("radio.faction-morse", negotiator, what)) Seen.Note("radio.faction-morse", negotiator, faction.Name, what);
    }

    /// <summary>
    /// How long a caravan takes from the settlement (B1): its tiles at a walking caravan's pace, the rules' factor for the ground, never less
    /// than an hour and never longer than the console's two days. An approximation: the real path is not walked.
    /// </summary>
    public static int TravelTicks(PlanetTile from, PlanetTile to)
    {
        float tiles = WorldPlaces.TilesApart(from, to);
        if (float.IsInfinity(tiles)) return ConsoleTraderArrivalTicks;
        int ticks = Mathf.RoundToInt(tiles * CaravanTicksPerMoveUtility.DefaultTicksPerMove * RadioRulesDef.Current.radioTraderTravelFactor);
        return Mathf.Clamp(ticks, LeastArrivalTicks, ConsoleTraderArrivalTicks);
    }

    /// <summary>
    /// Whether a hostile listener waylays the caravan (the owner's card: ambush the trader): each hostile settlement that hears the colony's
    /// stations adds the rules' chance; ambushed, it is lost or arrives hurt, half and half (authored). 0 none, 1 hurt, 2 lost.
    /// </summary>
    internal static (int, Faction?) Ambush(Map map)
    {
        if (!RadioMod.Settings.listenersAmbushTraders) return (0, null);
        List<Faction> listeners = Listeners(map);
        if (listeners.Count == 0) return (0, null);
        float spared = Mathf.Pow(1f - RadioRulesDef.Current.radioListenerAmbushChance, listeners.Count);
        if (!Rand.Chance(1f - spared)) return (0, null);
        return (Rand.Chance(RadioRulesDef.Current.radioAmbushLostShare) ? 2 : 1, listeners.RandomElement());
    }

    /// <summary>
    /// The hostile factions with a settlement that hears one of the colony's stations directly, at least faintly (a marginal line), within the
    /// rules' search: who could overhear a call. Asked once a request.
    /// </summary>
    public static List<Faction> Listeners(Map map)
    {
        var heard = new List<Faction>();
        foreach (Settlement ear in Ears(FactionDoctors.StationEnds(map), map.Tile, heard)) heard.Add(ear.Faction);
        return heard;
    }

    /// <summary>
    /// The hostile settlements that hear any of some radios directly, at least faintly, within the rules' search (Radio 0.197.0, shared with <see cref="MailEyes"/>).
    /// One of a faction in <paramref name="known"/>, which may grow as they come, is passed over.
    /// </summary>
    internal static IEnumerable<Settlement> Ears(List<RelayNode> radios, PlanetTile tile, List<Faction>? known = null)
    {
        if (radios.Count == 0) yield break;
        RadioRulesDef rules = RadioRulesDef.Current;
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
        {
            if (settlement.Faction is not { } faction || known?.Contains(faction) == true || !faction.HostileTo(Faction.OfPlayer)) continue;
            if (SpacePath.GroundTilesApart(tile, settlement.Tile, rules) > rules.factionSearchTiles) continue;
            // Radio 0.338.0 (EW23): a station of ours that hops is overheard only by a faction that hops itself and so can follow it.
            bool follows = RadioPropaganda.Hops(faction, rules);
            if (FactionDoctors.EndOf(settlement) is not { } ear) continue;
            if (radios.Exists(radio => (follows || !radio.Hops) && LinkBudgetService.EvaluateWorld(radio, ear, rules) is { Outcome: >= LinkOutcome.Marginal }))
                yield return settlement;
            else if (!follows && Seen.Wants("radio.hop-unheard", null) && radios.Exists(radio => radio.Hops && LinkBudgetService.EvaluateWorld(radio, ear, rules) is { Outcome: >= LinkOutcome.Marginal }))
                Seen.Note("radio.hop-unheard", null, faction.Name + " at " + settlement.LabelCap, "overhear");
        }
    }
}

/// <summary>A trader caravan asked for by radio, on its way (Radio 0.53.0): saved until it arrives, or is lost to an ambush.</summary>
public sealed class RadioTraderOrder : IExposable
{
    public Faction? faction;
    public Map? map;
    public TraderKindDef? kind;
    public int arriveTick;
    /// <summary>0 none, 1 arrives hurt, 2 lost.</summary>
    public int ambush;
    public Faction? ambusher;
    public string from = "";
    /// <summary>Asked for in person, of a departing caravan, not by radio (Radio 0.81.0, RN48): its arrival notes its own sighting.</summary>
    public bool byWord;
    /// <summary>No goodwill was paid for it (Radio 0.159.0): a favour, or a caravan turned our way. Only the words of an ambush differ.</summary>
    public bool free;
    /// <summary>It has called ahead, heard or not (Radio 0.339.0, NR9).</summary>
    public bool calledAhead;
    /// <summary>The town's production order (MD3) this caravan comes to collect, by its letter's affair; 0 for none (Radio 0.340.0).</summary>
    public int orderAffair;
    /// <summary>The order of goods from a town (MD17) this caravan brings, by its id; 0 for none (Radio 0.341.0).</summary>
    public int goodsOrder;
    /// <summary>The town whose truck brings the goods (Radio 0.343.0, MD17 #2); null for a caravan.</summary>
    public Settlement? truckFrom;

    public RadioTraderOrder() { }

    public RadioTraderOrder(Faction faction, Map map, TraderKindDef kind, int arriveTick, int ambush, Faction? ambusher, string from)
    {
        this.faction = faction;
        this.map = map;
        this.kind = kind;
        this.arriveTick = arriveTick;
        this.ambush = ambush;
        this.ambusher = ambusher;
        this.from = from;
    }

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        Scribe_References.Look(ref map, "map");
        Scribe_Defs.Look(ref kind, "kind");
        Scribe_Values.Look(ref arriveTick, "arriveTick");
        Scribe_Values.Look(ref ambush, "ambush");
        Scribe_References.Look(ref ambusher, "ambusher");
        Scribe_Values.Look(ref from, "from", "");
        Scribe_Values.Look(ref byWord, "byWord");
        Scribe_Values.Look(ref free, "free");
        Scribe_Values.Look(ref calledAhead, "calledAhead");
        Scribe_Values.Look(ref orderAffair, "orderAffair");
        Scribe_Values.Look(ref goodsOrder, "goodsOrder");
        Scribe_References.Look(ref truckFrom, "PhobosTruckFrom");
    }
}

/// <summary>
/// The radio's calls to other factions that outlast the call (Radio 0.53.0): trader caravans on their way, when each faction was last
/// checked in with, and the regular calls agreed (Radio 0.138.0). Saved. Cost: once every 250 ticks, a look at the caravans on their way (a handful at most).
/// </summary>
public class GameComponent_PhobosRadioDiplomacy : GameComponent
{
    const int LookTicks = 250;
    /// <summary>How long a caravan that cannot arrive yet keeps trying, as the game's queued trader does (a day).</summary>
    const int RetryTicks = 60000;

    List<RadioTraderOrder> orders = new();
    Dictionary<Faction, int> checkedIn = new();
    List<Faction>? checkInKeys;
    List<int>? checkInValues;

    // Radio 0.138.0: the regular calls, the last far call and the parleys are the game's own, so a new game or a load starts with none.
    public GameComponent_PhobosRadioDiplomacy(Game game)
    {
        RadioSkeds.Clear();
        RadioFarCalls.Clear();
        RadioParley.Clear();
    }

    public static GameComponent_PhobosRadioDiplomacy? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosRadioDiplomacy>();

    public void Order(RadioTraderOrder order) => orders.Add(order);

    /// <summary>Whether a trader asked for by radio is still on its way to this map (Radio 0.73.0: the standing order waits for it).</summary>
    public bool HasOrderFor(Map map) => orders.Any(order => order.map == map);

    /// <summary>Whether the caravan bringing an order of goods (MD17) is still on its way.</summary>
    public bool HasGoodsOrder(int id) => orders.Any(order => order.goodsOrder == id);

    public void CheckedIn(Faction faction) => checkedIn[faction] = Find.TickManager.TicksGame;

    /// <summary>Ticks until this faction can be checked in with again; 0 or less when it can.</summary>
    public int CheckInWait(Faction faction) =>
        checkedIn.TryGetValue(faction, out int last) ? last + Mathf.RoundToInt(RadioRulesDef.Current.radioCheckInDays * GenDate.TicksPerDay) - Find.TickManager.TicksGame : 0;

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % LookTicks != 0 || orders.Count == 0) return;
        for (int i = orders.Count - 1; i >= 0; i--)
        {
            RadioTraderOrder order = orders[i];
            // Radio 0.339.0 (NR9): a trader asked for calls ahead a few hours before it comes; an ambushed one never gets the chance.
            if (!order.calledAhead && order.ambush != 2 && !order.byWord && order.arriveTick - TraderCalls.CallAheadTicks <= now) TraderCalls.CallAhead(order);
            if (order.arriveTick > now) continue;
            if (order.faction == null || order.map == null || order.kind == null || !Find.Maps.Contains(order.map) || order.faction.HostileTo(Faction.OfPlayer))
            {
                orders.RemoveAt(i);
                continue;
            }
            if (order.ambush == 2)
            {
                orders.RemoveAt(i);
                // Radio 0.341.0 (MD17): a caravan bringing ordered goods is told of in the town's own letter, the goods lost with it.
                if (order.goodsOrder > 0)
                {
                    // Radio 0.349.0 (MD17 #3): heard by the colony, the couriers hold out on the road for a while, for it to come and help.
                    if (TownGoods.UnderAttack(order)) continue;
                    TownGoods.Lost(order.goodsOrder, order.ambusher);
                    if (Seen.Wants("radio.trader-ambushed", null, "lost")) Seen.Note("radio.trader-ambushed", null, order.faction.Name, "lost");
                    continue;
                }
                Find.LetterStack.ReceiveLetter("PhobosRadioCall_AmbushLostLabel".Translate(), (order.free
                    ? "PhobosRadioCall_AmbushLostFree".Translate(order.faction.Name.Named("FACTION"), (order.ambusher?.Name ?? "?").Named("AMBUSHERS"))
                    : "PhobosRadioCall_AmbushLost".Translate(order.faction.Name.Named("FACTION"), (order.ambusher?.Name ?? "?").Named("AMBUSHERS"))).Resolve(), LetterDefOf.NegativeEvent, new LookTargets(order.map.Parent));
                if (Seen.Wants("radio.trader-ambushed", null, "lost")) Seen.Note("radio.trader-ambushed", null, order.faction.Name, "lost");
                continue;
            }
            if (Arrive(order))
            {
                orders.RemoveAt(i);
                continue;
            }
            if (now - order.arriveTick > RetryTicks) orders.RemoveAt(i);
        }
    }

    /// <summary>The caravan arrives as the game's requested trader does; an ambushed one comes hurt. False when it could not arrive now.</summary>
    static bool Arrive(RadioTraderOrder order)
    {
        Map map = order.map!;
        // Radio 0.343.0 (MD17 #2): their truck drives in instead of a caravan walking in; a town that no longer keeps one sends its caravan.
        if (order.truckFrom is { Destroyed: false } town && TownTrucks.Refusal(town, map) == null)
            return TownGoods.TruckArrives(order, town, map);
        var before = new HashSet<Pawn>(map.mapPawns.SpawnedPawnsInFaction(order.faction!));
        var parms = new IncidentParms { target = map, faction = order.faction, traderKind = order.kind, forced = true };
        TraderCalls.Arriving(parms, storyteller: false);
        if (!IncidentDefOf.TraderCaravanArrival.Worker.TryExecute(parms)) return false;
        if (order.orderAffair > 0) TownOrders.Arrived(order, map);
        if (order.goodsOrder > 0) TownGoods.Arrived(order.goodsOrder, map, order.faction!, before);
        if (order.byWord)
        {
            if (Seen.Wants("radio.ask-caravan", null, "arrived")) Seen.Note("radio.ask-caravan", null, order.faction!.Name + ", asked of " + order.from, "arrived");
        }
        else if (Seen.Wants("radio.trader-arrived", null)) Seen.Note("radio.trader-arrived", null, order.faction!.Name + " from " + order.from);
        if (order.ambush != 1) return true;
        Hurt(order, map, map.mapPawns.SpawnedPawnsInFaction(order.faction!).Where(pawn => !before.Contains(pawn)).ToList(), Rand.Chance);
        return true;
    }

    /// <summary>An ambushed caravan or truck comes hurt: some of those who came are cut, and the player is told. <paramref name="hit"/>: whether each is hit, by its chance.</summary>
    internal static void Hurt(RadioTraderOrder order, Map map, IEnumerable<Pawn> came, Func<float, bool> hit)
    {
        foreach (Pawn pawn in came)
        {
            if (!pawn.RaceProps.Humanlike || !hit(0.5f)) continue;
            // Authored: a cut or two each, for the half of them that were hit.
            for (int cut = Rand.RangeInclusive(1, 2); cut > 0; cut--) pawn.TakeDamage(new DamageInfo(DamageDefOf.Cut, Rand.Range(5f, 10f)));
        }
        Find.LetterStack.ReceiveLetter("PhobosRadioCall_AmbushHurtLabel".Translate(), "PhobosRadioCall_AmbushHurt".Translate(order.faction!.Name.Named("FACTION"),
            (order.ambusher?.Name ?? "?").Named("AMBUSHERS")).Resolve(), LetterDefOf.NeutralEvent, new LookTargets(map.Parent));
        if (Seen.Wants("radio.trader-ambushed", null, "hurt")) Seen.Note("radio.trader-ambushed", null, order.faction.Name, "hurt");
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref orders, "PhobosRadio_TraderOrders", LookMode.Deep);
        Scribe_Collections.Look(ref checkedIn, "PhobosRadio_CheckedIn", LookMode.Reference, LookMode.Value, ref checkInKeys, ref checkInValues);
        RadioSkeds.ExposeData();
        RadioFarCalls.ExposeData();
        RadioParley.ExposeData();
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            orders ??= new List<RadioTraderOrder>();
            orders.RemoveAll(order => order.faction == null || order.map == null || order.kind == null);
            checkedIn ??= new Dictionary<Faction, int>();
            checkedIn.RemoveAll(entry => entry.Key == null);
        }
    }
}

[DefOf]
public static class RadioDiplomacyDefOf
{
    public static JobDef PhobosRadio_CallFaction = null!;
    public static HistoryEventDef PhobosRadio_CheckedInByRadio = null!;

    static RadioDiplomacyDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioDiplomacyDefOf));
}
