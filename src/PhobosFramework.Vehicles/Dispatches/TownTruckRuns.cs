using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Trade;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.VehicleSystems;

/// <summary>
/// A town's own road vehicle comes to a colony with goods and goes home (Framework 0.553.0; docs/development/mail-and-data-connections.md, MD17 #2,
/// "their truck"). Fills <see cref="TownTrucks"/>: the town's vehicle, of those VehicleRaid Framework says it keeps (VR11), enters at the map's edge
/// with its crew, drives to a spot near where traders wait and parks; its driver gets out as a trader and stands by it. Once the sender no longer wants
/// it there (its goods bought) or its stay is over, the driver gets back in and it drives off the map. Shot up, it stays where it stopped: a story.
/// <para>Cost: nothing per tick. Each run is looked at every 250 ticks (a handful at most, usually none); finding where to park is one radial search when
/// it arrives. Saved: one record per run, gone when the truck has left.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class TownTruckRuns
{
    static TownTruckRuns() => TownTrucks.Service = new Service();

    /// <summary>How near the waiting spot it parks, in cells (authored).</summary>
    internal const float ParkReach = 18f;
    /// <summary>How long it may take to reach the spot, or the edge, before it gives up driving there, in ticks (authored: six hours).</summary>
    internal const int DriveLimitTicks = GenDate.TicksPerHour * 6;

    /// <summary>The town's road vehicle it would send, or null: the first land vehicle of those it keeps.</summary>
    internal static VehicleDef? TruckOf(Settlement town) =>
        TownVehicles.Keeps(town).OfType<VehicleDef>().FirstOrDefault(static def => def.type == VehicleType.Land && !LoadoutSelector.IsTrailer(def));

    sealed class Service : ITownTruckService
    {
        public string? Refusal(Settlement town, Map map)
        {
            // VehicleRaid stays optional (owner, 9 Dec 2026): without it no town is known to keep a vehicle, and the reason names what is missing.
            if (!OptionalMods.IsActive(OptionalMods.VehicleRaid)) return "PhobosTownTruck_NoVehicles".Translate().Resolve();
            if (TruckOf(town) == null) return "PhobosTownTruck_NoTruck".Translate(town.LabelCap.Named("TOWN")).Resolve();
            return null;
        }

        public Pawn? Send(Settlement town, Map map, TraderKindDef kind, string owner, int key, int stayTicks)
        {
            if (TruckOf(town) is not { } def || town.Faction is not { } faction || GameComponent_PhobosTownTrucks.Current is not { } store) return null;
            if (!EdgeCell(map, def, out IntVec3 edge)) return null;
            VehiclePawn vehicle = VehicleSpawner.GenerateVehicle(def, faction);
            RaiderFlight.FuelAndCrew(vehicle, faction, map);
            Pawn? driver = vehicle.AllPawnsAboard.FirstOrDefault(static pawn => pawn.RaceProps.Humanlike);
            if (driver == null || !vehicle.HasEnoughOperators)
            {
                vehicle.Destroy();
                return null;
            }
            GenSpawn.Spawn(vehicle, edge, map, Rot4.North);
            driver.trader ??= new Pawn_TraderTracker(driver);
            driver.trader.traderKind = kind;
            var run = new TownTruckRun { vehicle = vehicle, driver = driver, owner = owner, key = key, stayTicks = stayTicks, since = Find.TickManager.TicksGame, town = town.LabelCap };
            if (!run.DriveToSpot())
            {
                // Nowhere to park within reach: it stops where it came in, and its driver gets out there.
                run.Park();
            }
            store.Add(run);
            if (Seen.Wants("vehicles.town-truck", vehicle, "arrived")) Seen.Note("vehicles.town-truck", vehicle, town.LabelCap, "arrived");
            return driver;
        }
    }

    /// <summary>A cell on the map's edge the vehicle can stand on, whole, and reach the colony from. False when none.</summary>
    static bool EdgeCell(Map map, VehicleDef def, out IntVec3 cell)
    {
        int inset = Mathf.Max(def.Size.x, def.Size.z) / 2 + 1;
        cell = IntVec3.Invalid;
        if (!CellFinder.TryFindRandomEdgeCellWith(c =>
        {
            IntVec3 inner = Inward(c, map, inset);
            CellRect body = def.VehicleRect(inner, Rot4.North);
            return body.InBounds(map) && body.Cells.All(each => each.Standable(map) && !each.Fogged(map)) && map.reachability.CanReachColony(inner);
        }, map, CellFinder.EdgeRoadChance_Neutral, out IntVec3 found)) return false;
        cell = Inward(found, map, inset);
        return true;
    }

    static IntVec3 Inward(IntVec3 c, Map map, int by) =>
        new(Mathf.Clamp(c.x, by, map.Size.x - 1 - by), 0, Mathf.Clamp(c.z, by, map.Size.z - 1 - by));
}

