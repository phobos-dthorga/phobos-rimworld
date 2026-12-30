using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What a supply truck does at a stop (the owner's card of 26 Nov 2026: "Chosen per stop").</summary>
public enum SupplyStopAction
{
    /// <summary>Only waits its time.</summary>
    Wait,
    /// <summary>Leaves everything it carries: into the depot on the tile (made if none), or on the ground beside it on a colony's map.</summary>
    Deliver,
    /// <summary>Takes everything the depot on the tile holds that it can carry. Not on a map: colonists load it there by hand.</summary>
    Fetch,
    /// <summary>At another faction's town (Framework 0.400.0): a colonist trades for it by radio while it waits (the owner's cards of 1 Dec 2026).</summary>
    Trade,
    /// <summary>At another faction's town (Framework 0.400.0): gives everything it carries for goodwill, as an aircraft's gift stop does.</summary>
    Gift,
}

/// <summary>Whether a crewless run needs radio reach home the whole way, or only to set off and at its stops (a setting; the owner's card).</summary>
public enum SupplyRunRadio
{
    AllTheWay,
    StartAndStops,
}

/// <summary>What a crewless run does when it drives out of reach (a setting; the owner's card).</summary>
public enum SupplyRunLostLink
{
    Hold,
    CarryOn,
    TurnBack,
}

/// <summary>One stop of a supply run: a tile, the place on it (a depot or a colony of the player's), what it does there and how long it waits.</summary>
public sealed class SupplyStop : IExposable
{
    public PlanetTile tile = PlanetTile.Invalid;
    public WorldObject? place;
    public SupplyStopAction action;
    public int waitTicks = RoundRule.WaitTicks(RoundRule.DefaultWaitHours);
    /// <summary>At a colony: what colonists load into it while it waits (Framework 0.332.0), each a kind of thing and how many in all.</summary>
    public List<ThingDefCountClass> load = new();
    /// <summary>At a colony: where the player wants it to park (Framework 0.335.0), or invalid to park near what it loads.</summary>
    public IntVec3 parkCell = IntVec3.Invalid;

    /// <summary>Another faction's town at this stop (Framework 0.400.0), or null.</summary>
    public Settlement? Town => place is Settlement { Faction: { } faction } town && faction != Faction.OfPlayer ? town : null;

    /// <summary>A colony map of the player's at this stop, entered at its edge.</summary>
    public Map? HomeMap => place is MapParent { HasMap: true, Faction.IsPlayer: true } parent ? parent.Map : null;

    /// <summary>How many of this kind its loading list asks for.</summary>
    public int LoadOf(ThingDef def) => load.FirstOrDefault(l => l.thingDef == def)?.count ?? 0;

    /// <summary>Any tile as a stop would name it: the place on it, or where it lies.</summary>
    public static string LabelOf(PlanetTile tile) =>
        new SupplyStop { tile = tile, place = tile.Valid ? Find.WorldObjects.ObjectsAt(tile).OfType<MapParent>().FirstOrDefault() : null }.Label;

    public string Label => place != null && !place.Destroyed ? place.LabelCap
        : "PhobosRound_TileLabel".Translate(Find.WorldGrid.LongLatOf(tile).x.ToStringLongitude().Named("LONG"),
            Find.WorldGrid.LongLatOf(tile).y.ToStringLatitude().Named("LAT")).Resolve();

    public void ExposeData()
    {
        Scribe_Values.Look(ref tile, "PhobosRunTile", PlanetTile.Invalid);
        Scribe_References.Look(ref place, "PhobosRunPlace");
        Scribe_Values.Look(ref action, "PhobosRunAction");
        Scribe_Values.Look(ref waitTicks, "PhobosRunWait", RoundRule.WaitTicks(RoundRule.DefaultWaitHours));
        Scribe_Collections.Look(ref load, "PhobosRunLoad", LookMode.Deep);
        Scribe_Values.Look(ref parkCell, "PhobosRunParkCell", IntVec3.Invalid);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            load ??= new List<ThingDefCountClass>();
            load.RemoveAll(l => l?.thingDef == null);
        }
    }
}

/// <summary>
/// Gives a vehicle a supply run: a round of stops on the world map it drives again and again, with a driver or by its route kit. D'thorga
/// Framework adds it at start-up to every land vehicle that can take the route kit; another mod's vehicle can name it in its comps.
/// </summary>
public class CompProperties_PhobosSupplyRun : CompProperties
{
    public CompProperties_PhobosSupplyRun() => compClass = typeof(CompPhobosSupplyRun);
}

/// <summary>
/// A truck's supply run (Framework 0.328.0; docs/development/vehicle-road-work.md; the owner's word of 26 Nov 2026, "Do the Fleet board,
/// relays, and crewless supply runs", and cards): a round of stops picked on the world map, depots, open tiles and the player's colonies,
/// driven with a driver aboard or, with the route kit working, with nobody, as an aircraft's round is flown. Between stops it is a convoy
/// of its own; at a colony it enters the map at its edge; at each stop it delivers, fetches or only waits, as set. A crewless run answers to
/// radio reach home as the settings say. Every rule is here; the buttons only ask.
/// </summary>
public sealed class CompPhobosSupplyRun : VehicleComp
{
    const int LookTicks = 250;
    /// <summary>A look while it drives to the map's edge, so it leaves within a second of arriving there.</summary>
    const int DrivingOutTicks = 60;
    /// <summary>The loading list's step buttons (the owner's way: preset buttons, round values).</summary>
    public static readonly int[] LoadSteps = { 10, 100 };

    List<SupplyStop> stops = new();
    bool running;
    int at = -1;
    int waitUntil = -1;
    bool crewless;
    bool heldForLink;
    string? waitingWhy;
    /// <summary>The tile it set off from, until it has been seen on another (Framework 0.404.0): told from one sent back there by hand.</summary>
    PlanetTile leaving = PlanetTile.Invalid;
    /// <summary>
    /// Where the player sent it by hand that is not one of its stops (Framework 0.408.0; the owner's answer of 3 Dec 2026, "It goes there, then takes up its
    /// run again"), or invalid. It goes there first, waits a game day, and then makes for <see cref="at"/>.
    /// </summary>
    PlanetTile detour = PlanetTile.Invalid;
    /// <summary>The edge cell it drives to before leaving a colony's map (Framework 0.332.0), or invalid.</summary>
    IntVec3 exitCell = IntVec3.Invalid;
    /// <summary>
    /// Ways out it set off for and could not get along, this departure (Framework 0.694.1), and whether the drive to <see cref="exitCell"/> was
    /// ordered: not saved, as after a load it simply sets off again for the cell it saved.
    /// </summary>
    readonly List<IntVec3> exitAvoid = new();
    bool exitOrdered;
    /// <summary>Whether colonists are loading it from its stop's list.</summary>
    bool loading;
    /// <summary>Where it is driving to park at a colony stop (Framework 0.335.0), or invalid; and whether it has parked there.</summary>
    IntVec3 parkTarget = IntVec3.Invalid;
    bool parked;
    /// <summary>
    /// Its trade by radio at a town stop (Framework 0.400.0), why it could not be asked, and whether it was asked this stop; never saved:
    /// asked again at the next look after a load.
    /// </summary>
    Phobos.Framework.Trade.RemoteTradeAsk? tradeAsk;
    string? tradeWhy;
    bool tradeAsked;
    /// <summary>How many times it has set off for its parking place this stop; after a few it parks where it stands (not saved).</summary>
    int parkTries;
    const int MostParkTries = 3;
    /// <summary>The rings round its target it looks for room to park in, nearest first (the player's own spot is tried on the spot first).</summary>
    const int ParkRings = 8;

