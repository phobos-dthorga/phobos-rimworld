using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>Why an aircraft comes home.</summary>
public enum HomeCause
{
    /// <summary>The player called it back.</summary>
    Called,
    /// <summary>Its weapons fired their last round.</summary>
    Dry,
    /// <summary>On a mission, its fuel left only the way home (Framework 0.892.0).</summary>
    Bingo,
}

/// <summary>What an aircraft taxis for (saved).</summary>
public enum TaxiFor
{
    None,
    /// <summary>Its stand: it shuts down there.</summary>
    Stand,
    /// <summary>The start of a strip (Framework 0.893.0, AO2): it stands there lined up, its engines running.</summary>
    Start,
}

/// <summary>
/// Coming home, taxiing and turning on the spot (Framework 0.891.0; docs/development/aircraft-orders.md, AO3 to AO5). One "Come home" serves every
/// reason: the player's order, guns run dry, and the way back from another place. It lands on its stand when it can hover, else on the nearest
/// clear strip or spot, and taxis over. On the ground it costs a look every quarter second while it taxis or turns, and nothing otherwise.
/// </summary>
public partial class CompPhobosFlight
{
    const int TaxiLookTicks = 15;
    const int DryLookTicks = GenTicks.TickRareInterval;
    /// <summary>Which tick of the rare look's 250 the dry look takes, away from the other looks.</summary>
    const int DryLookOffset = 121;
    /// <summary>Tries at landing at home before it gives up and holds where it is (authored).</summary>
    const int HomeTries = 4;
    /// <summary>How far round its spot at home one that can hover looks for clear ground, cells (authored).</summary>
    const float HomeSearchCells = 25f;

    // Its way home over this map.
    bool homeBound;
    int homeTries;
    IntVec3 homeCell = IntVec3.Invalid;
    Rot4 homeRot = Rot4.North;
    // Where it last took off from: a home of the player's when it has left one.
    MapParent? leftPlace;
    IntVec3 leftCell = IntVec3.Invalid;
    Rot4 leftRot = Rot4.North;
    // Come home dry: the player's switch for this aircraft, and whether its weapons held rounds at some look this flight.
    bool homeDry = true;
    bool heldRounds;
    // On the ground: a taxi under way, and a turn on the spot (its end, when it began and how long it takes; no turn while turnTicks is 0).
    TaxiFor taxi = TaxiFor.None;
    IntVec3 taxiCell = IntVec3.Invalid;
    Rot4 taxiRot = Rot4.North;
    Rot4 turnTo = Rot4.North;
    int turnStart, turnTicks;
    bool stopAfterTurn;

    /// <summary>Whether it is on its way home over this map.</summary>
    public bool HomeBound => homeBound;

    /// <summary>Whether it comes home by itself once its guns have fired their last round (the owner's choice: on for each aircraft at first).</summary>
    public bool ComesHomeDry => homeDry;

    public void SetComesHomeDry(bool on) => homeDry = on;

    /// <summary>Whether it is taxiing or turning on our order.</summary>
    bool GroundBusy => taxi != TaxiFor.None || turnTicks > 0;

    /// <summary>The place it last took off from, while it still has a map.</summary>
    public MapParent? LeftPlace => leftPlace is { Destroyed: false, HasMap: true } ? leftPlace : null;

    /// <summary>The spot it last took off from on this map, or null when it left another.</summary>
    public (IntVec3 Cell, Rot4 Rot)? LeftFrom(Map map) => LeftPlace is { } place && place == map.Parent && leftCell.IsValid ? (leftCell, leftRot) : null;

