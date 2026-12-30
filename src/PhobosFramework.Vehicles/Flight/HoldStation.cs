using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;
using Phobos.Framework.Skies;
using Phobos.Framework.Vehicles.Rules;

namespace Phobos.VehicleSystems;

/// <summary>
/// An aircraft holding station over a world tile (Framework 0.357.0; docs/development/electronic-warfare.md, EW7; the owner's card of 27 Nov
/// 2026, "Both a 'hold station' order and in transit"): it flies there, then circles the tile's neighbours for as long as its fuel allows,
/// turning for home in time to make it with the return flight's margin. Vehicle Framework's own circling is not used: it stops after one
/// node unless in recon, and is lost on a load. Instead the ring is plain nodes, kept topped up by the flight's rare look
/// (<see cref="HoldStation.Look"/>), so the path never runs empty and Arrived runs once, on reaching the tile. Saved with the flight's path,
/// as every arrival action is. What it is for: a radio relay from height (the Radio Framework's aircraft relay reads it).
/// </summary>
public class ArrivalAction_PhobosHoldStation : VehicleArrivalAction
{
    PlanetTile centre = PlanetTile.Invalid;
    bool holding;
    MapParent? home;
    IntVec3 homeCell = IntVec3.Invalid;
    Rot4 homeRot = Rot4.North;
    // UA16 (Framework 0.567.0): the convoy or aircraft it escorts, whose tile the hold's centre follows; and whether it escorts at all, kept apart
    // so an escort whose charge is gone by a load still ends as an escort.
    WorldObject? charge;
    bool escorting;
    // UA15 (Framework 0.573.0): a scout's hold, circling a wider ring to search, and how many air-defence sites the colony knew of when it
    // was ordered, so it can say on turning home how many it found.
    bool scouting;
    int knownAtStart;

    public ArrivalAction_PhobosHoldStation() { }

    public ArrivalAction_PhobosHoldStation(VehiclePawn vehicle, PlanetTile centre, MapParent? home, IntVec3 homeCell, Rot4 homeRot,
        WorldObject? charge = null, bool scouting = false) : base(vehicle)
    {
        this.centre = centre;
        this.home = home;
        this.homeCell = homeCell;
        this.homeRot = homeRot;
        this.charge = charge;
        escorting = charge != null;
        this.scouting = scouting;
        if (scouting) knownAtStart = HoldStation.KnownSites();
    }

    /// <summary>Whether this hold is a scout's search (UA15).</summary>
    public bool Scouting => scouting;

    /// <summary>How many tiles out from the centre it circles: a scout's wider search ring, or the tile's neighbours.</summary>
    public int Rings => scouting ? HoldStation.ScoutRings : 1;

    /// <summary>The tile it holds over.</summary>
    public PlanetTile Centre => centre;

    /// <summary>The convoy or aircraft it escorts, or null (UA16).</summary>
    public WorldObject? Charge => charge;

    /// <summary>Whether this hold escorts a charge (UA16), even one gone since.</summary>
    public bool Escorting => escorting;

    /// <summary>Moves the ring's centre to where its charge is now (UA16).</summary>
    internal void Follow(PlanetTile tile) => centre = tile;

    /// <summary>Whether it has reached the tile and is circling it (false on the way there).</summary>
    public bool Holding => holding;

    /// <summary>Where it goes when the hold ends: the colony it was sent from, or the nearest home.</summary>
    public MapParent? Home => home;

    public VehiclePawn Vehicle => vehicle;

    public override bool DestroyOnArrival => false;

