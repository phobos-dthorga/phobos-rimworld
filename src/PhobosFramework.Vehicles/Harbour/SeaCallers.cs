using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>What a harbour lacks for a boat that would come to it (Framework 0.996.0), the nearest to a free berth last.</summary>
public enum BerthLack
{
    /// <summary>Nothing: there is a free berth and a way in to it.</summary>
    None,
    /// <summary>No mooring here is long and wide enough for her, posts joined along a jetty counted as one.</summary>
    TooSmall,
    /// <summary>One would hold her, but another boat lies there or is on its way there, or something is built on its water.</summary>
    Taken,
    /// <summary>One is free, but she has no room to turn or no clear water from it to the map's edge.</summary>
    NoWayIn,
}

/// <summary>
/// Ships that call (working boats WB48 and WB49; Framework 0.595.0; docs/development/working-boats.md): a coastal friend's boat sails in from the map's edge
/// to a free berth that holds her, ties up, and her skipper stands on the jetty as a trader, his goods from her hold; when the stay is over he steps back
/// aboard and she sails out the way she came. A real boat of the other side's, on the town truck's run (<see cref="TownTruckRun"/>), so whatever can be
/// done to a vehicle can be done to her. No free berth that holds her, no clear way in, or a sea above what she was made for: she turns back, and the
/// harbourmaster's ledger and a message say who and why.
/// <para>Figures [A]: how far her town may be, how long she stays, and the most her hold may carry (her own cargo capacity).</para>
/// </summary>
public static class SeaCallers
{
    /// <summary>How far from the colony her home town may lie, in world tiles [A]: a few days' coasting.</summary>
    public const float ReachTiles = 40f;
    /// <summary>How long she stays tied up, in hours [A]: about a trade caravan's stay.</summary>
    public static readonly IntRange StayHours = new(18, 30);
    /// <summary>How near the colony a coaster at sea must be to be the one who calls (LR45) [A]: about a day's sailing.</summary>
    public const float CoasterReachTiles = 6f;
    /// <summary>The trader her skipper is: heavy goods first (WB49).</summary>
    public const string TraderKind = "PhobosTrader_SeaCaller";

    /// <summary>A sea vehicle that could call: a built boat, not one of the submarines, of a tech her faction has.</summary>
    static bool CanCall(VehicleDef def, Faction? faction) => def.type == VehicleType.Sea && def.buildDef != null && def.techLevel <= (faction?.def.techLevel ?? TechLevel.Industrial)
        && !def.comps.Exists(static c => c is CompProperties_PhobosSubmersible);

    /// <summary>The boat a side would usually sail: its longest that could call, of a side of this tech or none (the Industrial). Null where none is made.</summary>
    public static VehicleDef? TypicalBoat(Faction? faction) => DefDatabase<VehicleDef>.AllDefsListForReading
        .Where(def => CanCall(def, faction)).OrderByDescending(static def => Mathf.Max(def.size.x, def.size.z)).FirstOrDefault();

    /// <summary>The towns that could send a boat: of a side not hostile to the colony, ports (<see cref="Ports.Is"/>), within reach of this map.</summary>
    static IEnumerable<Settlement> Towns(Map map) => Find.WorldObjects.Settlements.Where(town => town.Faction is { } f && !f.IsPlayer && !f.HostileTo(Faction.OfPlayer)
        && !f.defeated && f.def.humanlikeFaction && Ports.Is(town) && !TownHolders.Occupied(town) && WorldPlaces.TilesApart(map.Tile, town.Tile) <= ReachTiles);

    /// <summary>Whether this map has a harbour at all: a mooring post. Without one, no boat is asked to call and none turns back.</summary>
    public static bool HasHarbour(Map map) => CompPhobosMooringPost.On(map).Count > 0;

    static (MooringLine line, List<IntVec3> wayIn)? Berth(Map map, VehicleDef def) => FreeBerth(map, def, out _);

    /// <summary>Whether a boat has a berth: she lies on it, or she is under way to it, so that two are never sent to one (Framework 0.996.0).</summary>
    static bool Has(VehiclePawn boat, CellRect berth) =>
        boat.OccupiedRect().Overlaps(berth) || boat.vehiclePather is { Moving: true } pather && berth.Contains(pather.Destination.Cell);

