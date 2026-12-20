using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Traffic on the ground (Radio 0.350.0; docs/development/living-region.md, slice 11, LR32 to LR35; the owner's cards of 9 Dec 2026): trading
/// parties between the towns near the colony, each a real world object of D'thorga Framework's (<see cref="WorldObject_PhobosRoadTraveller"/>)
/// along a way by road, or by the game's own pathfinder as a setting. <b>Found out, not shown</b>: one is drawn only once a home's radio has
/// heard it, a radar has seen it, or the colony's people have seen it pass; a setting shows them all.
/// <para><b>Background life threatens nobody</b> (LR16): a party attacks nothing and goes nowhere near the colony on purpose.</para>
/// <para>Cost: nothing per tick. Once a game hour, a glance at the parties (a dozen at most) and at most one new trip, whose way is worked out
/// once (kept for the session); every two hours, each party not yet found is listened for (the home's stations, one link sum each) and looked
/// for (a few distances). Saved: the parties themselves, as world objects; this keeps only references to them.</para>
/// </summary>
public sealed class GameComponent_PhobosGroundTraffic : GameComponent
{
    /// <summary>The reasons a party travels, as saved keys: between towns of one faction, or to a friend's.</summary>
    public const string ReasonOwn = "own", ReasonFriend = "friend", ReasonWeekly = "weekly";

    /// <summary>How it was found out, as saved keys.</summary>
    public const string FoundRadio = "radio", FoundRadar = "radar", FoundSeen = "seen", FoundMail = "mail", FoundAis = "ais", FoundSonar = "sonar";

    const int LookTicks = GenDate.TicksPerHour, ListenEvery = 2;

    List<WorldObject_PhobosRoadTraveller> parties = new();
    /// <summary>The weekly runs (Radio 0.351.0, LR36).</summary>
    List<GroundRoute> routes = new();
    /// <summary>The parties whose talk on the road has been overheard this trip (LR38), by world object id.</summary>
    List<int> chattered = new();
    int looks;

    public GameComponent_PhobosGroundTraffic(Game game)
    {
        RoadTravellers.ShowAll = static () => RadioMod.Settings.groundTrafficAllKnown;
        WorldObject_PhobosRoadTraveller.Panel = GroundTraffic.Panel;
        RoadParties.MayAttack = static () => RadioMod.Settings.groundTrafficAttack;
        RoadParties.Attacked = GroundTraffic.Attacked;
    }

    public static GameComponent_PhobosGroundTraffic? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosGroundTraffic>();

    public IReadOnlyList<WorldObject_PhobosRoadTraveller> Parties => parties;

    public IReadOnlyList<GroundRoute> Routes => routes;

    /// <summary>A weekly run sets out (LR36): it goes even with the random trips at their limit, since its own number is capped.</summary>
    internal WorldObject_PhobosRoadTraveller? SendRun(GroundRoute route)
    {
        if (GroundTraffic.Send(route.fromTown!, route.toTown!, ReasonWeekly) is not { } sent) return null;
        parties.Add(sent);
        return sent;
    }

    internal void Found(WorldObject_PhobosRoadTraveller party) => GroundHabits.Found(routes, party);

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % LookTicks != 0) return;
        parties.RemoveAll(static party => party == null || party.Destroyed);
        looks++;
        if (looks % ListenEvery == 0)
        {
            chattered.RemoveAll(id => !parties.Exists(party => party.ID == id));
            foreach (WorldObject_PhobosRoadTraveller party in parties)
            {
                if (!party.Found) GroundTraffic.Look(party);
                else if (!chattered.Contains(party.ID) && party.ShareDone >= GroundTraffic.ChatterFrom && GroundTraffic.Chatter(party)) chattered.Add(party.ID);
            }
        }
        GroundHabits.Hourly(this, routes, Find.TickManager.TicksGame);
        if (parties.Count(static party => party.reason != ReasonWeekly) < GroundTraffic.Most && GroundTraffic.NewTrip() is { } sent) parties.Add(sent);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref parties, "PhobosRadio_GroundParties", LookMode.Reference);
        Scribe_Values.Look(ref looks, "PhobosRadio_GroundLooks");
        Scribe_Collections.Look(ref routes!, "PhobosRadio_GroundRoutes", LookMode.Deep);
        Scribe_Collections.Look(ref chattered!, "PhobosRadio_GroundChattered", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) chattered ??= new List<int>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) parties = parties?.Where(static party => party != null).ToList() ?? new List<WorldObject_PhobosRoadTraveller>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) (routes ??= new List<GroundRoute>()).RemoveAll(static route => route?.faction == null);
    }
}

