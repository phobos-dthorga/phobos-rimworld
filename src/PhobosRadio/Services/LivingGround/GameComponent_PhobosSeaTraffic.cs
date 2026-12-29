using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.Sea;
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
        SeaTravellers.Weathered = SeaTraffic.Weathered;
        // LR46: a coaster in trouble is told of on the air, and her loss costs her town her cargo.
        SeaDistress.Told = SeaDistressWords.Told;
        SeaDistress.Foundered = SeaDistressWords.Foundered;
        // LR52: a ship in a port that heard the coast station's forecast reads it before she sails.
        SeaTravellers.ForecastHours = SeaForecasts.HoursFor;
    }

    public static GameComponent_PhobosSeaTraffic? Current => Phobos.Framework.Persistence.RememberedPart.Of<GameComponent_PhobosSeaTraffic>(Verse.Current.Game);

    public IReadOnlyList<WorldObject_PhobosShip> Ships => ships;

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % LookTicks != 0) return;
        ships.RemoveAll(static ship => ship == null || ship.Destroyed);
        looks++;
        // LR52: once an hour, whether each ship at sea is out in a sea above her limit; every few hours, the coast stations' sending.
        foreach (WorldObject_PhobosShip ship in ships) ship.LookCaughtOut();
        if (looks % System.Math.Max(1, RadioRulesDef.Current.seaForecastHours) == 0) SeaForecasts.Send(ships);
        // LR66: a coast station's weather radar warns ships at sea of the weather on their lanes.
        if (looks % Phobos.Framework.Rules.SeaVoyageRule.RadarLookHours == 0) SeaRadar.Look(ships);
        if (looks % LookEvery == 0)
        {
            foreach (WorldObject_PhobosShip ship in ships)
                if (!ship.Found && !ship.Calling) SeaTraffic.Look(ship);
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

    /// <summary>The most ports a new trip tries a lane to, in the order she would choose them (LR48) [A]: a lane is searched once a session for each pair.</summary>
    const int MostLanesTried = 3;

    /// <summary>
    /// Two ports near a home that might trade by sea, the lane between them and what she loads; null when there are none, or no lane. A port hurt
    /// sends nobody (LR36). Since Radio 0.440.0 (LR47, LR48) she loads from her port's own state and sails for the port that needs it most, as
    /// <see cref="CargoRule.Order"/> weighs them, never by a draw.
    /// </summary>
    internal static (Settlement From, Settlement To, List<PlanetTile> Lane, CargoManifest Cargo, double Need)? Pick()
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
        CargoManifest cargo = LivingEconomy.CargoFor(from);
        var ports = Find.WorldObjects.Settlements.Where(to => to != from && to.Faction is { defeated: false } other && !other.IsPlayer && !other.HostileTo(faction) && Ports.Is(to)
                && WorldPlaces.TilesApart(from.Tile, to.Tile) <= farthest && !TownHolders.Occupied(to)).ToDictionary(static to => to.ID);
        var order = CargoRule.Order(ports.Values.Select(to =>
            new CargoRule.PortOfCall(to.ID, LivingEconomy.NeedFor(to, cargo), LivingEconomy.TradeBetween(from, to), WorldPlaces.TilesApart(from.Tile, to.Tile))));
        foreach (CargoRule.PortOfCall call in order.Take(MostLanesTried))
            if (SeaLanes.Between(from, ports[call.Id]) is { Count: >= 2 } lane) return (from, ports[call.Id], lane, cargo, call.Need);
        return null;
    }

    /// <summary>A new trip between two ports near a home, or null this hour.</summary>
    internal static WorldObject_PhobosShip? NewTrip()
    {
        if (Pick() is not var (from, to, lane, cargo, need)) return null;
        string reason = to.Faction == from.Faction ? GameComponent_PhobosGroundTraffic.ReasonOwn : GameComponent_PhobosGroundTraffic.ReasonFriend;
        WorldObject_PhobosShip? ship = SeaTravellers.Send(SeaTrafficDefOf.PhobosSea_Coaster, from.Faction, from, to, lane, TilesPerDay, reason);
        if (ship != null)
        {
            ship.Load(cargo);
            if (Seen.Wants("radio.sea-cargo", null, "loaded")) Seen.Note("radio.sea-cargo", null, ship.ShipName + " at " + from.LabelCap + ": " + SeaCargo.Words(cargo), "loaded",
                new[] { new KeyValuePair<string, double>("silver", cargo.Total), new KeyValuePair<string, double>("food", cargo[CargoKind.Food]) });
            if (need > 0 && Seen.Wants("radio.sea-cargo", null, "by need")) Seen.Note("radio.sea-cargo", null, ship.ShipName + " for " + to.LabelCap, "by need",
                new[] { new KeyValuePair<string, double>("need", need) });
        }
        if (ship != null && Seen.Wants("radio.sea-traffic", null, "sent")) Seen.Note("radio.sea-traffic", null, ship.ShipName + ", " + from.LabelCap + " to " + to.LabelCap, "sent",
            new[] { new KeyValuePair<string, double>("tiles", lane.Count - 1) });
        return ship;
    }

    /// <summary>
    /// Whether the colony finds her (LR41): a home on the coast or a caravan of the player's sees her over the horizon (since Radio 0.499.0, the owner's
    /// answer to sf-coasters: the finding service's sums, <see cref="SeaFinding.Sees"/>, from a lookout's or a deck's height to her mast, at 30 km a
    /// tile, replacing "within a tile"); a listener of the player's at sea heard her (the finding service's fact, SF17); a home's radar picture holds her
    /// (each radar by its own sum, as for the traders on the ground; a marine radar carried at sea tells <see cref="SeenByRadar"/> itself); or a
    /// home's station hears her on the marine channel, by the ordinary link sum with her port's radios carried aboard [A: the port's own mix, as
    /// LR34's caravans carry their town's]. The first found, written down.
    /// </summary>
    internal static void Look(WorldObject_PhobosShip ship)
    {
        PlanetTile tile = ship.Tile;
        if (Find.WorldObjects.Caravans.Any(c => c.IsPlayerControlled && SeaFinding.Sees(c.Tile, tile, SeaFinding.DeckEyeMetres))
            || Find.Maps.Any(map => map.IsPlayerHome && SeaFinding.Sees(map.Tile, tile, SeaFinding.CoastEyeMetres))) Found(ship, GameComponent_PhobosGroundTraffic.FoundSeen, null);
        else if (SeaFinding.HeardBy(Faction.OfPlayer, Known.Of(ship))) Found(ship, GameComponent_PhobosGroundTraffic.FoundSonar, null);
        else if (GroundTraffic.OnRadar(ship)) Found(ship, GameComponent_PhobosGroundTraffic.FoundRadar, null);
        // LR53 (Radio 0.460.0): a home's AIS receiver hears her own set, with nobody listening; a ship that sails dark sends nothing.
        else if (ShipAis.HeardBy(ship) != null) Found(ship, GameComponent_PhobosGroundTraffic.FoundAis, null);
        else if (GroundTraffic.Hears(ship) is { } listener) Found(ship, GameComponent_PhobosGroundTraffic.FoundRadio, listener);
    }

    /// <summary>A marine radar carried at sea holds her on its scope (LR41, RMV5's vessel look): she is found, by radar.</summary>
    public static void SeenByRadar(WorldObject_PhobosShip ship)
    {
        if (!ship.Found) Found(ship, GameComponent_PhobosGroundTraffic.FoundRadar, null);
    }

    internal static void Found(WorldObject_PhobosShip ship, string how, Pawn? listener)
    {
        ship.foundBy = how;
        NamedArgument name = ship.ShipName.Named("SHIP"), faction = ship.Faction.Name.Named("FACTION"), from = ship.fromName.Named("FROM"), to = ship.toName.Named("TO");
        RadioLog.Add(RadioLogKind.World, (how == GameComponent_PhobosGroundTraffic.FoundRadio ? "PhobosRadioSea_Heard".Translate(listener!.LabelShort.Named("LISTENER"), name, faction, from, to)
            : how == GameComponent_PhobosGroundTraffic.FoundRadar ? "PhobosRadioSea_OnRadar".Translate(name, faction, from, to)
            : how == GameComponent_PhobosGroundTraffic.FoundAis ? "PhobosRadioSea_OnAis".Translate(name, faction, from, to)
            : how == GameComponent_PhobosGroundTraffic.FoundSonar ? "PhobosRadioSea_OnSonar".Translate(name, faction, from, to)
            : how == GameComponent_PhobosGroundTraffic.FoundPlaced ? "PhobosRadioSea_Placed".Translate(name, faction, from, to)
            : "PhobosRadioSea_Seen".Translate(name, faction, from, to)).Resolve());
        // LR50 (Radio 0.440.0): what she carries, as her crew or her papers say it.
        if (ship.CargoNow is { Empty: false } hold)
            RadioLog.Add(RadioLogKind.World, "PhobosRadioSea_Cargo".Translate(name, ((int)hold.Total).Named("SILVER"), SeaCargo.Words(hold).Named("GOODS")).Resolve());
        if (Seen.Wants("radio.sea-traffic", listener, how)) Seen.Note("radio.sea-traffic", listener, ship.ShipName + ", " + ship.fromName + " to " + ship.toName, how);
    }

    /// <summary>The sea changed a known ship's plans (LR42): a line of the radio log, as the harbour's talk would carry it.</summary>
    internal static void Weathered(WorldObject_PhobosShip ship, string what)
    {
        // Radio 0.608.0: the wait in port is over, so she reports as any ship that sails.
        if (what == WorldObject_PhobosShip.LogSailed) Traffic.TrafficLedger.SetOut(ship);
        if (!ship.Found) return;
        NamedArgument name = ship.ShipName.Named("SHIP"), home = ship.fromName.Named("PORT"), to = ship.toName.Named("TO"),
            waves = ship.Rough.Waves.ToString("0.0").Named("WAVES");
        string text = what switch
        {
            WorldObject_PhobosShip.LogWeatherbound => "PhobosRadioSea_Weatherbound".Translate(name, home, waves).Resolve(),
            WorldObject_PhobosShip.LogTurnedBack => "PhobosRadioSea_TurnedBack".Translate(name, home, waves).Resolve(),
            WorldObject_PhobosShip.LogRanOn => "PhobosRadioSea_RanOn".Translate(name, to, waves).Resolve(),
            WorldObject_PhobosShip.LogSailed => "PhobosRadioSea_Sailed".Translate(name, home, to).Resolve(),
            _ => "",
        };
        if (text.Length > 0) RadioLog.Add(RadioLogKind.World, text);
    }

    /// <summary>She came in to the far port: the radio log says so for a ship the colony knows of. Her trade by sea was counted by the economy already.</summary>
    internal static void Arrived(WorldObject_PhobosShip ship)
    {
        Traffic.TrafficLedger.TripOver(ship);
        // LR49 (Radio 0.440.0): her food landed eases a port whose harvest failed, whether or not the colony knows of her.
        if (!ship.Homeward && ship.to != null) LivingEconomy.FedBySea(ship.to, ship.CargoNow[CargoKind.Food], ship.ShipName);
        if (!ship.Found) return;
        if (ship.Homeward)
        {
            RadioLog.Add(RadioLogKind.World, "PhobosRadioSea_CameHome".Translate(ship.ShipName.Named("SHIP"), ship.fromName.Named("PORT")).Resolve());
            return;
        }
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
            GameComponent_PhobosGroundTraffic.FoundRadar => "PhobosRadioSea_KnownRadar".Translate().Resolve(),
            GameComponent_PhobosGroundTraffic.FoundRadio => "PhobosRadioSea_KnownRadio".Translate().Resolve(),
            GameComponent_PhobosGroundTraffic.FoundAis => "PhobosRadioSea_KnownAis".Translate().Resolve(),
            GameComponent_PhobosGroundTraffic.FoundSonar => "PhobosRadioSea_KnownSonar".Translate().Resolve(),
            GameComponent_PhobosGroundTraffic.FoundPlaced => "PhobosRadioSea_KnownPlaced".Translate().Resolve(),
            _ => "PhobosRadioSea_KnownAll".Translate().Resolve(),
        };
        // LR53: while a home's AIS receiver hears her, what she says of herself, and her course as the home's tracks follow it.
        if (ShipAis.HeardBy(ship) is not { } home) return why + "\n" + known;
        string says = "PhobosRadioSea_AisNow".Translate(ShipAis.Says(ship).Named("SAYS")).Resolve();
        if (RadarTracks.Of(home)?.MotionOf(ship) is { } motion)
            says += "\n" + "PhobosRadioSea_AisCourse".Translate(RadarWarning.CompassOf(motion.Heading).Named("HEADING")).Resolve();
        return why + "\n" + known + "\n" + says;
    }
}