    /// <summary>
    /// It fetches materials for a crew at work on the world map (Framework 0.896.0; docs/development/world-lines.md, WL20): its first stop is wherever the crew is, where it joins it again, and its
    /// second the home it is loaded at. <see cref="errand"/> stays set when the crew is gone, so that it can be said.
    /// </summary>
    Caravan? crew;
    bool errand;

    public Caravan? FetchesFor => errand && running ? crew : null;

    public IReadOnlyList<SupplyStop> Stops => stops;
    public bool Running => running;
    /// <summary>It drives with nobody aboard, by its route kit: Vehicle Framework's crew check reads this.</summary>
    public bool DrivesCrewless => crewless;

    // ---- Planning ----

    public string? AddStopRefusal(GlobalTargetInfo target)
    {
        if (!target.IsValid || !target.Tile.Valid) return "PhobosRound_RefuseNoPlace".Translate().Resolve();
        if (!RoundRule.MayAdd(stops.Count, stops.Count > 0 && stops[stops.Count - 1].tile == target.Tile))
            return stops.Count >= RoundRule.MostStops ? "PhobosRound_RefuseTooMany".Translate(RoundRule.MostStops.Named("MOST")).Resolve()
                : "PhobosRound_RefuseSameAsLast".Translate().Resolve();
        // Framework 0.400.0 (the owner's cards of 1 Dec 2026): a town not hostile to the player is a stop, to trade by radio or give.
        if (target.WorldObject is Settlement { Faction: { } faction } town && faction != Faction.OfPlayer && !TownTrade.Friendly(town))
            return "PhobosSupplyRun_RefuseTown".Translate().Resolve();
        return null;
    }

    public void BeginPlan()
    {
        (crew, errand) = (null, false);
        if (tradeAsk != null) tradeAsk.Withdrawn = true;
        tradeAsk = null;
        tradeAsked = false;
        running = false;
        detour = PlanetTile.Invalid;
        stops.Clear();
        at = -1;
        waitUntil = -1;
        waitingWhy = null;
        heldForLink = false;
        if (Vehicle.Spawned) AddStop(Vehicle.Map.Tile, Vehicle.Map.Parent);
        else if (Vehicle.GetVehicleCaravan() is { } convoy) AddStop(convoy.Tile, Depots.At(convoy.Tile));
    }

    public void AddStop(PlanetTile tile, WorldObject? place)
    {
        stops.Add(new SupplyStop { tile = tile, place = place is Caravan ? null : place });
        // Framework 0.400.0: a town stop trades by radio where it can, else only waits until the player sets it.
        if (stops[stops.Count - 1].Town != null)
            SetAction(stops.Count - 1, ActionRefusal(stops.Count - 1, SupplyStopAction.Trade) == null ? SupplyStopAction.Trade : SupplyStopAction.Wait);
        Messages.Message("PhobosRound_StopAdded".Translate(Vehicle.LabelShort.Named("VEHICLE"), stops.Count.Named("INDEX"), stops[stops.Count - 1].Label.Named("PLACE")),
            MessageTypeDefOf.SilentInput, false);
    }

    /// <summary>
    /// Why this stop cannot be set to this, or null: fetching is from a depot, never from a colony's map; trading and giving are at another
    /// faction's town only, which takes nothing else (Framework 0.400.0); trading needs the radio's answer.
    /// </summary>
    public string? ActionRefusal(int index, SupplyStopAction action)
    {
        bool town = stops[index].Town != null;
        if (action is SupplyStopAction.Trade or SupplyStopAction.Gift)
            return !town ? "PhobosSupplyRun_RefuseTownOnly".Translate().Resolve() : action == SupplyStopAction.Trade ? ConvoyRadio.TradeRefusal() : null;
        if (town && action != SupplyStopAction.Wait) return "PhobosSupplyRun_RefuseAtTown".Translate().Resolve();
        return action == SupplyStopAction.Fetch && stops[index].HomeMap != null ? "PhobosSupplyRun_RefuseFetchOnMap".Translate().Resolve() : null;
    }

    public void SetAction(int index, SupplyStopAction action)
    {
        if (index < 0 || index >= stops.Count || ActionRefusal(index, action) != null) return;
        // Framework 0.404.0: a stop set to trade waits a game day, unless its wait was already chosen.
        if (action == SupplyStopAction.Trade && stops[index].action != action && stops[index].waitTicks == RoundRule.WaitTicks(RoundRule.DefaultWaitHours))
            SetWait(index, RoundRule.DefaultTradeWaitHours);
        stops[index].action = action;
    }

    public void SetWait(int index, float hours)
    {
        if (index < 0 || index >= stops.Count) return;
        stops[index].waitTicks = RoundRule.WaitTicks(hours);
        // Framework 0.404.0: the stay it is in too, counted from now, as an aircraft's round does; its trade by radio is held as long.
        if (index != at || waitUntil < 0) return;
        waitUntil = Find.TickManager.TicksGame + stops[index].waitTicks;
        if (tradeAsk != null) tradeAsk.UntilTick = waitUntil;
    }

    /// <summary>Why this stop can have no loading list, or null: colonists load only at a colony of the player's.</summary>
    public string? LoadRefusal(int index) =>
        index < 0 || index >= stops.Count || stops[index].HomeMap == null ? "PhobosSupplyRun_RefuseLoadOffMap".Translate().Resolve() : null;

    /// <summary>Sets how many of this kind colonists load at this stop; none takes it off the list.</summary>
    public void SetLoad(int index, ThingDef def, int count)
    {
        if (LoadRefusal(index) != null || def == null) return;
        List<ThingDefCountClass> load = stops[index].load;
        load.RemoveAll(l => l.thingDef == def);
        if (count > 0) load.Add(new ThingDefCountClass(def, count));
    }

    public string? StartRefusal()
    {
        if (!RouteControl.On) return "PhobosRound_RefuseSettingOff".Translate().Resolve();
        if (!RoundRule.Flyable(stops.Count, stops.Count > 0 && stops[0].tile == stops[stops.Count - 1].tile)) return "PhobosRound_RefuseTooFew".Translate().Resolve();
        return null;
    }

    public void Start()
    {
        if (StartRefusal() is { } why)
        {
            Messages.Message(why, Vehicle, MessageTypeDefOf.RejectInput, false);
            return;
        }
        // Framework 0.407.0: on its way somewhere else by an earlier order, it is the run's from now.
        if (Vehicle.GetVehicleCaravan() is { vehiclePather: { Moving: true } pather }) pather.StopDead();
        running = true;
        detour = PlanetTile.Invalid;
        at = -1;
        waitUntil = -1;
        waitingWhy = null;
        heldForLink = false;
        Messages.Message("PhobosSupplyRun_Started".Translate(Vehicle.LabelShort.Named("VEHICLE"), stops.Count.Named("COUNT")), Vehicle, MessageTypeDefOf.SilentInput, false);
    }

    public void Stop()
    {
        if (errand) stops.Clear();
        (crew, errand) = (null, false);
        if (tradeAsk != null) tradeAsk.Withdrawn = true;
        tradeAsk = null;
        tradeAsked = false;
        running = false;
        detour = PlanetTile.Invalid;
        waitUntil = -1;
        waitingWhy = null;
        heldForLink = false;
        StopLoading();
        if (exitCell.IsValid && Vehicle.Spawned) VehicleAutoDrive.Halt(Vehicle, exitCell);
        if (parkTarget.IsValid && Vehicle.Spawned) VehicleAutoDrive.Halt(Vehicle, parkTarget);
        exitCell = IntVec3.Invalid;
        exitAvoid.Clear();
        exitOrdered = false;
        parkTarget = IntVec3.Invalid;
        parked = false;
        if (Vehicle.Spawned || !RemoteControl.CrewDrives(Vehicle) && Vehicle.GetVehicleCaravan() is { } convoy && !convoy.vehiclePather.Moving) crewless = false;
        Messages.Message("PhobosSupplyRun_Stopped".Translate(Vehicle.LabelShort.Named("VEHICLE")), Vehicle, MessageTypeDefOf.SilentInput, false);
    }