/// <summary>The rules of the ground traffic (Radio 0.350.0, slice 11): where parties go, and how they are found out.</summary>
public static class GroundTraffic
{
    static RadioRulesDef Rules => RadioRulesDef.Current;

    /// <summary>How many parties at once, by the setting: none, few, some, many.</summary>
    public static int Most => RadioMod.Settings.groundTraffic switch
    {
        Physics.GroundTrafficAmount.None => 0,
        Physics.GroundTrafficAmount.Few => Rules.groundTrafficFew,
        Physics.GroundTrafficAmount.Some => Rules.groundTrafficSome,
        _ => Rules.groundTrafficMany,
    };

    /// <summary>Tiles a day, at a walking caravan's pace as the radio's traders keep it (an approximation: roads and ground do not change it).</summary>
    public static float TilesPerDay => GenDate.TicksPerDay / (CaravanTicksPerMoveUtility.DefaultTicksPerMove * Rules.radioTraderTravelFactor);

    internal static bool Trades(Settlement town) => town is { Destroyed: false } && town.Faction is { IsPlayer: false, defeated: false } faction && faction.def.humanlikeFaction
        && !faction.def.caravanTraderKinds.NullOrEmpty() && WorldPlaces.OnSurface(town.Tile);

    /// <summary>Two towns near a home that might trade, and the way between them; null when there are none, or no way. A town hurt sends nobody (LR36).</summary>
    internal static (Settlement From, Settlement To, List<PlanetTile> Way)? Pick()
    {
        if (Most <= 0) return null;
        List<PlanetTile> homes = SkyPlans.Homes();
        if (homes.Count == 0) return null;
        float region = Rules.groundTrafficRegionTiles;
        int now = Find.TickManager.TicksGame;
        List<Settlement> near = Find.WorldObjects.Settlements.Where(town => Trades(town) && homes.Any(home => WorldPlaces.TilesApart(home, town.Tile) <= region)).ToList();
        if (near.Count < 2 || !near.Where(town => GroundHabits.Hurt(town, now) == null).TryRandomElement(out Settlement from)) return null;
        Faction faction = from.Faction;
        float farthest = Rules.groundTrafficTripTiles;
        // Radio 0.434.0: nobody sets out for a town held against its owner, as none sets out from one (GroundHabits.Hurt).
        if (!Find.WorldObjects.Settlements.Where(to => to != from && to.Faction is { defeated: false } other && !other.IsPlayer && !other.HostileTo(faction)
                && WorldPlaces.TilesApart(from.Tile, to.Tile) <= farthest && !TownHolders.Occupied(to)).TryRandomElement(out Settlement to)) return null;
        if (RoadRoutes.Between(from.Tile, to.Tile, RadioMod.Settings.groundTrafficPathfinder) is not { Count: >= 2 } way) return null;
        return (from, to, way);
    }

    /// <summary>A new trip between two towns near a home, or null this hour.</summary>
    internal static WorldObject_PhobosRoadTraveller? NewTrip() => Pick() is var (from, to, _)
        ? Send(from, to, to.Faction == from.Faction ? GameComponent_PhobosGroundTraffic.ReasonOwn : GameComponent_PhobosGroundTraffic.ReasonFriend) : null;

    /// <summary>A party sets out from one town to another, along the kept way; null with no way.</summary>
    internal static WorldObject_PhobosRoadTraveller? Send(Settlement from, Settlement to, string reason)
    {
        if (RoadRoutes.Between(from.Tile, to.Tile, RadioMod.Settings.groundTrafficPathfinder) is not { Count: >= 2 } way) return null;
        WorldObject_PhobosRoadTraveller? party = RoadTravellers.Send(GroundTrafficDefOf.PhobosRoad_Traveller, from.Faction, from, to, way, TilesPerDay, reason);
        // World industry's slice 2, piece 4 (IN19): its town loads it, from the deals between the two or from what it has to spare.
        if (party != null) party.Load(GoodsLoads.For(from, to, GameComponent_PhobosGroundTraffic.Current?.Parties ?? (IReadOnlyList<WorldObject_PhobosRoadTraveller>)new List<WorldObject_PhobosRoadTraveller>()));
        if (party != null && Seen.Wants("radio.ground-traffic", null, "sent")) Seen.Note("radio.ground-traffic", null, from.LabelCap + " to " + to.LabelCap, "sent",
            new[] { new KeyValuePair<string, double>("tiles", way.Count - 1) });
        return party;
    }