    /// <summary>
    /// A free berth that holds this design and a way in to it, edge first, posts joined along a jetty counted as one (SB10); null when none, and
    /// <paramref name="lack"/> then says what is lacking. Any mod may ask it for a boat it brings in (Framework 0.996.0; D'thorga Submarines, a bought boat
    /// sailed to the buyer's mooring).
    /// </summary>
    /// <param name="except">The boat it is asked for, where she is on the map already: she takes no berth from herself.</param>
    public static (MooringLine line, List<IntVec3> wayIn)? FreeBerth(Map map, VehicleDef def, out BerthLack lack, VehiclePawn? except = null)
    {
        (int length, int beam) = MooringRule.Hull(def.size.x, def.size.z);
        lack = BerthLack.TooSmall;
        foreach (MooringLine line in MooringLines.On(map))
        {
            if (line.FitFor(length, beam) != MooringFit.Holds) continue;
            if (lack == BerthLack.TooSmall) lack = BerthLack.Taken;
            CellRect berth = line.Berth;
            if (MooringBerths.Blocked(berth, map) > 0) continue;
            if (Moorings.Boats(map).Any(b => b != except && Has(b, berth))) continue;
            lack = BerthLack.NoWayIn;
            // A post alone keeps its own way in, from the strip her own size beside it; a joined berth's from its whole length.
            List<IntVec3>? way = line.Joined
                ? Waterways.WayIn(line, length, beam, map)
                : Waterways.WayIn(line.Posts[0].parent.Position, line.Posts[0].parent.Rotation, length, beam, map);
            if (way is not { Count: > 0 }) continue;
            lack = BerthLack.None;
            return (line, way);
        }
        return null;
    }

    /// <summary>
    /// Where a boat of this design comes onto the map along a way in (edge first): the first cell of it where her whole hull, facing in from the edge, lies on open
    /// water clear of any other boat. Null where there is none. A caller of ours is far shorter than her way in is wide, so <see cref="Come"/> keeps its
    /// own plain inset; this one is for a hull that may lie close beside an edge (Framework 0.996.0).
    /// </summary>
    public static (IntVec3 cell, Rot4 facing)? Entry(Map map, VehicleDef def, IReadOnlyList<IntVec3> wayIn)
    {
        var others = Moorings.Boats(map).Select(static b => b.OccupiedRect()).ToList();
        foreach (IntVec3 cell in wayIn)
        {
            Rot4 facing = Inward(cell, map);
            CellRect hull = GenAdj.OccupiedRect(cell, facing, def.size);
            if (!hull.InBounds(map) || others.Any(o => o.Overlaps(hull)) || MooringBerths.Blocked(hull, map) > 0) continue;
            return (cell, facing);
        }
        return null;
    }

    /// <summary>
    /// The coasters the colony knows of that are out on the water within <see cref="CoasterReachTiles"/> of it, nearest first (Framework 0.648.0): the
    /// ones a gale on its waters may catch, for the harbour board's warning. Not those in port, nor one calling here (she is a boat on the map then).
    /// </summary>
    public static List<WorldObject_PhobosShip> KnownAtSeaNear(Map map) => Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosShip>()
        .Where(ship => !ship.Destroyed && ship.Shown && Find.WorldGrid[ship.Tile] is { WaterCovered: true } && WorldPlaces.SameLayer(ship.Tile, map.Tile)
            && WorldPlaces.TilesApart(ship.Tile, map.Tile) <= CoasterReachTiles)
        .OrderBy(ship => WorldPlaces.TilesApart(ship.Tile, map.Tile)).ToList();

    /// <summary>
    /// The coaster at sea nearest the colony that could be the one who calls (LR45, the owner's card <c>st4-callers</c>): out on the water within
    /// <see cref="CoasterReachTiles"/>, sailing (not weatherbound, turned back, boarded or already calling), of a side not hostile to the colony, with
    /// a home port. Null for none: then a caller is made as before.
    /// </summary>
    public static WorldObject_PhobosShip? CoasterNear(Map map) => Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosShip>()
        .Where(ship => !ship.Destroyed && !ship.Calling && !ship.Weatherbound && !ship.Homeward && ship.Faction is { IsPlayer: false, defeated: false } f
            && !f.HostileTo(Faction.OfPlayer) && ship.HomePort is { Destroyed: false } home && !TownHolders.Occupied(home) && Find.WorldGrid[ship.Tile] is { WaterCovered: true }
            && WorldPlaces.SameLayer(ship.Tile, map.Tile) && WorldPlaces.TilesApart(ship.Tile, map.Tile) <= CoasterReachTiles)
        .OrderBy(ship => WorldPlaces.TilesApart(ship.Tile, map.Tile)).FirstOrDefault();