    void ExposeHome()
    {
        Scribe_Values.Look(ref homeBound, "PhobosFlight_HomeBound");
        Scribe_Values.Look(ref homeTries, "PhobosFlight_HomeTries");
        Scribe_Values.Look(ref homeCell, "PhobosFlight_HomeCell", IntVec3.Invalid);
        Scribe_Values.Look(ref homeRot, "PhobosFlight_HomeRot", Rot4.North);
        // A place gone since is not written: a reference to it could not be found on the next load.
        if (Scribe.mode == LoadSaveMode.Saving && leftPlace is { Destroyed: true }) leftPlace = null;
        Scribe_References.Look(ref leftPlace, "PhobosFlight_LeftPlace");
        Scribe_Values.Look(ref leftCell, "PhobosFlight_LeftCell", IntVec3.Invalid);
        Scribe_Values.Look(ref leftRot, "PhobosFlight_LeftRot", Rot4.North);
        Scribe_Values.Look(ref homeDry, "PhobosFlight_ComeHomeDry", true);
        Scribe_Values.Look(ref heldRounds, "PhobosFlight_HeldRounds");
        Scribe_Values.Look(ref taxi, "PhobosFlight_Taxi", TaxiFor.None);
        Scribe_Values.Look(ref taxiCell, "PhobosFlight_TaxiCell", IntVec3.Invalid);
        Scribe_Values.Look(ref taxiRot, "PhobosFlight_TaxiRot", Rot4.North);
        Scribe_Values.Look(ref turnTo, "PhobosFlight_TurnTo", Rot4.North);
        Scribe_Values.Look(ref turnStart, "PhobosFlight_TurnStart");
        Scribe_Values.Look(ref turnTicks, "PhobosFlight_TurnTicks");
        Scribe_Values.Look(ref stopAfterTurn, "PhobosFlight_StopAfterTurn");
    }

    /// <summary>
    /// Remembers where it stands as it takes off, to come home to: always at a home of the player's; at another place only while it has left no
    /// home that still stands, so a landing in the field does not become its home.
    /// </summary>
    void NoteLeft(VehiclePawn v)
    {
        EndGroundWork();
        ForgetHeavy();
        heldRounds = false;
        downed = false;
        EndMission();
        if (v.Map?.Parent is not { } place || (!v.Map.IsPlayerHome && LeftPlace is { } known && known != place)) return;
        leftPlace = place;
        leftCell = v.Position;
        leftRot = v.Rotation;
    }

    // ---- Coming home ----

