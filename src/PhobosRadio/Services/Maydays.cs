using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Dispatches;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A Mayday of one of the colony's aircraft that still matters: who answered it, which enemies heard it, and where it came down.</summary>
public sealed class MaydayCall : IExposable
{
    public Pawn? aircraft;
    /// <summary>Its name as it called, for the colony's paper once there is no aircraft left to ask.</summary>
    public string name = "";
    /// <summary>The town that answered, or null; and whether it said it would send help.</summary>
    public Settlement? town;
    public bool willSend;
    /// <summary>Whether it was to crash where it came down.</summary>
    public bool crashes;
    /// <summary>The colony's enemies that heard it. Never shown: nobody aboard could know.</summary>
    public List<Faction> enemies = new();
    /// <summary>When and where it came down, or -1 while it is in the air.</summary>
    public int downTick = -1;
    public PlanetTile at = PlanetTile.Invalid;

    public void ExposeData()
    {
        Scribe_References.Look(ref aircraft, "PhobosMayday_Aircraft");
        Scribe_Values.Look(ref name, "PhobosMayday_Name", "");
        Scribe_References.Look(ref town, "PhobosMayday_Town");
        Scribe_Values.Look(ref willSend, "PhobosMayday_WillSend");
        Scribe_Values.Look(ref crashes, "PhobosMayday_Crashes");
        Scribe_Collections.Look(ref enemies, "PhobosMayday_Enemies", LookMode.Reference);
        Scribe_Values.Look(ref downTick, "PhobosMayday_DownTick", -1);
        Scribe_Values.Look(ref at, "PhobosMayday_At", PlanetTile.Invalid);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        name ??= "";
        enemies ??= new List<Faction>();
        enemies.RemoveAll(static faction => faction == null);
    }
}

/// <summary>What an aircraft says as it calls, and with what: its radios on a band with a guard frequency, from its place and height.</summary>
public readonly record struct MaydayWords(Pawn Aircraft, Pawn Caller, IReadOnlyList<RelayNode> Radios, string Why, PlanetTile To, bool Crashes);

/// <summary>
/// The Maydays of the colony's aircraft (Radio 0.594.0; AM3 and AM4 in docs/development/airmanship.md; the owner's card of 14 Dec 2026: "Friends come; the storyteller may
/// send others"). An aircraft with every engine out calls on guard, by the one link sum, so distance, high ground and jamming decide who hears it: the colony's homes, towns
/// that would help, and enemies. The nearest town that would help answers, and once the aircraft is down away from home and cannot go on, sends what it needs through
/// the Framework's dispatches, for no payment but a favour owed (<see cref="MaydayFavours"/>, Radio 0.596.0). Enemies that heard it are only remembered: whether any come is the storyteller's
/// (<see cref="IncidentWorker_PhobosSalvageParty"/>).
/// <para>Cost: nothing without a Mayday. One is a distance to every town and a link sum for each radio aboard to every town within
/// <see cref="MaydayRule.FarthestTiles"/> that keeps a guard band, once; then a look at each open one every 250 ticks.</para>
/// </summary>
public static class Maydays
{
    /// <summary>Whether a radio works a band with a guard frequency: the air band, or the military one.</summary>
    public static bool Guards(RadioEndpoint end) => end.Bands.Any(static band => band.guardMHz > 0f);

    static float GuardOf(RadioEndpoint end) => end.Bands.FirstOrDefault(static band => band.guardMHz > 0f)?.guardMHz ?? 0f;

    /// <summary>How well a town hears these radios on guard, the best of them; null when it keeps no such radio or cannot make them out.</summary>
    static LinkEvaluation? Hears(Settlement town, IReadOnlyList<RelayNode> radios, RadioRulesDef rules)
    {
        if (SettlementRadios.EndOf(town) is not { } there || !Guards(there.End)) return null;
        LinkEvaluation? best = null;
        foreach (RelayNode radio in radios)
            if (LinkBudgetService.EvaluateGuard(there, radio, rules) is { InTouch: true } link && (best == null || link.MarginDb > best.MarginDb)) best = link;
        return best;
    }

    /// <summary>Whether this aircraft has a Mayday open: called, and not called off or over.</summary>
    public static bool Open(Pawn aircraft) => GameComponent_PhobosMaydays.Current is { } open && open.Calls.Any(call => call.aircraft == aircraft);