    /// <summary>
    /// Who would call and in what, or why she turns back. Null town where no friend is near: then nothing happens at all. A refusal with a town and a
    /// design: she set out and turned back, for that reason; <c>reason</c> is <see cref="SeaTrade.TooRough"/> when the sea turned her back, else null.
    /// Since Framework 0.615.0 (LR45) a coaster already at sea near the colony is the one who calls, from her own home port, where there is one: the
    /// storyteller still chose the visit; she only gives it an origin.
    /// </summary>
    public static (Settlement? town, VehicleDef? def, string? refusal, string? reason, WorldObject_PhobosShip? coaster) Plan(Map map)
    {
        WorldObject_PhobosShip? coaster = CoasterNear(map);
        Settlement? town = coaster?.HomePort ?? Towns(map).RandomElementWithFallback();
        if (town?.Faction is not { } faction) return (null, null, null, null, null);
        // The longest boat of her side's that fits a free berth here, for the biggest hold; else the shortest, to say why she could not.
        List<VehicleDef> designs = DefDatabase<VehicleDef>.AllDefsListForReading.Where(d => CanCall(d, faction)).OrderByDescending(d => Mathf.Max(d.size.x, d.size.z)).ToList();
        if (designs.Count == 0) return (null, null, null, null, null);
        foreach (VehicleDef def in designs)
        {
            if (Berth(map, def) is null) continue;
            PlanetTile water = TileSea.WaterFor(map.Tile);
            if (water.Valid && TileSea.Now(map.Tile) is { } sea && sea.Waves > SeaLimit(def))
                return (town, def, "PhobosSeaCaller_TooRough".Translate(sea.Waves.ToString("0.0").Named("WAVES"), SeaLimit(def).ToString("0.#").Named("LIMIT")).Resolve(),
                    SeaTrade.TooRough, coaster);
            return (town, def, null, null, coaster);
        }
        VehicleDef smallest = designs[designs.Count - 1];
        (int length, int beam) = MooringRule.Hull(smallest.size.x, smallest.size.z);
        bool anyHolds = CompPhobosMooringPost.On(map).Any(p => p.FitFor(length, beam) == MooringFit.Holds);
        return (town, smallest, (anyHolds ? "PhobosSeaCaller_NoWayIn" : "PhobosSeaCaller_NoBerth").Translate().Resolve(), null, coaster);
    }

    /// <summary>The highest waves she was made for, empty, in metres (WB2's reading, as the harbour board gives it).</summary>
    public static double SeaLimit(VehicleDef def) => SeakeepingRule.Limit(SeakeepingRule.ByLength(Mathf.Max(def.size.x, def.size.z)));

