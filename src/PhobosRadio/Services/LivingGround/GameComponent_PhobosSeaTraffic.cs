using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Traffic at sea (Radio 0.397.0; docs/development/living-region.md, section H, LR39 to LR41 and LR43; the owner's cards of 11 Dec 2026): coasters
/// between the ports near the colony, each a real ship of D'thorga Framework's (<see cref="WorldObject_PhobosShip"/>, a ship class built on the
/// road traveller) along a sea lane worked out once. To the sea what <see cref="GameComponent_PhobosGroundTraffic"/> is to the roads, and it
/// shares its "show them all" setting. <b>Found out, not shown</b>: a ship is drawn once a home on the coast or a caravan has seen her within a
/// tile. Reaching the far port she counts as trade by sea between the two towns (the Framework raises <see cref="SeaTrade.Arrived"/>).
/// <para><b>Background life threatens nobody</b> (LR16): a ship attacks nothing and goes nowhere near the colony on purpose.</para>
/// <para>Cost: nothing per tick. Once a game hour, a glance at the ships (eight at most) and at most one new trip, whose lane is searched once a
/// session; every two hours, each ship not yet found is looked for (a few distances). Saved: the ships themselves, as world objects; this keeps
/// only references to them.</para>
/// </summary>
public sealed class GameComponent_PhobosSeaTraffic : GameComponent
{
    const int LookTicks = GenDate.TicksPerHour, LookEvery = 2;

    List<WorldObject_PhobosShip> ships = new();
    int looks;

    public GameComponent_PhobosSeaTraffic(Game game)
    {
        SeaTravellers.Arrived = SeaTraffic.Arrived;
    }

    public static GameComponent_PhobosSeaTraffic? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosSeaTraffic>();

    public IReadOnlyList<WorldObject_PhobosShip> Ships => ships;

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % LookTicks != 0) return;
        ships.RemoveAll(static ship => ship == null || ship.Destroyed);
        looks++;
        if (looks % LookEvery == 0)
        {
            foreach (WorldObject_PhobosShip ship in ships)
                if (!ship.Found) SeaTraffic.Look(ship);
        }
        if (ships.Count < SeaTraffic.Most && SeaTraffic.NewTrip() is { } sent) ships.Add(sent);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref ships, "PhobosRadio_SeaShips", LookMode.Reference);
        Scribe_Values.Look(ref looks, "PhobosRadio_SeaLooks");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) ships = ships?.Where(static ship => ship != null).ToList() ?? new List<WorldObject_PhobosShip>();
    }
}

/// <summary>The rules of the traffic at sea (Radio 0.397.0, section H): which ports trade by sea, and how a ship is found out.</summary>
public static class SeaTraffic
{
    static RadioRulesDef Rules => RadioRulesDef.Current;

    /// <summary>How many coasters at once, by their own setting (the owner's card <c>st4-count</c>): none, few, some, many.</summary>
    public static int Most => RadioMod.Settings.seaTraffic switch
    {
        Physics.GroundTrafficAmount.None => 0,
        Physics.GroundTrafficAmount.Few => Rules.seaTrafficFew,
        Physics.GroundTrafficAmount.Some => Rules.seaTrafficSome,
        _ => Rules.seaTrafficMany,
    };

    /// <summary>Tiles a day: a walking caravan's pace as the radio's traders keep it, times the coasters' own share (authored [A]: wind and sea do not change it).</summary>
    public static float TilesPerDay => GroundTraffic.TilesPerDay * Rules.seaTrafficPace;

    static bool Sails(Settlement town) => GroundTraffic.Trades(town) && Ports.Is(town);

    /// <summary>Two ports near a home that might trade by sea, and the lane between them; null when there are none, or no lane. A port hurt sends nobody (LR36).</summary>
    internal static (Settlement From, Settlement To, List<PlanetTile> Lane)? Pick()
    {
        if (Most <= 0) return null;
        List<PlanetTile> homes = SkyPlans.Homes();
        if (homes.Count == 0) return null;
        float region = Rules.seaTrafficRegionTiles;
        int now = Find.TickManager.TicksGame;
        List<Settlement> near = Find.WorldObjects.Settlements.Where(town => Sails(town) && homes.Any(home => WorldPlaces.TilesApart(home, town.Tile) <= region)).ToList();
        if (near.Count == 0 || !near.Where(town => GroundHabits.Hurt(town, now) == null).TryRandomElement(out Settlement from)) return null;
        Faction faction = from.Faction;
        float farthest = Rules.seaTrafficTripTiles;
        if (!Find.WorldObjects.Settlements.Where(to => to != from && to.Faction is { defeated: false } other && !other.IsPlayer && !other.HostileTo(faction) && Ports.Is(to)
                && WorldPlaces.TilesApart(from.Tile, to.Tile) <= farthest).TryRandomElement(out Settlement to)) return null;
        if (SeaLanes.Between(from, to) is not { Count: >= 2 } lane) return null;
        return (from, to, lane);
    }