    /// <summary>
    /// For a crew left to judge (Radio 0.595.0; AM10): the enemy town that makes them keep silent, or null when they call. They go by the map, as
    /// <see cref="MaydayRule.CrewCalls"/> says: the nearest enemy town to where they come down, against the nearest town that would help within the distance a Mayday is
    /// listened for. A distance to every town, once, and only under that setting.
    /// </summary>
    public static Settlement? SilentFor(PlanetTile to, bool crashes)
    {
        if (crashes || !to.Valid) return null;
        Settlement? enemy = null;
        double enemyTiles = double.PositiveInfinity, friendTiles = double.PositiveInfinity;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { IsPlayer: false, defeated: false } side || !side.def.humanlikeFaction || !WorldPlaces.SameLayer(to, town.Tile)) continue;
            double tiles = WorldPlaces.TilesApart(to, town.Tile);
            if (!side.HostileTo(Faction.OfPlayer))
            {
                if (tiles <= MaydayRule.FarthestTiles && tiles < friendTiles) friendTiles = tiles;
            }
            else if (tiles < enemyTiles)
            {
                enemyTiles = tiles;
                enemy = town;
            }
        }
        bool calls = MaydayRule.CrewCalls(crashes, enemyTiles, friendTiles);
        string how = calls ? "calls" : "silent";
        if (Seen.Wants("radio.mayday-judged", null, how))
            Seen.Note("radio.mayday-judged", null, enemy?.LabelCap ?? "no enemy town", how, new List<KeyValuePair<string, double>>
            {
                new("enemyTiles", double.IsInfinity(enemyTiles) ? -1 : enemyTiles), new("friendTiles", double.IsInfinity(friendTiles) ? -1 : friendTiles),
            });
        return calls ? null : enemy;
    }

    /// <summary>The call goes out. What came of it, in whole sentences.</summary>
    public static string Called(MaydayWords call)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        PlanetTile from = call.Radios[0].Tile;
        var friends = new List<(Settlement Town, LinkEvaluation Link)>();
        var weighed = new List<MaydayFriend>();
        var enemies = new List<Faction>();
        int asked = 0;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { IsPlayer: false, defeated: false } side || !side.def.humanlikeFaction || !WorldPlaces.SameLayer(from, town.Tile)
                || WorldPlaces.TilesApart(from, town.Tile) > MaydayRule.FarthestTiles) continue;
            bool enemy = side.HostileTo(Faction.OfPlayer);
            if (enemy && enemies.Contains(side)) continue;
            asked++;
            if (Hears(town, call.Radios, rules) is not { } link) continue;
            if (enemy)
            {
                enemies.Add(side);
                continue;
            }
            friends.Add((town, link));
            weighed.Add(new MaydayFriend(WorldPlaces.TilesApart(call.To, town.Tile), !call.Crashes && RescueOf(side) != null));
        }
        int answers = MaydayRule.Answers(weighed);
        Settlement? answered = answers >= 0 ? friends[answers].Town : null;
        bool sends = answers >= 0 && weighed[answers].CanSend;
        float mhz = answers >= 0 ? friends[answers].Link.Band.guardMHz : GuardOf(call.Radios[0].End);
        Pawn? listener = Homes(call.Radios);
        NamedArgument aircraft = call.Aircraft.LabelShort.Named("VEHICLE"), pilot = call.Caller.LabelShort.Named("PILOT");
        string outcome = Outcome(answered, sends, call.Crashes, aircraft);
        string text = "PhobosRadioMayday_Called".Translate(pilot, mhz.ToString("0.0").Named("MHZ")).Resolve() + " " + outcome;
        if (listener != null) text += " " + "PhobosRadioMayday_Home".Translate(listener.LabelShort.Named("LISTENER")).Resolve();
        text += "\n\n" + "PhobosRadioMayday_Anybody".Translate().Resolve();
        RadioLog.Add(RadioLogKind.Urgent, "PhobosRadioMayday_Log".Translate(pilot, aircraft, call.Why.Named("WHY")).Resolve() + " " + outcome);
        GameComponent_PhobosMaydays.Current?.Open(new MaydayCall
        {
            aircraft = call.Aircraft, name = call.Aircraft.LabelShort, town = answered, willSend = sends, crashes = call.Crashes, enemies = enemies,
        });
        string how = sends ? "answered" : answered != null ? "nobody-to-send" : "unanswered";
        if (Seen.Wants("radio.mayday", call.Aircraft, how))
        {
            Seen.Note("radio.mayday", call.Aircraft, (answered?.LabelCap ?? "nobody") + (listener != null ? ", home too" : ""), how, new List<KeyValuePair<string, double>>
            {
                new("asked", asked), new("friends", friends.Count), new("enemies", enemies.Count), new("home", listener != null ? 1 : 0),
                new("margin", answers >= 0 ? friends[answers].Link.MarginDb : 0),
            });
        }
        return text;
    }

    static string Outcome(Settlement? town, bool sends, bool crashes, NamedArgument aircraft)
    {
        if (town == null) return "PhobosRadioMayday_Nobody".Translate().Resolve();
        NamedArgument where = town.LabelCap.Named("TOWN"), side = town.Faction.Name.Named("FACTION");
        return (sends ? "PhobosRadioMayday_Answered".Translate(where, side, aircraft)
            : crashes ? "PhobosRadioMayday_AnsweredCrash".Translate(where, side)
            : "PhobosRadioMayday_AnsweredNoHelp".Translate(where, side)).Resolve();
    }

    /// <summary>Who at one of the colony's homes hears these radios, or null.</summary>
    static Pawn? Homes(IReadOnlyList<RelayNode> radios)
    {
        foreach (RelayNode radio in radios)
            if (TownOwners.HomeHearing(radio, matters: true) is { } listener) return listener;
        return null;
    }

    /// <summary>It flies again: the call is off. The sentence that says so, or null when none was open.</summary>
    public static string? CalledOff(Pawn aircraft, Pawn? caller)
    {
        if (GameComponent_PhobosMaydays.Current is not { } open || !open.Close(aircraft)) return null;
        string text = (caller != null ? "PhobosRadioMayday_OffBy".Translate(caller.LabelShort.Named("PILOT")) : "PhobosRadioMayday_Off".Translate()).Resolve();
        RadioLog.Add(RadioLogKind.Urgent, aircraft.LabelShort + ": " + text);
        if (Seen.Wants("radio.mayday", aircraft, "called-off")) Seen.Note("radio.mayday", aircraft, "flies again", "called-off");
        return text;
    }

    /// <summary>Some of its engines stopped (AM3): it says so on guard, for whoever listens at home. Nobody comes for it.</summary>
    public static void PanPan(Pawn aircraft, Pawn caller, IReadOnlyList<RelayNode> radios, string stopped, int working, int engines)
    {
        string text = "PhobosRadioMayday_PanPan".Translate(caller.LabelShort.Named("PILOT"), aircraft.LabelShort.Named("VEHICLE"), stopped.CapitalizeFirst().Named("ENGINES"),
            working.Named("LEFT"), engines.Named("ALL")).Resolve();
        Pawn? listener = Homes(radios);
        if (listener != null) text += " " + "PhobosRadioMayday_Home".Translate(listener.LabelShort.Named("LISTENER")).Resolve();
        RadioLog.Add(RadioLogKind.Urgent, text);
        Messages.Message(text, aircraft.ParentHolder is WorldObject flight ? new LookTargets(flight) : LookTargets.Invalid, MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("radio.pan-pan", aircraft))
            Seen.Note("radio.pan-pan", aircraft, stopped, null, new List<KeyValuePair<string, double>> { new("working", working), new("home", listener != null ? 1 : 0) });
    }

    // ---- Once it is down ----

    /// <summary>One look at an open call. True when it is over.</summary>
    internal static bool Look(MaydayCall call, int now)
    {
        if (call.aircraft is not { Destroyed: false } aircraft)
        {
            // Lost later, once it was down, is another story.
            if (call.downTick < 0) Lost(call);
            return true;
        }
        if (aircraft.GetCaravan() is not { } caravan)
        {
            // In the air until it is down. Over a map its own people see to it, or it crashed there; gone from where it came down, it flies again.
            if (call.downTick < 0 && !aircraft.Spawned) return false;
            if (call.downTick < 0 && call.crashes && !aircraft.Map.IsPlayerHome) Lost(call);
            return true;
        }
        if (call.downTick < 0)
        {
            call.downTick = now;
            call.at = caravan.Tile;
            // Whoever holds the ground it came down on needed no radio to hear of it.
            foreach (WorldObject there in Find.WorldObjects.ObjectsAt(caravan.Tile))
                if (there.Faction is { } holder && holder.HostileTo(Faction.OfPlayer) && !call.enemies.Contains(holder)) call.enemies.Add(holder);
            string? helped = call.willSend ? Send(call, aircraft, caravan) : null;
            NamedArgument name = call.name.Named("VEHICLE"), place = WorldPlaces.Describe(caravan.Tile).Named("PLACE");
            Gazette.Mayday(call.name, (helped != null ? "PhobosRadioMayday_PaperHelped".Translate(name, place, helped.Named("TOWN"))
                : "PhobosRadioMayday_PaperAlone".Translate(name, place)).Resolve());
        }
        return call.enemies.Count == 0 || caravan.Tile != call.at || !MaydayRule.StillDraws(now - call.downTick, GenDate.TicksPerDay);
    }

    static void Lost(MaydayCall call)
    {
        RadioLog.Add(RadioLogKind.Urgent, "PhobosRadioMayday_LogLost".Translate(call.name.Named("VEHICLE")).Resolve());
        Gazette.Mayday(call.name, "PhobosRadioMayday_PaperLost".Translate(call.name.Named("VEHICLE")).Resolve());
        if (Seen.Wants("radio.mayday-lost")) Seen.Note("radio.mayday-lost", null, call.name);
    }

    /// <summary>The kind of dispatch that helps with a breakdown and that this faction could send the colony now, or null.</summary>
    static PhobosDispatchDef? RescueOf(Faction side) => GameComponent_PhobosDispatches.Current is not { } dispatches ? null
        : DefDatabase<PhobosDispatchDef>.AllDefsListForReading.Find(def => def.Worker is DispatchWorker_Rescue && def.On && dispatches.Refusal(def, side, Faction.OfPlayer) == null);

    static IEnumerable<DispatchOffer> Offers(DispatchPage page) => page.Offers.Concat(page.Pages.SelectMany(Offers));

    /// <summary>The town that answered sends what the aircraft lacks, for no payment but a favour owed: somebody who does the work where they can land and stay safe, else the parts. The town's
    /// name when help is on its way, or null, the player told why.</summary>
    static string? Send(MaydayCall call, Pawn aircraft, Caravan caravan)
    {
        if (call.town is not { Destroyed: false, Faction: { IsPlayer: false } side } town || side.HostileTo(Faction.OfPlayer)) return null;
        NamedArgument where = town.LabelCap.Named("TOWN"), name = aircraft.LabelShort.Named("VEHICLE");
        if (!DispatchTroubles.All().Exists(trouble => trouble.Subject == aircraft))
        {
            Say("PhobosRadioMayday_NotNeeded".Translate(where, name).Resolve(), caravan, MessageTypeDefOf.PositiveEvent);
            Note(aircraft, town, "not-needed", 0);
            return null;
        }
        var place = new DispatchPlace(caravan);
        string? noParts = DispatchCouriers.Refusal(side, place);
        DispatchOffer? offer = DispatchOffers.For(new DispatchAsk(side, null, null, Faction.OfPlayer, town.Tile)).Where(static page => page.Def.Worker is DispatchWorker_Rescue)
            .SelectMany(Offers).Where(one => one.Target.Subject == aircraft && (one.Visit != null ? !one.Visit.LandAnyway : noParts == null))
            .OrderByDescending(static one => one.Visit != null).FirstOrDefault();
        if (offer == null || GameComponent_PhobosDispatches.Current is not { } dispatches || dispatches.Refusal(offer.Def, side, Faction.OfPlayer) != null
            || !dispatches.Ask(offer, goodwill: 0))
        {
            Say("PhobosRadioMayday_NoWay".Translate(where, name).Resolve(), caravan, MessageTypeDefOf.NegativeEvent);
            Note(aircraft, town, "no-way", 0);
            return null;
        }
        // Radio 0.596.0 (AM11): no payment, but a favour owed, or one of theirs settled.
        string favour = MaydayFavours.Owe(town, call.name);
        string text = "PhobosRadioMayday_HelpText".Translate(where, side.Name.Named("FACTION"), name, offer.Says.Named("WHAT"),
            offer.DelayTicks.ToStringTicksToPeriod().Named("TIME"), favour.Named("FAVOUR")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadioMayday_HelpLabel".Translate(name), text, LetterDefOf.PositiveEvent, new LookTargets(caravan), side);
        RadioLog.Add(RadioLogKind.Urgent, text);
        side.TryAffectGoodwillWith(Faction.OfPlayer, MaydayRule.Goodwill, canSendMessage: true, canSendHostilityLetter: false, reason: MaydayDefOf.PhobosRadio_MaydayAnswered);
        Trust.Book(side, TrustSide.Ours, TrustDeed.CallAnswered, call.name);
        Note(aircraft, town, offer.Visit != null ? "mechanic" : "parts", offer.DelayTicks);
        return town.LabelCap;
    }

    static void Say(string text, WorldObject about, MessageTypeDef kind)
    {
        RadioLog.Add(RadioLogKind.Urgent, text);
        Messages.Message(text, new LookTargets(about), kind);
    }

    static void Note(Pawn aircraft, Settlement town, string how, int ticks)
    {
        if (Seen.Wants("radio.mayday-help", aircraft, how))
            Seen.Note("radio.mayday-help", aircraft, town.LabelCap, how, new[] { new KeyValuePair<string, double>("ticks", ticks) });
    }

    // ---- Enemies that heard it ----

    /// <summary>The enemies that heard this convoy's aircraft call and could come for it with so many points: hostile still, able to muster them, and with a town near enough. The
    /// nearest first.</summary>
    internal static List<Faction> Salvagers(Caravan caravan, float points)
    {
        var could = new List<Faction>();
        if (GameComponent_PhobosMaydays.Current?.DownWith(caravan) is not { } call) return could;
        var near = new Dictionary<Faction, double>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { } side || !call.enemies.Contains(side) || !WorldPlaces.SameLayer(town.Tile, caravan.Tile)) continue;
            double tiles = WorldPlaces.TilesApart(town.Tile, caravan.Tile);
            if (tiles <= MaydayRule.SalvageTiles && (!near.TryGetValue(side, out double least) || tiles < least)) near[side] = tiles;
        }
        could.AddRange(near.OrderBy(static pair => pair.Value).Select(static pair => pair.Key).Where(side => !side.defeated && side.HostileTo(Faction.OfPlayer)
            && side.def.MinPointsToGeneratePawnGroup(PawnGroupKindDefOf.Combat) <= points));
        return could;
    }
}

