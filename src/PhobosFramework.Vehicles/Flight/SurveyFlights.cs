using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Persistence;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using SmashTools.Targeting;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The way home at the end of a survey flight (Framework 0.1059.0; PR10): it lands as any way home does, and says while it flies that a survey is what it is on. Any newer order takes its
/// place, so nothing is left behind.
/// </summary>
public sealed class ArrivalAction_PhobosSurveyHome : ArrivalAction_PhobosComeHome
{
    public ArrivalAction_PhobosSurveyHome()
    {
    }

    public ArrivalAction_PhobosSurveyHome(VehiclePawn vehicle, MapParent home, IntVec3 cell, Rot4 rot) : base(vehicle, home, cell, rot)
    {
    }
}

/// <summary>A survey flight worked out: the tiles it turns at, how many of the area's passes it has fuel for, and how far it is there, over it and home.</summary>
public sealed record SurveyFlightPlan(List<PlanetTile> Way, int Passes, int AllPasses, double Tiles, MapParent Home);

/// <summary>
/// An aircraft flies back and forth over an area and comes home, on one order (Framework 0.1059.0; PR10 in docs/development/world/prospecting.md). What it sees is told as of any flight
/// (<see cref="GroundSurveys.FlownOver"/>): the order only gives the way.
/// <para>Cost: a plan is worked out when asked for and kept for ten seconds of the game; nothing in flight.</para>
/// </summary>
public static class SurveyFlights
{
    static readonly TickCache<(int, int, int, int), SurveyFlightPlan?> plans = new(600, 64);

    /// <summary>The survey this flight is on, or null.</summary>
    public static ArrivalAction_PhobosSurveyHome? Of(AerialVehicleInFlight flight) => flight.flightPath?.ArrivalAction as ArrivalAction_PhobosSurveyHome;

    /// <summary>The way over an area and home, with as many passes as there is fuel for; null with no home to come back to.</summary>
    public static SurveyFlightPlan? Plan(CompPhobosFlight comp, SurveyArea area)
    {
        VehiclePawn v = comp.Vehicle;
        PlanetTile from = Sorties.TileOf(v);
        return from.Valid ? plans.Get((v.thingIDNumber, from.tileId, area.Centre.tileId, area.Radius), _ => WorkOut(comp, area, from)) : null;
    }

    static SurveyFlightPlan? WorkOut(CompPhobosFlight comp, SurveyArea area, PlanetTile from)
    {
        VehiclePawn v = comp.Vehicle;
        if (AircraftHome.PlaceFor(comp, v.Spawned ? v.Map : null, from) is not { HasMap: true } home || !WorldPlaces.SameLayer(home.Tile, area.Centre)) return null;
        var way = new List<PlanetTile>();
        List<double> ends = new(), homes = new();
        List<SurveyLane> lanes = SurveyLaneRule.Lanes(area.Radius, GroundSurveys.LookHalfWidth);
        PlanetTile at = from;
        double flown = 0.0;
        foreach (SurveyLane lane in lanes)
        {
            foreach (PlanetTile turn in new[] { TileAt(area, home.Tile, lane.FromX, lane.Y), TileAt(area, home.Tile, lane.ToX, lane.Y) })
            {
                flown += WorldPlaces.TilesApart(at, turn);
                way.Add(at = turn);
            }
            ends.Add(flown);
            homes.Add(WorldPlaces.TilesApart(at, home.Tile));
        }
        int passes = SurveyLaneRule.Fits(ends, homes, tiles => v.CompFueledTravel is not { } fuel || BingoRule.Return.Enough(fuel.Fuel, Missions.WorldBurn(v, tiles), 1));
        // With fuel for none, the way of one is still told, so the player sees how far short it falls.
        int told = Math.Max(1, passes);
        return new SurveyFlightPlan(way.Take(told * 2).Where((tile, i) => i == 0 || tile != way[i - 1]).ToList(), passes, lanes.Count, ends[told - 1] + homes[told - 1], home);
    }

    /// <summary>The area's tile nearest a point so far along and across it, the near side being the one towards home.</summary>
    static PlanetTile TileAt(SurveyArea area, PlanetTile home, double x, double y)
    {
        WorldGrid grid = Find.WorldGrid;
        Vector3 point = KitGlobe.PointFrom(grid.GetTileCenter(area.Centre), grid.GetTileCenter(home), Math.Atan2(x, -y), Math.Sqrt(x * x + y * y) / WorldPlaces.TilesOfAngle(1f)).normalized;
        PlanetTile nearest = area.Centre;
        float most = -2f;
        foreach (PlanetTile tile in area.Tiles)
            if (Vector3.Dot(grid.GetTileCenter(tile).normalized, point) is var near && near > most) (nearest, most) = (tile, near);
        return nearest;
    }