    // ---- Driving it ----

    public override void CompTick()
    {
        base.CompTick();
        if (!Vehicle.Spawned || !Gen.IsHashIntervalTick(Vehicle, exitCell.IsValid || parkTarget.IsValid ? DrivingOutTicks : LookTicks)) return;
        if (!running)
        {
            crewless = false;
            return;
        }
        if (exitCell.IsValid) DriveOut(Vehicle.Map);
        else LookOnMap();
    }

    void Waits(string why)
    {
        if (why == waitingWhy) return;
        waitingWhy = why;
        Messages.Message("PhobosSupplyRun_Waits".Translate(Vehicle.LabelShort.Named("VEHICLE"), why.Named("REASON")), Vehicle, MessageTypeDefOf.CautionInput, false);
    }

    int Next => stops.Count == 0 ? -1 : (at + 1) % stops.Count;

    /// <summary>Why it cannot set off now, or null: someone to drive (a driver, or the route kit working), fuel, and reach home for a crewless
    /// run on the world map (both settings ask it to set off in reach).</summary>
    internal string? LeaveRefusal(VehicleCaravan? convoy)
    {
        // Framework 0.404.0: a friendly town's people are at work on it.
        if (TownHelp.WaitFor(convoy) is { } help) return help;
        if (!RemoteControl.CrewDrives(Vehicle) && !RouteControl.KitWorks(Vehicle)) return "PhobosSupplyRun_WaitNoDriver".Translate().Resolve();
        if (Vehicle.CompFueledTravel is { EmptyTank: true }) return "PhobosSupplyRun_WaitNoFuel".Translate().Resolve();
        if (convoy != null && !RemoteControl.CrewDrives(Vehicle) && ConvoyRadio.Available && !ConvoyRadio.CarriesOrders(convoy))
            return RoadOrders.SilentWhy(Vehicle);
        return null;
    }

    // ---- Fetching for a crew (Framework 0.896.0) ----

    /// <summary>Sets off home for a crew, already a convoy of its own; it comes back to the crew by itself.</summary>
    internal void FetchFor(VehicleCaravan forCrew, VehicleCaravan convoy, MapParent home, List<ThingDefCountClass> load)
    {
        stops = new List<SupplyStop>
        {
            new() { tile = forCrew.Tile, action = SupplyStopAction.Wait, waitTicks = 0 },
            new() { tile = home.Tile, place = home, action = SupplyStopAction.Wait, waitTicks = RoundRule.WaitTicks(LineFetch.HoursAtHome), load = load },
        };
        (crew, errand, running) = (forCrew, true, true);
        crewless = !RemoteControl.CrewDrives(Vehicle);
        Head(convoy, 1);
    }

    /// <summary>Whether its crew is still there to go back to; if not it says so and stays where it is.</summary>
    bool CrewIsThere()
    {
        if (!errand || crew is { Destroyed: false }) return true;
        Stop();
        Messages.Message("PhobosFetch_CrewGone".Translate(Vehicle.LabelShort.Named("VEHICLE")), Vehicle, MessageTypeDefOf.CautionInput, false);
        return false;
    }

    void FetchOver()
    {
        (crew, errand, running, crewless) = (null, false, false, false);
        (at, waitUntil, waitingWhy, heldForLink) = (-1, -1, null, false);
        stops.Clear();
    }

    /// <summary>Keeps its way to wherever the crew is by now, and joins it there. True once it has.</summary>
    bool BackWithCrew(VehicleCaravan convoy)
    {
        if (!errand || crew == null) return false;
        // The player put it back with the crew by hand.
        if (convoy == crew)
        {
            FetchOver();
            return true;
        }
        PlanetTile was = stops[0].tile;
        stops[0].tile = crew.Tile;
        if (at != 0 || detour.Valid) return false;
        if (convoy.Tile != crew.Tile)
        {
            if (was != crew.Tile && convoy.vehiclePather.Moving && convoy.vehiclePather.Destination == was) Head(convoy, 0);
            return false;
        }
        Caravan to = crew;
        int brought = Vehicle.inventory.innerContainer.Sum(static thing => thing.stackCount);
        convoy.vehiclePather.StopDead();
        FetchOver();
        convoy.pawns.TryTransferAllToContainer(to.pawns);
        convoy.Destroy();
        to.Notify_Merged(new List<Caravan> { convoy });
        Messages.Message("PhobosFetch_Back".Translate(Vehicle.LabelShortCap.Named("VEHICLE"), to.LabelCap.Named("CARAVAN")), to, MessageTypeDefOf.TaskCompletion, false);
        bool held = Vehicle.GetVehicleCaravan() == to;
        if (Seen.WantsResult("vehicles.line-fetch.back", held, Vehicle)) Seen.Result("vehicles.line-fetch.back", held, Vehicle, brought + " things", null, new[] { new KeyValuePair<string, double>("brought", brought) });
        return true;
    }

    void LookOnMap()
    {
        if (!CrewIsThere()) return;
        Map map = Vehicle.Map;
        int here = stops.FindIndex(s => s.tile == map.Tile);
        // Framework 0.408.0: on a map it was sent to by hand, it stays its time and then goes back to its run.
        if (here < 0 && detour.Valid && detour == map.Tile)
        {
            if (!DetourOver()) return;
            if (LeaveRefusal(null) is { } stays) Waits(stays);
            else LeaveMap(map);
            return;
        }
        if (here < 0)
        {
            Waits("PhobosRound_WaitNotAtStop".Translate().Resolve());
            return;
        }
        if (at != here)
        {
            at = here;
            waitUntil = -1;
            parked = false;
        }
        int now = Find.TickManager.TicksGame;
        // Framework 0.335.0 (the owner's card of 27 Nov 2026, "Your spot, else near its list"): at a colony it first drives to park where it is
        // loaded and unloaded, rather than waiting at the edge it came in by.
        if (waitUntil < 0 && !parked && stops[at].HomeMap == map)
        {
            if (!parkTarget.IsValid)
            {
                parkTries = 0;
                parkTarget = ParkingFor(stops[at]);
                if (!parkTarget.IsValid) parked = true;
                else crewless = !RemoteControl.CrewDrives(Vehicle);
            }
            if (!parked)
            {
                DriveToPark();
                if (!parked) return;
            }
        }
        if (waitUntil < 0)
        {
            Arrive(stops[at], null);
            StartLoading(stops[at]);
            waitUntil = now + stops[at].waitTicks;
        }
        // The owner's card of 27 Nov 2026, "Loaded, or time up": with a loading list it leaves once the list is loaded, or when its time is up.
        // Registering again is a no-op while registered, and puts the haulers back to work after a load.
        if (loading) map.GetCachedMapComponent<VehicleReservationManager>().RegisterLister(Vehicle, ReservationType.LoadVehicle);
        bool loaded = loading && !AnyLeftToLoad;
        if (!loaded && !RoundRule.WaitOver(now, waitUntil)) return;
        if (LeaveRefusal(null) is { } why)
        {
            Waits(why);
            return;
        }
        if (loading)
        {
            Messages.Message((loaded ? "PhobosSupplyRun_Loaded" : "PhobosSupplyRun_LoadedPart").Translate(Vehicle.LabelShort.Named("VEHICLE"),
                stops[at].Label.Named("PLACE")), Vehicle, loaded ? MessageTypeDefOf.TaskCompletion : MessageTypeDefOf.CautionInput, false);
            if (Seen.Wants("vehicles.supply-run", Vehicle, "loaded")) Seen.Note("vehicles.supply-run", Vehicle, loaded ? "all" : "part", "loaded");
        }
        StopLoading();
        LeaveMap(map);
    }