/// <summary>
/// Keeps the colony's open Maydays (Radio 0.594.0).
/// <para>Cost: one comparison a tick with none open; with one, a look every 250 ticks.</para>
/// </summary>
public sealed class GameComponent_PhobosMaydays : GameComponent
{
    /// <summary>How often the open ones are looked at, and where in that the look falls (authored).</summary>
    const int LookTicks = 250, LookOffset = 91;

    List<MaydayCall> calls = new();
    /// <summary>The favours the colony owes towns that came to its aircraft (Radio 0.596.0; <see cref="MaydayFavours"/>).</summary>
    List<OwedFavour> owed = new();

    public GameComponent_PhobosMaydays(Game game) { }

    public static GameComponent_PhobosMaydays? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosMaydays>();

    public IReadOnlyList<MaydayCall> Calls => calls;

    public IReadOnlyList<OwedFavour> Owed => owed;

    internal void Owe(OwedFavour favour) => owed.Add(favour);

    /// <summary>One favour owed to this town is owed no longer: promised, repaid or refused.</summary>
    internal void Drop(Settlement town)
    {
        int at = owed.FindIndex(favour => favour.town == town);
        if (at >= 0) owed.RemoveAt(at);
    }

    /// <summary>Opens a call; one the same aircraft made before gives way to it.</summary>
    internal void Open(MaydayCall call)
    {
        calls.RemoveAll(held => held.aircraft == call.aircraft);
        calls.Add(call);
    }