    /// <summary>Why it cannot fly a survey now, in the player's words, or null.</summary>
    public static string? Refusal(CompPhobosFlight comp, SurveyArea? area)
    {
        VehiclePawn v = comp.Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (v.Spawned ? comp.MissionRefusal() is { } why : InFlight(v) == null && (why = "PhobosMission_RefuseGone".Translate(who).Resolve()) != null) return why;
        if (GroundSurveys.FlightRefusal(v.AllPawnsAboard) is { } nobody) return nobody;
        if (area == null) return null;
        if (Plan(comp, area) is not { } plan) return "PhobosAircraftOrders_RefuseNoHome".Translate(who).Resolve();
        return plan.Passes > 0 ? null : "PhobosSurveyFlight_NoFuel".Translate(who, WorldPlaces.DistanceText((float)plan.Tiles).Named("DISTANCE")).Resolve();
    }

    static AerialVehicleInFlight? InFlight(VehiclePawn v) => v.ParentHolder as AerialVehicleInFlight is { Flying: true } flight ? flight : null;

    /// <summary>Sends it, or has it taxi to a strip first; whatever stops it is said.</summary>
    public static void Order(CompPhobosFlight comp, SurveyArea area)
    {
        VehiclePawn v = comp.Vehicle;
        if (Refusal(comp, area) is { } refused)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (comp.MissionNeedsTaxi) comp.TaxiForSurvey(area.Centre, area.Radius);
        else SetOut(comp, area);
    }