/// <summary>
/// One town truck on a map (Framework 0.553.0, MD17 #2): where it is in its visit. Saved. Since Framework 0.595.0 it may be a town's boat calling by sea
/// (working boats WB48, <see cref="SeaCallers"/>): she sails to a berth instead of driving to a spot, her skipper steps onto the jetty and back, and the
/// harbourmaster's ledger notes her coming and going.
/// </summary>
public sealed class TownTruckRun : IExposable
{
    public const int Driving = 0, Parked = 1, Leaving = 2;

    public VehiclePawn? vehicle;
    public Pawn? driver;
    public string owner = "";
    public int key;
    public int stayTicks;
    public int stage;
    /// <summary>When this stage began (game ticks).</summary>
    public int since;
    public IntVec3 spot = IntVec3.Invalid;
    public string town = "";
    /// <summary>A boat calling by sea (WB48), and the silver her skipper carried when she tied up, to tell what was traded (WB49).</summary>
    public bool bySea;
    public int silverAtArrival = -1;
    /// <summary>When her skipper set off back to her, or -1: he is put aboard after an hour rather than stranded.</summary>
    public int boardingFrom = -1;
    /// <summary>The coaster from the traffic she is (Framework 0.615.0, LR45), by world object ID, or -1; and whether she sailed away as planned.</summary>
    public int coasterId = -1;
    bool left;

    /// <summary>The run is over: a coaster from the traffic goes on along her lane if she sailed away, and is lost to it otherwise (her boat taken,
    /// sunk, kept, or her skipper fallen).</summary>
    internal void Ended()
    {
        if (coasterId < 0) return;
        if (Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosShip>().FirstOrDefault(ship => ship.ID == coasterId) is not { } coaster) return;
        // Framework 0.652.0 (LR47): she sails on with what her skipper carried away.
        if (left && driver?.inventory?.innerContainer is { } carried) coaster.Reloaded(carried);
        coaster.EndCall(lost: !left);
    }

    Map? Map => vehicle?.MapHeld;

    /// <summary>Sails or drives to this cell (a berth's middle, for a boat). False when she cannot reach it.</summary>
    internal bool GoTo(IntVec3 cell)
    {
        if (vehicle is not { Spawned: true } v || !v.CanReachVehicle(cell, PathEndMode.OnCell, Danger.Deadly, TraverseMode.ByPawn)) return false;
        spot = cell;
        if (!v.Drafted) v.ignition.Drafted = true;
        v.vehiclePather.StartPath(new LocalTargetInfo(cell), PathEndMode.OnCell);
        stage = Driving;
        since = Find.TickManager.TicksGame;
        return true;
    }

