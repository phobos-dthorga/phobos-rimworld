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
    public const string FoundRadio = "radio", FoundRadar = "radar", FoundSeen = "seen";

    const int LookTicks = GenDate.TicksPerHour, ListenEvery = 2;

    List<WorldObject_PhobosRoadTraveller> parties = new();
    /// <summary>The weekly runs (Radio 0.351.0, LR36).</summary>
    List<GroundRoute> routes = new();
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
            foreach (WorldObject_PhobosRoadTraveller party in parties)
                if (!party.Found) GroundTraffic.Look(party);
        GroundHabits.Hourly(this, routes, Find.TickManager.TicksGame);
        if (parties.Count(static party => party.reason != ReasonWeekly) < GroundTraffic.Most && GroundTraffic.NewTrip() is { } sent) parties.Add(sent);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref parties, "PhobosRadio_GroundParties", LookMode.Reference);
        Scribe_Values.Look(ref looks, "PhobosRadio_GroundLooks");
        Scribe_Collections.Look(ref routes!, "PhobosRadio_GroundRoutes", LookMode.Deep);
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

    static bool Trades(Settlement town) => town is { Destroyed: false } && town.Faction is { IsPlayer: false, defeated: false } faction && faction.def.humanlikeFaction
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
        if (!Find.WorldObjects.Settlements.Where(to => to != from && to.Faction is { defeated: false } other && !other.IsPlayer && !other.HostileTo(faction)
                && WorldPlaces.TilesApart(from.Tile, to.Tile) <= farthest).TryRandomElement(out Settlement to)) return null;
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
        else if (Find.Maps.Any(map => map.IsPlayerHome && WorldPlaces.TilesApart(map.Tile, tile) <= Rules.groundTrafficRadarTiles && MapComponent_PhobosRadar.For(map).AnyEyes))
            how = GameComponent_PhobosGroundTraffic.FoundRadar;
        else if (party.from is { } town && SkyPlans.Homes().Any(home => WorldPlaces.TilesApart(home, tile) <= SkyHearing.FarthestTiles)
                 && SettlementRadios.EndOf(town) is { } theirs && TownOwners.HomeHearing(theirs with { Tile = tile, Moving = true, SiteMetres = RelayNode.SiteOf(tile) }) is { } listener)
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

    /// <summary>
    /// A caravan of the colony's fell on a party (LR37): its faction is hostile already (the Framework's doing, as for a town attacked). Its allies hear of it
    /// by radio and think less of the colony, and the radio log says so. [Simplification: every ally hears, wherever its towns are.]
    /// </summary>
    internal static void Attacked(WorldObject_PhobosRoadTraveller party, Caravan caravan)
    {
        Faction victim = party.Faction;
        int loss = Rules.groundTrafficFriendsGoodwill;
        var told = new List<string>();
        foreach (Faction friend in Find.FactionManager.AllFactionsListForReading)
        {
            if (friend == victim || friend.IsPlayer || friend.defeated || friend.Hidden || !friend.def.humanlikeFaction || friend.HostileTo(Faction.OfPlayer)
                || victim.RelationKindWith(friend) != FactionRelationKind.Ally) continue;
            if (friend.TryAffectGoodwillWith(Faction.OfPlayer, -loss, canSendMessage: true, canSendHostilityLetter: true, GroundTrafficDefOf.PhobosRadio_AttackedFriendsTraders))
                told.Add(friend.Name);
        }
        string text = (told.Count == 0
            ? "PhobosRadioGround_AttackedHeard".Translate(caravan.LabelCap.Named("CARAVAN"), victim.Name.Named("FACTION"))
            : "PhobosRadioGround_AttackedFriends".Translate(caravan.LabelCap.Named("CARAVAN"), victim.Name.Named("FACTION"), told.ToCommaList(useAnd: true).Named("FRIENDS"), loss.Named("GOODWILL"))).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        if (Seen.Wants("radio.ground-attack", null, told.Count > 0 ? "friends" : "alone"))
            Seen.Note("radio.ground-attack", null, victim.Name, told.Count > 0 ? "friends" : "alone", new[] { new KeyValuePair<string, double>("friends", told.Count) });
    }

    /// <summary>The panel's own lines: why it travels, and how the colony knows of it.</summary>
    internal static string Panel(WorldObject_PhobosRoadTraveller party)
    {
        string why = party.reason == GameComponent_PhobosGroundTraffic.ReasonWeekly ? "PhobosRadioGround_ReasonWeekly".Translate(party.toName.Named("TO")).Resolve()
            : party.reason == GameComponent_PhobosGroundTraffic.ReasonOwn
            ? "PhobosRadioGround_ReasonOwn".Translate(party.toName.Named("TO")).Resolve()
            : "PhobosRadioGround_ReasonFriend".Translate((party.to?.Faction?.Name ?? party.toName).Named("FRIEND")).Resolve();
        string known = party.foundBy switch
        {
            GameComponent_PhobosGroundTraffic.FoundRadio => "PhobosRadioGround_KnownRadio".Translate().Resolve(),
            GameComponent_PhobosGroundTraffic.FoundRadar => "PhobosRadioGround_KnownRadar".Translate().Resolve(),
            GameComponent_PhobosGroundTraffic.FoundSeen => "PhobosRadioGround_KnownSeen".Translate().Resolve(),
            _ => "PhobosRadioGround_KnownAll".Translate().Resolve(),
        };
        return why + "\n" + known;
    }
}

[DefOf]
public static class GroundTrafficDefOf
{
    public static WorldObjectDef PhobosRoad_Traveller = null!;
    public static HistoryEventDef PhobosRadio_AttackedFriendsTraders = null!;

    static GroundTrafficDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GroundTrafficDefOf));
}