    /// <summary>Sets off over the area. Where known defences may fire at it, Vehicle Framework's launch asks first, as for any flight.</summary>
    internal static void SetOut(CompPhobosFlight comp, SurveyArea area)
    {
        VehiclePawn v = comp.Vehicle;
        if (Plan(comp, area) is not { Passes: > 0 } plan)
        {
            Messages.Message(Refusal(comp, area) ?? "PhobosMission_RefuseGone".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        var data = new TargetData<GlobalTargetInfo>();
        foreach (PlanetTile tile in plan.Way) data.targets.Add(new GlobalTargetInfo(tile));
        data.targets.Add(new GlobalTargetInfo(plan.Home.Tile));
        bool fromHome = v.Spawned && v.Map.Parent == plan.Home && !comp.Airborne;
        // The common way home first: it warns of a landing too heavy, and knows the stand.
        IArrivalAction landing = ReturnFlight.Landing(v, plan.Home, fromHome ? v.Position : IntVec3.Invalid, fromHome ? v.Rotation : Rot4.North);
        if (landing is ArrivalAction_PhobosComeHome && AircraftHome.SpotOn(v, plan.Home.Map, fromHome ? v.Position : IntVec3.Invalid, fromHome ? v.Rotation : Rot4.North) is { } spot)
            landing = new ArrivalAction_PhobosSurveyHome(v, plan.Home, spot.Cell, spot.Rot);
        if (InFlight(v) is { } flight) flight.Launch(data, landing);
        else v.CompVehicleLauncher.Launch(data, landing);
        string variant = plan.Passes < plan.AllPasses ? "part" : "all";
        if (Seen.Wants("aircraft.survey-flight", v, variant))
            Seen.Note("aircraft.survey-flight", v, plan.Home.LabelCap, variant, new List<KeyValuePair<string, double>> { new("passes", plan.Passes), new("of", plan.AllPasses), new("tiles", plan.Tiles) });
    }

    /// <summary>Calls it home from its survey.</summary>
    public static void CallOff(CompPhobosFlight comp)
    {
        if (InFlight(comp.Vehicle) is { } flight && Of(flight) != null) AircraftHome.FromWorld(flight, comp);
        else comp.ForgetWaitingSurvey();
    }

    /// <summary>What it would do, or is doing, in a line.</summary>
    public static string Says(CompPhobosFlight comp, SurveyArea? area)
    {
        VehiclePawn v = comp.Vehicle;
        if (InFlight(v) is { } flight && Of(flight) != null)
            return flight.flightPath.Count > 1 ? "PhobosSurveyFlight_On".Translate(WorldPlaces.DistanceText(Tiles(flight)).Named("DISTANCE")).Resolve() : "PhobosSurveyFlight_Home".Translate().Resolve();
        if (comp.WaitsToSurvey) return "PhobosSurveyFlight_Taxiing".Translate().Resolve();
        if (area == null || Plan(comp, area) is not { } plan) return "";
        double ticks = plan.Tiles * Phobos.Framework.Rules.AirHopRule.TicksPerTile(v.CompVehicleLauncher?.FlightSpeed ?? 0f);
        NamedArgument far = WorldPlaces.DistanceText((float)plan.Tiles).Named("DISTANCE"), time = Mathf.RoundToInt((float)ticks).ToStringTicksToPeriod(allowSeconds: false).Named("TIME");
        return plan.Passes >= plan.AllPasses ? "PhobosSurveyFlight_All".Translate(far, time).Resolve()
            : "PhobosSurveyFlight_Part".Translate(plan.Passes.Named("PASSES"), plan.AllPasses.Named("ALL"), time).Resolve();
    }

    static float Tiles(AerialVehicleInFlight flight)
    {
        float tiles = 0f;
        PlanetTile at = FlightPlace.TileUnder(flight);
        foreach (FlightNode node in flight.flightPath.Path)
        {
            if (WorldPlaces.SameLayer(at, node.Tile)) tiles += WorldPlaces.TilesApart(at, node.Tile);
            at = node.Tile;
        }
        return tiles;
    }

    /// <summary>
    /// The tiles a flight has turned at since a look before, for a way seen then and the way left now: what is gone from its front. Empty where the order changed between. An aircraft may
    /// pass a turn or two between looks, and looked down on its way there, not along the straight line between.
    /// </summary>
    internal static IEnumerable<PlanetTile> Turned(List<PlanetTile> before, FlightPath? now)
    {
        int gone = before.Count - (now?.Count ?? 0);
        if (now == null || gone <= 0 || now.Count > 0 && before[gone] != now[0].Tile) return Array.Empty<PlanetTile>();
        return before.Take(gone);
    }
}

/// <summary>The colony's aircraft among those who can survey an area (PR10): what the survey desk lists and sends.</summary>
[StaticConstructorOnStartup]
sealed class AircraftSurveyors : ISurveyParties
{
    static AircraftSurveyors() => AreaSurveys.Register(new AircraftSurveyors());

    public string Title => "PhobosSurveyFlight_Way".Translate();
    public string Tip => "PhobosSurveyFlight_WayTip".Translate(GroundSurveys.LookHalfWidth.Named("TILES")).Resolve();
    public int Order => 10;

    /// <summary>Every aircraft of the colony's on our flight, on a map or crossing the world.</summary>
    static IEnumerable<CompPhobosFlight> All()
    {
        foreach (Map map in Find.Maps)
            foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
                if (pawn is VehiclePawn { CompVehicleLauncher: not null } vehicle && vehicle.GetComp<CompPhobosFlight>() is { } flight) yield return flight;
        foreach (WorldObject up in Find.WorldObjects.AllWorldObjects)
            if (up is AerialVehicleInFlight { Vehicle: { } vehicle } && vehicle.Faction == Faction.OfPlayer && vehicle.GetComp<CompPhobosFlight>() is { } flight) yield return flight;
    }

    static CompPhobosFlight? By(int id) => All().FirstOrDefault(comp => comp.Vehicle.thingIDNumber == id);

    public IEnumerable<SurveyParty> For(SurveyArea? area)
    {
        foreach (CompPhobosFlight comp in All())
        {
            VehiclePawn v = comp.Vehicle;
            var crossing = v.ParentHolder as AerialVehicleInFlight;
            bool on = comp.WaitsToSurvey || crossing != null && SurveyFlights.Of(crossing) != null;
            yield return new SurveyParty(v.thingIDNumber, v.LabelShortCap, v.def.uiIcon, Color.white, SurveyFlights.Says(comp, area), on ? null : SurveyFlights.Refusal(comp, area), on,
                crossing != null ? crossing : v);
        }
    }

    public void Send(int id, SurveyArea area)
    {
        if (By(id) is { } comp) SurveyFlights.Order(comp, area);
    }

    public void CallOff(int id)
    {
        if (By(id) is { } comp) SurveyFlights.CallOff(comp);
    }
}