    /// <summary>On reaching the tile: it starts circling, the ring put in place before Vehicle Framework looks for the next node.</summary>
    public override void Arrived(GlobalTargetInfo target)
    {
        bool first = !holding;
        holding = true;
        if (AerialVehicle is not { } flight) return;
        HoldStation.TopUp(flight, centre, Rings);
        if (!first) return;
        if (scouting)
        {
            Messages.Message("PhobosScout_MsgSearching".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), flight, MessageTypeDefOf.NeutralEvent,
                historical: false);
            if (Seen.Wants("flight.scout", vehicle, "searching")) Seen.Note("flight.scout", vehicle, "searching the ring", "searching");
            return;
        }
        if (escorting)
        {
            Messages.Message("PhobosEscort_MsgEscorting".Translate(vehicle.LabelShort.Named("VEHICLE"), (charge?.LabelCap ?? "").Named("CHARGE")).Resolve(),
                flight, MessageTypeDefOf.NeutralEvent, historical: false);
            if (Seen.Wants("flight.escort", vehicle, "with")) Seen.Note("flight.escort", vehicle, charge?.LabelCap ?? "", "with");
            return;
        }
        Messages.Message("PhobosHold_MsgHolding".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), flight, MessageTypeDefOf.NeutralEvent,
            historical: false);
        if (Seen.Wants("flight.hold-station", vehicle, "holding")) Seen.Note("flight.hold-station", vehicle, "over the tile", "holding");
    }

    /// <summary>Ends the hold: home if the fuel allows, landing where it took off from when that is known; else down where it is.</summary>
    public void EndHold(AerialVehicleInFlight flight)
    {
        holding = false;
        if (escorting) EscortWatch.Forget(vehicle);
        if (scouting) HoldStation.ScoutDone(flight, vehicle, knownAtStart);
        if (home is { HasMap: true } && ReturnFlight.EnoughFuel(vehicle, centre, home.Tile))
        {
            flight.OrderFlyToTiles(new List<FlightNode> { new(new GlobalTargetInfo(home.Tile)) }, ReturnFlight.Landing(vehicle, home, homeCell, homeRot));
            return;
        }
        Messages.Message("PhobosAirdrop_MsgNoFuelHome".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.NegativeEvent);
        flight.SwitchToCaravan();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref centre, "PhobosHold_Centre", PlanetTile.Invalid);
        Scribe_Values.Look(ref holding, "PhobosHold_Holding");
        Scribe_References.Look(ref home, "PhobosHold_Home");
        Scribe_Values.Look(ref homeCell, "PhobosHold_HomeCell", IntVec3.Invalid);
        Scribe_Values.Look(ref homeRot, "PhobosHold_HomeRot", Rot4.North);
        Scribe_References.Look(ref charge, "PhobosHold_Charge");
        Scribe_Values.Look(ref escorting, "PhobosHold_Escorting");
        Scribe_Values.Look(ref scouting, "PhobosHold_Scouting");
        Scribe_Values.Look(ref knownAtStart, "PhobosHold_KnownAtStart");
    }
}

/// <summary>
/// The hold-station order's service (Framework 0.357.0): ordering it, keeping the ring topped up, and turning for home on fuel. Called from the
/// world-map flight comp's rare look (<see cref="WorldObjectComp_PhobosFlightSystems"/>) and its buttons. Cost: one path count and, while
/// holding, one fuel sum per flight each rare tick; nothing for an aircraft not holding.
/// </summary>
public static class HoldStation
{
    /// <summary>Extra tiles of fuel kept over the way home, so it turns before the margin is gone (a lap's worth; authored).</summary>
    public static readonly float ReserveTiles = (float)BingoRule.Hold.ReserveTiles;

    /// <summary>Nodes kept ahead of a holding aircraft, a lap's worth, so its path never runs empty between looks (a fast aircraft may pass
    /// several tiles in one).</summary>
    const int KeepAhead = 7;

    static readonly List<PlanetTile> ring = new();
    static readonly List<PlanetTile> inner = new();
    static readonly List<PlanetTile> next = new();

    /// <summary>
    /// How many tiles out a scout circles (UA15) [authored]: two, a ring of about a dozen tiles, wide enough that its direction-finding set takes
    /// bearings from well-spaced places (two crossing at <c>DirectionFinding.MinCrossDegrees</c> or more fix a site) while each lap stays short.
    /// </summary>
    public const int ScoutRings = 2;

    /// <summary>The hold a flight is on, or null.</summary>
    public static ArrivalAction_PhobosHoldStation? Of(AerialVehicleInFlight flight) =>
        flight.flightPath?.ArrivalAction as ArrivalAction_PhobosHoldStation;

    /// <summary>Whether this aircraft is circling over its tile now (false on the way there, or not on a hold).</summary>
    public static bool Holding(AerialVehicleInFlight flight) => Of(flight) is { Holding: true } && flight.Flying;