    /// <summary>She comes: made, crewed and fuelled, at the map's edge on her way in, with her goods, sailing for the berth. False when she could not.</summary>
    public static bool Come(Map map, Settlement town, VehicleDef def, WorldObject_PhobosShip? coaster = null)
    {
        if (town.Faction is not { } faction || GameComponent_PhobosTownTrucks.Current is not { } store || Berth(map, def) is not { } berth) return false;
        (int length, int beam) = MooringRule.Hull(def.size.x, def.size.z);
        // Far enough in from the edge for her whole hull, along the way in.
        int inset = Mathf.Max(def.size.x, def.size.z) / 2 + 1;
        IntVec3 start = berth.wayIn.FirstOrDefault(c => c.x >= inset && c.z >= inset && c.x < map.Size.x - inset && c.z < map.Size.z - inset);
        if (!start.IsValid) return false;
        VehiclePawn boat = VehicleSpawner.GenerateVehicle(def, faction);
        // Out of the town that sent her, on her stern and in every line about her.
        BoatRegistry.Of(boat)?.SetPort(town);
        // LR45: a coaster from the traffic keeps her name, on her bow and in every line about her.
        if (coaster is { ShipName.Length: > 0 }) boat.Name = new NameSingle(coaster.ShipName);
        RaiderFlight.FuelAndCrew(boat, faction, map);
        Pawn? skipper = boat.AllPawnsAboard.FirstOrDefault(static pawn => pawn.RaceProps.Humanlike);
        if (skipper == null || !boat.HasEnoughOperators)
        {
            boat.Destroy();
            return false;
        }
        GenSpawn.Spawn(boat, start, map, Inward(start, map));
        skipper.trader ??= new Pawn_TraderTracker(skipper);
        if (DefDatabase<TraderKindDef>.GetNamedSilentFail(TraderKind) is { } kind)
        {
            skipper.trader.traderKind = kind;
            Stock(skipper, boat, kind, map, faction, coaster);
        }
        var run = new TownTruckRun
        {
            vehicle = boat, driver = skipper, owner = "", stayTicks = StayHours.RandomInRange * GenDate.TicksPerHour, since = Find.TickManager.TicksGame,
            town = town.LabelCap, bySea = true,
        };
        // The middle of the berth, so she lies along it whichever way round she comes.
        if (!run.GoTo(berth.line.Berth.CenterCell)) run.Park();
        store.Add(run);
        if (coaster != null)
        {
            run.coasterId = coaster.ID;
            coaster.BeginCall(map.Parent?.LabelCap ?? "");
            if (Seen.Wants("vehicles.sea-caller", boat, "from traffic")) Seen.Note("vehicles.sea-caller", boat, coaster.ShipName + ", " + town.LabelCap, "from traffic");
        }
        Messages.Message("PhobosSeaCaller_Coming".Translate(BoatRegistry.Called(boat).Named("BOAT")).Resolve(), boat,
            MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("vehicles.sea-caller", boat, "coming")) Seen.Note("vehicles.sea-caller", boat, town.LabelCap + ", " + def.defName, "coming");
        return true;
    }

    /// <summary>
    /// She turned back: a message, and a line in the harbourmaster's ledger. When the sea turned her (<paramref name="reason"/> is
    /// <see cref="SeaTrade.TooRough"/>), her port's economy hears of it (ST3); a missing berth is the colony's harbour, never the port's trade.
    /// </summary>
    public static void TurnedBack(Map map, Settlement town, VehicleDef def, string why, string? reason)
    {
        if (reason == SeaTrade.TooRough) SeaTrade.TurnedBack?.Invoke(town, map.Tile, reason);
        string boat = "PhobosHarbour_Called".Translate(def.LabelCap.Named("BOAT"), town.LabelCap.Named("PORT")).Resolve();
        Messages.Message("PhobosSeaCaller_TurnedBack".Translate(boat.Named("BOAT"), why.Named("WHY")).Resolve(), MessageTypeDefOf.NeutralEvent, historical: false);
        HarbourLedger.TurnedBackFrom(map.Tile, boat, why);
        if (Seen.Wants("vehicles.sea-caller", null, "turned back")) Seen.Note("vehicles.sea-caller", null, town.LabelCap + ": " + why, "turned back");
    }