    /// <summary>
    /// Framework 0.332.0: it drives to the map's edge before leaving, as any convoy does. Framework 0.694.1: the way out is
    /// <see cref="VehicleMapExit"/>'s, so a vehicle already at an edge leaves from where it stands, and a wider search follows Vehicle
    /// Framework's own pick.
    /// </summary>
    void LeaveMap(Map map)
    {
        crewless = !RemoteControl.CrewDrives(Vehicle);
        exitAvoid.Clear();
        exitOrdered = false;
        if (!VehicleMapExit.TryFindExit(Vehicle, exitAvoid, out IntVec3 edge, out VehicleMapExit.Failure why))
        {
            crewless = false;
            Waits(VehicleMapExit.Reason(why));
            return;
        }
        exitCell = edge;
        DriveOut(map);
    }

    /// <summary>
    /// A look while it drives to the edge: at the edge it leaves as a convoy of its own; otherwise it keeps (or takes again) its drive there,
    /// starting its engine as a driver would. A crewless run's crew check answers yes from here (RemoteControlOperatorsPatch). Framework
    /// 0.694.1: it is at the edge once it is near its exit cell or can leave from where it stands (<see cref="VehicleMapExit.SideAt"/>), and a
    /// drive that ends short of the edge, or is refused, sets that way aside and tries another, up to <see cref="MapExitRule.MostDriveTries"/>.
    /// </summary>
    void DriveOut(Map map)
    {
        if (Vehicle.Position.InHorDistOf(exitCell, Vehicle.VehicleDef.Size.z) || VehicleMapExit.SideAt(Vehicle).IsValid)
        {
            exitAvoid.Clear();
            exitOrdered = false;
            VehicleAutoDrive.Halt(Vehicle, exitCell);
            exitCell = IntVec3.Invalid;
            parked = false;
            if (Seen.Wants("vehicles.supply-run", Vehicle, "edge")) Seen.Note("vehicles.supply-run", Vehicle, map.Parent.LabelCap, "edge");
            int next = detour.Valid ? at : Next;
            detour = PlanetTile.Invalid;
            VehicleCaravan? convoy = CaravanHelper.ExitMapAndCreateVehicleCaravan(new Pawn[] { Vehicle }, Faction.OfPlayer, map.Tile, stops[next].tile, stops[next].tile, sendMessage: false);
            if (convoy == null)
            {
                crewless = false;
                Waits("PhobosSupplyRun_WaitCannotLeave".Translate().Resolve());
                return;
            }
            Head(convoy, next);
            return;
        }
        bool heading = VehicleAutoDrive.HeadingFor(Vehicle, exitCell);
        if (heading && VehicleMotion.Moving(Vehicle)) return;
        if (VehicleAutoDrive.CannotDrive(Vehicle) is { } refused)
        {
            StopDrivingOut();
            Waits(refused);
            return;
        }
        if (!VehicleAutoDrive.StartEngine(Vehicle, out _))
        {
            StopDrivingOut();
            Waits("PhobosSupplyRun_WaitCannotStart".Translate().Resolve());
            return;
        }
        // The drive it was given ended short of the edge (it found no way there, or was stopped for good): that way out is set aside.
        if (exitOrdered && !heading && !TryAnotherWayOut()) return;
        exitOrdered = VehicleAutoDrive.DriveTo(Vehicle, exitCell);
        if (!exitOrdered && TryAnotherWayOut()) exitOrdered = VehicleAutoDrive.DriveTo(Vehicle, exitCell);
        if (!exitOrdered)
        {
            StopDrivingOut();
            Waits("PhobosSupplyRun_WaitCannotSetOff".Translate().Resolve());
        }
    }

    /// <summary>
    /// Sets the way out it could not get along aside and takes the next (Framework 0.694.1). False, after it has told why and given up this
    /// departure, when it has tried <see cref="MapExitRule.MostDriveTries"/> ways or none is left; the next look at the stop sets off afresh.
    /// </summary>
    bool TryAnotherWayOut()
    {
        exitAvoid.Add(exitCell);
        exitOrdered = false;
        if (exitAvoid.Count < MapExitRule.MostDriveTries && VehicleMapExit.TryFindExit(Vehicle, exitAvoid, out IntVec3 other, out _))
        {
            exitCell = other;
            return true;
        }
        int tried = exitAvoid.Count;
        StopDrivingOut();
        Waits("PhobosSupplyRun_WaitEdgeUnreached".Translate(tried.Named("COUNT")).Resolve());
        return false;
    }

    void StopDrivingOut()
    {
        if (exitCell.IsValid && Vehicle.Spawned) VehicleAutoDrive.Halt(Vehicle, exitCell);
        exitCell = IntVec3.Invalid;
        exitAvoid.Clear();
        exitOrdered = false;
        crewless = false;
    }

    // ---- Parking at a colony (Framework 0.335.0) ----

    /// <summary>
    /// Where it parks at this colony stop, or invalid to stay where it stands: room for it at the player's spot, else beside the nearest of
    /// the things on its loading list, else (delivering) beside the nearest stockpile, each by Vehicle Framework's own tests
    /// (<see cref="VehicleAutoDrive.TryFindStandCell(VehiclePawn, IntVec3, int, out IntVec3)"/>), nearest ring first.
    /// </summary>
    IntVec3 ParkingFor(SupplyStop stop)
    {
        Map map = Vehicle.Map;
        IntVec3 from = Vehicle.Position;
        IntVec3 target = IntVec3.Invalid;
        int firstRing = 1;
        if (stop.parkCell.IsValid && stop.parkCell.InBounds(map))
        {
            target = stop.parkCell;
            firstRing = 0;
        }
        else
        {
            foreach (ThingDefCountClass want in stop.load)
            {
                Thing? nearest = map.listerThings.ThingsOfDef(want.thingDef)
                    .Where(t => t.Spawned && !t.IsForbidden(Faction.OfPlayer) && !t.Position.Fogged(map))
                    .OrderBy(t => t.Position.DistanceToSquared(from)).FirstOrDefault();
                if (nearest == null) continue;
                target = nearest.Position;
                break;
            }
            if (!target.IsValid && stop.action == SupplyStopAction.Deliver)
            {
                IntVec3 best = IntVec3.Invalid;
                foreach (Zone_Stockpile pile in map.zoneManager.AllZones.OfType<Zone_Stockpile>())
                {
                    foreach (IntVec3 cell in pile.Cells)
                        if (!best.IsValid || cell.DistanceToSquared(from) < best.DistanceToSquared(from)) best = cell;
                }
                target = best;
            }
        }
        if (!target.IsValid) return IntVec3.Invalid;
        for (int ring = firstRing; ring <= ParkRings; ring++)
            if (VehicleAutoDrive.TryFindStandCell(Vehicle, target, ring, farthestFirst: false, c => !Phobos.Framework.Environment.FireGround.Near(c, Vehicle.Map), out IntVec3 cell)) return cell;
        return IntVec3.Invalid;
    }

    /// <summary>A look while it drives to park: there, it stops and its stop begins; refused or stuck a few times, it parks where it stands.</summary>
    void DriveToPark()
    {
        if (Vehicle.Position.InHorDistOf(parkTarget, 1.5f))
        {
            Parked();
            return;
        }
        if (VehicleAutoDrive.HeadingFor(Vehicle, parkTarget) && VehicleMotion.Moving(Vehicle)) return;
        if (parkTries++ >= MostParkTries || VehicleAutoDrive.CannotDrive(Vehicle) != null || !VehicleAutoDrive.StartEngine(Vehicle, out _)
            || !VehicleAutoDrive.DriveTo(Vehicle, parkTarget))
            Parked();
    }