    /// <summary>
    /// Adds a lap to the path while fewer than a few nodes are left: the tiles <paramref name="rings"/> steps out from the centre (its neighbours
    /// for one), in compass order round it so the lap is a circle and not a zigzag.
    /// </summary>
    public static void TopUp(AerialVehicleInFlight flight, PlanetTile centre, int rings = 1)
    {
        if (flight.flightPath == null || flight.flightPath.Count >= KeepAhead || !centre.Valid) return;
        RingOf(centre, rings);
        if (ring.Count == 0) ring.Add(centre);
        foreach (PlanetTile tile in ring) flight.flightPath.AddNode(tile);
    }

    /// <summary>Fills <see cref="ring"/> with the tiles exactly <paramref name="rings"/> steps from the centre, in compass order round it.</summary>
    static void RingOf(PlanetTile centre, int rings)
    {
        ring.Clear();
        Find.WorldGrid.GetTileNeighbors(centre, ring);
        if (rings <= 1) return;
        inner.Clear();
        inner.Add(centre);
        for (int step = 1; step < rings; step++)
        {
            next.Clear();
            foreach (PlanetTile tile in ring)
            {
                int before = next.Count;
                Find.WorldGrid.GetTileNeighbors(tile, next);
                for (int i = next.Count - 1; i >= before; i--)
                    if (inner.Contains(next[i]) || ring.Contains(next[i]) || next.IndexOf(next[i]) < i) next.RemoveAt(i);
            }
            inner.AddRange(ring);
            ring.Clear();
            ring.AddRange(next);
        }
        ring.Sort((a, b) => Find.WorldGrid.GetHeadingFromTo(centre, a).CompareTo(Find.WorldGrid.GetHeadingFromTo(centre, b)));
    }

    /// <summary>Why this aircraft cannot hold over that tile now, or null: the fuel to get there, hold a little and get home.</summary>
    public static string? Refusal(AerialVehicleInFlight flight, VehiclePawn vehicle, PlanetTile tile) => Refusal(flight, vehicle, tile, 1);

    /// <summary>The same for a ring <paramref name="rings"/> tiles out: the way home counted from its far side.</summary>
    static string? Refusal(AerialVehicleInFlight flight, VehiclePawn vehicle, PlanetTile tile, int rings)
    {
        if (!tile.Valid) return "PhobosHold_NoTile".Translate().Resolve();
        PlanetTile here = FlightPlace.TileUnder(flight);
        MapParent? home = NearestHome(tile);
        if (vehicle.CompFueledTravel is not { } fuel || vehicle.CompVehicleLauncher is not { } launcher) return null;
        float there = WorldPlaces.TilesApart(here, tile);
        float back = home != null && WorldPlaces.SameLayer(tile, home.Tile) ? WorldPlaces.TilesApart(tile, home.Tile) + (rings - 1) : 0f;
        float burn = launcher.FuelNeededToLaunchAtDist((float)BingoRule.Hold.Tiles(there + back));
        return BingoRule.Hold.Enough(fuel.Fuel, burn) ? null : "PhobosHold_NoFuel".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
    }

