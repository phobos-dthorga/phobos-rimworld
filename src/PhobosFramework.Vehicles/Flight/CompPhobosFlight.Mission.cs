using System.Collections.Generic;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A mission (Framework 0.892.0; docs/development/aircraft-orders.md, AO1): it circles the point it was sent to, takes every order an aircraft
/// takes while it is there, and comes home when called, at bingo fuel, or dry. The order lasts until it goes home or lands.
/// </summary>
public partial class CompPhobosFlight
{
    bool onMission;
    /// <summary>The point it was sent to, until it circles it.</summary>
    IntVec3 missionCell = IntVec3.Invalid;

    public bool OnMission => onMission;

    void ExposeMission()
    {
        Scribe_Values.Look(ref onMission, "PhobosFlight_OnMission");
        Scribe_Values.Look(ref missionCell, "PhobosFlight_MissionCell", IntVec3.Invalid);
    }

    void EndMission()
    {
        onMission = false;
        missionCell = IntVec3.Invalid;
    }

    /// <summary>Fuel burnt a second flying ahead over a map; 0 for one that burns none.</summary>
    double ForwardFuelPerSecond() => Vehicle.CompFueledTravel is not { } fuel ? 0
        : CompPhobosVehicleSystems.Of(Vehicle)?.Powertrain?.MapFuelPerSecond(Vehicle, PhaseReader_OwnFlight.Forward) ?? fuel.ConsumptionRatePerTickRaw * TicksPerSecond;

    MissionRule MissionFuel => new(ForwardFuelPerSecond(), Props.speedCellsPerSecond * LoadSpeedShare);

    /// <summary>Why it cannot set out on a mission from where it is, or null.</summary>
    public string? MissionRefusal() => homeBound ? "PhobosAircraftOrders_RefuseHomeAlready".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve() : DepartRefusal();

    /// <summary>Why it has not the fuel for a mission from one tile over another and home, or null.</summary>
    public string? MissionFuelRefusal(PlanetTile from, PlanetTile target)
    {
        VehiclePawn v = Vehicle;
        if (v.CompFueledTravel is not { } fuel || AircraftHome.PlaceFor(this, v.Spawned ? v.Map : null, target) is not { } home) return null;
        double tiles = WorldPlaces.TilesApart(from, target) + (WorldPlaces.SameLayer(target, home.Tile) ? WorldPlaces.TilesApart(target, home.Tile) : 0);
        double needed = MissionFuel.Out(MapCells, Missions.WorldBurn(v, tiles));
        return needed <= fuel.Fuel ? null : "PhobosMission_RefuseFuel".Translate(v.LabelShort.Named("VEHICLE"), Mathf.CeilToInt((float)needed).Named("NEEDED"),
            Mathf.FloorToInt(fuel.Fuel).Named("ABOARD")).Resolve();
    }

    /// <summary>Cells it flies over maps on the way out of one and into another: a colony map across (authored; the maps are not open yet).</summary>
    const double MapCells = 250;

    /// <summary>Sends it to circle a point of this map and work there; it takes off first if it stands on the ground.</summary>
    public void FlyMissionHere(IntVec3 cell)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        string? refused = MissionRefusal();
        if (refused == null && !cell.InBounds(v.Map)) refused = "PhobosFlight_RefuseOffMap".Translate(who).Resolve();
        if (refused == null && v.CompFueledTravel is { } fuel)
        {
            double needed = MissionFuel.Out(2 * cell.DistanceTo(v.Position), 0);
            if (needed > fuel.Fuel)
                refused = "PhobosMission_RefuseFuel".Translate(who, Mathf.CeilToInt((float)needed).Named("NEEDED"), Mathf.FloorToInt(fuel.Fuel).Named("ABOARD")).Resolve();
        }
        if (refused != null)
        {
            Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (Airborne) CancelDeparture();
        else TakeOff();
        if (!Airborne) return;
        onMission = true;
        missionCell = cell;
        FleckMaker.Static(cell, v.Map, FleckDefOf.FeedbackGoto);
        Messages.Message("PhobosMission_MsgSent".Translate(who).Resolve(), v, MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>In over the edge of the place a mission was sent to: it goes on to circle the middle.</summary>
    internal void ArriveOnMission(Map map)
    {
        onMission = true;
        missionCell = map.Center;
    }

    /// <summary>Once a second on a mission: its circle begun, and its fuel for the way home.</summary>
    void MissionLook()
    {
        VehiclePawn v = Vehicle;
        if (Departing || homeBound || (run == null && !FlightStates.Steady(state))) return;
        if (missionCell.IsValid)
        {
            IntVec3 cell = missionCell;
            missionCell = IntVec3.Invalid;
            Circle(cell);
            string variant = v.Map.IsPlayerHome ? "here" : "away";
            if (Seen.Wants("aircraft.mission", v, variant)) Seen.Note("aircraft.mission", v, v.Map.Parent?.LabelCap, variant);
            return;
        }
        // A drop under way is finished first; an attack run is ended, since one flown again and again would burn the way home.
        if (Dropping || LinesOutRefusal() != null || v.CompFueledTravel is not { } fuel || AircraftHome.PlaceFor(this, v.Map, v.Map.Tile) is not { } home) return;
        double cells, burn = 0;
        if (home == v.Map.Parent)
        {
            IntVec3 spot = AircraftHome.SpotOn(v, v.Map, IntVec3.Invalid, Rot4.North)?.Cell ?? v.Map.Center;
            cells = Mathf.Sqrt((spot.x - x) * (spot.x - x) + (spot.z - z) * (spot.z - z));
        }
        else
        {
            cells = Mathf.Max(v.Map.Size.x, v.Map.Size.z);
            burn = Missions.WorldBurn(v, WorldPlaces.TilesApart(v.Map.Tile, home.Tile));
        }
        MissionRule rule = MissionFuel;
        if (!rule.Bingo(fuel.Fuel, cells, burn)) return;
        if (run != null)
        {
            // Home at the next look, once it flies steadily again.
            EndRun(RunEnd.Bingo);
            return;
        }
        double keep = rule.Home(cells, burn), aboard = fuel.Fuel;
        // Acted on once: if it cannot go, ComeHome says why, and it stays the player's.
        EndMission();
        if (!ComeHome(HomeCause.Bingo)) return;
        Messages.Message("PhobosMission_MsgBingo".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.CautionInput);
        if (Seen.On && Seen.Wants("aircraft.mission", v, "bingo"))
            Seen.Note("aircraft.mission", v, home.LabelCap, "bingo", new List<KeyValuePair<string, double>> { new("aboard", aboard), new("keep", keep) });
    }

    string? MissionInspect() => !onMission ? null : (missionCell.IsValid ? "PhobosMission_InspectOut" : "PhobosMission_InspectOver").Translate().Resolve();
}