    void Parked()
    {
        if (parkTarget.IsValid) VehicleAutoDrive.Halt(Vehicle, parkTarget);
        if (Seen.Wants("vehicles.supply-run", Vehicle, "parked"))
            Seen.Note("vehicles.supply-run", Vehicle, Vehicle.Position.InHorDistOf(parkTarget, 1.5f) ? "at its place" : "where it stood", "parked");
        parkTarget = IntVec3.Invalid;
        parked = true;
        VehicleAutoDrive.StopEngine(Vehicle);
    }

    /// <summary>Sets where it parks at this colony stop, or clears it with an invalid cell.</summary>
    public void SetParking(int index, IntVec3 cell)
    {
        if (LoadRefusal(index) != null) return;
        stops[index].parkCell = cell;
    }

    // ---- Loading at a colony (Framework 0.332.0) ----

    bool AnyLeftToLoad => Vehicle.cargoToLoad != null && Vehicle.cargoToLoad.Any(t => t.CountToTransfer > 0);

    /// <summary>
    /// Asks colonists to load the stop's list, less what it carries already, from what lies on the map unforbidden: Vehicle Framework's own
    /// loading, as its cargo window sets it (VehiclePawn.cargoToLoad and the "load vehicle" lister), so haulers carry it in by the game's
    /// work priorities. What the colony lacks is loaded as far as it goes.
    /// </summary>
    void StartLoading(SupplyStop stop)
    {
        if (stop.HomeMap == null || stop.load.Count == 0 || !Vehicle.Spawned) return;
        Map map = Vehicle.Map;
        Vehicle.cargoToLoad ??= new List<TransferableOneWay>();
        Vehicle.cargoToLoad.Clear();
        foreach (ThingDefCountClass want in stop.load)
        {
            int need = want.count - Vehicle.inventory.innerContainer.TotalStackCountOfDef(want.thingDef);
            if (need <= 0) continue;
            List<Thing> stacks = map.listerThings.ThingsOfDef(want.thingDef)
                .Where(t => t.Spawned && !t.IsForbidden(Faction.OfPlayer) && !t.Position.Fogged(map)).ToList();
            if (stacks.Count == 0) continue;
            var transfer = new TransferableOneWay();
            transfer.things.AddRange(stacks);
            transfer.AdjustTo(Mathf.Min(need, transfer.MaxCount));
            if (transfer.CountToTransfer > 0) Vehicle.cargoToLoad.Add(transfer);
        }
        if (Vehicle.cargoToLoad.Count == 0) return;
        map.GetCachedMapComponent<VehicleReservationManager>().RegisterLister(Vehicle, ReservationType.LoadVehicle);
        loading = true;
    }

    void StopLoading()
    {
        if (!loading) return;
        loading = false;
        Vehicle.cargoToLoad?.Clear();
        if (Vehicle.Spawned) Vehicle.Map.GetCachedMapComponent<VehicleReservationManager>().RemoveLister(Vehicle, ReservationType.LoadVehicle);
    }

    /// <summary>Whether its stay where it was sent by hand is over; begun at the first look there.</summary>
    bool DetourOver()
    {
        int now = Find.TickManager.TicksGame;
        if (waitUntil < 0)
        {
            waitUntil = now + RoundRule.WaitTicks(RoundRule.DetourWaitHours);
            waitingWhy = null;
            if (Seen.Wants("vehicles.supply-run", Vehicle, "detour")) Seen.Note("vehicles.supply-run", Vehicle, SupplyStop.LabelOf(detour), "detour");
        }
        return RoundRule.WaitOver(now, waitUntil);
    }

    /// <summary>Takes up its way again: to where it was sent by hand, else to its stop.</summary>
    void HeadOn(VehicleCaravan convoy)
    {
        if (!detour.Valid)
        {
            Head(convoy, at);
            return;
        }
        waitUntil = -1;
        waitingWhy = null;
        heldForLink = false;
        leaving = convoy.Tile;
        convoy.vehiclePather.StartPath(detour, null, repathImmediately: true);
    }

    void Head(VehicleCaravan convoy, int next)
    {
        detour = PlanetTile.Invalid;
        at = next;
        waitUntil = -1;
        waitingWhy = null;
        heldForLink = false;
        leaving = convoy.Tile;
        convoy.vehiclePather.StartPath(stops[next].tile, null, repathImmediately: true);
        if (Seen.Wants("vehicles.supply-run", Vehicle, crewless ? "crewless" : "driven")) Seen.Note("vehicles.supply-run", Vehicle, stops[next].Label, crewless ? "crewless" : "driven");
    }

    /// <summary>A look while it is a convoy on the world map (the world component's).</summary>
    internal void LookOnRoad(VehicleCaravan convoy)
    {
        if (!running)
        {
            if (!convoy.vehiclePather.Moving) crewless = false;
            return;
        }
        if (!CrewIsThere() || BackWithCrew(convoy)) return;
        if (!RouteControl.On)
        {
            Waits("PhobosRound_RefuseSettingOff".Translate().Resolve());
            return;
        }
        if (convoy.VehiclesListForReading.Count > 1)
        {
            Waits("PhobosSupplyRun_WaitOthers".Translate().Resolve());
            return;
        }
        if (at < 0 || at >= stops.Count) at = Mathf.Max(0, stops.FindIndex(s => s.tile == convoy.Tile));
        bool moving = convoy.vehiclePather.Moving;
        // Framework 0.407.0: on its way by the player's own order, which a crewless truck had stood waiting on for ever.
        if (moving) TakeHandOrder(convoy);
        if (convoy.Tile != leaving) leaving = PlanetTile.Invalid;
        // Framework 0.404.0 (the owner's report of 3 Dec 2026): sent back by hand to one of its stops, it has arrived there and stays its time.
        // Before, it was taken as stopped short of the stop it had been making for, and drove off again at once.
        if (!moving && !detour.Valid && convoy.Tile != stops[at].tile)
        {
            int here = stops.FindIndex(s => s.tile == convoy.Tile);
            if (RoundRule.ArrivedAtAnother(here, leaving == convoy.Tile))
            {
                at = here;
                waitUntil = -1;
                heldForLink = false;
                if (Seen.Wants("vehicles.supply-run", Vehicle, "sent-back")) Seen.Note("vehicles.supply-run", Vehicle, stops[at].Label, "sent-back");
            }
        }
        SupplyStop target = stops[at];
        // Radio reach for a crewless run (the owner's two settings): out of reach while driving, it holds, carries on or turns back.
        if (crewless && ConvoyRadio.Available && moving && VehicleSystemsMod.Settings.supplyRunRadio == SupplyRunRadio.AllTheWay && !ConvoyRadio.CarriesOrders(convoy))
        {
            switch (VehicleSystemsMod.Settings.supplyRunLostLink)
            {
                case SupplyRunLostLink.Hold:
                    convoy.vehiclePather.StopDead();
                    heldForLink = true;
                    LostLink(convoy, "PhobosSupplyRun_LostHold");
                    return;
                case SupplyRunLostLink.TurnBack:
                    // Sent somewhere else by hand, it gives that up and goes back to its run.
                    int back = detour.Valid ? at : (at - 1 + stops.Count) % stops.Count;
                    LostLink(convoy, "PhobosSupplyRun_LostTurnBack");
                    Head(convoy, back);
                    return;
                default:
                    LostLink(convoy, "PhobosSupplyRun_LostCarryOn");
                    break;
            }
        }
        if (heldForLink)
        {
            if (!ConvoyRadio.CarriesOrders(convoy))
            {
                // Framework 0.404.0: the battery, not the distance, when that is why nobody hears it.
                if (RoadOrders.FlatBattery(Vehicle)) Waits("PhobosSupplyRun_WaitFlat".Translate().Resolve());
                return;
            }
            heldForLink = false;
            Messages.Message("PhobosSupplyRun_LinkBack".Translate(Vehicle.LabelShort.Named("VEHICLE")), convoy, MessageTypeDefOf.PositiveEvent, false);
            HeadOn(convoy);
            return;
        }
        if (moving) return;
        if (detour.Valid)
        {
            if (convoy.Tile == detour && !DetourOver()) return;
            if (LeaveRefusal(convoy) is { } stays)
            {
                Waits(stays);
                return;
            }
            crewless = !RemoteControl.CrewDrives(Vehicle);
            if (convoy.Tile == detour) Head(convoy, at);
            else HeadOn(convoy);
            return;
        }
        if (convoy.Tile != target.tile)
        {
            // Stopped short (a load, a fight, the fuel): set off again for where it was going.
            if (LeaveRefusal(convoy) is { } why) Waits(why);
            else Head(convoy, at);
            return;
        }
        if (target.HomeMap is { } map)
        {
            if (Seen.Wants("vehicles.supply-run", Vehicle, "entered")) Seen.Note("vehicles.supply-run", Vehicle, target.Label, "entered");
            CaravanEnterMapUtility.Enter(convoy, map, CaravanEnterMode.Edge, CaravanDropInventoryMode.DoNotDrop, draftColonists: false);
            return;
        }
        int now = Find.TickManager.TicksGame;
        if (waitUntil < 0)
        {
            waitUntil = now + target.waitTicks;
            tradeAsked = false;
            Arrive(target, convoy);
        }
        // Framework 0.400.0: at a town to trade, a colonist is asked for on the radio as it arrives, and again after a load.
        if (target.action == SupplyStopAction.Trade && target.Town is { } town && !tradeAsked && !RoundRule.WaitOver(now, waitUntil))
        {
            tradeAsked = true;
            tradeAsk = TownTrade.Ask(Vehicle, convoy, town, waitUntil, out tradeWhy);
            if (tradeAsk != null) TownTrade.TakeBackOverflow(Vehicle, convoy);
        }
        if (!RoundRule.WaitOver(now, waitUntil)) return;
        if (tradeAsked)
        {
            TownTrade.Finish(Vehicle, tradeAsk, tradeWhy);
            tradeAsk = null;
            tradeWhy = null;
            tradeAsked = false;
        }
        if (LeaveRefusal(convoy) is { } leave)
        {
            Waits(leave);
            return;
        }
        crewless = !RemoteControl.CrewDrives(Vehicle);
        Head(convoy, Next);
    }