/// <summary>
/// The coasters as the colony's radars meet them (Radio 0.399.0, LR41): a vessel at her tile, by the marine radar's own figures, which every
/// radar weighs by its own sum, horizon and high ground; of the radars vehicles carry, only a marine radar looks for vessels.
/// <para>Cost: eight ships at most, a record each, when a radar picture is asked for.</para>
/// </summary>
public sealed class SeaTrafficTargets : IRadarTargetSource
{
    /// <summary>A boat to a marine radar (slice 22, RMV5) [authored]: 50 m² of echo, its top 4 m above the sea; real small craft are a few to some
    /// tens of square metres, ships far more. The carried marine radar takes its convoys' figures from here.</summary>
    public const double SquareMetres = 50.0, HeightMetres = 4.0;

    public void Collect(List<RadarTarget> into)
    {
        if (GameComponent_PhobosSeaTraffic.Current is not { Ships.Count: > 0 } traffic) return;
        foreach (WorldObject_PhobosShip ship in traffic.Ships)
            if (TargetOf(ship) is { } target) into.Add(target);
    }

    /// <summary>A ship as a radar meets her, or null where she is not at sea. LR45: a coaster calling at a colony is the boat at its harbour, seen
    /// there; she is not a second contact at sea. The AIS picture (LR53) gives the same, known by name.</summary>
    internal static RadarTarget? TargetOf(WorldObject_PhobosShip ship) =>
        ship is not { Destroyed: false, Calling: false } || !ship.Tile.Valid ? null
            : new RadarTarget(ship, ship.Tile, HeightMetres, SquareMetres, ship.Faction, ship.Label, RadarContactKind.Vessel, Transponder: false)
            {
                Ordinary = true, Unknown = "PhobosCarriedRadar_UnknownVessel".Translate().Resolve(), At = ship.DrawPos,
            };
}

[StaticConstructorOnStartup]
public static class SeaTrafficStartup
{
    static SeaTrafficStartup() => RadarTargets.Register(new SeaTrafficTargets());
}

[DefOf]
public static class SeaTrafficDefOf
{
    public static WorldObjectDef PhobosSea_Coaster = null!;

    static SeaTrafficDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SeaTrafficDefOf));
}
