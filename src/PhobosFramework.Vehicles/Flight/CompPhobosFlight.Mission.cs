using System;
using System.Collections.Generic;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;
using TakeoffWay = Phobos.Framework.Rules.TakeoffWay;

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

    // The mission it is taxiing to a strip for (Framework 0.897.0): a point of this map, or another place. Neither when it waits for none.
    IntVec3 waitingCell = IntVec3.Invalid;
    MapParent? waitingPlace;
    // Or an area to survey (Framework 0.1059.0): its middle and how far it reaches.
    PlanetTile waitingSurvey = PlanetTile.Invalid;
    int waitingRadius;

    public bool OnMission => onMission;

    /// <summary>Whether it is on its way to a strip to set out on a mission from.</summary>
    bool MissionWaits => waitingCell.IsValid || waitingPlace != null || waitingSurvey.Valid;

    /// <summary>Whether it is on its way to a strip to set out on a survey from.</summary>
    public bool WaitsToSurvey => waitingSurvey.Valid;

    void ExposeMission()
    {
        Scribe_Values.Look(ref onMission, "PhobosFlight_OnMission");
        Scribe_Values.Look(ref missionCell, "PhobosFlight_MissionCell", IntVec3.Invalid);
        Scribe_Values.Look(ref waitingCell, "PhobosFlight_MissionWaitingCell", IntVec3.Invalid);
        // A place gone since is not written: a reference to it could not be found on the next load.
        if (Scribe.mode == LoadSaveMode.Saving && waitingPlace is { Destroyed: true }) waitingPlace = null;
        Scribe_References.Look(ref waitingPlace, "PhobosFlight_MissionWaitingPlace");
        Scribe_Values.Look(ref waitingSurvey, "PhobosFlight_SurveyWaiting", PlanetTile.Invalid);
        Scribe_Values.Look(ref waitingRadius, "PhobosFlight_SurveyWaitingRadius");
        ExposeSortie();
    }

    void EndMission()
    {
        onMission = false;
        missionCell = IntVec3.Invalid;
    }

    /// <summary>Fuel burnt a second flying ahead over a map; 0 for one that burns none.</summary>
    double ForwardFuelPerSecond() => Vehicle.CompFueledTravel is not { } fuel ? 0
        : CompPhobosVehicleSystems.Of(Vehicle)?.Powertrain?.MapFuelPerSecond(Vehicle, PhaseReader_OwnFlight.Forward) ?? fuel.ConsumptionRatePerTickRaw * TicksPerSecond;

    /// <summary>For a dev action: the fuel so many seconds of flying ahead burn.</summary>
    internal float FuelFor(double seconds) => (float)(ForwardFuelPerSecond() * seconds);

    MissionRule MissionFuel => new(ForwardFuelPerSecond(), Props.speedCellsPerSecond * LoadSpeedShare);

    /// <summary>Why it cannot set out on a mission from where it is, or null.</summary>
    public string? MissionRefusal()
    {
        if (homeBound) return "PhobosAircraftOrders_RefuseHomeAlready".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        return MissionNeedsTaxi ? GroundRefusal(taxisFirst: true) ?? StartRefusal(evenIfThere: true) : DepartRefusal();
    }

    /// <summary>
    /// Whether it stands on the ground and must taxi before it can set out (Framework 0.897.0, the owner's card of 24 Dec 2026: one press does
    /// both): it must roll, and has no clear strip ahead or its engines are off.
    /// </summary>
    public bool MissionNeedsTaxi
    {
        get
        {
            if (!Vehicle.Spawned || Airborne || !CanRoll) return false;
            TakeoffPlan plan = LikedPlan;
            if (!plan.Answer.Can || plan.Way == TakeoffWay.StraightUp) return false;
            // Framework 0.918.0 (JT12): one that would rather roll, with no strip to be found, goes straight up from here when it is light enough.
            if (NoStripLately && plan.StripWhy != null && Vehicle.Drafted && MayGoStraightUp) return false;
            return !Vehicle.Drafted || plan.StripWhy != null;
        }
    }

    /// <summary>Whether its engines are still lighting one after another.</summary>
    bool EnginesStarting => Vehicle.Drafted && CompPhobosVehicleSystems.Of(Vehicle)?.StartSequence.Refusal() != null;

    /// <summary>Sends it taxiing to the nearest strip, to set out from there over a point of this map, or over another place (with
    /// <paramref name="cell"/> the point there it circles, or none for the middle). It says so, or why not.</summary>
    internal void TaxiForMission(IntVec3 cell, MapParent? place) => TaxiFirst(() => (waitingCell, waitingPlace, waitingPoint) = place == null ? (cell, null, IntVec3.Invalid) : (IntVec3.Invalid, place, cell));

    /// <summary>The same, to survey an area from there (Framework 0.1059.0).</summary>
    internal void TaxiForSurvey(PlanetTile centre, int radius) => TaxiFirst(() => (waitingCell, waitingPlace, waitingPoint, waitingSurvey, waitingRadius) = (IntVec3.Invalid, null, IntVec3.Invalid, centre, radius));

    /// <summary>The player's Stop while it taxies out to a survey: it goes on to the strip and waits there.</summary>
    internal void ForgetWaitingSurvey()
    {
        if (WaitsToSurvey) EndMissionWait(say: true);
    }

    /// <summary>Taxies to the nearest strip, with what it is to do from there written down by <paramref name="remember"/> once it may go.</summary>
    void TaxiFirst(Action remember)
    {
        VehiclePawn v = Vehicle;
        if ((MissionRefusal() ?? BeginTaxiToStart()) is { } refused)
        {
            if (NoStripLately && Vehicle.Drafted && MayGoStraightUp && DepartRefusal() == null)
            {
                // Framework 0.918.0 (JT12): no strip for the roll it would rather take, and light enough to go straight up from where it stands.
                remember();
                SetOutFromStart(v);
                return;
            }
            Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        remember();
        Messages.Message("PhobosMission_MsgTaxi".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>Forgets the mission it was taxiing for; said when it was stopped on the way.</summary>
    void EndMissionWait(bool say)
    {
        if (!MissionWaits) return;
        waitingCell = waitingPoint = IntVec3.Invalid;
        waitingPlace = null;
        waitingSurvey = PlanetTile.Invalid;
        VehiclePawn v = Vehicle;
        if (say && v.Spawned && v.Faction == Faction.OfPlayer)
            Messages.Message("PhobosMission_MsgTaxiStopped".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.CautionInput, historical: false);
    }

    /// <summary>Lined up on its strip: it sets out on the mission it taxied for, if there is one. Whatever stops it now is said.</summary>
    void SetOutFromStart(VehiclePawn v)
    {
        if (!MissionWaits) return;
        IntVec3 cell = waitingCell, point = waitingPoint;
        MapParent? place = waitingPlace;
        (PlanetTile survey, int radius) = (waitingSurvey, waitingRadius);
        EndMissionWait(say: false);
        if (cell.IsValid) FlyMissionHere(cell, taxied: true);
        else if (DepartRefusal() is { } refused) Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
        else if (survey.Valid) SurveyFlights.SetOut(this, new SurveyArea(survey, radius));
        else Missions.SetOut(v, place, v.Map.Tile, point, v.CompVehicleLauncher.Launch);
        if ((Airborne || Departing) && Seen.Wants("aircraft.mission-taxi", v, cell.IsValid ? "here" : "away"))
            Seen.Note("aircraft.mission-taxi", v, variant: cell.IsValid ? "here" : "away");
    }

    /// <summary>Why it has not the fuel for a mission from one tile over another and home, with the least time over it, or null.</summary>
    public string? MissionFuelRefusal(PlanetTile from, PlanetTile target)
    {
        if (SortieFuel(from, target, SortieRule.LeastHours) is not { Enough: false } sum) return null;
        // Between the outer two rings of its reach it could go, and never come back (AR29): said, so the dotted line is understood.
        bool oneWay = Sortie()!.Value.Needed(WorldPlaces.TilesApart(from, target), 0) <= sum.Aboard;
        return (oneWay ? "PhobosMission_RefuseFuelOneWay" : "PhobosMission_RefuseFuel").Translate(Vehicle.LabelShort.Named("VEHICLE"),
            Mathf.CeilToInt((float)sum.Needed).Named("NEEDED"), Mathf.FloorToInt((float)sum.Aboard).Named("ABOARD")).Resolve();
    }

    /// <summary>Cells it flies over maps on the way out of one and into another: a colony map across (authored; the maps are not open yet).</summary>
    const double MapCells = 250;

    /// <summary>Sends it to circle a point of this map and work there; it takes off first if it stands on the ground, and taxis to a strip before
    /// that if it must, unless it just has (<paramref name="taxied"/>).</summary>
    public void FlyMissionHere(IntVec3 cell, bool taxied = false)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        string? refused = taxied ? DepartRefusal() : MissionRefusal();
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
        if (!taxied && MissionNeedsTaxi)
        {
            TaxiForMission(cell, null);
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

    /// <summary>In over the edge of the place a mission was sent to: it goes on to circle the point the player picked there, or the middle.</summary>
    internal void ArriveOnMission(Map map, IntVec3 point, bool opened)
    {
        onMission = true;
        missionCell = point.IsValid && point.InBounds(map) ? point : map.Center;
        // Nobody could pick a point of a place that was not open; now they can.
        if (opened) Messages.Message("PhobosMission_MsgOverMiddle".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle, MessageTypeDefOf.NeutralEvent, historical: false);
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
            // Near the edge its circle is moved in, so the point is somewhere inside it rather than at its middle.
            float off = new Vector2(orbitX - cell.x - 0.5f, orbitZ - cell.z - 0.5f).magnitude;
            bool over = state == FlightState.Orbit && off <= orbitRadius;
            if (variant == "away" && Seen.WantsResult("aircraft.sortie-over-point", over, v))
            {
                Seen.Result("aircraft.sortie-over-point", over, v, v.Map.Parent?.LabelCap,
                    values: new List<KeyValuePair<string, double>> { new("cellsOff", off), new("radius", orbitRadius) });
            }
            return;
        }
        // A drop under way is finished first.
        if (Dropping || LinesOutRefusal() != null || MissionKeeps() is not { } keeps || keeps.Aboard > keeps.Keep) return;
        MissionAtBingo(v, keeps);
    }

    /// <summary>What it must keep for the way home from here, what is aboard, and where home is; null for one that burns no fuel or has no home.</summary>
    (double Keep, double Aboard, MapParent Home)? MissionKeeps()
    {
        VehiclePawn v = Vehicle;
        if (v.CompFueledTravel is not { } fuel || AircraftHome.PlaceFor(this, v.Map, v.Map.Tile) is not { } home) return null;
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
        // One that burns nothing never must go home for it.
        MissionRule rule = MissionFuel;
        return rule.PerSecond > 0 ? (rule.Home(cells, burn), fuel.Fuel, home) : null;
    }

    /// <summary>Whether it is on a mission and time to turn for home, so no new pass is begun.</summary>
    bool MissionOver => onMission && MissionKeeps() is { } keeps && keeps.Aboard <= keeps.Keep;

    /// <summary>Its fuel says home: a pass nearly flown is flown out first (AR32, Framework 0.922.0), and none is begun after it.</summary>
    void MissionAtBingo(VehiclePawn v, (double Keep, double Aboard, MapParent Home) keeps)
    {
        (double keep, double aboard, MapParent home) = keeps;
        if (run != null)
        {
            if (MayFinishPass())
            {
                if (Seen.Wants("aircraft.sortie-last-pass", v))
                    Seen.Note("aircraft.sortie-last-pass", v, values: new List<KeyValuePair<string, double>> { new("aboard", aboard), new("keep", keep) });
                return;
            }
            // Home at the next look, once it flies steadily again.
            EndRun(RunEnd.Bingo);
            return;
        }
        // Acted on once: if it cannot go, ComeHome says why, and it stays the player's.
        EndMission();
        if (!ComeHome(HomeCause.Bingo)) return;
        Messages.Message("PhobosMission_MsgBingo".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.CautionInput);
        if (Seen.On && Seen.Wants("aircraft.mission", v, "bingo"))
            Seen.Note("aircraft.mission", v, home.LabelCap, "bingo", new List<KeyValuePair<string, double>> { new("aboard", aboard), new("keep", keep) });
    }

    string? MissionInspect() => !onMission ? null : (missionCell.IsValid ? "PhobosMission_InspectOut" : "PhobosMission_InspectOver").Translate().Resolve();
}