    /// <summary>Whether a home hears, sees by radar, or sees it pass; the first found, written down.</summary>
    internal static void Look(WorldObject_PhobosRoadTraveller party)
    {
        PlanetTile tile = party.Tile;
        string how = "";
        Pawn? who = null;
        if (Find.WorldObjects.Caravans.Any(c => c.IsPlayerControlled && WorldPlaces.TilesApart(c.Tile, tile) <= Rules.groundTrafficSeenTiles)
            || Find.Maps.Any(map => map.IsPlayerHome && WorldPlaces.TilesApart(map.Tile, tile) <= Rules.groundTrafficSeenTiles)) how = GameComponent_PhobosGroundTraffic.FoundSeen;
        else if (OnRadar(party))
            how = GameComponent_PhobosGroundTraffic.FoundRadar;
        else if (Hears(party) is { } listener)
        {
            how = GameComponent_PhobosGroundTraffic.FoundRadio;
            who = listener;
        }
        if (how.Length == 0) return;
        party.foundBy = how;
        string text = (how == GameComponent_PhobosGroundTraffic.FoundRadio
            ? "PhobosRadioGround_Heard".Translate(who!.LabelShort.Named("LISTENER"), party.Faction.Name.Named("FACTION"), party.fromName.Named("FROM"), party.toName.Named("TO"))
            : "PhobosRadioGround_Seen".Translate(party.Faction.Name.Named("FACTION"), party.fromName.Named("FROM"), party.toName.Named("TO"))).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        GameComponent_PhobosGroundTraffic.Current?.Found(party);
        if (Seen.Wants("radio.ground-traffic", who, how)) Seen.Note("radio.ground-traffic", who, party.fromName + " to " + party.toName, how);
    }

    /// <summary>Who at home hears this party's radios, by the ordinary link sum (LR34), or null: the town's own radio mix, carried on the road.</summary>
    internal static Pawn? Hears(WorldObject_PhobosRoadTraveller party)
    {
        PlanetTile tile = party.Tile;
        if (party.from is not { } town || !SkyPlans.Homes().Any(home => WorldPlaces.TilesApart(home, tile) <= SkyHearing.FarthestTiles)) return null;
        return SettlementRadios.EndOf(town) is { } theirs ? TownOwners.HomeHearing(theirs with { Tile = tile, Moving = true, SiteMetres = RelayNode.SiteOf(tile) }) : null;
    }

    /// <summary>
    /// Whether a home's radar picture holds it (Radio 0.357.0, LR38): every radar decides by its own sum, horizon and the high ground between, as for a flight
    /// (<see cref="GroundTrafficTargets"/>), so a mast on a hill looks into the next valley and one in a valley sees its own tile at best. Pictures sent home
    /// by a vehicle's radar (RMV4's ground mast) count too.
    /// </summary>
    internal static bool OnRadar(WorldObject_PhobosRoadTraveller party) =>
        Find.Maps.Any(map => map.IsPlayerHome && MapComponent_PhobosRadar.For(map) is { AnyEyes: true } radar && radar.Contacts().Exists(contact => contact.Key == party && !contact.Ais));

    /// <summary>A found party's talk is listened for once it is this far along its way, so it is not heard as it sets out (authored [A]).</summary>
    internal const float ChatterFrom = 0.3f;

    /// <summary>How many lines of road talk there are to pick from (the keys PhobosRadioGround_Chatter1 to this).</summary>
    const int ChatterLines = 6;

    /// <summary>
    /// Their talk on the road, overheard once a trip (Radio 0.357.0, LR38): on the same VHF sum that found them by radio. A line of the radio log. Their sets
    /// are a town's VHF and handhelds, never the air band, which is the sky's (LR8) [A].
    /// </summary>
    internal static bool Chatter(WorldObject_PhobosRoadTraveller party)
    {
        if (Hears(party) is not { } listener) return false;
        int which = Rand.RangeInclusive(1, ChatterLines);
        NamedArgument who = listener.LabelShort.Named("LISTENER"), faction = party.Faction.Name.Named("FACTION"), to = party.toName.Named("TO"), from = party.fromName.Named("FROM");
        string text = (which switch
        {
            1 => "PhobosRadioGround_Chatter1".Translate(who, faction, to, from),
            2 => "PhobosRadioGround_Chatter2".Translate(who, faction, to, from),
            3 => "PhobosRadioGround_Chatter3".Translate(who, faction, to, from),
            4 => "PhobosRadioGround_Chatter4".Translate(who, faction, to, from),
            5 => "PhobosRadioGround_Chatter5".Translate(who, faction, to, from),
            _ => "PhobosRadioGround_Chatter6".Translate(who, faction, to, from),
        }).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        if (Seen.Wants("radio.ground-chatter", listener)) Seen.Note("radio.ground-chatter", listener, party.fromName + " to " + party.toName);
        return true;
    }