    /// <summary>
    /// The player's own order to a convoy on its run (Framework 0.407.0; the owner's report of 3 Dec 2026, two crewless trucks that would go nowhere
    /// after trading): to one of its stops, that is where the run goes now, crewless as it would; to anywhere else, it goes there first, and then takes
    /// up its run again (0.408.0, the owner's answer of the same day). Nothing while it drives its own leg.
    /// </summary>
    internal void TakeHandOrder(VehicleCaravan convoy)
    {
        PlanetTile to = convoy.vehiclePather.Destination;
        bool itsLeg = detour.Valid ? detour == to : at >= 0 && at < stops.Count && stops[at].tile == to;
        bool driven = crewless || RemoteControl.CrewDrives(Vehicle);
        if (itsLeg && driven) return;
        if (!itsLeg)
        {
            int stop = stops.FindIndex(s => s.tile == to);
            bool stood = !detour.Valid && at >= 0 && at < stops.Count && convoy.Tile == stops[at].tile;
            at = stop >= 0 ? stop : RoadOrderRule.StopAfterDetour(at, stops.Count, stood);
            detour = stop >= 0 ? PlanetTile.Invalid : to;
            leaving = convoy.Tile;
            if (tradeAsk != null) tradeAsk.Withdrawn = true;
            tradeAsk = null;
            tradeWhy = null;
            tradeAsked = false;
            waitUntil = -1;
            waitingWhy = null;
            heldForLink = false;
            if (detour.Valid)
                Messages.Message("PhobosSupplyRun_Detour".Translate(Vehicle.LabelShort.Named("VEHICLE"), SupplyStop.LabelOf(to).Named("PLACE"),
                    stops[at].Label.Named("STOP")), convoy, MessageTypeDefOf.NeutralEvent, false);
        }
        if (driven) return;
        if (LeaveRefusal(convoy) is { } why)
        {
            Waits(why);
            return;
        }
        crewless = true;
        waitingWhy = null;
        if (Seen.Wants("vehicles.supply-run", Vehicle, "by-hand")) Seen.Note("vehicles.supply-run", Vehicle, SupplyStop.LabelOf(to), "by-hand");
    }

    void LostLink(VehicleCaravan convoy, string key)
    {
        string why = key.Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (why == waitingWhy) return;
        waitingWhy = why;
        Messages.Message(why, convoy, MessageTypeDefOf.CautionInput, false);
        if (Seen.Wants("vehicles.supply-run", Vehicle, "lost-link")) Seen.Note("vehicles.supply-run", Vehicle, VehicleSystemsMod.Settings.supplyRunLostLink.ToString(), "lost-link");
    }

    /// <summary>What it does as it arrives at a stop: delivers or fetches, as set, and says what it did.</summary>
    void Arrive(SupplyStop stop, VehicleCaravan? convoy)
    {
        waitingWhy = null;
        // Framework 0.400.0: at a town, a gift is the shared one, and trading is asked for by the look.
        if (stop.Town is { } town)
        {
            if (stop.action == SupplyStopAction.Gift) TownTrade.Give(Vehicle, town);
            return;
        }
        int moved = stop.action switch
        {
            SupplyStopAction.Deliver => Deliver(stop),
            SupplyStopAction.Fetch => convoy != null ? Fetch(stop, convoy) : 0,
            _ => 0,
        };
        if (stop.action is SupplyStopAction.Wait or SupplyStopAction.Trade or SupplyStopAction.Gift) return;
        Messages.Message(("PhobosSupplyRun_" + stop.action).Translate(Vehicle.LabelShort.Named("VEHICLE"), moved.Named("COUNT"), stop.Label.Named("PLACE")),
            Vehicle.Spawned ? (LookTargets)Vehicle : convoy, MessageTypeDefOf.TaskCompletion, false);
        string variant = stop.action == SupplyStopAction.Deliver ? "deliver" : "fetch";
        if (moved > 0 && Seen.Wants("vehicles.supply-run", Vehicle, variant)) Seen.Note("vehicles.supply-run", Vehicle, moved + " things", variant);
    }

    int Deliver(SupplyStop stop)
    {
        int count = 0;
        List<Thing> load = Vehicle.inventory.innerContainer.ToList();
        if (Vehicle.Spawned)
        {
            foreach (Thing thing in load)
            {
                count += thing.stackCount;
                Vehicle.inventory.innerContainer.TryDrop(thing, Vehicle.Position, Vehicle.Map, ThingPlaceMode.Near, out _);
            }
            return count;
        }
        if (load.Count == 0) return 0;
        PhobosSlingWreck depot = Depots.At(stop.tile) ?? PhobosSlingWreck.MakeDepot(stop.tile);
        foreach (Thing thing in load)
        {
            count += thing.stackCount;
            depot.Keep(thing);
        }
        return count;
    }

    int Fetch(SupplyStop stop, VehicleCaravan convoy)
    {
        if (Depots.At(stop.tile) is not { } depot) return 0;
        int count = 0;
        foreach (Thing thing in depot.Items.ToList())
        {
            if (convoy.MassUsage + thing.GetStatValue(StatDefOf.Mass) * thing.stackCount > convoy.MassCapacity) continue;
            thing.holdingOwner?.Remove(thing);
            int stack = thing.stackCount;
            if (Vehicle.inventory.innerContainer.TryAdd(thing)) count += stack;
            else depot.Keep(thing);
        }
        convoy.RecacheVehicles();
        depot.RemoveIfEmpty();
        return count;
    }