    /// <summary>Closes an aircraft's call; false when it had none.</summary>
    internal bool Close(Pawn aircraft) => calls.RemoveAll(held => held.aircraft == aircraft) > 0;

    /// <summary>The call of an aircraft that came down with this convoy, where it still stands, or null.</summary>
    internal MaydayCall? DownWith(Caravan caravan) =>
        calls.Find(call => call.downTick >= 0 && call.at == caravan.Tile && call.aircraft is { } aircraft && caravan.ContainsPawn(aircraft));

    public override void GameComponentTick()
    {
        if (calls.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        if (now % LookTicks != LookOffset) return;
        for (int i = calls.Count - 1; i >= 0; i--)
            if (Maydays.Look(calls[i], now)) calls.RemoveAt(i);
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref calls, "PhobosRadioMaydays", LookMode.Deep);
        Scribe_Collections.Look(ref owed, "PhobosRadioMaydayFavours", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        calls ??= new List<MaydayCall>();
        calls.RemoveAll(static call => call?.aircraft == null);
        // A town that is gone is owed nothing: the game saves no destroyed town, so its favour loads with none.
        owed ??= new List<OwedFavour>();
        owed.RemoveAll(static favour => favour?.town == null);
    }
}

[DefOf]
public static class MaydayDefOf
{
    public static HistoryEventDef PhobosRadio_MaydayAnswered = null!;
    /// <summary>Why a faction's goodwill fell: the colony refused the favour it owed, or promised it and did not come.</summary>
    public static HistoryEventDef PhobosRadio_FavourNotRepaid = null!;

    static MaydayDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(MaydayDefOf));
}