    /// <summary>
    /// What a town's news letter says of its traders on the road (Radio 0.357.0, LR38): its own party out, and one coming to it, each where it truly is.
    /// At most one of each.
    /// </summary>
    internal static IEnumerable<WorldObject_PhobosRoadTraveller> OnTheRoad(Settlement town)
    {
        if (GameComponent_PhobosGroundTraffic.Current is not { } traffic) yield break;
        if (traffic.Parties.FirstOrDefault(party => party is { Destroyed: false } && party.from == town) is { } outgoing) yield return outgoing;
        if (traffic.Parties.FirstOrDefault(party => party is { Destroyed: false } && party.to == town) is { } coming) yield return coming;
    }

    /// <summary>The news letter's lines for those parties.</summary>
    internal static void NewsLines(Settlement town, List<string> lines)
    {
        foreach (WorldObject_PhobosRoadTraveller party in OnTheRoad(town))
        {
            NamedArgument left = party.TicksLeft.ToStringTicksToPeriod().Named("LEFT");
            lines.Add(party.from == town
                ? "PhobosRadioGround_NewsOut".Translate(party.toName.Named("TO"), left).Resolve()
                : "PhobosRadioGround_NewsComing".Translate(party.Faction.Name.Named("FACTION"), party.fromName.Named("FROM"), left).Resolve());
        }
    }

    /// <summary>A news letter came: the parties it named are found out, by mail, and shown from now on.</summary>
    internal static void ToldOf(Settlement town)
    {
        foreach (WorldObject_PhobosRoadTraveller party in OnTheRoad(town).ToList())
        {
            if (party.Found) continue;
            party.foundBy = GameComponent_PhobosGroundTraffic.FoundMail;
            GameComponent_PhobosGroundTraffic.Current?.Found(party);
            if (Seen.Wants("radio.ground-mail", null)) Seen.Note("radio.ground-mail", null, town.LabelCap + ": " + party.fromName + " to " + party.toName);
        }
    }

    /// <summary>
    /// A caravan of the colony's fell on a party (LR37): its faction is hostile already (the Framework's doing, as for a town attacked). Its allies hear of it
    /// by radio and think less of the colony, and the radio log says so. [Simplification: every ally hears, wherever its towns are.]
    /// </summary>
    internal static void Attacked(WorldObject_PhobosRoadTraveller party, Caravan caravan)
    {
        Faction victim = party.Faction;
        // Radio 0.367.0 (EC1): what it carried is lost to its town.
        LivingEconomy.Robbed(party);
        int loss = Rules.groundTrafficFriendsGoodwill;
        var told = new List<string>();
        foreach (Faction friend in Find.FactionManager.AllFactionsListForReading)
        {
            if (friend == victim || friend.IsPlayer || friend.defeated || friend.Hidden || !friend.def.humanlikeFaction || friend.HostileTo(Faction.OfPlayer)
                || victim.RelationKindWith(friend) != FactionRelationKind.Ally) continue;
            if (friend.TryAffectGoodwillWith(Faction.OfPlayer, -loss, canSendMessage: true, canSendHostilityLetter: true, GroundTrafficDefOf.PhobosRadio_AttackedFriendsTraders))
                told.Add(friend.Name);
        }
        // Radio 0.400.0 (LR44): a coaster boarded at sea is told of as a ship, by her name.
        string text = (party is WorldObject_PhobosShip ship
            ? told.Count == 0
                ? "PhobosRadioSea_BoardedHeard".Translate(caravan.LabelCap.Named("CARAVAN"), ship.ShipName.Named("SHIP"), victim.Name.Named("FACTION"))
                : "PhobosRadioSea_BoardedFriends".Translate(caravan.LabelCap.Named("CARAVAN"), ship.ShipName.Named("SHIP"), victim.Name.Named("FACTION"), told.ToCommaList(useAnd: true).Named("FRIENDS"), loss.Named("GOODWILL"))
            : told.Count == 0
                ? "PhobosRadioGround_AttackedHeard".Translate(caravan.LabelCap.Named("CARAVAN"), victim.Name.Named("FACTION"))
                : "PhobosRadioGround_AttackedFriends".Translate(caravan.LabelCap.Named("CARAVAN"), victim.Name.Named("FACTION"), told.ToCommaList(useAnd: true).Named("FRIENDS"), loss.Named("GOODWILL"))).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        if (party is not WorldObject_PhobosShip && Seen.Wants("radio.ground-attack", null, told.Count > 0 ? "friends" : "alone"))
            Seen.Note("radio.ground-attack", null, victim.Name, told.Count > 0 ? "friends" : "alone", new[] { new KeyValuePair<string, double>("friends", told.Count) });
    }