    // ---- What the player sees ----

    /// <summary>The Fleet board's and the inspect pane's line while it runs, or null.</summary>
    public string? DoingLine
    {
        get
        {
            if (!running || stops.Count == 0) return null;
            if (waitingWhy != null) return "PhobosSupplyRun_DoingWaiting".Translate(waitingWhy.Named("REASON")).Resolve();
            SupplyStop stop = stops[Mathf.Clamp(at, 0, stops.Count - 1)];
            if (FetchesFor is { } waiting && !detour.Valid)
                return (at == 1 ? "PhobosFetch_DoingOut" : "PhobosFetch_DoingBack").Translate(waiting.LabelCap.Named("CARAVAN"), stops[1].Label.Named("HOME")).Resolve();
            if (detour.Valid)
                return (waitUntil >= 0 ? "PhobosSupplyRun_DoingDetourStay" : "PhobosSupplyRun_DoingDetour").Translate(SupplyStop.LabelOf(detour).Named("PLACE"),
                    stop.Label.Named("STOP")).Resolve();
            return (crewless ? "PhobosSupplyRun_DoingCrewless" : "PhobosSupplyRun_Doing").Translate(stop.Label.Named("PLACE")).Resolve();
        }
    }

    public override string? CompInspectStringExtra() => DoingLine ?? (stops.Count > 0 ? "PhobosSupplyRun_InspectPlanned".Translate(stops.Count.Named("COUNT")).Resolve() : null);

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        foreach (Gizmo gizmo in Buttons()) yield return gizmo;
    }

    public override IEnumerable<Gizmo> CompCaravanGizmos()
    {
        foreach (Gizmo gizmo in base.CompCaravanGizmos()) yield return gizmo;
        foreach (Gizmo gizmo in Buttons()) yield return gizmo;
    }

    IEnumerable<Gizmo> Buttons()
    {
        if (Vehicle.Faction != Faction.OfPlayer || !RouteControl.On) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosSupplyRun_Plan".Translate(),
            defaultDesc = "PhobosSupplyRun_PlanDesc".Translate(RoundRule.MostStops.Named("MOST")),
            icon = SupplyRunIcons.Plan,
            action = () => SupplyRunPlanner.Begin(this),
        }.In(BarFamilyDefOf.PhobosBar_Errands, "supply.plan");
        // Framework 0.497.2: with no stops planned, Its stops and Start stay, greyed out, saying so (phobos-modkit rules/designs.md, "What is possible stays in view").
        string? noStops = stops.Count == 0 ? "PhobosSupplyRun_NoStops".Translate().Resolve() : null;
        var list = new Command_Action
        {
            defaultLabel = "PhobosSupplyRun_Stops".Translate(),
            defaultDesc = "PhobosSupplyRun_StopsDesc".Translate(),
            icon = SupplyRunIcons.Stops,
            action = () => SupplyRunPlanner.StopsMenu(this),
        };
        if (noStops != null) list.Disable(noStops);
        yield return list.In(BarFamilyDefOf.PhobosBar_Errands, "supply.stops");
        var go = new Command_Action
        {
            defaultLabel = (running ? "PhobosSupplyRun_StopGizmo" : "PhobosSupplyRun_StartGizmo").Translate(),
            defaultDesc = (running ? "PhobosSupplyRun_StopGizmoDesc" : "PhobosSupplyRun_StartGizmoDesc").Translate(),
            icon = running ? RouteIcons.Stop : SupplyRunIcons.Start,
            action = running ? Stop : Start,
        };
        if (!running && (noStops ?? StartRefusal()) is { } refused) go.Disable(refused);
        yield return running ? go : go.In(BarFamilyDefOf.PhobosBar_Errands, "supply.start");
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref stops, "PhobosRunStops", LookMode.Deep);
        Scribe_Values.Look(ref running, "PhobosRunRunning");
        Scribe_Values.Look(ref at, "PhobosRunAt", -1);
        Scribe_Values.Look(ref waitUntil, "PhobosRunWaitUntil", -1);
        Scribe_Values.Look(ref crewless, "PhobosRunCrewless");
        Scribe_Values.Look(ref heldForLink, "PhobosRunHeldForLink");
        Scribe_Values.Look(ref exitCell, "PhobosRunExitCell", IntVec3.Invalid);
        Scribe_Values.Look(ref loading, "PhobosRunLoading");
        Scribe_Values.Look(ref parkTarget, "PhobosRunParkTarget", IntVec3.Invalid);
        Scribe_Values.Look(ref parked, "PhobosRunParked");
        Scribe_Values.Look(ref leaving, "PhobosRunLeaving", PlanetTile.Invalid);
        Scribe_Values.Look(ref detour, "PhobosRunDetour", PlanetTile.Invalid);
        Scribe_Values.Look(ref errand, "PhobosRunErrand");
        // Framework 0.958.3: a crew merged or lost since is not written; the errand stays set, so the truck can still say its crew is gone.
        if (Scribe.mode == LoadSaveMode.Saving && crew is { Destroyed: true }) crew = null;
        if (errand) Scribe_References.Look(ref crew, "PhobosRunCrew");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) stops ??= new List<SupplyStop>();
    }
}

/// <summary>The supply run's own button pictures (Framework 0.336.1; night 16, the owner's picks of 27 Nov 2026). Stopping keeps the route
/// kit's stop picture: a stop button means the same everywhere.</summary>
[StaticConstructorOnStartup]
public static class SupplyRunIcons
{
    public static readonly Texture2D Plan = SystemIcons.For("Phobos/VehicleSystems/SupplyRun/Plan");
    public static readonly Texture2D Stops = SystemIcons.For("Phobos/VehicleSystems/SupplyRun/Stops");
    public static readonly Texture2D Start = SystemIcons.For("Phobos/VehicleSystems/SupplyRun/Start");
}

/// <summary>Picking a supply run's stops on the world map, and its stops' menu. Presentation only: the run's comp says what may be added.</summary>
public static class SupplyRunPlanner
{
    public static void Begin(CompPhobosSupplyRun run)
    {
        run.BeginPlan();
        PickNext(run);
    }

    static void PickNext(CompPhobosSupplyRun run)
    {
        CameraJumper.TryShowWorld();
        PlanetTile last = run.Stops.Count > 0 ? run.Stops[run.Stops.Count - 1].tile : PlanetTile.Invalid;
        Find.WorldTargeter.BeginTargeting(target => Picked(run, target), canTargetTiles: true, mouseAttachment: RouteIcons.Waypoint,
            closeWorldTabWhenFinished: false, onUpdate: null, extraLabelGetter: target => run.AddStopRefusal(target) ?? default(TaggedString),
            canSelectTarget: null, originForClosest: last, showCancelButton: true);
    }