    /// <summary>A new trip between two ports near a home, or null this hour.</summary>
    internal static WorldObject_PhobosShip? NewTrip()
    {
        if (Pick() is not var (from, to, lane)) return null;
        string reason = to.Faction == from.Faction ? GameComponent_PhobosGroundTraffic.ReasonOwn : GameComponent_PhobosGroundTraffic.ReasonFriend;
        WorldObject_PhobosShip? ship = SeaTravellers.Send(SeaTrafficDefOf.PhobosSea_Coaster, from.Faction, from, to, lane, TilesPerDay, reason);
        if (ship != null && Seen.Wants("radio.sea-traffic", null, "sent")) Seen.Note("radio.sea-traffic", null, ship.ShipName + ", " + from.LabelCap + " to " + to.LabelCap, "sent",
            new[] { new KeyValuePair<string, double>("tiles", lane.Count - 1) });
        return ship;
    }

    /// <summary>Whether a home on the coast, or a caravan of the player's, sees her within a tile (LR41); the first sighting, written down.</summary>
    internal static void Look(WorldObject_PhobosShip ship)
    {
        PlanetTile tile = ship.Tile;
        float seen = Rules.seaTrafficSeenTiles;
        if (!Find.WorldObjects.Caravans.Any(c => c.IsPlayerControlled && WorldPlaces.TilesApart(c.Tile, tile) <= seen)
            && !Find.Maps.Any(map => map.IsPlayerHome && WorldPlaces.TilesApart(map.Tile, tile) <= seen)) return;
        ship.foundBy = GameComponent_PhobosGroundTraffic.FoundSeen;
        RadioLog.Add(RadioLogKind.World, "PhobosRadioSea_Seen".Translate(ship.ShipName.Named("SHIP"), ship.Faction.Name.Named("FACTION"), ship.fromName.Named("FROM"),
            ship.toName.Named("TO")).Resolve());
        if (Seen.Wants("radio.sea-traffic", null, GameComponent_PhobosGroundTraffic.FoundSeen))
            Seen.Note("radio.sea-traffic", null, ship.ShipName + ", " + ship.fromName + " to " + ship.toName, GameComponent_PhobosGroundTraffic.FoundSeen);
    }

    /// <summary>She came in to the far port: the radio log says so for a ship the colony knows of. Her trade by sea was counted by the economy already.</summary>
    internal static void Arrived(WorldObject_PhobosShip ship)
    {
        if (!ship.Found) return;
        RadioLog.Add(RadioLogKind.World, "PhobosRadioSea_Arrived".Translate(ship.ShipName.Named("SHIP"), ship.toName.Named("TO"), ship.fromName.Named("FROM")).Resolve());
        if (Seen.Wants("radio.sea-traffic", null, "arrived")) Seen.Note("radio.sea-traffic", null, ship.ShipName + ", " + ship.fromName + " to " + ship.toName, "arrived");
    }

    /// <summary>The panel's own lines for a ship: why she sails, and how the colony knows of her.</summary>
    internal static string Panel(WorldObject_PhobosShip ship)
    {
        string why = ship.reason == GameComponent_PhobosGroundTraffic.ReasonOwn
            ? "PhobosRadioSea_ReasonOwn".Translate(ship.toName.Named("TO")).Resolve()
            : "PhobosRadioSea_ReasonFriend".Translate(ship.toName.Named("TO"), (ship.to?.Faction?.Name ?? ship.toName).Named("FRIEND")).Resolve();
        string known = ship.foundBy switch
        {
            GameComponent_PhobosGroundTraffic.FoundSeen => "PhobosRadioSea_KnownSeen".Translate().Resolve(),
            _ => "PhobosRadioSea_KnownAll".Translate().Resolve(),
        };
        return why + "\n" + known;
    }
}

[DefOf]
public static class SeaTrafficDefOf
{
    public static WorldObjectDef PhobosSea_Coaster = null!;

    static SeaTrafficDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SeaTrafficDefOf));
}