    /// <summary>Why it cannot be called home now, or null.</summary>
    public string? ComeHomeRefusal()
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (!Airborne) return "PhobosAircraftOrders_RefuseHomeOnGround".Translate(who).Resolve();
        if (LinesOutRefusal() is { } lines) return lines;
        if (homeBound) return "PhobosAircraftOrders_RefuseHomeAlready".Translate(who).Resolve();
        if (!FlightStates.Steady(state)) return "PhobosFlight_RefuseNotFlying".Translate(who).Resolve();
        if (AircraftHome.PlaceFor(this) is not { } home) return "PhobosAircraftOrders_RefuseNoHome".Translate(who).Resolve();
        // Landing here with a load below would land on it; to another place it goes along.
        return home == v.Map.Parent ? LandRefusal() : null;
    }

    /// <summary>The player's Come home.</summary>
    public void CallHome() => ComeHome(HomeCause.Called);

    /// <summary>
    /// Sends it home: over this map to its stand or the spot it left, or off to the place that is its home. False, having said why, when it
    /// cannot go.
    /// </summary>
    public bool ComeHome(HomeCause cause)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (ComeHomeRefusal() is { } refused)
        {
            Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        MapParent home = AircraftHome.PlaceFor(this)!;
        Map here = v.Map;
        if (home == here.Parent)
        {
            HomeSpot spot = AircraftHome.SpotOn(v, here, IntVec3.Invalid, Rot4.North) ?? new HomeSpot(here.Center, FlightRules.Rot4For(heading), false);
            if (!LandAtHome(spot, tries: 0)) return false;
        }
        else
        {
            if (home.Tile == here.Tile || !ReturnFlight.EnoughFuel(v, here.Tile, home.Tile))
            {
                Messages.Message("PhobosAircraftOrders_RefuseHomeFuel".Translate(who, home.LabelCap.Named("PLACE")).Resolve(), v, MessageTypeDefOf.RejectInput, historical: false);
                return false;
            }
            Depart(new List<FlightNode> { new(new GlobalTargetInfo(home.Tile)) }, ReturnFlight.Landing(v, home, IntVec3.Invalid, Rot4.North));
            if (!Departing) return false;
        }
        if (cause == HomeCause.Called)
            Messages.Message("PhobosAircraftOrders_MsgHome".Translate(who).Resolve(), v, MessageTypeDefOf.SilentInput, historical: false);
        string variant = cause switch { HomeCause.Dry => "dry", HomeCause.Bingo => "bingo", _ => "called" };
        if (Seen.Wants("aircraft.come-home", v, variant)) Seen.Note("aircraft.come-home", v, home.LabelCap, variant);
        return true;
    }

    /// <summary>In over the edge from another place, home: to its stand or the spot chosen. False, having said why, when it can land nowhere near.</summary>
    public bool ArriveHome(IntVec3 cell, Rot4 rot)
    {
        VehiclePawn v = Vehicle;
        bool lands = LandAtHome(AircraftHome.SpotOn(v, v.Map, cell, rot) ?? new HomeSpot(v.Map.Center, rot, false), tries: 0);
        if (lands && Seen.Wants("aircraft.come-home", v, "arrived")) Seen.Note("aircraft.come-home", v, v.Map.Parent?.LabelCap, "arrived");
        return lands;
    }

    /// <summary>
    /// Goes to land at home. One that can hover sets down on the spot itself, or on the nearest clear ground round it. One that cannot takes
    /// the strip it left by if that is long enough, or the clear strip that ends nearest its spot.
    /// </summary>
    bool LandAtHome(HomeSpot spot, int tries)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (LandRefusal() is { } refused)
        {
            Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        bool rolls = NeedsRollingLanding();
        // JT13: too heavy to come straight down, it may be told to lighten itself first; and the player is told, if it was not on the way here.
        if (rolls && CirclesToLighten(spot)) return true;
        if (rolls && v.Map.Parent is { } here) LookAhead(here, 0);
        (IntVec3 cell, Rot4 rot) = rolls ? StripHome(spot) : ClearGroundHome(spot);
        if (!cell.IsValid)
        {
            Messages.Message("PhobosAircraftOrders_MsgHomeNoRoom".Translate(who).Resolve(), v, MessageTypeDefOf.CautionInput, historical: false);
            return false;
        }
        Land(cell, rot);
        if (landCell != cell) return false;
        // After the order: any order, this landing's too, ends a way home that was under way.
        homeBound = true;
        homeTries = tries;
        homeCell = spot.Cell;
        homeRot = spot.Rot;
        return true;
    }

    (IntVec3, Rot4) ClearGroundHome(HomeSpot spot)
    {
        VehiclePawn v = Vehicle;
        if (FlightRules.SpotRefusal(v, spot.Cell, spot.Rot, forced: false) == null) return (spot.Cell, spot.Rot);
        foreach (IntVec3 c in GenRadial.RadialCellsAround(spot.Cell, HomeSearchCells, useCenter: false))
        {
            if (c.InBounds(v.Map) && FlightRules.SpotRefusal(v, c, spot.Rot, forced: false) == null) return (c, spot.Rot);
        }
        return (IntVec3.Invalid, spot.Rot);
    }

    (IntVec3, Rot4) StripHome(HomeSpot spot)
    {
        VehiclePawn v = Vehicle;
        int cells = Props.LandingRollCells;
        if (!CanRoll) return (IntVec3.Invalid, spot.Rot);
        if (LeftFrom(v.Map) is { } left && FlightRules.StripRefusal(v, left.Cell, left.Rot, cells, Props.needsBuiltFloor, out _, waits: true) == null)
            return (left.Cell, left.Rot);
        foreach ((IntVec3 start, Rot4 rot) in FlightRules.StripsNear(v, spot.Cell, cells, Props.needsBuiltFloor, byEnd: true, spot.Rot, waits: true)) return (start, rot);
        return (IntVec3.Invalid, spot.Rot);
    }

    /// <summary>Whether a strip long enough for its landing roll is clear near its spot at home, on any map. Every cell is looked at once: for a letter
    /// being opened, never for each frame.</summary>
    public bool StripClearAt(Map home)
    {
        if (!CanRoll) return false;
        IntVec3 near = AircraftHome.SpotOn(Vehicle, home, IntVec3.Invalid, Rot4.North)?.Cell ?? home.Center;
        foreach ((IntVec3, Rot4) _ in FlightRules.StripsNear(Vehicle, near, Props.LandingRollCells, Props.needsBuiltFloor, byEnd: true, Rot4.North, home, waits: true)) return true;
        return false;
    }

    /// <summary>Once a second on its way home: a landing that came to nothing (its spot or strip taken) is planned afresh, a few times.</summary>
    void HomeLook()
    {
        if (landCell.IsValid || Departing || state is not (FlightState.Hover or FlightState.Orbit)) return;
        if (StillCirclesToLighten()) return;
        int tries = homeTries + 1;
        homeBound = false;
        if (tries <= HomeTries)
        {
            LandAtHome(AircraftHome.SpotOn(Vehicle, Vehicle.Map, homeCell, homeRot)!.Value, tries);
            return;
        }
        Messages.Message("PhobosAircraftOrders_MsgHomeGivenUp".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle, MessageTypeDefOf.CautionInput);
    }

    /// <summary>Just landed: whether it was on its way home and now taxis on to its stand, its engines kept running for it.</summary>
    bool HomeAndDown(VehiclePawn v)
    {
        if (!homeBound) return false;
        homeBound = false;
        if (AircraftStands.Of(v, v.Map) is not { } stand) return false;
        if (stand.Holds(v))
        {
            NoteParked(v, "set down");
            return false;
        }
        if (TaxiToStand(stand) is not { } why) return true;
        Messages.Message("PhobosAircraftOrders_MsgStandNoTaxi".Translate(v.LabelShort.Named("VEHICLE"), why.Named("WHY")).Resolve(), v, MessageTypeDefOf.CautionInput, historical: false);
        return false;
    }

    static void NoteParked(VehiclePawn v, string how)
    {
        if (Seen.Wants("aircraft.stand-parked", v, how)) Seen.Note("aircraft.stand-parked", v, variant: how);
    }

    // ---- Come home dry ----

    /// <summary>On a rare tick in the air: once its weapons held rounds and now have none, it comes home, with a letter saying why.</summary>
    void DryLook()
    {
        VehiclePawn v = Vehicle;
        if (v.Faction != Faction.OfPlayer) return;
        bool armed = AircraftWeapons.Armed(this);
        (heldRounds, bool dry) = DryWatchRule.Look(heldRounds, armed, armed && AircraftWeapons.AnyRounds(this));
        // An attack run or a drop under way is finished first, and a journey or an order already taking it home stands.
        if (!dry || !homeDry || homeBound || Departing || run != null || Dropping || !FlightStates.Steady(state) || LinesOutRefusal() != null) return;
        // Acted on once, whether or not it can go: a message says why not.
        heldRounds = false;
        if (!ComeHome(HomeCause.Dry)) return;
        Find.LetterStack.ReceiveLetter("PhobosAircraftOrders_LetterDryLabel".Translate(v.LabelShort.Named("VEHICLE")),
            "PhobosAircraftOrders_LetterDry".Translate(v.LabelShort.Named("VEHICLE")), LetterDefOf.NeutralEvent, v);
    }

    // ---- Turning on the spot ----

    /// <summary>Why it cannot turn on the spot this way now, or null.</summary>
    public string? TurnRefusal(bool clockwise)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (!v.Spawned || Airborne) return "PhobosFlight_RefuseNotOnGround".Translate(who).Resolve();
        if (GroundBusy) return "PhobosAircraftOrders_RefuseTurnBusy".Translate(who).Resolve();
        if (!VehicleMotion.AtRest(v)) return "PhobosFlight_RefuseRolling".Translate(who).Resolve();
        if (VehicleAutoDrive.CannotDrive(v) is { } cannot) return cannot;
        return FlightRules.StandRefusal(v, v.Position, TurnEnd(v, clockwise)) is { } blocked
            ? "PhobosAircraftOrders_RefuseTurnBlocked".Translate(who, blocked.Named("WHY")).Resolve() : null;
    }

    static Rot4 TurnEnd(VehiclePawn v, bool clockwise) => FlightRules.Rot4For(SpotTurnRule.Next(v.FullRotation.AsAngle, clockwise));

    /// <summary>Turns it on the spot to the next of the four headings, clockwise or the other way; it takes a while by its length.</summary>
    public void TurnOnSpot(bool clockwise)
    {
        VehiclePawn v = Vehicle;
        if (TurnRefusal(clockwise) is { } refused)
        {
            Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (!VehicleAutoDrive.StartEngine(v, out bool started)) return;
        stopAfterTurn = started;
        BeginTurn(TurnEnd(v, clockwise));
    }

    void BeginTurn(Rot4 to)
    {
        VehiclePawn v = Vehicle;
        IntVec2 size = v.VehicleDef.Size;
        turnTo = to;
        turnStart = Find.TickManager.TicksGame;
        turnTicks = SpotTurnRule.Ticks(Mathf.Max(size.x, size.z), FlightPathRule.Turn(v.FullRotation.AsAngle, to.AsAngle));
        StartTicking();
    }

    /// <summary>A tick of the turn: its picture swings round; at the end it stands on its new cells, once nobody is on them.</summary>
    void TurnStep(int now)
    {
        VehiclePawn v = Vehicle;
        if (!v.Drafted || v.vehiclePather.Moving)
        {
            // Switched off or driven away: the turn is dropped where it began, and with it the taxi it was the end of (Framework 0.897.0: before,
            // the taxi went on and began the same turn again and again).
            EndTurn(v);
            EndTaxi();
            return;
        }
        float share = Mathf.Clamp01((now - turnStart) / (float)turnTicks);
        v.Transform.rotation = (float)FlightPathRule.Turn(v.FullRotation.AsAngle, turnTo.AsAngle) * share;
        if (share < 1f) return;
        if (FlightRules.StandRefusal(v, v.Position, turnTo) is { } blocked)
        {
            EndTurn(v);
            EndTaxi();
            if (v.Faction == Faction.OfPlayer)
                Messages.Message("PhobosAircraftOrders_RefuseTurnBlocked".Translate(v.LabelShort.Named("VEHICLE"), blocked.Named("WHY")).Resolve(), v, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (BayTrips.SomeoneOn(v, v.VehicleRect(v.Position, turnTo), v.Map)) return;
        bool stop = stopAfterTurn;
        turnTicks = 0;
        v.Transform.rotation = 0f;
        BayTrips.Turn(v, turnTo);
        stopAfterTurn = false;
        if (stop) VehicleAutoDrive.StopEngine(v);
        if (Seen.WantsResult("aircraft.turn-on-spot", v.Rotation == turnTo, v)) Seen.Result("aircraft.turn-on-spot", v.Rotation == turnTo, v);
    }

    void EndTurn(VehiclePawn v)
    {
        turnTicks = 0;
        stopAfterTurn = false;
        v.Transform.rotation = 0f;
    }

    // ---- Taxiing ----

    /// <summary>Why it cannot taxi to its stand now, or null.</summary>
    public string? TaxiToStandRefusal(CompPhobosAircraftStand stand)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (!v.Spawned || Airborne) return "PhobosFlight_RefuseNotOnGround".Translate(who).Resolve();
        if (stand.Holds(v)) return "PhobosAircraftOrders_RefuseOnStand".Translate(who).Resolve();
        return TaxiRefusal(stand.Cell, stand.Facing);
    }

    /// <summary>Why it cannot taxi to a cell and stand there facing this way, or null.</summary>
    string? TaxiRefusal(IntVec3 cell, Rot4 rot)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (GroundBusy) return "PhobosAircraftOrders_RefuseTurnBusy".Translate(who).Resolve();
        if (VehicleAutoDrive.CannotDrive(v) is { } cannot) return cannot;
        if (FlightRules.StandRefusal(v, cell, rot) is { } blocked) return "PhobosAircraftOrders_RefuseTaxiBlocked".Translate(who, blocked.Named("WHY")).Resolve();
        return cell == v.Position || v.CanReachVehicle(cell, PathEndMode.OnCell, Danger.Deadly)
            ? null : "PhobosAircraftOrders_RefuseTaxiNoWay".Translate(who).Resolve();
    }

    /// <summary>Sends it taxiing to its stand. Returns why not, or null when it is on its way.</summary>
    public string? TaxiToStand(CompPhobosAircraftStand stand) => TaxiToStandRefusal(stand) ?? BeginTaxi(TaxiFor.Stand, stand.Cell, stand.Facing);

    string? BeginTaxi(TaxiFor why, IntVec3 cell, Rot4 rot)
    {
        VehiclePawn v = Vehicle;
        string cannot = "PhobosAircraftOrders_RefuseTaxiNoWay".Translate(v.LabelShort.Named("VEHICLE")).Resolve();
        if (!VehicleAutoDrive.StartEngine(v, out bool started)) return cannot;
        VehicleAutoDrive.ClearOrders(v);
        if (v.Position != cell && !VehicleAutoDrive.DriveTo(v, cell, rot))
        {
            if (started) VehicleAutoDrive.StopEngine(v);
            return cannot;
        }
        taxi = why;
        taxiCell = cell;
        taxiRot = rot;
        StartTicking();
        return null;
    }

    /// <summary>A quarter second of a taxi: still rolling, there (it squares up and shuts down on its stand), or taken over by another order.</summary>
    void TaxiLook()
    {
        VehiclePawn v = Vehicle;
        if (v.vehiclePather.Moving)
        {
            if (!VehicleAutoDrive.HeadingFor(v, taxiCell)) EndTaxi();
            return;
        }
        if (v.Position != taxiCell)
        {
            if (VehicleAutoDrive.HeadingFor(v, taxiCell)) return;
            EndTaxi();
            if (v.Faction == Faction.OfPlayer)
                Messages.Message("PhobosAircraftOrders_MsgTaxiShort".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.CautionInput, historical: false);
            return;
        }
        if (v.Rotation != taxiRot || !Mathf.Approximately(v.Angle, 0f))
        {
            BeginTurn(taxiRot);
            return;
        }
        // A mission waits at the start for the last of its engines to light.
        if (MissionWaits && EnginesStarting) return;
        TaxiFor what = taxi;
        taxi = TaxiFor.None;
        if (what == TaxiFor.Start) LinedUp(v);
        if (what != TaxiFor.Stand) return;
        VehicleAutoDrive.StopEngine(v);
        Messages.Message("PhobosAircraftOrders_MsgParked".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.SilentInput, historical: false);
        NoteParked(v, "taxied");
    }

    /// <summary>A tick on the ground with a turn or a taxi under way.</summary>
    void GroundStep(int now)
    {
        if (turnTicks > 0) TurnStep(now);
        else if ((now + Vehicle.thingIDNumber) % TaxiLookTicks == 0) TaxiLook();
    }

    /// <summary>Drops a taxi under way, and the mission it was for, said.</summary>
    void EndTaxi()
    {
        taxi = TaxiFor.None;
        EndMissionWait(say: true);
    }

    /// <summary>Drops a turn or a taxi under way.</summary>
    void EndGroundWork()
    {
        EndTaxi();
        if (turnTicks > 0) EndTurn(Vehicle);
    }

    // ---- What it says ----

    string? HomeInspect() => homeBound ? "PhobosAircraftOrders_InspectHome".Translate().Resolve() : null;

    string? GroundInspect()
    {
        if (turnTicks > 0) return "PhobosAircraftOrders_InspectTurning".Translate().Resolve();
        return taxi switch
        {
            TaxiFor.Stand => "PhobosAircraftOrders_InspectTaxiStand".Translate().Resolve(),
            TaxiFor.Start when MissionWaits => "PhobosMission_InspectTaxi".Translate().Resolve(),
            TaxiFor.Start => "PhobosAircraftOrders_InspectTaxiStart".Translate().Resolve(),
            _ => null,
        };
    }
}