    static bool Picked(CompPhobosSupplyRun run, GlobalTargetInfo target)
    {
        if (run.AddStopRefusal(target) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, false);
            return false;
        }
        WorldObject? place = target.WorldObject is MapParent { HasMap: true, Faction.IsPlayer: true } or PhobosSlingWreck { IsDepot: true }
            || target.WorldObject is Settlement { Faction.IsPlayer: false } ? target.WorldObject : null;
        run.AddStop(target.Tile, place);
        return false;
    }

    /// <summary>The stops, each opening its own choices: what it does there, and how long it waits.</summary>
    public static void StopsMenu(CompPhobosSupplyRun run)
    {
        var options = new List<FloatMenuOption>();
        for (int i = 0; i < run.Stops.Count; i++)
        {
            int index = i;
            SupplyStop stop = run.Stops[i];
            string label = "PhobosSupplyRun_StopLine".Translate((i + 1).Named("INDEX"), stop.Label.Named("PLACE"),
                ("PhobosSupplyRun_Action" + stop.action).Translate().Named("ACTION"), stop.waitTicks.ToStringTicksToPeriod().Named("WAIT")).Resolve();
            options.Add(new FloatMenuOption(label, () => StopMenu(run, index)));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    static readonly float[] WaitHours = { 0f, 1f, 6f, 24f };

    /// <summary>Shows the colony's map and asks for the cell it parks at.</summary>
    static void PickParking(CompPhobosSupplyRun run, int index)
    {
        if (run.Stops[index].HomeMap is not { } map) return;
        Current.Game.CurrentMap = map;
        CameraJumper.TryHideWorld();
        Find.Targeter.BeginTargeting(new TargetingParameters { canTargetLocations = true, canTargetPawns = false, canTargetBuildings = false },
            target =>
            {
                run.SetParking(index, target.Cell);
                Messages.Message("PhobosSupplyRun_ParkSet".Translate(run.Vehicle.LabelShort.Named("VEHICLE"), run.Stops[index].Label.Named("PLACE")),
                    new LookTargets(target.Cell, map), MessageTypeDefOf.SilentInput, false);
            });
    }

    static void StopMenu(CompPhobosSupplyRun run, int index)
    {
        var options = new List<FloatMenuOption>();
        foreach (SupplyStopAction action in System.Enum.GetValues(typeof(SupplyStopAction)))
        {
            string label = ("PhobosSupplyRun_Action" + action).Translate().CapitalizeFirst();
            options.Add(run.ActionRefusal(index, action) is { } why
                ? new FloatMenuOption(label + ": " + why, null)
                : new FloatMenuOption(label, () => run.SetAction(index, action)));
        }
        foreach (float hours in WaitHours)
            options.Add(new FloatMenuOption("PhobosSupplyRun_WaitFor".Translate(RoundRule.WaitTicks(hours).ToStringTicksToPeriod().Named("WAIT")), () => run.SetWait(index, hours)));
        string loadLabel = "PhobosSupplyRun_LoadList".Translate(run.Stops[index].load.Count.Named("COUNT")).Resolve();
        options.Add(run.LoadRefusal(index) is { } noLoad
            ? new FloatMenuOption(loadLabel + ": " + noLoad, null)
            : new FloatMenuOption(loadLabel, () => Find.WindowStack.Add(new Dialog_PhobosSupplyLoad(run, index))));
        // Framework 0.335.0: where it parks there.
        string parkLabel = "PhobosSupplyRun_ParkPick".Translate().Resolve();
        if (run.LoadRefusal(index) is { } noPark) options.Add(new FloatMenuOption(parkLabel + ": " + noPark, null));
        else
        {
            options.Add(new FloatMenuOption(parkLabel, () => PickParking(run, index)));
            if (run.Stops[index].parkCell.IsValid)
                options.Add(new FloatMenuOption("PhobosSupplyRun_ParkClear".Translate(), () => run.SetParking(index, IntVec3.Invalid)));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }
}

/// <summary>
/// A colony stop's loading list (Framework 0.332.0): every kind of thing the colony has counted, and anything already on the list, each with
/// how many the colony has and how many to load, set by preset buttons. Presentation only: the run's comp keeps the list.
/// </summary>
public sealed class Dialog_PhobosSupplyLoad : KitDialog
{
    const float Row = 30f;
    readonly CompPhobosSupplyRun run;
    readonly int index;
    readonly KitScroll scroll = new();

    public Dialog_PhobosSupplyLoad(CompPhobosSupplyRun run, int index)
    {
        this.run = run;
        this.index = index;
        doCloseButton = true;
    }

    protected override Vector2 WantedSize => new(620f, 640f);

    protected override string? Title =>
        index < run.Stops.Count ? "PhobosSupplyRun_LoadTitle".Translate(run.Stops[index].Label.Named("PLACE")).Resolve() : null;

    List<(ThingDef def, int have)> Rows()
    {
        SupplyStop stop = run.Stops[index];
        Map? map = stop.HomeMap;
        var counted = map?.resourceCounter.AllCountedAmounts.Where(p => p.Value > 0).ToDictionary(p => p.Key, p => p.Value) ?? new Dictionary<ThingDef, int>();
        foreach (ThingDefCountClass line in stop.load)
            if (!counted.ContainsKey(line.thingDef)) counted[line.thingDef] = map?.resourceCounter.GetCount(line.thingDef) ?? 0;
        return counted.Select(p => (p.Key, p.Value)).OrderByDescending(r => stop.LoadOf(r.Key) > 0).ThenBy(r => r.Key.label).ToList();
    }

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        if (index >= run.Stops.Count)
        {
            Close();
            return;
        }
        SupplyStop stop = run.Stops[index];
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 44f), "PhobosSupplyRun_LoadExplain".Translate());
        List<(ThingDef def, int have)> rows = Rows();
        Rect view = scroll.Begin(new Rect(inRect.x, inRect.y + 48f, inRect.width, inRect.height - 48f - CloseButSize.y - 10f));
        for (int i = 0; i < rows.Count; i++)
        {
            var rect = new Rect(0f, i * Row, view.width, Row);
            if (!scroll.InView(rect.y, Row)) continue;
            (ThingDef def, int have) = rows[i];
            KitRows.Row(rect, i);
            Widgets.ThingIcon(new Rect(rect.x, rect.y + 3f, 24f, 24f), def);
            int want = stop.LoadOf(def);
            using (new TextBlock(TextAnchor.MiddleLeft))
            {
                Widgets.Label(new Rect(rect.x + 30f, rect.y, 200f, Row), def.LabelCap.Truncate(200f));
                Widgets.Label(new Rect(rect.x + 232f, rect.y, 90f, Row), "PhobosSupplyRun_LoadHave".Translate(have.Named("COUNT")));
            }
            using (new TextBlock(TextAnchor.MiddleCenter)) Widgets.Label(new Rect(rect.x + 322f, rect.y, 60f, Row), want.ToString());
            float x = rect.x + 386f;
            foreach (int step in CompPhobosSupplyRun.LoadSteps.Reverse())
            {
                if (Widgets.ButtonText(new Rect(x, rect.y + 2f, 44f, Row - 4f), "-" + step) && want > 0) run.SetLoad(index, def, Mathf.Max(0, want - step));
                x += 46f;
            }
            foreach (int step in CompPhobosSupplyRun.LoadSteps)
            {
                if (Widgets.ButtonText(new Rect(x, rect.y + 2f, 44f, Row - 4f), "+" + step)) run.SetLoad(index, def, want + step);
                x += 46f;
            }
        }
        scroll.End(rows.Count * Row);
    }
}

/// <summary>Looks at the supply runs whose trucks are convoys on the world map, a few times a game hour (Framework 0.328.0).</summary>
public sealed class WorldComponent_PhobosSupplyRuns : WorldComponent
{
    public WorldComponent_PhobosSupplyRuns(World world) : base(world) { }

    public override void WorldComponentTick()
    {
        if (Find.TickManager.TicksGame % 250 != 83) return;
        foreach (Caravan caravan in Find.WorldObjects.Caravans.ToList())
        {
            if (caravan is not VehicleCaravan convoy || convoy.Faction != Faction.OfPlayer) continue;
            foreach (VehiclePawn vehicle in convoy.VehiclesListForReading.ToList())
            {
                if (vehicle.GetComp<CompPhobosSupplyRun>() is { } run && (run.Running || run.DrivesCrewless)) run.LookOnRoad(convoy);
            }
        }
    }
}