    /// <summary>Sends the aircraft to hold over a tile, telling the player what it did or why not.</summary>
    public static void Order(AerialVehicleInFlight flight, VehiclePawn vehicle, PlanetTile tile)
    {
        if (Refusal(flight, vehicle, tile) is { } refused)
        {
            Messages.Message(refused, flight, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        MapParent? home = NearestHome(tile);
        var hold = new ArrivalAction_PhobosHoldStation(vehicle, tile, home, IntVec3.Invalid, Rot4.North);
        flight.OrderFlyToTiles(new List<FlightNode> { new(tile) }, hold);
        Messages.Message("PhobosHold_MsgOrdered".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), flight, MessageTypeDefOf.SilentInput,
            historical: false);
        if (Seen.Wants("flight.hold-station", vehicle, "ordered")) Seen.Note("flight.hold-station", vehicle, "ordered", "ordered");
    }

    /// <summary>The player's End hold: home now.</summary>
    public static void End(AerialVehicleInFlight flight)
    {
        if (Of(flight) is not { } hold) return;
        Messages.Message("PhobosHold_MsgEnded".Translate(hold.Vehicle.LabelShort.Named("VEHICLE")).Resolve(), flight, MessageTypeDefOf.SilentInput,
            historical: false);
        hold.EndHold(flight);
    }

    /// <summary>
    /// The flight's rare look: while holding, the ring kept topped up, and the turn for home once the fuel left is what the way home needs with
    /// the return margin and a lap in hand. With no home to go to, it comes down where it is at the same reserve.
    /// </summary>
    public static void Look(AerialVehicleInFlight flight, VehiclePawn vehicle)
    {
        if (Of(flight) is not { } hold || !flight.Flying) return;
        // UA16: an escort follows its charge first, on the way there too, and ends when it is gone.
        if (Follow(flight, vehicle, hold)) return;
        if (hold.Escorting) EscortWatch.Look(flight, vehicle, hold);
        if (!hold.Holding) return;
        TopUp(flight, hold.Centre, hold.Rings);
        if (vehicle.CompFueledTravel is not { } fuel || vehicle.CompVehicleLauncher is not { } launcher) return;
        // UA15: a scout may be on the far side of its wider ring when it turns, so that much more is kept for the way back.
        float back = hold.Home is { HasMap: true } home && WorldPlaces.SameLayer(hold.Centre, home.Tile) ? WorldPlaces.TilesApart(hold.Centre, home.Tile) + (hold.Rings - 1) : 0f;
        if (!BingoRule.Hold.Bingo(fuel.Fuel, launcher.FuelNeededToLaunchAtDist((float)BingoRule.Hold.Tiles(back)))) return;
        Messages.Message("PhobosHold_MsgFuel".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), flight, MessageTypeDefOf.CautionInput,
            historical: false);
        if (Seen.Wants("flight.hold-station", vehicle, "fuel")) Seen.Note("flight.hold-station", vehicle, "turned for home on fuel", "fuel");
        hold.EndHold(flight);
    }

    // ---- Scout (UA15, Framework 0.573.0; docs/development/autonomous-aircraft.md) ----