    /// <summary>
    /// Her goods, made as a trader's stock of this kind and kept to what her hold could carry: the heaviest stacks are put ashore first until she is
    /// within her cargo capacity (heavy goods are what a boat brings, WB49, but never more than she could float). Carried by her skipper, so the game's own
    /// trade window sells them; what is bought is put down by him, on the jetty.
    /// </summary>
    static void Stock(Pawn skipper, VehiclePawn boat, TraderKindDef kind, Map map, Faction faction, WorldObject_PhobosShip? coaster)
    {
        List<Thing> goods = ThingSetMakerDefOf.TraderStock.root.Generate(new ThingSetMakerParams { traderDef = kind, tile = map.Tile, makingFaction = faction });
        // Framework 0.652.0 (LR47): a coaster from the traffic brings her own hold, the stock's silver and animals kept.
        if (coaster?.CargoNow is { Empty: false } hold)
        {
            foreach (Thing thing in goods.Where(static t => t is not Pawn && t.def != ThingDefOf.Silver).ToList())
            {
                goods.Remove(thing);
                thing.Destroy();
            }
            goods.AddRange(SeaCargo.Make(hold, kind, faction.def.techLevel, coaster.ID));
            if (Seen.Wants("vehicles.sea-caller", boat, "cargo")) Seen.Note("vehicles.sea-caller", boat, coaster.ShipName + ": " + SeaCargo.Words(hold), "cargo",
                new[] { new KeyValuePair<string, double>("silver", hold.Total) });
        }
        float room = boat.GetStatValue(VehicleStatDefOf.CargoCapacity);
        float mass = goods.Sum(static t => t.GetStatValue(StatDefOf.Mass) * t.stackCount);
        foreach (Thing heavy in goods.OrderByDescending(static t => t.GetStatValue(StatDefOf.Mass) * t.stackCount).ToList())
        {
            if (mass <= room || heavy.def == ThingDefOf.Silver) continue;
            mass -= heavy.GetStatValue(StatDefOf.Mass) * heavy.stackCount;
            goods.Remove(heavy);
            heavy.Destroy();
        }
        foreach (Thing thing in goods)
        {
            if (thing is Pawn animal) Find.WorldPawns.PassToWorld(animal);
            else if (!skipper.inventory.innerContainer.TryAdd(thing)) thing.Destroy();
        }
    }

    /// <summary>The crew a boat of this design sails with: every seat that moves her, as a caller is crewed (<see cref="RaiderFlight.FuelAndCrew"/>).</summary>
    public static int Crew(VehicleDef def) => def.properties?.roles?.Where(static r => (r.HandlingTypes & HandlingType.Movement) != 0).Sum(static r => r.Slots) ?? 0;

    /// <summary>The silver her skipper carries.</summary>
    public static int Silver(Pawn skipper) => skipper.inventory?.innerContainer.TotalStackCountOfDef(ThingDefOf.Silver) ?? 0;

    /// <summary>She has tied up and her skipper is ashore: a message and the ledger.</summary>
    internal static void TiedUp(TownTruckRun run, VehiclePawn boat, Pawn skipper)
    {
        bool moored = Moorings.PostOf(boat) != null;
        Messages.Message((moored ? "PhobosSeaCaller_Moored" : "PhobosSeaCaller_Anchored").Translate(BoatRegistry.Called(boat).Named("BOAT"),
            skipper.LabelShort.Named("SKIPPER")).Resolve(), new LookTargets(skipper), MessageTypeDefOf.PositiveEvent, historical: false);
        HarbourLedger.CallerTiedUp(boat);
        if (Seen.Wants("vehicles.sea-caller", boat, moored ? "moored" : "short")) Seen.Note("vehicles.sea-caller", boat, run.town, moored ? "moored" : "short");
    }

    /// <summary>She sails for home: the ledger says what was traded, from the silver her skipper carries now against when she tied up.</summary>
    internal static void Sailing(TownTruckRun run, VehiclePawn boat, Pawn? skipper)
    {
        int traded = skipper != null && run.silverAtArrival >= 0 ? Silver(skipper) - run.silverAtArrival : 0;
        HarbourLedger.CallerLeft(boat, traded);
        // Her port's economy hears she traded and sailed (ST2). The trade itself was counted, for her port, when the trade window closed (HomePortOf).
        if (BoatRegistry.Of(boat)?.PortPlace is Settlement home) SeaTrade.Arrived?.Invoke(home, null, boat.Map?.Tile ?? home.Tile, traded);
        if (Seen.Wants("vehicles.sea-caller", boat, "sailed")) Seen.Note("vehicles.sea-caller", boat, run.town + ", " + traded + " silver", "sailed");
    }

    /// <summary>The town a caller's skipper sailed from, while he is on her run; null for anyone else (ST2: the trade window credits her port).</summary>
    public static Settlement? HomePortOf(Pawn pawn) =>
        GameComponent_PhobosTownTrucks.Current?.RunOf(pawn) is { bySea: true, vehicle: { } boat } ? BoatRegistry.Of(boat)?.PortPlace as Settlement : null;