    /// <summary>The panel's own lines: why it travels, and how the colony knows of it.</summary>
    internal static string Panel(WorldObject_PhobosRoadTraveller party)
    {
        // Radio 0.397.0: a ship shares the traveller's panel, in words of the sea (LR39).
        if (party is WorldObject_PhobosShip ship) return SeaTraffic.Panel(ship);
        string why = party.reason == GameComponent_PhobosGroundTraffic.ReasonWeekly ? "PhobosRadioGround_ReasonWeekly".Translate(party.toName.Named("TO")).Resolve()
            : party.reason == GameComponent_PhobosGroundTraffic.ReasonOwn
            ? "PhobosRadioGround_ReasonOwn".Translate(party.toName.Named("TO")).Resolve()
            : "PhobosRadioGround_ReasonFriend".Translate((party.to?.Faction?.Name ?? party.toName).Named("FRIEND")).Resolve();
        string known = party.foundBy switch
        {
            GameComponent_PhobosGroundTraffic.FoundRadio => "PhobosRadioGround_KnownRadio".Translate().Resolve(),
            GameComponent_PhobosGroundTraffic.FoundRadar => "PhobosRadioGround_KnownRadar".Translate().Resolve(),
            GameComponent_PhobosGroundTraffic.FoundSeen => "PhobosRadioGround_KnownSeen".Translate().Resolve(),
            GameComponent_PhobosGroundTraffic.FoundMail => "PhobosRadioGround_KnownMail".Translate().Resolve(),
            _ => "PhobosRadioGround_KnownAll".Translate().Resolve(),
        };
        return why + "\n" + known;
    }
}

/// <summary>
/// The parties as the colony's radars meet them (Radio 0.357.0, LR38): a target on the ground at its tile, 2.5 m tall, as RMV4's mast takes a caravan;
/// people on foot are 2 m² to a radar, with a town's vehicle riding along 10 m² [A, the mast's own figures]. Every radar decides by its own sum: a home's pays
/// the ground's clutter unless it has the moving-target filter, and of the radars vehicles carry only those that look at the ground see them.
/// <para>Cost: a dozen parties at most, a record each, when a radar picture is asked for.</para>
/// </summary>
public sealed class GroundTrafficTargets : IRadarTargetSource
{
    /// <summary>The height and sizes of a party to a radar, the ground mast's figures for a caravan (authored [A]).</summary>
    public const double HeightMetres = 2.5, OnFootSquareMetres = 2.0, WithVehicleSquareMetres = 10.0;

    public void Collect(List<RadarTarget> into)
    {
        if (GameComponent_PhobosGroundTraffic.Current is not { Parties.Count: > 0 } traffic) return;
        foreach (WorldObject_PhobosRoadTraveller party in traffic.Parties)
        {
            if (party is not { Destroyed: false } || !party.Tile.Valid) continue;
            into.Add(new RadarTarget(party, party.Tile, HeightMetres, party.vehicle != null ? WithVehicleSquareMetres : OnFootSquareMetres, party.Faction, party.Label,
                RadarContactKind.Ground, Transponder: false)
            {
                Ordinary = true, Unknown = "PhobosRadioGround_RadarUnknown".Translate().Resolve(), At = party.DrawPos,
            });
        }
    }
}

[StaticConstructorOnStartup]
public static class GroundTrafficStartup
{
    static GroundTrafficStartup() => RadarTargets.Register(new GroundTrafficTargets());
}

[DefOf]
public static class GroundTrafficDefOf
{
    public static WorldObjectDef PhobosRoad_Traveller = null!;
    public static HistoryEventDef PhobosRadio_AttackedFriendsTraders = null!;

    static GroundTrafficDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GroundTrafficDefOf));
}