    /// <summary>Drives to a free spot near where traders wait. False when it cannot.</summary>
    internal bool DriveToSpot()
    {
        if (vehicle is not { Spawned: true } v) return false;
        Map map = v.Map;
        if (!RCellFinder.TryFindRandomSpotJustOutsideColony(v.Position, map, out IntVec3 waiting)) return false;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(waiting, TownTruckRuns.ParkReach, useCenter: true))
        {
            CellRect body = v.VehicleRect(cell, Rot4.North);
            if (!body.InBounds(map) || !body.Cells.All(c => c.Standable(map) && c.GetFirstBuilding(map) == null && (c.GetFirstPawn(map) is not { } there || there == v))) continue;
            if (!v.CanReachVehicle(cell, PathEndMode.OnCell, Danger.Deadly, TraverseMode.ByPawn)) continue;
            spot = cell;
            if (!v.Drafted) v.ignition.Drafted = true;
            v.vehiclePather.StartPath(new LocalTargetInfo(cell), PathEndMode.OnCell);
            stage = Driving;
            since = Find.TickManager.TicksGame;
            return true;
        }
        return false;
    }

    /// <summary>It stops; its driver gets out and waits by it, as a trader.</summary>
    internal void Park()
    {
        stage = Parked;
        since = Find.TickManager.TicksGame;
        if (vehicle is not { Spawned: true } v || driver is not { Dead: false } d) return;
        if (v.Drafted) v.ignition.Drafted = false;
        if (!d.Spawned) v.DisembarkPawn(d);
        if (!d.Spawned) return;
        d.mindState.wantsToTradeWithColony = true;
        d.GetLord()?.Notify_PawnLost(d, PawnLostCondition.Undefined);
        LordMaker.MakeNewLord(d.Faction, new LordJob_DefendPoint(d.Position, wanderRadius: 3f, defendRadius: 6f), v.Map, new[] { d });
        if (bySea)
        {
            silverAtArrival = SeaCallers.Silver(d);
            SeaCallers.TiedUp(this, v, d);
            return;
        }
        Messages.Message("PhobosTownTruck_Parked".Translate(town.Named("TOWN"), d.LabelShort.Named("DRIVER")).Resolve(), new LookTargets(d), MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("vehicles.town-truck", v, "parked")) Seen.Note("vehicles.town-truck", v, town, "parked");
    }

    /// <summary>Its driver gets back in (walking over first) and it drives off the map's nearest edge. False while the driver is still walking over.</summary>
    bool Board()
    {
        if (vehicle is not { Spawned: true } v || driver is not { Dead: false, Downed: false } d) return true;
        if (d.Spawned)
        {
            d.mindState.wantsToTradeWithColony = false;
            // A boat's own cells are water: her skipper walks to the dry cell beside her nearest him, and steps aboard from there (WB48).
            IntVec3 aboard = bySea ? SeaCallers.Gangway(v, d) : v.Position;
            if (bySea ? !v.OccupiedRect().ExpandedBy(1).Contains(d.Position) : d.Position.DistanceTo(v.Position) > Mathf.Max(v.def.size.x, v.def.size.z) + 1f)
            {
                if (d.CurJobDef != JobDefOf.Goto) d.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Goto, aboard), JobCondition.InterruptForced);
                // Nowhere dry beside her, or he cannot get there within the hour: he is put aboard rather than stranded (WB51 is the full way home).
                if (boardingFrom < 0) boardingFrom = Find.TickManager.TicksGame;
                if (!bySea || Find.TickManager.TicksGame - boardingFrom < GenDate.TicksPerHour) return false;
            }
            d.GetLord()?.Notify_PawnLost(d, PawnLostCondition.ExitedMap);
            if (!v.TryAddPawn(d)) d.ExitMap(allowedToJoinOrCreateCaravan: false, Rot4.Invalid);
        }
        return true;
    }

    void Leave()
    {
        stage = Leaving;
        since = Find.TickManager.TicksGame;
        if (vehicle is not { Spawned: true } v) return;
        Map map = v.Map;
        if (bySea) SeaCallers.Sailing(this, v, driver);
        if (!v.Drafted) v.ignition.Drafted = true;
        // Framework 0.694.1: the way out is the shared one (VehicleMapExit), padded for the truck's size as Vehicle Framework keeps it; a raw edge
        // cell, as before, could not be reached by a wide truck, which then stood for an hour before leaving where it was.
        if (VehicleMapExit.TryFindExit(v, null, out IntVec3 edge, out _) && edge != v.Position)
            v.vehiclePather.StartPath(new LocalTargetInfo(edge), PathEndMode.OnCell);
        if (Seen.Wants("vehicles.town-truck", v, "left")) Seen.Note("vehicles.town-truck", v, town, "left");
    }

    /// <summary>Every 250 ticks. True when the run is over and can be forgotten.</summary>
    internal bool Look()
    {
        int now = Find.TickManager.TicksGame;
        if (vehicle is not { Spawned: true, Dead: false } v || v.Faction == null || v.Faction.IsPlayer || v.Faction.HostileTo(Faction.OfPlayer)) return true;
        bool moving = v.vehiclePather.Moving;
        switch (stage)
        {
            case Driving:
                if (!moving || now - since > TownTruckRuns.DriveLimitTicks) Park();
                return false;
            case Parked:
                // The driver fell, or was taken: the truck waits where it is, a story for the player.
                if (driver is not { Dead: false } d || d.Downed || d.IsPrisoner) return true;
                if ((bySea || TownTrucks.StillWanted(owner, key)) && now - since < stayTicks) return false;
                if (Board()) Leave();
                return false;
            case Leaving:
                if (v.Position.x <= 1 || v.Position.z <= 1 || v.Position.x >= v.Map.Size.x - 2 || v.Position.z >= v.Map.Size.z - 2 || VehicleMapExit.SideAt(v).IsValid
                    || (!moving && now - since > GenDate.TicksPerHour)
                    || now - since > TownTruckRuns.DriveLimitTicks)
                {
                    v.ExitMap(allowedToJoinOrCreateCaravan: false, Rot4.Invalid);
                    left = true;
                    return true;
                }
                return false;
        }
        return true;
    }

    public void ExposeData()
    {
        Scribe_References.Look(ref vehicle, "PhobosVehicle");
        Scribe_References.Look(ref driver, "PhobosDriver");
        Scribe_Values.Look(ref owner, "PhobosOwner", "");
        Scribe_Values.Look(ref key, "PhobosKey");
        Scribe_Values.Look(ref stayTicks, "PhobosStay");
        Scribe_Values.Look(ref stage, "PhobosStage");
        Scribe_Values.Look(ref since, "PhobosSince");
        Scribe_Values.Look(ref spot, "PhobosSpot", IntVec3.Invalid);
        Scribe_Values.Look(ref town, "PhobosTown", "");
        Scribe_Values.Look(ref bySea, "PhobosBySea");
        Scribe_Values.Look(ref silverAtArrival, "PhobosSilverAtArrival", -1);
        Scribe_Values.Look(ref boardingFrom, "PhobosBoardingFrom", -1);
        Scribe_Values.Look(ref coasterId, "PhobosCoasterId", -1);
    }
}

/// <summary>The town trucks on the colony's maps (Framework 0.553.0, MD17 #2). Saved under PhobosTownTrucks. Cost: every 250 ticks while any is here; nothing otherwise.</summary>
public class GameComponent_PhobosTownTrucks : GameComponent
{
    const int LookTicks = 250;

    List<TownTruckRun> runs = new();

    public GameComponent_PhobosTownTrucks(Game game) { }

    public static GameComponent_PhobosTownTrucks? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosTownTrucks>();

    public void Add(TownTruckRun run) => runs.Add(run);

    /// <summary>The run this pawn drives or skippers, or null.</summary>
    public TownTruckRun? RunOf(Pawn pawn) => runs.Find(run => run.driver == pawn);

    public override void GameComponentTick()
    {
        if (runs.Count == 0 || Find.TickManager.TicksGame % LookTicks != 0) return;
        for (int i = runs.Count - 1; i >= 0; i--)
            if (runs[i].Look())
            {
                runs[i].Ended();
                runs.RemoveAt(i);
            }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref runs, "PhobosTownTrucks", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            runs ??= new List<TownTruckRun>();
            runs.RemoveAll(static run => run?.vehicle == null);
        }
    }
}