    /// <summary>
    /// Sends the aircraft to scout round a tile (UA15): a hold whose ring is <see cref="ScoutRings"/> tiles out, so it searches a wider patch. With
    /// nobody aboard it goes quiet as it is sent (the agent's lean, taken by the owner on 10 Dec 2026: a crewless scout flies quiet from take-off),
    /// so it searches by listening: its direction-finding set fixes a radar it hears from two places on the ring, and its warning receiver tells of
    /// one. The player may switch its radar back on, to search the sea with a radar that sees vessels and send the picture home. A crewed aircraft
    /// keeps its radar as the crew left it.
    /// </summary>
    public static void OrderScout(AerialVehicleInFlight flight, VehiclePawn vehicle, PlanetTile tile)
    {
        if (Refusal(flight, vehicle, tile, ScoutRings) is { } refused)
        {
            Messages.Message(refused, flight, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        var hold = new ArrivalAction_PhobosHoldStation(vehicle, tile, NearestHome(tile), IntVec3.Invalid, Rot4.North, scouting: true);
        flight.OrderFlyToTiles(new List<FlightNode> { new(tile) }, hold);
        bool quiet = vehicle.Faction == Faction.OfPlayer && !RemoteControl.CrewDrives(vehicle) && !EmissionControl.Silent(vehicle) && !EmissionControl.KeptOn(vehicle);
        if (quiet) EmissionControl.Set(vehicle, true);
        Messages.Message((quiet ? "PhobosScout_MsgOrderedQuiet" : "PhobosScout_MsgOrdered").Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), flight,
            MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("flight.scout", vehicle, "ordered")) Seen.Note("flight.scout", vehicle, quiet ? "ordered, gone quiet" : "ordered", "ordered");
    }

    /// <summary>How many air-defence sites the colony knows of now (none without the skies).</summary>
    internal static int KnownSites()
    {
        if (WorldComponent_PhobosSkies.Current is not { } skies) return 0;
        int known = 0;
        foreach (SkySite site in skies.Sites) if (site.Known) known++;
        return known;
    }

    /// <summary>A scout turning for home says how many sites the colony has come to know of while it searched (by it or anyone else).</summary>
    internal static void ScoutDone(AerialVehicleInFlight flight, VehiclePawn vehicle, int knownAtStart)
    {
        int found = System.Math.Max(0, KnownSites() - knownAtStart);
        Messages.Message("PhobosScout_MsgDone".Translate(vehicle.LabelShort.Named("VEHICLE"), found.Named("COUNT")).Resolve(), flight,
            found > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("flight.scout", vehicle, "done"))
            Seen.Note("flight.scout", vehicle, found + " sites found", "done", new[] { new KeyValuePair<string, double>("found", found) });
    }

    // ---- Escort (UA16, Framework 0.567.0; docs/development/autonomous-aircraft.md) ----

    /// <summary>How far its charge may move from the ring's centre before the escort turns to follow, in tiles [authored]: a lap's reach, so it
    /// keeps over the charge without chasing every step.</summary>
    const float FollowTiles = 1.5f;

    /// <summary>Whether an aircraft may escort this world object: a convoy or another aircraft of the colony's, on the world map now.</summary>
    public static bool MayEscort(AerialVehicleInFlight flight, WorldObject? target) =>
        target != null && target != flight && target.Faction == Faction.OfPlayer && target is Caravan or AerialVehicleInFlight && On(target);

    /// <summary>Whether the charge is still on the world map: a convoy that reached a map, or an aircraft that landed, is gone from it.</summary>
    static bool On(WorldObject? charge) => charge is { Destroyed: false } && Find.WorldObjects.Contains(charge);

    /// <summary>Where the charge is: an aircraft's tile under it, a convoy's tile.</summary>
    public static PlanetTile TileOf(WorldObject charge) => charge is AerialVehicleInFlight flight ? FlightPlace.TileUnder(flight) : charge.Tile;

    /// <summary>Why this aircraft cannot escort that, or null: not a convoy or aircraft of the colony's, or not the fuel to reach it and come home.</summary>
    public static string? EscortRefusal(AerialVehicleInFlight flight, VehiclePawn vehicle, WorldObject? target) =>
        !MayEscort(flight, target) ? "PhobosEscort_NoCharge".Translate().Resolve() : Refusal(flight, vehicle, TileOf(target!));

    /// <summary>Sends the aircraft to escort a convoy or another aircraft, telling the player what it did or why not.</summary>
    public static void OrderEscort(AerialVehicleInFlight flight, VehiclePawn vehicle, WorldObject? target)
    {
        if (EscortRefusal(flight, vehicle, target) is { } refused)
        {
            Messages.Message(refused, flight, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        PlanetTile tile = TileOf(target!);
        var hold = new ArrivalAction_PhobosHoldStation(vehicle, tile, NearestHome(tile), IntVec3.Invalid, Rot4.North, target);
        flight.OrderFlyToTiles(new List<FlightNode> { new(tile) }, hold);
        Messages.Message("PhobosEscort_MsgOrdered".Translate(vehicle.LabelShort.Named("VEHICLE"), target!.LabelCap.Named("CHARGE")).Resolve(), flight,
            MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("flight.escort", vehicle, "ordered")) Seen.Note("flight.escort", vehicle, target.LabelCap, "ordered");
    }

    /// <summary>
    /// An escort's look (UA16): its charge gone, it turns for home (true); moved past <see cref="FollowTiles"/>, the ring's centre moves to it and the
    /// aircraft flies there. Cost: one distance per escort each rare look.
    /// </summary>
    static bool Follow(AerialVehicleInFlight flight, VehiclePawn vehicle, ArrivalAction_PhobosHoldStation hold)
    {
        if (!hold.Escorting) return false;
        if (!On(hold.Charge))
        {
            Messages.Message("PhobosEscort_MsgDone".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), flight, MessageTypeDefOf.NeutralEvent,
                historical: false);
            if (Seen.Wants("flight.escort", vehicle, "done")) Seen.Note("flight.escort", vehicle, "charge gone, turned for home", "done");
            hold.EndHold(flight);
            return true;
        }
        PlanetTile at = TileOf(hold.Charge!);
        if (!at.Valid || WorldPlaces.TilesApart(at, hold.Centre) < FollowTiles) return false;
        hold.Follow(at);
        flight.OrderFlyToTiles(new List<FlightNode> { new(at) }, hold);
        if (Seen.Wants("flight.escort", vehicle, "follows")) Seen.Note("flight.escort", vehicle, hold.Charge!.LabelCap, "follows");
        return false;
    }

    /// <summary>Whether there is anything of the colony's on the world map this aircraft could escort.</summary>
    static bool AnyCharge(AerialVehicleInFlight flight) => Find.WorldObjects.AllWorldObjects.Any(each => MayEscort(flight, each));

    /// <summary>The player's home colony nearest a tile, or null.</summary>
    internal static MapParent? NearestHome(PlanetTile tile) => Find.Maps
        .Where(map => map.IsPlayerHome && map.Parent != null)
        .Select(map => map.Parent)
        .OrderBy(parent => WorldPlaces.TilesApart(tile, parent.Tile))
        .FirstOrDefault();

    // ---- Buttons on the flight (presentation only) ----

    static Texture2D HoldIcon => SystemIcons.For("Phobos/VehicleSystems/Flight/Circle");
    static Texture2D EndIcon => SystemIcons.For("Phobos/VehicleSystems/Flight/RoundStop");
    /// <summary>UA16: the escort borrows our Fly to picture until its own is drawn.</summary>
    static Texture2D EscortIcon => SystemIcons.For("Phobos/VehicleSystems/Flight/FlyTo");
    /// <summary>UA15: the scout's own picture, a search ring with a bearing line (scripts/art/draw_scout_icon.py).</summary>
    static Texture2D ScoutIcon => SystemIcons.For("Phobos/VehicleSystems/Flight/Scout");

    /// <summary>"Hold station over…" while flying and not on a hold; "End hold" while on one.</summary>
    public static IEnumerable<Gizmo> Gizmos(AerialVehicleInFlight flight, VehiclePawn vehicle)
    {
        if (!flight.Flying) yield break;
        if (Of(flight) is { } hold)
        {
            yield return new Command_Action
            {
                defaultLabel = (hold.Escorting ? "PhobosEscort_GizmoEnd" : hold.Scouting ? "PhobosScout_GizmoEnd" : "PhobosHold_GizmoEnd").Translate().Resolve(),
                defaultDesc = "PhobosHold_GizmoEndDesc".Translate().Resolve(),
                icon = EndIcon,
                action = () => End(flight),
            };
            yield break;
        }
        // UA16: escort a convoy or another aircraft; greyed, saying why, with nothing of the colony's on the world map to escort.
        var escort = new Command_Action
        {
            defaultLabel = "PhobosEscort_Gizmo".Translate().Resolve(),
            defaultDesc = "PhobosEscort_GizmoDesc".Translate().Resolve(),
            icon = EscortIcon,
            action = () => Find.WorldTargeter.BeginTargeting(target =>
            {
                if (!MayEscort(flight, target.WorldObject))
                {
                    Messages.Message("PhobosEscort_NoCharge".Translate().Resolve(), MessageTypeDefOf.RejectInput, historical: false);
                    return false;
                }
                OrderEscort(flight, vehicle, target.WorldObject);
                return true;
            }, canTargetTiles: false, mouseAttachment: EscortIcon),
        };
        if (!AnyCharge(flight)) escort.Disable("PhobosEscort_NothingToEscort".Translate().Resolve());
        yield return escort.In(BarFamilyDefOf.PhobosBar_FlightPlanning, "world.escort");
        yield return new Command_Action
        {
            defaultLabel = "PhobosHold_Gizmo".Translate().Resolve(),
            defaultDesc = "PhobosHold_GizmoDesc".Translate().Resolve(),
            icon = HoldIcon,
            action = () => Find.WorldTargeter.BeginTargeting(target =>
            {
                Order(flight, vehicle, target.Tile);
                return true;
            }, canTargetTiles: true, mouseAttachment: HoldIcon),
        }.In(BarFamilyDefOf.PhobosBar_FlightPlanning, "world.hold");
        yield return new Command_Action
        {
            defaultLabel = "PhobosScout_Gizmo".Translate().Resolve(),
            defaultDesc = "PhobosScout_GizmoDesc".Translate(ScoutRings.Named("RINGS")).Resolve(),
            icon = ScoutIcon,
            action = () => Find.WorldTargeter.BeginTargeting(target =>
            {
                OrderScout(flight, vehicle, target.Tile);
                return true;
            }, canTargetTiles: true, mouseAttachment: ScoutIcon),
        }.In(BarFamilyDefOf.PhobosBar_FlightPlanning, "world.scout");
    }
}