    /// <summary>The dry cell beside her nearest her skipper, where he steps aboard; her own cell where there is none.</summary>
    internal static IntVec3 Gangway(VehiclePawn boat, Pawn skipper)
    {
        Map map = boat.Map;
        IntVec3 best = boat.Position;
        float bestDistance = float.MaxValue;
        foreach (IntVec3 cell in boat.OccupiedRect().ExpandedBy(1).EdgeCells)
        {
            if (!cell.InBounds(map) || !cell.Standable(map) || !skipper.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)) continue;
            float distance = cell.DistanceToSquared(skipper.Position);
            if (distance >= bestDistance) continue;
            best = cell;
            bestDistance = distance;
        }
        return best;
    }

    /// <summary>Which way she faces coming in: away from the edge she entered by.</summary>
    static Rot4 Inward(IntVec3 cell, Map map)
    {
        int west = cell.x, east = map.Size.x - 1 - cell.x, south = cell.z, north = map.Size.z - 1 - cell.z;
        int least = Mathf.Min(Mathf.Min(west, east), Mathf.Min(south, north));
        return least == west ? Rot4.East : least == east ? Rot4.West : least == south ? Rot4.North : Rot4.South;
    }
}

/// <summary>
/// A coastal friend's boat calls (WB48): an ordinary incident any storyteller may pick, for a colony home with a mooring post. Who comes, and whether
/// she can get in, is <see cref="SeaCallers.Plan"/>'s: a boat that cannot turns back and says why, so a harbour that cannot take her learns it.
/// </summary>
public class IncidentWorker_PhobosSeaCaller : IncidentWorker
{
    protected override bool CanFireNowSub(IncidentParms parms) =>
        parms.target is Map map && map.IsPlayerHome && SeaCallers.HasHarbour(map) && SeaCallers.Plan(map).town != null;

    protected override bool TryExecuteWorker(IncidentParms parms)
    {
        if (parms.target is not Map map) return false;
        (Settlement? town, VehicleDef? def, string? refusal, string? reason, WorldObject_PhobosShip? coaster) = SeaCallers.Plan(map);
        if (town == null || def == null) return false;
        if (refusal != null)
        {
            SeaCallers.TurnedBack(map, town, def, refusal, reason);
            return true;
        }
        return SeaCallers.Come(map, town, def, coaster);
    }
}

/// <summary>Tells the Framework, once at start-up, how to find a caller's home port, so trade with her skipper counts for the town she sailed from (ST2),
/// and what a side's coasters are made for at sea (LR42).</summary>
[StaticConstructorOnStartup]
public static class SeaCallerPorts
{
    static SeaCallerPorts()
    {
        SeaTrade.HomePortOf = SeaCallers.HomePortOf;
        // LR42 (Framework 0.614.0): a coaster at sea is held to her side's typical boat's limit, as a caller is.
        SeaTravellers.WaveLimit = static faction => SeaCallers.TypicalBoat(faction) is { } boat ? SeaCallers.SeaLimit(boat) : null;
        // LR46 (Framework 0.650.0): a coaster's hull is worth her typical boat's, and a convoy of the player's sails in what its weakest boat was made for.
        SeaDistress.HullValue = static faction => SeaCallers.TypicalBoat(faction) is { } boat ? boat.BaseMarketValue : null;
        SeaDistress.ConvoyLimit = static caravan => caravan is VehicleCaravan convoy && convoy.VehiclesListForReading.Where(static v => v.VehicleDef.type == VehicleType.Sea)
            .Select(static v => SeaCallers.SeaLimit(v.VehicleDef)).DefaultIfEmpty(-1).Min() is var least && least >= 0 ? least : null;
        // LR44 (Framework 0.615.0): a coaster's crew is her typical boat's, as a caller's is.
        SeaMeetings.CrewOf = static faction => SeaCallers.TypicalBoat(faction) is { } boat ? SeaCallers.Crew(boat) : null;
        // LR52 (Framework 0.672.0): a coast station sends the forecast its home's harbour boards read, the best of them.
        SeaTravellers.BoardHours = static map =>
        {
            int best = 0;
            foreach (CompPhobosHarbourBoard board in CompPhobosHarbourBoard.On(map))
                if (board.ForecastHours > best) best = board.ForecastHours;
            return best;
        };
    }
}
