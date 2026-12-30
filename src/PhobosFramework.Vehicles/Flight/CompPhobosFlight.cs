using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using SmashTools;
using UnityEngine;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;
using Verse.AI.Group;

namespace Phobos.VehicleSystems;

/// <summary>Where an aircraft on our own flight is in its flight over a map (saved; the design's states, the hover half).</summary>
public enum FlightState
{
    /// <summary>On the ground: Vehicle Framework drives and draws it as any vehicle.</summary>
    Ground,
    /// <summary>Climbing straight up from where it stood.</summary>
    LiftingOff,
    /// <summary>Holding still in the air.</summary>
    Hover,
    /// <summary>Flying to a point over the map.</summary>
    Moving,
    /// <summary>Coming straight down onto a landing spot.</summary>
    Settling,
    /// <summary>It cannot stay up: coming down where it is.</summary>
    ComingDown,
    /// <summary>Rolling along a strip to take off, too heavy to lift straight up (Framework 0.151.0).</summary>
    TakeoffRoll,
    /// <summary>Coming down onto a strip and rolling to a stop, unable to hover (Framework 0.151.0).</summary>
    RollingLanding,
    /// <summary>Flying round a centre, ordered or because it cannot hover where it would hold (Framework 0.153.0).</summary>
    Orbit,
    /// <summary>Hovering low at its ropes or hoist (Framework 0.155.0): coming down to its work height, at work, or climbing back.</summary>
    LineWork,
}

/// <summary>
/// Which flight states each order may be given from, in one place (Framework 0.399.0; docs/development/code-tidy-2026-12-01.md, round two):
/// the orders' refusals ask these, and the buttons ask the refusals. Before, each order and the buttons kept a hand-written list, and the Land
/// button was greyed while lifting off though the order took it. On the ground every order but taking off is refused first; at the lines,
/// the orders that ask LinesOutRefusal are refused before these are asked.
/// </summary>
public static class FlightStates
{
    /// <summary>Steady flight: hovering, flying to a point, circling, or at its lines. Not climbing off, coming down, settling or on a strip.
    /// Circling, drop passes, LAPES and water passes are given only from here.</summary>
    public static bool Steady(FlightState state) => state is FlightState.Hover or FlightState.Moving or FlightState.Orbit or FlightState.LineWork;

    /// <summary>Flying to a point: steady, or settling onto a spot (the landing is called off and it climbs again).</summary>
    public static bool MayFlyTo(FlightState state) => Steady(state) || state == FlightState.Settling;

    /// <summary>Landing: steady, or still lifting off.</summary>
    public static bool MayLand(FlightState state) => Steady(state) || state == FlightState.LiftingOff;

    /// <summary>Setting off for another place from the air: steady, or rolling along a strip to take off.</summary>
    public static bool MayDepartFromAir(FlightState state) => Steady(state) || state == FlightState.TakeoffRoll;

    /// <summary>Cutting the engines: in the air and not already coming down or on a strip (steady, lifting off or settling).</summary>
    public static bool MayCutEngines(FlightState state) => Steady(state) || state is FlightState.LiftingOff or FlightState.Settling;

    /// <summary>Taking off or landing (Framework 0.808.0, FX24 and FX27 in docs/development/more-effects.md): rolling along a strip either way,
    /// lifting off, settling onto a spot, or coming down where it is.</summary>
    public static bool NearGround(FlightState state) =>
        state is FlightState.TakeoffRoll or FlightState.LiftingOff or FlightState.Settling or FlightState.RollingLanding or FlightState.ComingDown;

    /// <summary>
    /// What the engines are doing in each state in the air, as its flight profile's phase (Framework 0.918.0; docs/development/vehicle-f35b.md, JT7).
    /// Every state is named: before, one nobody listed burned as a hover without a word. tests/test_flight_state_phases.py refuses a state left
    /// out. On the ground there is none here: that is the reader's, by whether the engines run.
    /// </summary>
    public static string? FuelPhase(FlightState state)
    {
        switch (state)
        {
            case FlightState.Ground: return null;
            case FlightState.LiftingOff: return PhaseReader_OwnFlight.Hover;
            case FlightState.Hover: return PhaseReader_OwnFlight.Hover;
            case FlightState.Moving: return PhaseReader_OwnFlight.Forward;
            case FlightState.Settling: return PhaseReader_OwnFlight.Hover;
            case FlightState.ComingDown: return PhaseReader_OwnFlight.Hover;
            case FlightState.TakeoffRoll: return PhaseReader_OwnFlight.TakeoffRoll;
            case FlightState.RollingLanding: return PhaseReader_OwnFlight.RunwayLanding;
            case FlightState.Orbit: return PhaseReader_OwnFlight.Forward;
            case FlightState.LineWork: return PhaseReader_OwnFlight.Hover;
            default:
                VehicleSystemsMod.Logger.ErrorOnce("The flight state " + state + " names no fuel phase; it burns as a hover.");
                return PhaseReader_OwnFlight.Hover;
        }
    }
}

/// <summary>
/// Our own flight over a map, on any vehicle whose Def carries these properties (D'thorga Framework 0.147.0;
/// docs/development/vehicle-flight-over-the-map.md, the hover half). Every figure authored per aircraft; another author gives a vehicle
/// of theirs our flight by adding this in XML.
/// </summary>
public class CompProperties_PhobosFlight : VehicleCompProperties
{
    /// <summary>Its top speed over a map, cells a second at normal speed.</summary>
    public float speedCellsPerSecond = 6f;
    /// <summary>How fast it speeds up and brakes, cells a second, each second.</summary>
    public float accelerationCellsPerSecond = 1.5f;
    /// <summary>How fast it turns, degrees a second.</summary>
    public float turnDegreesPerSecond = 45f;
    /// <summary>Seconds from the ground to its flight height.</summary>
    public float climbSeconds = 6f;
    /// <summary>Seconds from its flight height down onto a landing spot.</summary>
    public float descentSeconds = 8f;
    /// <summary>Seconds from its flight height to the ground when it cannot stay up.</summary>
    public float fallSeconds = 3f;
    /// <summary>The one height it flies a map at, metres: what a rope, a hoist and the shadow read. Shown in Engineer mode.</summary>
    public float flightHeightMetres = 60f;
    /// <summary>Its shortest take-off roll, just too heavy to lift straight up, cells (Framework 0.151.0).</summary>
    public int shortestRollCells = 5;
    /// <summary>Its full take-off roll at its rolling share, and the strip a rolling landing needs, cells.</summary>
    public int fullRollCells = 20;
    /// <summary>Whether its strip must be a built floor (a jet's would); rough ground does for most.</summary>
    public bool needsBuiltFloor;

    /// <summary>
    /// Whether it can hover at all (Framework 0.302.0; docs/development/vehicle-c27j.md): false for an aeroplane, which takes off along a strip
    /// by its weight (TakeoffRule), lands rolling, circles where a rotorcraft would hold, and never drops from a hover, slings a load or works a
    /// hoist or ropes. A rotorcraft's ability to hover is still judged by its engines.
    /// </summary>
    public bool canHover = true;
    /// <summary>The most it may weigh at take-off, kilograms, whichever way it goes: an aeroplane's full roll is at this weight. 0: no limit.
    /// Since Framework 0.918.0 it holds for an aircraft that can hover too (docs/development/vehicle-f35b.md, JT2).</summary>
    public float maxTakeoffKilograms;
    /// <summary>
    /// Flies on its wings between hovers (Framework 0.918.0, JT3), as a jet with a lift fan does: over a map its hover margin says only whether it
    /// can hover, never whether it stays up, and it circles where it would hold unless told to stop. For one whose <see cref="canHover"/> is true.
    /// </summary>
    public bool wingBorne;
    /// <summary>Rolls to take off when the strip ahead is clear, though it could go straight up (JT12): a short roll saves fuel.</summary>
    public bool prefersRoll;
    /// <summary>For one that can hover and also take off on its wings alone (JT6): its runway roll at its most weight, cells; 0 for none.</summary>
    public int runwayRollCells;
    /// <summary>How many times its cruising speed it flies at between tiles on a dash with its afterburner (JT10); 1 for none.</summary>
    public float dashSpeedFactor = 1f;
    /// <summary>Fuel it can let go in the air, units a second at normal speed (docs/development/vehicle-f35b.md, JT13): the way down to a hover for one
    /// come home too heavy. 0 for one that cannot.</summary>
    public float fuelDumpPerSecond;
    /// <summary>Where its hot exhaust falls when it stands on its thrust (JT14): it lights a floor that burns and wears any other, unless that is
    /// heat-proof (<see cref="PhobosHeatProofFloorExtension"/>). Left out, none.</summary>
    public List<ExhaustSpot> exhaust = new();
    /// <summary>The strip a rolling landing needs, cells (Framework 0.302.0); left out, its full roll.</summary>
    public int landingRollCells = -1;
    /// <summary>Its speed leaving the ground at the end of a roll, as a share of its top speed over the map (authored).</summary>
    public float liftOffSpeedShare = 0.6f;
    /// <summary>Its speed circling, cells a second (Framework 0.153.0); left out, seven tenths of its top speed (authored).</summary>
    public float orbitSpeedCellsPerSecond = float.NaN;
    /// <summary>Its tightest circle's radius, cells: never tighter than its turn allows at its circling speed.</summary>
    public float orbitRadiusCells = 12f;
    /// <summary>Its three circle sizes, cells from the centre, smallest first (Framework 0.967.0; docs/development/aeroplane-flight.md, PF5): an
    /// aircraft's own, where the shares of <see cref="orbitRadiusCells"/> that every aircraft has would not suit it. Left out, those shares.</summary>
    public List<float>? orbitRadiiCells;
    /// <summary>How fast it turns while it flies on its wings, degrees a second (PF2); left out, <see cref="turnDegreesPerSecond"/>.</summary>
    public float wingTurnDegreesPerSecond = float.NaN;
    /// <summary>On its wings, the seconds its turn takes to build from none to its fastest, and to ease off again (PF2; authored). 0: at once.</summary>
    public float turnEaseSeconds = 1f;
    /// <summary>After a take-off roll it climbs straight ahead until this share of its flight height (PF6; authored), sooner where the map's
    /// edge is close ahead.</summary>
    public float straightClimbShare = (float)WingFlightRule.StraightClimbShare;
    /// <summary>Its speed on the way in to a strip, cells a second (Framework 0.968.0; PF7); left out, its circling speed. It never flies
    /// slower than it leaves a strip at.</summary>
    public float approachSpeedCellsPerSecond = float.NaN;
    /// <summary>The straight approach it flies before a strip, cells, and the shortest it makes do with where the map's edge is close (PF7;
    /// authored).</summary>
    public float approachCells = 45f;
    public float leastApproachCells = 20f;
    /// <summary>The cells before a strip over which it comes down from its flight height (PF7; authored).</summary>
    public float approachDescentCells = 75f;
    /// <summary>How far it leans at its fastest turn on its wings, degrees (Framework 0.969.0; PF11; authored, as the comparison page drew
    /// it): its picture is drawn narrower across its nose's line by the lean's cosine. 0: it never leans.</summary>
    public float leanDegrees = 35f;
    /// <summary>How much larger its picture is drawn at its flight height, as a share (PF11; the owner's 12 per cent, 0.12); left out, 0.12
    /// for one that flies on wings and nothing for one that hovers, which stays as it is. 0: it never grows.</summary>
    public float growShare = float.NaN;

    /// <summary>The height it comes down to for its ropes and hoist, metres (Framework 0.155.0; authored from the Army's 90 ft fast ropes less a
    /// margin, about 21 m, a rule read on a study card and unverified).</summary>
    public float workHeightMetres = 20f;
    /// <summary>Its fast-rope points: people on the ropes at once (the V-22 guide's two).</summary>
    public int ropePoints = 2;
    /// <summary>How fast a person slides down a fast rope, metres a second (authored).</summary>
    public float ropeSlideMetresPerSecond = 4f;
    /// <summary>Its hoist's rated load, kilograms: the person and everything they carry (the V-22 guide's 600 lb).</summary>
    public float hoistRatedKilograms = 272f;
    /// <summary>The hoist's speed at its rated load, metres a second (125 to 150 ft a minute at 600 lb, the Army manual and Breeze-Eastern).</summary>
    public float hoistLoadedMetresPerSecond = 0.7f;
    /// <summary>The hoist's speed with the hook empty, metres a second (250 ft a minute at 300 lb, the Army manual).</summary>
    public float hoistEmptyMetresPerSecond = 1.2f;
    /// <summary>Seconds to strap a person in at the bottom (authored).</summary>
    public float hoistHookSeconds = 10f;
    /// <summary>How far from the foot of the hoist, on the ground, it can reach someone or set them down, cells (authored).</summary>
    public float hoistReachCells = 3f;

    /// <summary>
    /// Stands idle unless the player's "Stock helicopters fly over the map" setting is on (Framework 0.160.0; owner, 18 Nov 2026: a setting, off
    /// by default): set on another author's helicopter given our flight in XML, so it flies as its author made it while the setting is off.
    /// </summary>
    public bool onlyWithStockSetting;

    /// <summary>
    /// Flies on our flight only while it makes a parachute drop pass (Framework 0.288.0; docs/development/airdrop.md): set on another
    /// author's aeroplane given our airdrop (the C-17), so its take-off, landing and world flight stay its author's. It comes in over the edge
    /// already flying, makes its pass and leaves; on the ground our flight never answers for it.
    /// </summary>
    public bool onlyInDrops;

    /// <summary>The sound it makes in the air on our flight (Framework 0.174.0). Left out, the sound its Def starts on Vehicle Framework's launch
    /// event, if any.</summary>
    public SoundDef? flightSound;

    /// <summary>The sound inside it in flight (Framework 0.331.0), heard while the player follows it between tiles on the world map:
    /// a sustained sound for the camera (<see cref="GameComponent_PhobosCabinSound"/>). Left out, none.</summary>
    public SoundDef? cabinSound;

    /// <summary>
    /// How fast its drawn rotors turn at full speed, degrees a tick (Framework 0.173.0): Vehicle Framework's rotor overlays (Graphic_Propeller)
    /// are turned only inside its own take-off and landing animation, which our flight replaces. Left out, the full rate of the aircraft's own
    /// take-off animation, as its author drew it (the Cherokee's 48); 0 for none.
    /// </summary>
    public float rotorDegreesPerTick = float.NaN;
    /// <summary>Seconds for its rotors to spin up to full once the engines run (authored).</summary>
    public float rotorSpinUpSeconds = 6f;
    /// <summary>Seconds for its rotors to run down to rest once the engines stop (authored; a real rotor takes longer without a brake).</summary>
    public float rotorRunDownSeconds = 10f;

    /// <summary>
    /// How far it glides with no engine, metres forward for each metre down, and how fast, metres a second (Framework 0.923.0; AR37 in
    /// docs/development/aircraft-attack-runs.md). Left out: 14 at 62 on wings, as a transport's; 4 at 30 on rotors, a helicopter's descent with its
    /// rotor turned by the air (all authored). How far that is over a map follows from its height and its circling speed. Between places (Framework 0.979.0,
    /// AM1) it glides this figure times its real height, at this speed.
    /// </summary>
    public float glideFigure = float.NaN;
    public float glideMetresPerSecond = float.NaN;

    /// <summary>Whether it flies on wings between its hovers, or never hovers.</summary>
    public bool OnWings => !canHover || wingBorne;
    public float GlideFigure => !float.IsNaN(glideFigure) ? glideFigure : (float)(OnWings ? GlideRule.WingFigure : GlideRule.RotorFigure);
    public float GlideMetresPerSecond => !float.IsNaN(glideMetresPerSecond) ? glideMetresPerSecond : (float)(OnWings ? GlideRule.WingMetresPerSecond : GlideRule.RotorMetresPerSecond);

    /// <summary>The strip a rolling landing needs, cells.</summary>
    public int LandingRollCells => landingRollCells > 0 ? landingRollCells : fullRollCells;

    /// <summary>Its speed circling, cells a second.</summary>
    public float OrbitSpeed => float.IsNaN(orbitSpeedCellsPerSecond) ? speedCellsPerSecond * 0.7f : orbitSpeedCellsPerSecond;

    /// <summary>Its speed on the way in to a strip, cells a second.</summary>
    public float ApproachSpeed => float.IsNaN(approachSpeedCellsPerSecond) ? OrbitSpeed : approachSpeedCellsPerSecond;
    public float GrowShare => !float.IsNaN(growShare) ? growShare : OnWings ? DefaultGrowShare : 0f;
    /// <summary>The owner's figure (29 Dec 2026): an aeroplane's picture is 12 per cent larger at its flight height.</summary>
    public const float DefaultGrowShare = 0.12f;

    /// <summary>How fast it turns while it flies on its wings, degrees a second.</summary>
    public float WingTurnDegrees => float.IsNaN(wingTurnDegreesPerSecond) ? turnDegreesPerSecond : wingTurnDegreesPerSecond;

    /// <summary>A circle size's radius, cells: its own three where its Def gives them, else the shares every aircraft has of its tightest.</summary>
    public float RadiusOfSize(int size)
    {
        int index = Mathf.Clamp(size, 0, OrbitRule.SizeShares.Length - 1);
        return orbitRadiiCells is { } own && own.Count == OrbitRule.SizeShares.Length ? own[index] : orbitRadiusCells * (float)OrbitRule.SizeShares[index];
    }

    public CompProperties_PhobosFlight() => compClass = typeof(CompPhobosFlight);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (speedCellsPerSecond <= 0f || accelerationCellsPerSecond <= 0f || turnDegreesPerSecond <= 0f) yield return "flight speeds must be positive";
        if (climbSeconds <= 0f || descentSeconds <= 0f || fallSeconds <= 0f) yield return "flight climb, descent and fall times must be positive";
        if (shortestRollCells < 1 || fullRollCells < shortestRollCells) yield return "a roll needs shortestRollCells of at least 1 and fullRollCells no shorter";
        if (OrbitSpeed <= 0f || OrbitSpeed > speedCellsPerSecond) yield return "orbitSpeedCellsPerSecond must be above 0 and no more than speedCellsPerSecond";
        double tightest = OrbitRule.TightestRadius(OrbitSpeed, turnDegreesPerSecond);
        if (workHeightMetres <= 0f || workHeightMetres > flightHeightMetres) yield return "workHeightMetres must be above 0 and no more than flightHeightMetres";
        if (ropePoints < 1 || ropeSlideMetresPerSecond <= 0f || hoistLoadedMetresPerSecond <= 0f || hoistEmptyMetresPerSecond <= 0f || hoistRatedKilograms <= 0f)
            yield return "ropePoints, rope and hoist speeds and the hoist's rated load must be positive";
        if (maxTakeoffKilograms < 0f) yield return "maxTakeoffKilograms may not be negative";
        if (wingBorne && !canHover) yield return "wingBorne is for one that can hover: an aeroplane always flies on its wings";
        if (runwayRollCells != 0 && (!canHover || runwayRollCells < shortestRollCells)) yield return "runwayRollCells is for one that can hover, and no shorter than shortestRollCells";
        if (runwayRollCells > 0 && maxTakeoffKilograms <= 0f) yield return "runwayRollCells needs maxTakeoffKilograms, the weight it is the roll at";
        if (dashSpeedFactor < 1f) yield return "dashSpeedFactor may not be under 1";
        if (fuelDumpPerSecond < 0f) yield return "fuelDumpPerSecond may not be negative";
        foreach (ExhaustSpot spot in exhaust) if (spot.radius <= 0f || spot.heat <= 0f) yield return "an exhaust spot needs a radius and a heat above 0";
        if (glideFigure <= 0f || glideMetresPerSecond <= 0f) yield return "glideFigure and glideMetresPerSecond must be above 0, or left out";
        if (landingRollCells > 0 && landingRollCells < shortestRollCells) yield return "landingRollCells may not be shorter than shortestRollCells";
        if (orbitRadiusCells < tightest) yield return $"orbitRadiusCells {orbitRadiusCells} is tighter than it can turn at its circling speed ({tightest:0.0} cells)";
        if (wingTurnDegreesPerSecond <= 0f) yield return "wingTurnDegreesPerSecond must be above 0, or left out";
        if (turnEaseSeconds < 0f) yield return "turnEaseSeconds may not be negative";
        if (straightClimbShare < 0f || straightClimbShare > 1f) yield return "straightClimbShare is a share of its flight height: 0 to 1";
        if (approachSpeedCellsPerSecond <= 0f) yield return "approachSpeedCellsPerSecond must be above 0, or left out";
        if (leastApproachCells <= 0f || approachCells < leastApproachCells) yield return "leastApproachCells must be above 0, and approachCells no shorter";
        if (approachDescentCells <= 0f) yield return "approachDescentCells must be above 0";
        if (leanDegrees < 0f || leanDegrees > WingFlightRule.MostLeanDegrees) yield return "leanDegrees must be 0 to " + WingFlightRule.MostLeanDegrees;
        if (growShare < 0f || growShare > 1f) yield return "growShare must be 0 to 1, or left out";
        if (orbitRadiiCells != null)
        {
            if (orbitRadiiCells.Count != OrbitRule.SizeShares.Length) yield return $"orbitRadiiCells needs {OrbitRule.SizeShares.Length} radii, smallest first";
            else if (orbitRadiiCells[0] <= 0f || orbitRadiiCells[1] < orbitRadiiCells[0] || orbitRadiiCells[2] < orbitRadiiCells[1])
                yield return "orbitRadiiCells must be above 0 and rise from the smallest";
        }
        // An aeroplane's ways are laid a little wider than its tightest turn (WingFlightRule.RadiusMargin); its smallest circle must take one.
        double least = OrbitRule.TightestRadius(Math.Max(OrbitSpeed, speedCellsPerSecond * liftOffSpeedShare), WingTurnDegrees) * WingFlightRule.RadiusMargin;
        if (OnWings && RadiusOfSize(0) < least - 0.05)
            yield return $"its smallest circle ({RadiusOfSize(0):0.#} cells) is tighter than it flies on its wings ({least:0.0} cells): widen it, or it is widened in flight";
    }
}

/// <summary>
/// The aircraft stays an ordinary Vehicle Framework vehicle of the stock class, spawned on the cell beneath it; this comp moves it, keeps
/// its true position and heading, and decides what it may do from the engine model's one hover margin. It ticks only while airborne
/// (Vehicle Framework's tick by request), so a parked aircraft costs nothing. Orders are services here; the gizmos only call them.
/// </summary>
public partial class CompPhobosFlight : VehicleComp, IKeepsTicking, IVehicleLookSwitch
{
    /// <summary>Whether it still needs its tick (fault-read W11): in the air, or a raiders' aircraft unloading on the ground.</summary>
    public bool WantsTicks => Vehicle.Spawned && (Airborne || raider != null || RotorsWantTicks || GroundBusy);

    const float TicksPerSecond = 60f;
    const int JudgeEveryTicks = 60;
    const int IdleResetTicks = 250;
    /// <summary>The share of one over-limit lift-off's strain each second of over-limit hover costs (authored: a minute of it as one).</summary>
    const float HoverStrainShare = 1f / 60f;

    FlightState state = FlightState.Ground;
    float x, z, heading, climb;
    float targetX = float.NaN, targetZ = float.NaN;
    IntVec3 landCell = IntVec3.Invalid;
    Rot4 landRot = Rot4.North;
    // Leaving the map (Framework 0.149.0): the journey Vehicle Framework's destination picker chose, kept until it reaches the edge.
    List<FlightNode>? departNodes;
    IArrivalAction? departAction;
    // A roll along a strip (Framework 0.151.0): where it began and how long it is; a landing that rolls.
    float rollFromX = float.NaN, rollFromZ = float.NaN;
    int rollCells;
    bool landRolling;
    // Circling (Framework 0.153.0): the centre and radius flown now (NaN when not circling), and the player's size and way round.
    float orbitX = float.NaN, orbitZ = float.NaN, orbitRadius;
    int orbitSize = 1;
    bool orbitClockwise = true;

    // Derived, never saved.
    float speed;
    float margin = float.NaN;
    FlightHold hold = FlightHold.Hover;
    bool redraftTold;
    // Fault-read F9: whether it has been judged since it was spawned or loaded; until then its margin is unknown (not saved).
    bool judged;
    // Fault-read F7: whether the cells under its hover have had their path cost worked out (not saved: worked out again after a load).
    bool hoverCosted;

    public CompProperties_PhobosFlight Props => (CompProperties_PhobosFlight)props;

    public FlightState State => state;
    public bool Airborne => state != FlightState.Ground;

    /// <summary>
    /// Whether our flight answers for this aircraft now (Framework 0.160.0): always for our own aircraft; for a stock helicopter only with the
    /// player's setting on. One already in the air finishes its flight first, whatever the setting.
    /// </summary>
    public bool Active => Airborne || (!Props.onlyInDrops && (!Props.onlyWithStockSetting || VehicleSystemsMod.Settings.stockHelicoptersFly));

    /// <summary>Whether this vehicle flies on the map on our own flight now: it has the comp, and the comp is active.</summary>
    public static bool FliesOnOurs(VehiclePawn? vehicle) => vehicle?.GetComp<CompPhobosFlight>() is { Active: true };

    /// <summary>Whether it is hovering, or flying and able to stop in one (Framework 0.161.0): what a lift from a hover needs.</summary>
    public bool HoversSteadily => (state is FlightState.Hover or FlightState.Moving or FlightState.Orbit) && hold == FlightHold.Hover;

    /// <summary>Whether it could still hold a hover with this much more weight on it (Framework 0.161.0: a load on the hook), under the player's
    /// hover-limit setting; true where its engines are not judged.</summary>
    public bool WouldHoverWith(double extraKg) => FlightRules.WouldHoverWith(Vehicle, extraKg);

    /// <summary>Its height now, metres: its own, and more over a tall thing (Framework 0.1021.0, HM417).</summary>
    public float HeightMetresNow => state == FlightState.Ground ? 0f : climb * Props.flightHeightMetres + over;

    /// <summary>The share of its speed it flies at now: less with a load hanging (the sling's slung flight, Framework 0.161.0), and with an engine out
    /// (Framework 0.923.0, AR39).</summary>
    float LoadSpeedShare => (Vehicle.GetComp<CompPhobosSling>()?.MapSpeedShare ?? 1f) * EngineShare;

    /// <summary>How far it has climbed: 0 on the ground to 1 at its flight height.</summary>
    public float Climb => state == FlightState.Ground ? 0f : climb;

    /// <summary>Its true centre in the world, at ground level.</summary>
    public Vector3 TrueCenter => new(x, 0f, z);

    /// <summary>Its true heading, degrees clockwise from north.</summary>
    public float Heading => heading;

    /// <summary>Its speed over the map now, cells a second (derived).</summary>
    public float Speed => speed;

    /// <summary>The hover margin at the last judgement (1 is just enough), NaN when it cannot be judged.</summary>
    public float Margin => margin;

    public override bool TickByRequest => true;

    PhobosVehicleFlightProfileDef? Profile => CompPhobosVehicleSystems.Of(Vehicle)?.Powertrain?.Profile;
    float ForwardShare => Profile?.forwardFlightShare ?? 0.6f;
    /// <summary>
    /// The least hover margin it can roll off at: its flight profile's; or, for one lifted by thrust that gives none (Framework 0.918.0, JT1), its
    /// hover limit in standard air over its most weight at take-off, which is what the published pair of weights would give.
    /// </summary>
    float RollingShare
    {
        get
        {
            float given = Profile?.rollingShare ?? float.NaN;
            if (!float.IsNaN(given) || Props.maxTakeoffKilograms <= 0f || Train is not { LiftsByThrust: true } train) return given;
            return (float)RollRule.RollingShareThrust(train.HoverLimitKg, Props.maxTakeoffKilograms);
        }
    }
    /// <summary>Whether it can roll along a strip at all: an aeroplane always; one that hovers, with a rolling share or a runway roll.</summary>
    public bool CanRoll => !Props.canHover || Props.runwayRollCells > 0 || !float.IsNaN(RollingShare);

    // ---- Saving ----

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref state, "PhobosFlight_State", FlightState.Ground);
        Scribe_Values.Look(ref x, "PhobosFlight_X");
        Scribe_Values.Look(ref z, "PhobosFlight_Z");
        Scribe_Values.Look(ref heading, "PhobosFlight_Heading");
        Scribe_Values.Look(ref enginesCut, "PhobosFlight_EnginesCut", false);
        Scribe_Values.Look(ref climb, "PhobosFlight_Climb");
        Scribe_Values.Look(ref targetX, "PhobosFlight_TargetX", float.NaN);
        Scribe_Values.Look(ref targetZ, "PhobosFlight_TargetZ", float.NaN);
        Scribe_Values.Look(ref landCell, "PhobosFlight_LandCell", IntVec3.Invalid);
        Scribe_Values.Look(ref landRot, "PhobosFlight_LandRot", Rot4.North);
        Scribe_Collections.Look(ref departNodes, "PhobosFlight_DepartNodes", LookMode.Deep);
        Scribe_Deep.Look(ref departAction, "PhobosFlight_DepartAction");
        Scribe_Values.Look(ref rollFromX, "PhobosFlight_RollFromX", float.NaN);
        Scribe_Values.Look(ref rollFromZ, "PhobosFlight_RollFromZ", float.NaN);
        Scribe_Values.Look(ref rollCells, "PhobosFlight_RollCells");
        Scribe_Values.Look(ref landRolling, "PhobosFlight_LandRolling");
        Scribe_Values.Look(ref orbitX, "PhobosFlight_OrbitX", float.NaN);
        Scribe_Values.Look(ref orbitZ, "PhobosFlight_OrbitZ", float.NaN);
        Scribe_Values.Look(ref orbitRadius, "PhobosFlight_OrbitRadius");
        Scribe_Values.Look(ref orbitSize, "PhobosFlight_OrbitSize", 1);
        Scribe_Values.Look(ref orbitClockwise, "PhobosFlight_OrbitClockwise", true);
        Scribe_Values.Look(ref sideGunAimed, "PhobosFlight_SideGunAimed");
        ExposeLeaving();
        ExposeWings();
        ExposeTurn();
        ExposeLines();
        ExposeRaider();
        ExposeDrop();
        ExposeRun();
        ExposeHome();
        ExposeMission();
        ExposeHeavy();
        ExposeEmergency();
        if (Scribe.mode == LoadSaveMode.PostLoadInit && departNodes is { Count: 0 }) departNodes = null;
    }

    /// <summary>Whether it is on its way to the map's edge to leave for another place.</summary>
    public bool Departing => departNodes != null;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (!Airborne)
        {
            // A raiders' aircraft loaded on the ground, its raiders stepping out: it goes on thinking (Framework 0.157.0); and one with its
            // engines running turns its rotors (Framework 0.173.0).
            if (raider != null || RotorsWantTicks || GroundBusy) StartTicking();
            return;
        }
        // An aircraft spawned in the air: after a load (Transform's turn is not saved) or on the map it was on. Never from anywhere else.
        // Framework 0.174.0 (the owner's decision 3): its rotors are already turning at full.
        rotorRate = RotorFull;
        FlightRegistry.Add(this);
        ApplyTurn();
        StartTicking();
    }

    public override void EventRegistration()
    {
        base.EventRegistration();
        // Framework 0.173.0: the engines started on the ground spin the rotors up. Once only, as Vehicle Framework may ask again.
        if (eventsRegistered) return;
        eventsRegistered = true;
        Vehicle.AddEvent(VehicleEventDefOf.IgnitionOn, OnIgnitionOn);
    }

    bool eventsRegistered;

    public override void OnDeSpawn()
    {
        base.OnDeSpawn();
        FlightRegistry.Remove(this);
        judged = false;
        // Fault-read F2 (Framework 0.163.0): taken off the map in the air by anything but its own hand-over (a caravan formed with it, the map
        // removed), it is put back in the ground state, its people off the lines and aboard, so it never comes back "airborne" at old points.
        if (state != FlightState.Ground) Grounded();
        // Framework 0.891.0: and off the map on the ground, a turn or a taxi under way is over.
        EndGroundWork();
    }

    /// <summary>Back to the ground state with nothing under way: no target, landing, circle, roll, journey or raid.</summary>
    void Grounded()
    {
        ReturnLinesAboard();
        ResetToGround();
        raider = null;
        drop = null;
        EndRun(RunEnd.Quiet);
        circleAims.Clear();
        homeBound = false;
        EndMission();
        StopTicking();
    }

    /// <summary>
    /// The one reset to the ground state (Framework 0.399.0; docs/development/code-tidy-2026-12-01.md, round two): its sound ended, standing
    /// still and level, no target, landing, circle, roll, journey or arrival, and out of the airborne list. Every way out of the air asks it:
    /// put down on a map, handed over to the world map, taken off a removed map, a raider gone over the edge, and despawned in the air. Each
    /// keeps its own steps (the lines, a drop, the raid, the tick). Before, five copies each cleared their own share; the removed map's left a
    /// landing, a rolling landing and a journey behind.
    /// </summary>
    void ResetToGround()
    {
        EndFlightSound();
        state = FlightState.Ground;
        climb = 0f;
        speed = 0f;
        ClearTarget();
        NoLanding();
        orbitX = orbitZ = float.NaN;
        rollFromX = rollFromZ = float.NaN;
        rollAfterburner = false;
        rollWay = TakeoffWay.StraightUp;
        stopThere = false;
        WingsOff();
        departNodes = null;
        departAction = null;
        inTransit = false;
        hoverCosted = false;
        down = DownHow.None;
        downLayout = null;
        slideGround = null;
        // Framework 0.958.3: a spot the camera was kept on belongs to the map she was over. Kept past a landing, a bare cell was read as a cell
        // of the next map, and a laser-guided run there was refused for a camera "kept on another place".
        FreeCamera();
        RunWantsAfterburner = false;
        Vehicle.Transform.rotation = 0f;
        FlightRegistry.Remove(this);
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
        // Framework 0.801.0 (FA46): a raiders' aircraft destroyed while still on its raid is lost to its town (one gone home has no plan by now).
        LostToHome();
        FlightRegistry.Remove(this);
    }

    // ---- Orders: each says what it did, or why not ----

    /// <summary>Its weight now, kilograms: the engine model's, else Vehicle Framework's mass stat.</summary>
    double MassKgNow() => CompPhobosVehicleSystems.Of(Vehicle)?.Powertrain is { } train ? train.MassKg() : Vehicle.GetStatValue(StatDefOf.Mass);

    /// <summary>The strip ahead for a roll of so many cells: why it will not do, or null. Each length's answer is kept for the tick, since the
    /// launch button asks for every way every frame.</summary>
    public string? StripAheadRefusal(int cells)
    {
        int now = Find.TickManager.TicksGame;
        if (stripTick != now) stripAsked.Clear();
        stripTick = now;
        if (stripAsked.TryGetValue(cells, out string? known)) return known;
        string? refusal = FlightRules.StripRefusal(Vehicle, Vehicle.Position, Vehicle.Rotation, cells, Props.needsBuiltFloor, out _);
        stripAsked[cells] = refusal;
        return refusal;
    }

    int stripTick = -1;
    // A cache, not saved: each strip length's answer this tick.
    readonly Dictionary<int, string?> stripAsked = new();

    /// <summary>Why it may not leave the ground in any way now (crew, fuel, roof, the systems), or null: everything but its weight. With
    /// <paramref name="taxisFirst"/>, neither the roof it stands under nor engines switched off: a taxi to a strip sees to both.</summary>
    string? GroundRefusal(bool taxisFirst = false)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (!v.Spawned || Airborne) return "PhobosFlight_RefuseNotOnGround".Translate(who).Resolve();
        if (v.vehiclePather.Moving) return "PhobosFlight_RefuseRolling".Translate(who).Resolve();
        if (!taxisFirst && !v.Drafted) return "PhobosFlight_RefuseEnginesOff".Translate(who).Resolve();
        if (!v.HasEnoughOperators) return "PhobosFlight_RefuseCrew".Translate(who).Resolve();
        if (v.CompFueledTravel is { } fuel && fuel.Fuel <= 0f) return "PhobosFlight_RefuseNoFuel".Translate(who).Resolve();
        if (!taxisFirst && FootprintRoofed(v.Position, v.Rotation)) return "PhobosFlight_RefuseRoof".Translate(who).Resolve();
        // Framework 0.174.0 (the audit of 19 Nov 2026, finding 4, after VTOL Vehicle): no air to fly in over a map in space, unless Vehicle
        // Framework's own launcher says this aircraft flies in space.
        if (v.Map.Tile.LayerDef is { isSpace: true } && v.CompVehicleLauncher is not { SpaceFlight: true })
        {
            Seen.Note("aircraft.space-refused", v);
            return "PhobosFlight_RefuseSpace".Translate(who).Resolve();
        }
        if (CompPhobosVehicleSystems.Of(v)?.LaunchRefusal() is { } systems) return systems;
        if (LaunchChecks.Refusal(v) is { } other) return other;
        // Framework 0.923.0 (AR36): what could not stay up may not leave the ground.
        if (UnfitWhy() is { } unfit)
        {
            Seen.Note("aircraft.unfit-refused", v, unfit);
            return "PhobosFlight_RefuseUnfit".Translate(who, unfit.Named("WHY")).Resolve();
        }
        return null;
    }

    /// <summary>Starts the climb from where it stands. The over-limit strain or warning is the caller's: our button's, or Vehicle
    /// Framework's launch event when it is leaving for another place (whose listeners include it).</summary>
    void BeginTakeOff()
    {
        VehiclePawn v = Vehicle;
        NoteLeft(v);
        v.vehiclePather.StopDead();
        Vector3 centre = v.TrueCenter();
        x = centre.x;
        z = centre.z;
        heading = (float)FlightPathRule.Normalise(v.FullRotation.AsAngle + v.Transform.rotation);
        climb = 0f;
        speed = 0f;
        ClearTarget();
        state = FlightState.LiftingOff;
        FlightRegistry.Add(this);
        StartTicking();
        EndJobsOn(v);
        Seen.Note("aircraft.flight-takeoff", v);
        SayRotorsSpinningUp(v);
        // Framework 0.160.0: a stock helicopter on our flight, by its Def.
        if (Props.onlyWithStockSetting && Seen.On && Seen.Wants("aircraft.flight-stock", v, v.def.defName)) Seen.Note("aircraft.flight-stock", v, variant: v.def.defName);
        LandingSurface.OnTakeOff(v);    // Framework 0.158.0: what the ground beneath does as it lifts off
    }

    /// <summary>Ends the jobs of anyone working on, boarding, loading or refuelling it (fault-read W10, Framework 0.167.0): it is leaving the
    /// ground, and the guards would only refuse them on arrival.</summary>
    static void EndJobsOn(VehiclePawn v)
    {
        Map map = v.Map;
        if (map == null) return;
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
        {
            if (pawn == v || pawn.jobs?.curJob is not { } job) continue;
            if (job.targetA.Thing == v || job.targetB.Thing == v || job.targetC.Thing == v) pawn.jobs.EndCurrentJob(Verse.AI.JobCondition.InterruptForced);
        }
    }

    /// <summary>Starts a roll along the strip ahead, straight along its heading of four, to leave the ground at the end (Framework 0.151.0).</summary>
    void BeginRoll(in TakeoffPlan plan)
    {
        VehiclePawn v = Vehicle;
        int cells = plan.Cells;
        // Framework 0.316.0: an aeroplane's roll by its weight (TakeoffRule), its cells and weight the evidence.
        if (!Props.canHover && Seen.Wants("aircraft.aeroplane-roll", v))
        {
            Seen.Note("aircraft.aeroplane-roll", v, values: new List<KeyValuePair<string, double>>
            {
                new("cells", cells), new("kg", MassKgNow()), new("maxTakeoffKg", Props.maxTakeoffKilograms),
            });
        }
        NoteLeft(v);
        v.vehiclePather.StopDead();
        Vector3 centre = v.TrueCenter();
        x = rollFromX = centre.x;
        z = rollFromZ = centre.z;
        heading = v.Rotation.AsAngle;
        rollCells = Mathf.Max(1, cells);
        rollWay = plan.Way;
        rollAfterburner = plan.Afterburner;
        climb = 0f;
        speed = 0f;
        ClearTarget();
        state = FlightState.TakeoffRoll;
        FlightRegistry.Add(this);
        StartTicking();
        EndJobsOn(v);
        SayRotorsSpinningUp(v);
        Seen.Note("aircraft.flight-roll", v, variant: "takeoff");
        LandingSurface.OnTakeOff(v, rolling: true);
    }

    /// <summary>Why it may not set off for another place from where it is now, or null: on the ground, why it may not take off; in the air,
    /// a steady flight and its crew and fuel (Vehicle Framework judged it as standing on the ground).</summary>
    public string? DepartRefusal()
    {
        if (!Airborne) return TakeOffRefusal();
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (LinesOutRefusal() is { } lines) return lines;
        if (!FlightStates.MayDepartFromAir(state)) return "PhobosFlight_RefuseNotFlying".Translate(who).Resolve();
        if (!v.HasEnoughOperators) return "PhobosFlight_RefuseCrew".Translate(who).Resolve();
        if (v.CompFueledTravel is { } fuel && fuel.Fuel <= 0f) return "PhobosFlight_RefuseNoFuel".Translate(who).Resolve();
        return null;
    }

    /// <summary>
    /// Sets off for another place (Framework 0.149.0; the design's slice 3): lifts off if it is on the ground, flies to the map's edge on the
    /// side of the first place on the journey, and there hands over to Vehicle Framework's world flight with the journey and arrival the
    /// destination picker chose. Vehicle Framework's launch event fires now, as it does at its own lift-off.
    /// </summary>
    public void Depart(List<FlightNode> nodes, IArrivalAction arrivalAction)
    {
        VehiclePawn v = Vehicle;
        if (DepartRefusal() is { } refused)
        {
            Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (nodes.NullOrEmpty())
        {
            return;
        }
        homeBound = false;
        EndMission();
        // Framework 0.876.0 (AR12): a journey ends an attack run.
        EndRun(RunEnd.Order);
        if (OnLaidDrop) EndDrop("PhobosAirdrop_MsgPassCalledOff");
        // Fault-read W4 (Framework 0.167.0): sent to land on a spot on the map it is on, it flies there.
        if (FlightArrival.SameMapSpot(v, nodes, arrivalAction, out IntVec3 spot, out Rot4 spotRot))
        {
            if (!Airborne) Leave(UsualPlan, launchEventFollows: false);
            if (LandRefusal(spot, spotRot) is { } why)
            {
                Messages.Message(why, v, MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
            Land(spot, spotRot);
            return;
        }
        if (!Airborne) Leave(UsualPlan, launchEventFollows: true);
        departNodes = nodes;
        departAction = arrivalAction;
        NoLanding();
        PlanetTile first = nodes[0].Tile;
        PlanetTile here = v.Map.Tile;
        double bearing = first.Valid && first != here ? Find.WorldGrid.GetHeadingFromTo(here, first) : heading;
        (float ex, float ez) = EdgeBounds();
        (double tx, double tz) = FlightPathRule.EdgePoint(x, z, bearing, ex, v.Map.Size.x - ex, ez, v.Map.Size.z - ez);
        (targetX, targetZ) = ((float)tx, (float)tz);
        LeaveOrbit();
        EndFlightSound();    // Framework 0.174.0: Vehicle Framework's launch sound takes over for the journey
        v.EventRegistry[VehicleEventDefOf.AerialVehicleLaunch].ExecuteEvents();
        if (v.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosFlight_MsgDeparting".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.SilentInput, historical: false);
        }
    }

    /// <summary>A new order on the map ends a departure under way, and says so.</summary>
    void CancelDeparture()
    {
        // Framework 0.891.0: and a way home, for the same reason.
        homeBound = false;
        stopThere = false;
        // Framework 0.876.0 (AR12): any other order ends an attack run.
        if (run != null) EndRun(RunEnd.Order);
        // Framework 0.879.0: and a drop pass laid on the placer, which steers her until it is over.
        if (OnLaidDrop) EndDrop("PhobosAirdrop_MsgPassCalledOff");
        if (!Departing) return;
        departNodes = null;
        departAction = null;
        EndLaunchSound(Vehicle);
        Messages.Message("PhobosFlight_MsgDepartureCancelled".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle, MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>
    /// Ends the sounds the aircraft's Def starts on Vehicle Framework's launch event (Framework 0.173.1; the audit of 19 Nov 2026). <see cref="Depart"/>
    /// fires that event as a journey starts, and the Def stops them only when it leaves the map (the Cherokee's and Mosquito's rotor sound), so
    /// a journey cancelled by a new order, or ended by coming down, left the sound playing after landing, where stopping the engines could not
    /// stop it: the likeliest cause of the owner's "impossible to shut off the engines" (19 Nov 2026). Only those sounds are ended; the launch
    /// event's other listeners are not told it left.
    /// </summary>
    static void EndLaunchSound(VehiclePawn v)
    {
        List<VehicleSustainerEventEntry<VehicleEventDef>>? entries = v.VehicleDef.soundSustainersOnEvent;
        if (entries == null || v.sustainers == null) return;
        for (int i = 0; i < entries.Count; i++)
        {
            VehicleSustainerEventEntry<VehicleEventDef> entry = entries[i];
            if (entry.start != VehicleEventDefOf.AerialVehicleLaunch || entry.value == null) continue;
            v.sustainers.EndAll(entry.value);
            if (Seen.On) Seen.Note("aircraft.launch-sound-ended", v, entry.value.defName);
        }
    }

    /// <summary>At the map's edge: off the map and into Vehicle Framework's world flight, as its own lift-off hands over.</summary>
    void HandOver()
    {
        VehiclePawn v = Vehicle;
        Map map = v.Map;
        List<FlightNode> nodes = departNodes!;
        IArrivalAction action = departAction!;
        departNodes = null;
        departAction = null;
        // Framework 0.288.0: a drop cut short by the edge ends here; what did not go stays aboard for home.
        EndDrop(null);
        EndRun(RunEnd.Quiet);
        circleAims.Clear();
        homeBound = false;
        ResetToGround();
        StopTicking();
        Seen.Note("aircraft.flight-departed", v);
        // Fault-read H2 (Framework 0.163.0): patients on its litters stay aboard; the litter would set them down as it despawns.
        v.GetComp<CompPhobosLitter>()?.HoldThroughDespawn();
        v.DeSpawn(DestroyMode.Vanish);
        map.GetDetachedMapComponent<VehiclePositionManager>().ReleaseClaimed(v);
        AerialVehicleInFlight flight = AerialVehicleInFlight.Create(v, map.Tile);
        flight.OrderFlyToTiles(nodes, action);
        v.EventRegistry[VehicleEventDefOf.AerialVehicleLeftMap].ExecuteEvents();
        if (v.Faction == Faction.OfPlayer)
        {
            Messages.Message("VF_AerialVehicleLeft".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.PositiveEvent);
        }
    }

    /// <summary>
    /// Enters a map already flying, at a point on its edge, heading inward (Framework 0.149.0): an arrival from another place. The vehicle has
    /// just been spawned there by FlightArrival; this puts it in the air at full height and speed.
    /// </summary>
    public void EnterFlying(float px, float pz, float inward)
    {
        VehiclePawn v = Vehicle;
        (x, z) = Clamped(px, pz);
        heading = (float)FlightPathRule.Normalise(inward);
        climb = 1f;
        speed = Props.speedCellsPerSecond;
        ClearTarget();
        NoLanding();
        departNodes = null;
        departAction = null;
        state = FlightState.Hover;
        inTransit = true;
        rotorRate = RotorFull;    // Framework 0.174.0: it arrives flying, its rotors at full
        if (v.CompVehicleLauncher is { } launcher)
        {
            launcher.inFlight = false;
            launcher.launchProtocol?.Release();
        }
        v.vehiclePather.StopDead();
        FlightRegistry.Add(this);
        StartTicking();
        SyncPosition();
    }

    /// <summary>
    /// It has come over the map with no engine (Framework 0.979.0, AM1), just put in the air by FlightArrival: at the height it still has of the one it
    /// flies at here, already coming down.
    /// </summary>
    internal void ComeInGliding(double metresOverGround, string why)
    {
        climb = (float)GlideRule.ComingIn(metresOverGround, 0, Props.flightHeightMetres);
        BeginFall(why);
    }

    /// <summary>Why it may not be sent to this point now, or null. An invalid cell skips the point (the button asks so).</summary>
    public string? FlyToRefusal(IntVec3 cell)
    {
        if (LinesOutRefusal() is { } lines) return lines;
        NamedArgument who = Vehicle.LabelShort.Named("VEHICLE");
        if (!Airborne || !FlightStates.MayFlyTo(state)) return "PhobosFlight_RefuseNotFlying".Translate(who).Resolve();
        if (cell.IsValid && !cell.InBounds(Vehicle.Map)) return "PhobosFlight_RefuseOffMap".Translate(who).Resolve();
        return null;
    }

    /// <summary>Flies to the middle of a cell and holds there (as near as the map's edge allows). One that cannot stop there flies onto a
    /// circle round it instead (Framework 0.967.0, PF4): one smooth path, never over the spot first.</summary>
    public void FlyTo(IntVec3 cell)
    {
        if (FlyToRefusal(cell) is { } refused)
        {
            Messages.Message(refused, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        CancelDeparture();
        Vector3 c = cell.ToVector3Shifted();
        // As circling and the two passes do (Framework 0.802.1): a rolling landing ordered earlier is given up with its spot, or an engine
        // switched off in the air later would not look for a clear spot nearby.
        NoLanding();
        // Just come in over the edge it has not been judged yet: whether it can hover is asked now.
        if (!judged) NeedsRollingLanding();
        if (state != FlightState.Settling && KeepsFlying)
        {
            ClearTarget();
            BeginOrbit(c.x, c.z);
            FleckMaker.Static(cell, Vehicle.Map, FleckDefOf.FeedbackGoto);
            return;
        }
        (targetX, targetZ) = Clamped(c.x, c.z);
        if (state == FlightState.Settling) state = FlightState.LiftingOff;
        else LeaveOrbit();
        FleckMaker.Static(cell, Vehicle.Map, FleckDefOf.FeedbackGoto);
    }

    /// <summary>Whether it is flying somewhere, or circling, so that it could be told to hold.</summary>
    public bool CanHold => state is FlightState.Moving or FlightState.Orbit;

    /// <summary>Why it may not hold now, or null: not moving, or circling already and unable to hover. One circling until its turn to land may: it then
    /// gives that landing up.</summary>
    public string? HoldRefusal()
    {
        if (LinesOutRefusal() is { } lines) return lines;
        NamedArgument who = Vehicle.LabelShort.Named("VEHICLE");
        if (!CanHold) return "PhobosFlight_RefuseNotMoving".Translate(who).Resolve();
        if (state == FlightState.Orbit && hold != FlightHold.Hover && !landWaits) return "PhobosFlight_RefuseCirclingNoHover".Translate(who).Resolve();
        return null;
    }

    /// <summary>Stops where it is and hovers; one that cannot hover circles here instead (Framework 0.153.0), and says so.</summary>
    public void Hold()
    {
        VehiclePawn v = Vehicle;
        if (HoldRefusal() is { } refused)
        {
            Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        CancelDeparture();
        // Framework 0.986.0: a landing it was on its way to is given up, as for every other order. Before, a helicopter told to hold on its way to
        // land came down where it had stopped, and was then put on the spot it had first been sent to.
        NoLanding();
        if (hold != FlightHold.Hover)
        {
            // The design's holding: where a hovering aircraft would hold, one that cannot hover circles, starting on its present course.
            ClearTarget();
            float r = OrbitRadiusNow();
            (double cx, double cz) = OrbitRule.CentreFrom(x, z, heading, r, OrbitClockwise);
            BeginOrbit((float)cx, (float)cz);
            Seen.Note("aircraft.flight-orbit", v, variant: "holding");
            Messages.Message("PhobosFlight_MsgCirclingInstead".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.SilentInput, historical: false);
            return;
        }
        LeaveOrbit();
        stopThere = true;
        // Brake to rest where it can stop: the point its present speed carries it to.
        double stop = speed * speed / (2 * Props.accelerationCellsPerSecond);
        double rad = heading * Math.PI / 180;
        (targetX, targetZ) = Clamped((float)(x + Math.Sin(rad) * stop), (float)(z + Math.Cos(rad) * stop));
    }

    /// <summary>Why it may not land anywhere now, or null: its lines, its state and a load on the hook, before any spot is chosen (the button
    /// asks this; the order asks it through <see cref="LandRefusal(IntVec3, Rot4)"/>).</summary>
    public string? LandRefusal()
    {
        if (LinesOutRefusal() is { } lines) return lines;
        NamedArgument who = Vehicle.LabelShort.Named("VEHICLE");
        if (!Airborne || !FlightStates.MayLand(state)) return "PhobosFlight_RefuseNotFlying".Translate(who).Resolve();
        // Framework 0.161.0: a load hanging below would be landed on; it is set down first.
        if (Vehicle.GetComp<CompPhobosSling>() is { Carried: { } load }) return "PhobosFlight_RefuseLandWithLoad".Translate(who, load.LabelShort.Named("LOAD")).Resolve();
        return null;
    }

    /// <summary>Why it may not land on this cell facing this way, or null.</summary>
    public string? LandRefusal(IntVec3 cell, Rot4 rot)
    {
        if (LandRefusal() is { } refused) return refused;
        NamedArgument who = Vehicle.LabelShort.Named("VEHICLE");
        if (NeedsRollingLanding())
        {
            // Framework 0.151.0: it cannot hover, so it lands on a strip of its full roll ahead of the spot, facing as asked.
            if (!CanRoll) return "PhobosFlight_RefuseCannotHoverNoStrip".Translate(who).Resolve();
            // PF13: an aircraft landing on it, or just down, will be off it: this one waits its turn.
            return FlightRules.StripRefusal(Vehicle, cell, rot, Props.LandingRollCells, Props.needsBuiltFloor, out _, waits: true) is { } strip
                ? "PhobosFlight_RefuseLand".Translate(who, strip.Named("WHY")).Resolve() : null;
        }
        return FlightRules.SpotRefusal(Vehicle, cell, rot, forced: false) is { } why
            ? "PhobosFlight_RefuseLand".Translate(who, why.Named("WHY")).Resolve() : null;
    }

    /// <summary>Whether a landing ordered now would be one along a strip (judged afresh): it cannot hover, and it can roll. The button asks,
    /// to lay the strip with its way in.</summary>
    public bool WouldLandRolling() => NeedsRollingLanding() && CanRoll;

    /// <summary>Whether a landing now must roll: its engines cannot hold it in a hover (judged afresh).</summary>
    bool NeedsRollingLanding()
    {
        margin = FlightRules.Margin(Vehicle);
        hold = FlightRules.Hold(Vehicle, margin, ForwardShare);
        return hold == FlightHold.ForwardOnly;
    }

    /// <summary>Flies over the spot, turns to face as asked, and comes straight down.</summary>
    public void Land(IntVec3 cell, Rot4 rot)
    {
        if (LandRefusal(cell, rot) is { } refused)
        {
            Messages.Message(refused, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        CancelDeparture();
        EndMission();
        landCell = cell;
        landRot = rot;
        landRolling = NeedsRollingLanding();
        ForgetTurn();
        landAsked = Find.TickManager.TicksGame;
        goRounds = blockedRounds = 0;
        wingFinalFrom = float.NaN;
        Vector3 c = Ext_Vehicles.TrueCenter(cell, new Rot8(rot), Vehicle.VehicleDef.Size, 0f);
        (targetX, targetZ) = (c.x, c.z);
        LeaveOrbit();
        // JT14: what its exhaust will do to the floor there is said as the order is given, while another spot can still be picked.
        if (!landRolling && Vehicle.Faction == Faction.OfPlayer && HotExhaust.WarningAt(Vehicle, Vehicle.Map, cell, rot) is { } scorch)
            Messages.Message(scorch, new TargetInfo(cell, Vehicle.Map), MessageTypeDefOf.CautionInput, historical: false);
    }

    // ---- Circling (Framework 0.153.0; the design's slice 5) ----

    /// <summary>Why it may not be told to circle this point now, or null. An invalid cell skips the point (the button asks so).</summary>
    public string? CircleRefusal(IntVec3 cell)
    {
        if (LinesOutRefusal() is { } lines) return lines;
        NamedArgument who = Vehicle.LabelShort.Named("VEHICLE");
        if (!Airborne || !FlightStates.Steady(state)) return "PhobosFlight_RefuseNotFlying".Translate(who).Resolve();
        if (cell.IsValid && !cell.InBounds(Vehicle.Map)) return "PhobosFlight_RefuseOffMap".Translate(who).Resolve();
        return null;
    }

    /// <summary>Flies round a point, at the player's chosen size and way round, until told otherwise; the circle is kept inside the map.</summary>
    public void Circle(IntVec3 cell)
    {
        if (CircleRefusal(cell) is { } refused)
        {
            Messages.Message(refused, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        CancelDeparture();
        NoLanding();
        ClearTarget();
        Vector3 c = cell.ToVector3Shifted();
        BeginOrbit(c.x, c.z);
        Seen.Note("aircraft.flight-orbit", Vehicle, variant: "ordered");
        FleckMaker.Static(cell, Vehicle.Map, FleckDefOf.FeedbackGoto);
    }

    /// <summary>The player's circle size, an index into <see cref="OrbitRule.SizeShares"/>.</summary>
    public int OrbitSize => Mathf.Clamp(orbitSize, 0, OrbitRule.SizeShares.Length - 1);

    /// <summary>
    /// Whether it circles clockwise, seen from above: toward a fitted side gun's side (Framework 0.329.0, <see cref="SideGuns"/>), else the
    /// player's choice.
    /// </summary>
    public bool OrbitClockwise => SideGuns.CirclesClockwise(Vehicle) ?? orbitClockwise;

    // Whether its side gun's automatic aim has been switched on for it once (SideGuns.AimOnce); from then on it is the player's.
    bool sideGunAimed;

    /// <summary>Whether a fitted side gun sets which way it circles, so the player's choice does not.</summary>
    public bool SideGunSetsWay => SideGuns.CirclesClockwise(Vehicle) != null;

    /// <summary>A circle size's radius for this aircraft, cells, before fitting it to the map.</summary>
    public float RadiusOfSize(int size) => Props.RadiusOfSize(size);

    /// <summary>Sets the size of its circles; a circle under way widens or tightens at once.</summary>
    public void SetOrbitSize(int size)
    {
        orbitSize = Mathf.Clamp(size, 0, OrbitRule.SizeShares.Length - 1);
        if (state == FlightState.Orbit) BeginOrbit(orbitX, orbitZ);
    }

    /// <summary>Turns its circles the other way round; a circle under way changes at once.</summary>
    public void ReverseOrbit()
    {
        orbitClockwise = !orbitClockwise;
    }

    /// <summary>The radius it circles at now: the player's size, made smaller where the map is too small for it.</summary>
    float OrbitRadiusNow()
    {
        (float ex, float ez) = EdgeBounds();
        IntVec3 size = Vehicle.Map.Size;
        float fitted = (float)OrbitRule.FitRadius(RadiusOfSize(OrbitSize), ex, size.x - ex, ez, size.z - ez);
        // Framework 0.967.0: on its wings, never tighter than it can fly, though the circle then passes over the map's edge (PF10).
        return KeepsFlying ? Mathf.Max(fitted, (float)WingFiguresNow.LeastCircle) : fitted;
    }

    /// <summary>Starts circling a centre (moved inward as little as it must be so the circle stays on the map).</summary>
    void BeginOrbit(float cx, float cz)
    {
        (float ex, float ez) = EdgeBounds();
        IntVec3 size = Vehicle.Map.Size;
        orbitRadius = OrbitRadiusNow();
        (double fx, double fz) = OrbitRule.FitCentre(cx, cz, orbitRadius, ex, size.x - ex, ez, size.z - ez);
        (orbitX, orbitZ) = ((float)fx, (float)fz);
        state = FlightState.Orbit;
        if (!sideGunAimed) sideGunAimed = SideGuns.AimOnce(Vehicle);
    }

    /// <summary>Stops circling, flying on to whatever target it now has.</summary>
    void LeaveOrbit()
    {
        orbitX = orbitZ = float.NaN;
        if (state is FlightState.Hover or FlightState.Orbit) state = FlightState.Moving;
    }

    /// <summary>One tick round the circle: steering at its tangent (OrbitRule), within its turn rate, at its circling speed.</summary>
    void OrbitStep(float dt)
    {
        if (float.IsNaN(orbitX))
        {
            state = FlightState.Moving;
            return;
        }
        // Framework 0.967.0 (PF1 to PF6): one that cannot stop flies its circle as an aeroplane does.
        if (KeepsFlying)
        {
            WingOrbitStep(dt);
            return;
        }
        WingsOff();
        if (climb < 1f) climb = Mathf.Min(1f, climb + dt / Props.climbSeconds);
        double wanted = OrbitRule.Heading(x, z, orbitX, orbitZ, orbitRadius, OrbitClockwise, heading);
        heading = (float)FlightPathRule.TurnToward(heading, wanted, TurnRate * dt);
        speed = (float)FlightPathRule.NextSpeed(speed, 1e6, Props.OrbitSpeed * LoadSpeedShare, Props.accelerationCellsPerSecond, dt);
        MoveAlongHeading(speed * dt);
    }

    // ---- Each tick in the air ----

    public override void CompTick()
    {
        base.CompTick();
        VehiclePawn v = Vehicle;
        int now = Find.TickManager.TicksGame;
        if (!v.Spawned || !Airborne)
        {
            // Framework 0.157.0: a raiders' aircraft keeps thinking on the ground while its raiders step out.
            if (v.Spawned && raider != null)
            {
                RotorStep();
                if ((now + v.thingIDNumber) % RaiderThinkTicks == 0) RaiderThink();
                return;
            }
            // Framework 0.173.0: on the ground, the rotors turn while the engines run and run down after. Framework 0.891.0: a turn on the
            // spot or a taxi of ours under way.
            if (v.Spawned && (RotorsWantTicks || GroundBusy))
            {
                RotorStep();
                if (GroundBusy) GroundStep(now);
                return;
            }
            StopTicking();
            FlightRegistry.Remove(this);
            return;
        }
        float dt = 1f / TicksPerSecond;
        RotorStep();
        SwingStep(dt);
        LookStep(dt);
        // Framework 0.1021.0 (HM417): higher over a tall thing.
        TallStep(dt, now);
        CameraStep(now);
        ViewStep(now);
        // Framework 0.174.0: the sound of its flight, except while Vehicle Framework's own launch sound plays for a journey.
        if (!flightSoundOn && !Departing) StartFlightSound();
        if (v.vehiclePather.Moving) v.vehiclePather.StopDead();
        if ((now + v.thingIDNumber) % IdleResetTicks == 0) v.ResetIdleTicks();
        if (state != FlightState.ComingDown && Engines(v)) Judge(v, now);
        // Framework 0.876.0: an attack run is flown in forward flight only; anything that took her out of it ended it.
        if (run is { waiting: false } && state != FlightState.Moving) EndRun(RunEnd.Quiet);
        if (OnLaidDrop && state != FlightState.Moving) EndDrop("PhobosAirdrop_MsgPassCalledOff");
        switch (state)
        {
            case FlightState.TakeoffRoll:
                // Framework 0.174.0 (the owner's decision 2): it rolls only once its rotors are up to speed.
                if (RotorsSpinningUp) break;
                RollStep(dt, now);
                break;
            case FlightState.RollingLanding:
                RollingLandingStep(dt, now);
                break;
            case FlightState.Orbit:
                OrbitStep(dt);
                // Framework 0.986.0 (PF13): circling until its turn on a busy strip.
                if (landWaits) WaitLook(now);
                break;
            case FlightState.LineWork:
                LineStep(dt, now);
                break;
            case FlightState.LiftingOff:
                // Framework 0.174.0 (the owner's decision 2): it leaves the ground only once its rotors are up to speed.
                if (RotorsSpinningUp) break;
                climb = Mathf.Min(1f, climb + ClimbStep(dt));
                if (climb >= 1f) state = HasTarget ? FlightState.Moving : FlightState.Hover;
                break;
            case FlightState.Hover:
                // Fault-read W8: lifted into a hover low (a roll's end), it climbs on to its height.
                if (climb < 1f) climb = Mathf.Min(1f, climb + dt / Props.climbSeconds);
                if (HasTarget) state = FlightState.Moving;
                break;
            case FlightState.Moving:
                // Framework 0.876.0 (AR13): on an attack run she is steered along its path, not at a point.
                if (run is { waiting: false })
                {
                    RunStep(dt);
                    break;
                }
                // Framework 0.879.0: as on a drop pass laid on the placer.
                if (drop is { way: not null } laid)
                {
                    PassStep(laid, dt);
                    break;
                }
                // After a roll it climbs as it flies on; on the way in to a strip its height is the approach's (Framework 0.968.0, PF7).
                if (climb < 1f && !OnApproach) climb = Mathf.Min(1f, climb + ClimbStep(dt));
                Step(dt);
                break;
            case FlightState.Settling:
                climb = Mathf.Max(0f, climb - dt / SettleSeconds);
                if (climb <= 0f)
                {
                    NoteLandedBeside("settled");
                    TouchDown();
                }
                break;
            case FlightState.ComingDown:
                // Framework 0.923.0 (AR37): steered down along its glide, sliding, or falling with nobody to steer it.
                if (down != DownHow.None)
                {
                    DownStep(dt);
                    break;
                }
                if (speed > 0f && HasTarget) Step(dt);
                climb = Mathf.Max(0f, climb - dt / Props.fallSeconds);
                if (climb <= 0f) ForcedLanding();
                break;
        }
        if (v.Spawned) HoverPathCost(v);
        // Framework 0.288.0: a parachute drop under way.
        if (drop != null && v.Spawned && Airborne) DropStep(dt);
        // Framework 0.876.0: once a second with a run ordered, her fuel, and her turn on a run several fly.
        if (run != null && v.Spawned && Airborne && (now + v.thingIDNumber) % AttackRunFigures.LookEveryTicks == 0) RunLook();
        // Framework 0.1013.0 (GS37): what is to be let go from wherever she flies.
        if (circleAims.Count > 0 && v.Spawned && Airborne && (now + v.thingIDNumber) % LookTicks == 0) CircleStep(now);
        // Framework 0.1014.0 (GS38): a station somebody aboard loads again in flight.
        if (v.Spawned && Airborne && (now + v.thingIDNumber) % JudgeEveryTicks == ReloadLookOffset) Stores?.ReloadLook(now);
        // Framework 0.891.0: a way home that came to nothing is tried again; and, on a rare tick, whether her guns have run dry.
        if (homeBound && v.Spawned && Airborne && (now + v.thingIDNumber) % JudgeEveryTicks == 0) HomeLook();
        // JT13: fuel let go, its weight with it.
        if (dumping && v.Spawned && Airborne && (now + v.thingIDNumber) % DumpEveryTicks == 0) DumpStep();
        if (v.Spawned && Airborne && (now + v.thingIDNumber) % DryLookTicks == DryLookOffset) DryLook();
        // Framework 0.892.0 (AO1): on a mission, its circle begun and its fuel for home.
        if (onMission && v.Spawned && Airborne && (now + v.thingIDNumber) % JudgeEveryTicks == 30) MissionLook();
        // One coming down has nothing left to decide (Framework 0.923.0: a glide outlasts the fall it was).
        if (raider != null && v.Spawned && Airborne && state != FlightState.ComingDown && (now + v.thingIDNumber) % RaiderThinkTicks == 0) RaiderThink();
        // Framework 0.923.0 (AR45): once a second, whether anything aims at it.
        if (v.Spawned && Airborne && (now + v.thingIDNumber) % JudgeEveryTicks == AimLookOffset) AimLook();
        // Framework 0.161.0: a load to lift or set down from a hover.
        if (v.Spawned && Airborne && (now + v.thingIDNumber) % RaiderThinkTicks == 15) v.GetComp<CompPhobosSling>()?.FlightThink(this);
    }

    /// <summary>Its look for anything aiming at it falls between its other looks of each second.</summary>
    const int AimLookOffset = 45;
    /// <summary>And its look at what is loaded again in flight.</summary>
    const int ReloadLookOffset = 52;

    bool HasTarget => !float.IsNaN(targetX);

    void ClearTarget()
    {
        targetX = targetZ = float.NaN;
    }

    /// <summary>Keeps the engines running, or starts the fall when they cannot run. False when it is now coming down.</summary>
    bool Engines(VehiclePawn v)
    {
        if (v.CompFueledTravel is { } fuel && fuel.Fuel <= 0f)
        {
            if (state == FlightState.TakeoffRoll) AbortRoll("PhobosFlight_WhyNoFuel".Translate().Resolve());
            else BeginFall("PhobosFlight_WhyNoFuel".Translate().Resolve());
            return false;
        }
        if (!v.HasEnoughOperators)
        {
            // Fault-read F5 and W1 (Framework 0.163.0): nobody left aboard who can fly it.
            string why = "PhobosFlight_WhyCrewLost".Translate().Resolve();
            if (state == FlightState.TakeoffRoll) AbortRoll(why);
            else if (state != FlightState.RollingLanding) BeginFall(why);
            return state == FlightState.RollingLanding;
        }
        if (!v.Drafted)
        {
            // Framework 0.174.0 (the owner's decision 1): on the take-off roll, switching the engines off stops the take-off where it is.
            if (state == FlightState.TakeoffRoll && v.Faction == Faction.OfPlayer)
            {
                AbortRoll("PhobosFlight_WhyEnginesSwitchedOff".Translate().Resolve());
                return false;
            }
            // Stopping the engines in the air cannot be refused through Vehicle Framework: they are started again at once. If the game
            // refuses that too, it comes down (fault-read F5: before, the refusal repeated every tick).
            v.ignition.Drafted = true;
            // Framework 0.173.0: said in the verbose log each time, with what our flight believes, so an aircraft that looks landed but is
            // still flying by our state (its engines then cannot be stopped) can be told from a report.
            if (VehicleSystemsMod.Logger.DebugEnabled)
                VehicleSystemsMod.Logger.Debug(v.LabelShort + " (" + v.ThingID + ") engines stopped in the air and started again: state " + state + ", climb "
                    + climb.ToString("0.00") + ", at " + v.Position);
            if (!v.Drafted)
            {
                string why = "PhobosFlight_WhyEngines".Translate().Resolve();
                if (state == FlightState.TakeoffRoll) AbortRoll(why);
                else if (state != FlightState.RollingLanding) BeginFall(why);
                return state == FlightState.RollingLanding;
            }
            // Framework 0.174.0 (the owner's decision 1): switched off in the air, it lands on the nearest clear spot and shuts down there,
            // as VTOL Vehicle does. Only where it can find one; otherwise its engines are kept, and it says why.
            if (v.Faction == Faction.OfPlayer && !redraftTold)
            {
                redraftTold = true;
                if (!LandToShutDown(v))
                    Messages.Message("PhobosFlight_MsgEnginesKept".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.RejectInput, historical: false);
            }
        }
        else redraftTold = false;
        return true;
    }

    /// <summary>Judges what the engines leave it able to do, once a second: the engine model's hover margin read three ways.</summary>
    void Judge(VehiclePawn v, int now)
    {
        if (judged && (now + v.thingIDNumber) % JudgeEveryTicks != 0) return;
        judged = true;
        margin = FlightRules.Margin(v);
        hold = FlightRules.Hold(v, margin, ForwardShare);
        if (state == FlightState.TakeoffRoll)
        {
            // On the roll: it stops if the engines can no longer roll it off the ground (an engine lost, the air hotter).
            // Framework 0.918.0: the way it is rolling is judged; a roll saved before then named none, and is judged as it was.
            bool can = rollWay == TakeoffWay.StraightUp ? RollNeed().Verdict != RollVerdict.Refused : PlanOf(rollWay).Answer.Can;
            if (!can) AbortRoll("PhobosFlight_WhyEngines".Translate().Resolve());
            return;
        }
        // Coming down onto a strip already: it rolls in whatever the margin.
        if (state == FlightState.RollingLanding) return;
        // Framework 0.923.0 (AR36): its flight controls no longer answer, or its airframe has failed.
        if (UnfitWhy() is { } unfit)
        {
            BeginFall(unfit);
            return;
        }
        if (hold == FlightHold.Falling)
        {
            // Framework 0.316.0: an aeroplane with every engine out comes down.
            if (!Props.canHover) Seen.Note("aircraft.aeroplane-engines-out", v);
            BeginFall("PhobosFlight_WhyEngines".Translate().Resolve());
            return;
        }
        if (hold == FlightHold.ForwardOnly && state == FlightState.Hover && WingBorne && climb >= 1f && margin >= ForwardShare)
        {
            // Framework 0.918.0 (JT3): at its flight height with a little too much weight for the air, it lowers its nose and flies on its wings.
            state = FlightState.Moving;
            stopThere = false;
            Seen.Note("aircraft.wing-borne", v, variant: "hover-left");
            return;
        }
        if (hold == FlightHold.ForwardOnly && WingBorne && state is FlightState.Moving or FlightState.Orbit && margin < ForwardShare
            && Seen.Wants("aircraft.wing-borne", v, "flies-on"))
        {
            Seen.Note("aircraft.wing-borne", v, "too heavy to hover, flying on its wings", "flies-on", new[] { new KeyValuePair<string, double>("margin", margin) });
        }
        if (hold == FlightHold.ForwardOnly && state is FlightState.Hover or FlightState.LiftingOff or FlightState.Settling or FlightState.LineWork)
        {
            // It cannot hold a hover: it comes down where it is (the engine lost in a hover). Moving, it keeps flying (below).
            BeginFall("PhobosFlight_WhyCannotHover".Translate().Resolve());
        }
        if (margin < 1f && hold == FlightHold.Hover && VehicleSystemsMod.Settings.hoverLimit == VehicleSystemsSettings.HoverLimit.AllowWithDamage
            && (state is FlightState.Hover or FlightState.LiftingOff or FlightState.Settling or FlightState.LineWork) && CompPhobosVehicleSystems.Of(v) is { } comp)
        {
            // Allowed at a cost (fault-read F11, Framework 0.163.0): each second hovering past the limit strains the engines by a sixtieth of an
            // over-limit lift-off (authored: a minute's over-limit hover as one lift-off), never in forward flight, which asks less.
            HoverLimits.Strain(comp, HoverStrainShare);
        }
    }

    /// <summary>Whether it flies on rather than stop where it is going: it cannot hover; or it flies on its wings (JT3) and was neither told to
    /// stop nor to come straight down there.</summary>
    bool KeepsFlying => hold == FlightHold.ForwardOnly || (WingBorne && !stopThere && !(landCell.IsValid && !landRolling));

    /// <summary>One tick of flight toward the target: turn, speed up or brake, move, and arrive.</summary>
    void Step(float dt)
    {
        // Framework 0.967.0 (PF1 to PF6): one that cannot stop flies where its nose points, along a way to its target.
        if (state == FlightState.Moving && KeepsFlying)
        {
            WingStep(dt);
            return;
        }
        WingsOff();
        if (!HasTarget)
        {
            speed = 0f;
            if (state == FlightState.Moving) state = FlightState.Hover;
            return;
        }
        // Framework 0.876.0 (AR9): beyond the map's edge after an attack run she flies back in, and is not put on the edge at once.
        bool inside = InsideBounds(x, z);
        float dx = targetX - x, dz = targetZ - z;
        float distance = Mathf.Sqrt(dx * dx + dz * dz);
        double wanted = FlightPathRule.HeadingTo(dx, dz, heading);
        heading = (float)FlightPathRule.TurnToward(heading, wanted, TurnRate * dt);
        double share = FlightPathRule.TurnSpeedShare(FlightPathRule.Turn(heading, wanted));
        // Leaving over the edge it flies its leg through at speed. (One that cannot hover flies on its wings, above.)
        bool mustKeepMoving = Departing || raider is { stage: RaiderStage.Leaving };
        speed = (float)FlightPathRule.NextSpeed(speed, mustKeepMoving ? 1e6 : distance, Props.speedCellsPerSecond * share * LoadSpeedShare, Props.accelerationCellsPerSecond, dt);
        float move = speed * dt;
        if (move >= distance)
        {
            x = targetX;
            z = targetZ;
            Arrive();
            // Fault-read F6 (Framework 0.163.0): the hand-over took it off the map; there is no map to hold it inside.
            if (!Vehicle.Spawned) return;
        }
        else
        {
            x += dx / distance * move;
            z += dz / distance * move;
        }
        if (inside) (x, z) = Clamped(x, z);
        SyncPosition();
    }

    /// <summary>Over the target: hold there, or begin the landing; one that cannot hover comes down on the move.</summary>
    void Arrive()
    {
        inTransit = false;
        if (state == FlightState.ComingDown) return;
        // Leaving for another place: at the edge it hands over, whether or not it could hover (Framework 0.149.0).
        if (Departing)
        {
            HandOver();
            return;
        }
        // Framework 0.151.0: one that cannot hover lands rolling on a clear strip ahead of its spot; chosen while it could hover, the strip
        // is looked at now.
        if (landCell.IsValid && (landRolling || hold == FlightHold.ForwardOnly) && CanRoll)
        {
            // Framework 0.986.0 (PF13): another aircraft on it, or coming down on it: it waits, and spends no go-round on it.
            if (KeepsFlying && OthersGoFirst(0))
            {
                WaitForStrip();
                return;
            }
            // Fault-read W7 (Framework 0.167.0): the whole strip is looked at as it arrives, a rolling landing chosen earlier too.
            if (FlightRules.StripRefusal(Vehicle, landCell, landRot, Props.LandingRollCells, Props.needsBuiltFloor, out _) is not { } blocked)
            {
                BeginRollingLanding();
                return;
            }
            // Framework 0.968.0 (PF8): on its wings it goes round and tries again, and gives the landing up only after several.
            if (KeepsFlying)
            {
                if (!GoRound(blocked)) GiveLandingUp(blocked);
                return;
            }
            landRolling = false;
        }
        if (KeepsFlying)
        {
            // Framework 0.153.0: over a point it cannot hover at, it circles over it (the design's holding). Sent to land there and no strip
            // clear ahead of the spot, it circles too, and says why, rather than come down where it is.
            VehiclePawn v = Vehicle;
            // Framework 0.967.0: a raiders' aeroplane over the edge it leaves by is gone, as its next look would have it; before, it came back
            // to that point from a circle, which on wings is a whole turn more.
            if (!landCell.IsValid && raider is { stage: RaiderStage.Inbound or RaiderStage.Leaving } plan && Mathf.Abs(x - plan.exitX) + Mathf.Abs(z - plan.exitZ) < 3f)
            {
                Vanish();
                return;
            }
            if (landCell.IsValid && v.Faction == Faction.OfPlayer)
            {
                Messages.Message("PhobosFlight_MsgCannotLandCircling".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.CautionInput);
            }
            NoLanding();
            ClearTarget();
            // Framework 0.967.0 (PF4): the circle begins beside its course, so it is on it at once; before, it was round the point it had
            // just reached, which it then had to fly out of.
            (double cx, double cz) = OrbitRule.CentreFrom(x, z, heading, OrbitRadiusNow(), OrbitClockwise);
            BeginOrbit((float)cx, (float)cz);
            Seen.Note("aircraft.flight-orbit", v, variant: "holding");
            return;
        }
        speed = 0f;
        ClearTarget();
        // Told to hold, it is where it stopped: read back, whether a landing was left to go on with from there.
        if (stopThere && Seen.WantsResult("aircraft.holds-where-told", !landCell.IsValid, Vehicle))
            Seen.Result("aircraft.holds-where-told", !landCell.IsValid, Vehicle);
        if (landCell.IsValid)
        {
            heading = landRot.AsAngle;
            state = FlightState.Settling;
            SyncPosition();
            VehicleWorkSounds.Play(Vehicle, "Landing");    // Framework 0.169.0: the aircraft's own landing sound, if its Def names one
            return;
        }
        state = FlightState.Hover;
    }

    /// <summary>
    /// One tick of the take-off roll: speeding up along its heading to leave the ground at the strip's end (an even acceleration that reaches
    /// its lift-off speed there), looking at the strip ahead every half second. Then it climbs as it flies on.
    /// </summary>
    void RollStep(float dt, int now)
    {
        float liftOff = LiftOffSpeed;
        float acceleration = liftOff * liftOff / (2f * rollCells);
        speed = Mathf.Min(liftOff, speed + acceleration * dt);
        float before = Rolled();
        MoveAlongHeading(speed * dt);
        float rolled = Rolled();
        // Fault-read F4: held at the map's edge it can roll no further, so it lifts off there.
        if (rolled < rollCells && speed > 0.1f && rolled - before < 1e-5f) rolled = rollCells;
        if ((now + Vehicle.thingIDNumber) % 30 == 0)
        {
            int left = Mathf.CeilToInt(rollCells - rolled);
            if (left > 0 && FlightRules.StripRefusal(Vehicle, Vehicle.Position, Vehicle.Rotation, left, Props.needsBuiltFloor, out _) is { } blocked)
            {
                AbortRoll(blocked);
                return;
            }
        }
        if (rolled < rollCells) return;
        // Off the ground: on to wherever it was going, climbing.
        rollFromX = rollFromZ = float.NaN;
        rollAfterburner = false;
        climb = 0.01f;
        Seen.Note("aircraft.flight-roll", Vehicle, variant: "lifted-off");
        if (hold == FlightHold.Hover && !WingBorne)
        {
            state = HasTarget ? FlightState.Moving : FlightState.Hover;
            return;
        }
        // Framework 0.967.0 (PF6): on its wings it climbs straight ahead first, then turns for where it was going; with no journey it circles
        // on from its course, climbing, until it is told where to go (Framework 0.153.0).
        WingsOff();
        straightOut = true;
        state = FlightState.Moving;
    }

    /// <summary>The roll is stopped (the strip blocked, the engines failing): it brakes to a stop where it is, the journey off, and says why.</summary>
    void AbortRoll(string why)
    {
        VehiclePawn v = Vehicle;
        departNodes = null;
        departAction = null;
        rollFromX = rollFromZ = float.NaN;
        PutDown(v.Position, v.Rotation);
        Seen.Note("aircraft.flight-roll", v, variant: "stopped");
        if (v.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosFlight_MsgRollAborted".Translate(v.LabelShort.Named("VEHICLE"), why.Named("WHY")).Resolve(), v, MessageTypeDefOf.RejectInput);
        }
    }

    /// <summary>
    /// At the start of its strip: it rolls to a stop at its end. Off an approach on its wings (Framework 0.968.0, PF7) it is down and in line
    /// already, and what is left of either is eased out on the roll; one that flew over the spot as a helicopter does turns to face along it.
    /// </summary>
    void BeginRollingLanding()
    {
        VehiclePawn v = Vehicle;
        if (KeepsFlying)
        {
            // Read back as its wheels touch: how far aside of the strip's line it is, and how far off its direction.
            (_, double aside) = AttackRunRule.OnLine(new FlightPose(targetX, targetZ, landRot.AsAngle), x, z);
            double off = FlightPathRule.Turn(heading, landRot.AsAngle);
            bool inLine = Math.Abs(aside) <= WingFlightRule.GoRoundAsideCells && Math.Abs(off) <= WingFlightRule.GoRoundDegrees;
            if (Seen.WantsResult("aircraft.wing-touch-down", inLine, v))
            {
                Seen.Result("aircraft.wing-touch-down", inLine, v, values: new List<KeyValuePair<string, double>>
                {
                    new("aside", aside), new("degrees", off), new("climb", climb), new("rounds", goRounds),
                });
            }
        }
        else heading = landRot.AsAngle;
        NoteAloneOnStrip();
        goRounds = blockedRounds = 0;
        rollFromX = x;
        rollFromZ = z;
        rollCells = Props.LandingRollCells;
        IntVec3 end = landCell + landRot.FacingCell * rollCells;
        Vector3 c = Ext_Vehicles.TrueCenter(end, new Rot8(landRot), v.VehicleDef.Size, 0f);
        (targetX, targetZ) = (c.x, c.z);
        speed = Mathf.Max(speed, Props.speedCellsPerSecond * Props.liftOffSpeedShare);
        NoteLandedBeside("rolled");
        state = FlightState.RollingLanding;
        SyncPosition();
        VehicleWorkSounds.Play(v, "Landing");    // Framework 0.169.0
    }

    /// <summary>
    /// One tick of a rolling landing (Framework 0.968.0, PF9): braking lightly over the first half of the strip and then as hard as stops it at
    /// its end (<see cref="WingFlightRule.Rollout"/>), its nose eased onto the strip's line, the strip ahead looked at every half second.
    /// Blocked, it stops hard where it is. Whatever height it still has (a short approach; a save made in a landing before this version, which
    /// came down over the strip's first two-fifths) comes off at its quickest.
    /// </summary>
    void RollingLandingStep(float dt, int now)
    {
        VehiclePawn v = Vehicle;
        // The strip's end, pointing along it: how far short of it, and how far aside of its line.
        var end = new FlightPose(targetX, targetZ, landRot.AsAngle);
        (double past, double aside) = AttackRunRule.OnLine(end, x, z);
        float left = Mathf.Max(0f, (float)-past);
        WingFlight next = WingFlightRule.Rollout(new WingFlight(x, z, heading, 0, speed), WingFlightRule.RolloutHeading(end.Heading, aside), left, rollCells, dt);
        (heading, speed) = ((float)next.Heading, (float)next.Speed);
        float move = Mathf.Min(left, speed * dt);
        float wasX = x, wasZ = z;
        MoveAlongHeading(move);
        // Fault-read F4: held at the map's edge it can roll no further: it stops there.
        if (move > 0.01f && Mathf.Abs(x - wasX) + Mathf.Abs(z - wasZ) < 1e-5f)
        {
            RolledIn(v.Position, hard: false, null);
            return;
        }
        climb = (float)WingFlightRule.HeightToward(climb, 0, Props.climbSeconds, dt);
        if (climb <= 0f && (now + v.thingIDNumber) % 30 == 0)
        {
            int ahead = Mathf.CeilToInt(left);
            if (ahead > 0 && FlightRules.StripRefusal(v, v.Position, landRot, ahead, Props.needsBuiltFloor, out _) is { } blocked)
            {
                RolledIn(v.Position, hard: true, blocked);
                return;
            }
        }
        if (left - move <= 0.05f)
        {
            if (Seen.Wants("aircraft.wing-landing", v, "rolled-out"))
            {
                Seen.Note("aircraft.wing-landing", v, v.def.defName, "rolled-out", new List<KeyValuePair<string, double>>
                {
                    new("rolled", Rolled()), new("aside", aside), new("degrees", FlightPathRule.Turn(heading, end.Heading)),
                });
            }
            RolledIn(landCell + landRot.FacingCell * rollCells, hard: false, null);
        }
    }

    /// <summary>A rolling landing is over: on the ground at this cell, the undercarriage worn as a rolling landing wears it, or harder where it
    /// stopped short.</summary>
    void RolledIn(IntVec3 cell, bool hard, string? why)
    {
        VehiclePawn v = Vehicle;
        float m = float.IsNaN(margin) ? 0f : margin;
        landRolling = false;
        rollFromX = rollFromZ = float.NaN;
        PutDown(cell, landRot);
        stoppedAt = Find.TickManager.TicksGame;
        LandingSurface.OnTouchDown(v, rolling: true);    // Framework 0.158.0, judged where it came to rest
        if (!VehicleSystemsMod.Settings.showOnly)
        {
            CompPhobosVehicleSystems.Of(v)?.WearLanding(hard ? (float)FlightPathRule.ForcedLandingShare(m) : LandingCheck.RunOnWearShare);
        }
        Seen.Note("aircraft.flight-landed", v, variant: hard ? "rolled-short" : "rolled");
        EnginesOffAfterLanding(v);
        if (v.Faction != Faction.OfPlayer) return;
        string text = hard
            ? "PhobosFlight_MsgRolledShort".Translate(v.LabelShort.Named("VEHICLE"), (why ?? "").Named("WHY")).Resolve()
            : "PhobosFlight_MsgRolledIn".Translate(v.LabelShort.Named("VEHICLE")).Resolve();
        Messages.Message(text, v, hard ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.SilentInput);
    }

    float Rolled() => float.IsNaN(rollFromX) ? 0f : Mathf.Sqrt((x - rollFromX) * (x - rollFromX) + (z - rollFromZ) * (z - rollFromZ));

    void MoveAlongHeading(float distance)
    {
        double rad = heading * Math.PI / 180;
        float nx = x + (float)Math.Sin(rad) * distance, nz = z + (float)Math.Cos(rad) * distance;
        // Framework 0.876.0 (AR9): beyond the edge after an attack run she circles back in; inside, she is held inside as ever.
        (x, z) = InsideBounds(x, z) ? Clamped(nx, nz) : (nx, nz);
        SyncPosition();
    }

    /// <summary>The descent onto the spot is over: it lands if the spot is still clear, or climbs back and says why.</summary>
    void TouchDown()
    {
        VehiclePawn v = Vehicle;
        if (FlightRules.SpotRefusal(v, landCell, landRot, forced: false, knowsGround: IsRaider) is { } blocked)
        {
            if (v.Faction == Faction.OfPlayer)
                Messages.Message("PhobosFlight_MsgSpotBlocked".Translate(v.LabelShort.Named("VEHICLE"), blocked.Named("WHY")).Resolve(), v, MessageTypeDefOf.RejectInput);
            NoLanding();
            state = FlightState.LiftingOff;
            Seen.Note("aircraft.flight-landed", v, variant: "climbed-back");
            return;
        }
        PutDown(landCell, landRot);
        stoppedAt = Find.TickManager.TicksGame;
        LandingSurface.OnTouchDown(v, rolling: false);    // Framework 0.158.0
        Seen.Note("aircraft.flight-landed", v, variant: "landed");
        EnginesOffAfterLanding(v);
    }

    /// <summary>The crew cut the engines in the air (Framework 0.185.0, EM29): the fall that follows is judged as one with no power at all.</summary>
    bool enginesCut;

    /// <summary>Why the engines cannot be cut now, or null: only in the air, and not while it is already coming down or rolling.</summary>
    public string? CutEnginesRefusal() =>
        !Airborne || !FlightStates.MayCutEngines(state)
            ? "PhobosFlight_RefuseNotFlying".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve() : null;

    /// <summary>
    /// Cuts the engines in the air (Framework 0.185.0; docs/development/vehicle-emergent-play.md, EM29: the owner chose "warn, then allow" on
    /// 20 Nov 2026). Switching them off the ordinary way still lands it first (the owner's decision of Framework 0.174.0); this is the order
    /// the player gives knowingly, from its own button, whose text says what follows: it falls where it is, everyone aboard is hurt as in a
    /// fall with no power, a load on the hook drops, and over bad ground it is wrecked.
    /// </summary>
    public void CutEngines()
    {
        if (CutEnginesRefusal() != null) return;
        enginesCut = true;
        Seen.Note("aircraft.engines-cut", Vehicle);
        BeginFall("PhobosFlight_WhyEnginesCut".Translate().Resolve());
    }

    /// <summary>It cannot stay up: it comes down where it is, carrying on a little way if it was moving.</summary>
    void BeginFall(string why)
    {
        if (state == FlightState.ComingDown) return;
        VehiclePawn v = Vehicle;
        EndRun(RunEnd.Quiet);
        circleAims.Clear();
        homeBound = false;
        EndMission();
        if (!HasTarget && speed > 0f)
        {
            // Framework 0.153.0: circling, it has no point ahead; it glides on along its course while it comes down.
            double stop = speed * speed / (2 * Props.accelerationCellsPerSecond);
            double rad = heading * Math.PI / 180;
            (targetX, targetZ) = Clamped((float)(x + Math.Sin(rad) * stop), (float)(z + Math.Cos(rad) * stop));
        }
        orbitX = orbitZ = float.NaN;
        // Fault-read W6: coming down ends a journey under way; it is not kept for after the landing.
        if (departNodes != null) EndLaunchSound(v);
        departNodes = null;
        departAction = null;
        // Framework 0.161.0: a load hanging below falls from where it hangs (with release and drops on).
        v.GetComp<CompPhobosSling>()?.OnFlightFalling(HeightMetresNow);
        // Framework 0.155.0: whoever is on a rope or the hoist falls from where they were (the owner's real consequences).
        if (state == FlightState.LineWork) DropLines();
        state = FlightState.ComingDown;
        NoLanding();
        // Framework 0.923.0 (AR37): it is steered down as far as anything of it still answers. Engines cut by order keep the fall that order names.
        if (Emergencies && !enginesCut)
        {
            StartDown(why);
            return;
        }
        if (v.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosFlight_MsgComingDown".Translate(v.LabelShort.Named("VEHICLE"), why.Named("WHY")).Resolve(), v, MessageTypeDefOf.ThreatSmall);
        }
    }

    /// <summary>
    /// The end of a fall: over open ground it lands hard, the undercarriage and airframe worn by how far short of a hover it was and everyone
    /// aboard jolted; over a building, impassable ground, another vehicle or deep water it is wrecked through Vehicle Framework's own
    /// destruction (owner, 18 Nov 2026: real consequences).
    /// </summary>
    void ForcedLanding()
    {
        VehiclePawn v = Vehicle;
        // Framework 0.876.0: one that began to fall beyond the map's edge comes down at the edge (a simplification: there is no ground
        // of ours out there).
        (x, z) = Clamped(x, z);
        Rot4 rot = FlightRules.Rot4For(heading);
        IntVec3 cell = FlightRules.CellFor(v, x, z, new Rot8(rot));
        // Framework 0.185.0 (EM29): with its engines cut there is no power left to soften the fall.
        float m = enginesCut ? 0f : float.IsNaN(margin) ? 0f : margin;
        enginesCut = false;
        HurtAboard(v, (float)FlightPathRule.ForcedLandingHarm(m));
        string? wreck = FlightRules.SpotRefusal(v, cell, rot, forced: true);
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (wreck != null)
        {
            Wreck(cell, wreck);
            return;
        }
        if (IsRaider)
        {
            HurtParts(v, (float)ForcedLandingRule.FallPartShare);
            RaiderRests(cell, rot, ForcedLandingRule.FallPartShare);
            return;
        }
        PutDown(cell, rot);
        // Fault-read F8 (Framework 0.163.0): trees and bushes beneath are crushed.
        CrushPlants(v);
        LandingSurface.OnTouchDown(v, rolling: false);    // Framework 0.158.0; a wreck is judged by nothing
        CompPhobosVehicleSystems? comp = CompPhobosVehicleSystems.Of(v);
        if (comp != null && !VehicleSystemsMod.Settings.showOnly)
        {
            float share = (float)FlightPathRule.ForcedLandingShare(m);
            comp.WearLanding(share);
            comp.WearLanding(share);
        }
        Seen.Note("aircraft.flight-forced", v, variant: "hard-landing");
        if (v.Faction == Faction.OfPlayer) Messages.Message("PhobosFlight_MsgHardLanding".Translate(who).Resolve(), v, MessageTypeDefOf.NegativeEvent);
        // Framework 0.185.0 (EM23, EM13): the logbook, and a tale for everyone who walks away from it.
        VehicleStory.HardLanding(v);
        EnginesOffAfterLanding(v);
    }

    /// <summary>It is lost where it came down: said, its cargo set down beside it, and destroyed through Vehicle Framework. For a raiders' aircraft that
    /// came to rest first, <paramref name="hull"/> says why it is a hull now (AR47).</summary>
    void Wreck(IntVec3 cell, string? wreck, RaiderDownWhy hull = RaiderDownWhy.Smashed)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        bool wasRaider = IsRaider;
        if (wasRaider)
        {
            LostToHome();
            raider = null;
            Seen.Note("aircraft.raider", v, variant: "shot-down");
            string text = ("PhobosFlight_MsgRaiderDown" + (hull == RaiderDownWhy.Smashed ? "" : hull.ToString())).Translate(who, (v.Faction?.Name ?? "").Named("FACTION")).Resolve();
            if (hull != RaiderDownWhy.Smashed && VehicleHulls.Leaves(v)) text += " " + "PhobosFlight_MsgRaiderDownHull".Translate().Resolve();
            Messages.Message(text, new TargetInfo(cell, v.Map),
                v.Faction != null && v.Faction.HostileTo(Faction.OfPlayer) ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NegativeEvent);
        }
        else
        {
            Seen.Note("aircraft.flight-forced", v, wreck, "wrecked");
            if (v.Faction == Faction.OfPlayer) Messages.Message("PhobosFlight_MsgWrecked".Translate(who, wreck!.Named("WHY")).Resolve(), new TargetInfo(cell, v.Map), MessageTypeDefOf.NegativeEvent);
        }
        state = FlightState.Ground;
        FlightRegistry.Remove(this);
        StopTicking();
        UnloadBeforeWreck(v, cell);
        // Fault-read W9 (Framework 0.167.0): through Vehicle Framework's own destruction, its wreck left as the design says.
        // Framework 0.947.0 (AR47): a raiders' aircraft smashed to pieces leaves nothing; one that came to rest leaves its hull, where hulls stay.
        using (wasRaider && hull == RaiderDownWhy.Smashed ? VehicleHulls.Suppress() : null) v.Kill(null, DestroyMode.KillFinalize, spawnWreckage: !wasRaider);
    }

    /// <summary>
    /// Sets the cargo down on standable ground beside a wreck before Vehicle Framework destroys the aircraft (Framework 0.173.0; the owner's log
    /// of 19 Nov 2026). Its destruction drops the cargo where the aircraft stands, which for a wreck is over a building or impassable ground: a
    /// chunk set down there was gone at once, the game's own drop then threw, and the aircraft's tick failed. Here the game's own placement
    /// finds the cells, from a standable one nearby, and nothing is done to a thing after it is placed. People aboard are left to Vehicle
    /// Framework, as before.
    /// </summary>
    static void UnloadBeforeWreck(VehiclePawn v, IntVec3 cell)
    {
        Map? map = v.Map;
        ThingOwner? cargo = v.inventory?.innerContainer;
        if (map == null || cargo == null || cargo.Count == 0) return;
        // Never under the aircraft: its wreck takes those cells.
        CellRect footprint = v.OccupiedRect();
        Predicate<IntVec3> clear = c => !footprint.Contains(c);
        IntVec3 root = CellFinder.StandableCellNear(cell, map, CargoDropRadius, clear);
        if (!root.IsValid) return;
        int before = cargo.Count;
        cargo.TryDropAll(root, map, ThingPlaceMode.Near, nearPlaceValidator: clear);
        if (Seen.Wants("aircraft.wreck-cargo-dropped", v)) Seen.Note("aircraft.wreck-cargo-dropped", v, (before - cargo.Count) + " of " + before + " stacks");
    }

    /// <summary>How far from a wreck its cargo may be set down, cells (authored: a few aircraft lengths).</summary>
    const float CargoDropRadius = 12f;

    static void CrushPlants(VehiclePawn v)
    {
        Map map = v.Map;
        if (map == null) return;
        foreach (IntVec3 c in v.OccupiedRect())
        {
            if (!c.InBounds(map)) continue;
            foreach (Thing thing in c.GetThingList(map).ToList())
            {
                if (thing is Plant plant && !plant.Destroyed) plant.Destroy();
            }
        }
    }

    internal static void HurtAboard(VehiclePawn v, float harm)
    {
        if (harm <= 0f || VehicleSystemsMod.Settings.showOnly) return;
        foreach (Pawn pawn in v.AllPawnsAboard.ToList())
        {
            if (pawn.Dead || pawn.health == null) continue;
            pawn.TakeDamage(new DamageInfo(DamageDefOf.Blunt, harm));
        }
    }

    /// <summary>
    /// The engines were switched off in the air (Framework 0.174.0; the owner's decision 1, after VTOL Vehicle): it lands on the nearest spot it
    /// may land on, within <see cref="ShutDownSearchCells"/> of where it is, and its landing then shuts the engines off. Says where it goes.
    /// False, and nothing ordered, where it may not land now (its lines out, a load on the hook, already coming down) or no spot is in reach.
    /// </summary>
    bool LandToShutDown(VehiclePawn v)
    {
        if (state is FlightState.Settling or FlightState.RollingLanding or FlightState.ComingDown || landCell.IsValid) return true;
        Rot4 rot = FlightRules.Rot4For(heading);
        IntVec3 under = FlightRules.CellFor(v, x, z, new Rot8(rot));
        IntVec3 spot = IntVec3.Invalid;
        if (LandRefusal(under, rot) == null) spot = under;
        else if (!landRolling && LinesOutRefusal() == null && v.GetComp<CompPhobosSling>() is not { Carried: not null } && !NeedsRollingLanding())
        {
            // The general refusals pass, so only the spot can be at fault: look outwards for the nearest clear one.
            foreach (IntVec3 c in GenRadial.RadialCellsAround(under, ShutDownSearchCells, useCenter: false))
            {
                if (!c.InBounds(v.Map) || FlightRules.SpotRefusal(v, c, rot, forced: false) != null) continue;
                spot = c;
                break;
            }
        }
        if (!spot.IsValid) return false;
        Land(spot, rot);
        if (!landCell.IsValid) return false;
        Messages.Message("PhobosFlight_MsgLandingToShutDown".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), new TargetInfo(spot, v.Map),
            MessageTypeDefOf.TaskCompletion, historical: false);
        Seen.Note("aircraft.shutdown-lands", v);
        return true;
    }

    /// <summary>How far it looks for a spot to land on when its engines are switched off in the air, cells (authored).</summary>
    const float ShutDownSearchCells = 15f;

    /// <summary>
    /// A landing's last step, as Vehicle Framework's own landings end (Framework 0.173.0; the owner's report of 19 Nov 2026: the Cherokee
    /// never shut its engines off after landing): the brakes on and the engines off, so it stands parked, burns nothing and its rotors run
    /// down. Only the player's aircraft: a raiders' goes on thinking with its engines running. Start the engines again to take off.
    /// </summary>
    void EnginesOffAfterLanding(VehiclePawn v)
    {
        if (raider != null || v.Faction != Faction.OfPlayer || !v.Spawned) return;
        if (v.vehiclePather.Moving) v.vehiclePather.StopDead();
        // Framework 0.891.0: come home and down short of its stand, it taxis there first and shuts down on it.
        if (HomeAndDown(v)) return;
        if (!v.Drafted) return;
        v.ignition.Drafted = false;
        if (v.Drafted)
        {
            // Something refused or turned them on again at once; said in the verbose log, so a repeat names it.
            if (VehicleSystemsMod.Logger.DebugEnabled)
                VehicleSystemsMod.Logger.Debug(v.LabelShort + " (" + v.ThingID + ") landed but its engines stayed on: state " + state + ", pather moving "
                    + v.vehiclePather.Moving + ", lord " + (v.GetLord()?.LordJob?.GetType().Name ?? "none") + ", job " + (v.CurJobDef?.defName ?? "none"));
            return;
        }
        Seen.Note("aircraft.engines-off-after-landing", v);
    }

    /// <summary>On the ground at this cell and heading: back to Vehicle Framework's own driving and drawing.</summary>
    void PutDown(IntVec3 cell, Rot4 rot)
    {
        VehiclePawn v = Vehicle;
        ResetToGround();
        // Framework 0.918.0 (JT10): down, a dash is over; the next journey is priced without it.
        if (dashAsked) SetDash(false);
        CellRect was = v.OccupiedRect();
        v.FullRotation = new Rot8(rot);
        if (v.Position != cell) v.Position = cell;
        // Fault-read F7 (Framework 0.163.0): the ground it left and the ground it stands on now.
        RecalculatePathCost(v, was);
        RecalculatePathCost(v, v.OccupiedRect());
        Vector3 c = v.TrueCenter();
        x = c.x;
        z = c.z;
        heading = rot.AsAngle;
        v.vehiclePather.ResetToCurrentPosition();
        v.DrawTracker.tweener.ResetTweenedPosToRoot();
        // A raiders' aircraft goes on thinking on the ground (Framework 0.157.0); rotors still turning run down first (Framework 0.173.0).
        if (!WantsTicks) StopTicking();
        // Framework 0.161.0: down with a load still on the hook (its release off when it came down): set down beside it.
        v.GetComp<CompPhobosSling>()?.OnFlightLanded();
    }

    // ---- Where it is ----

    /// <summary>A point brought inside the map, less half the aircraft's longest side and a cell, so no footprint cell is ever off it.</summary>
    (float X, float Z) Clamped(float px, float pz)
    {
        IntVec3 size = Vehicle.Map.Size;
        (float ex, float ez) = EdgeBounds();
        (double cx, double cz) = FlightPathRule.Clamp(px, pz, ex, size.x - ex, ez, size.z - ez);
        return ((float)cx, (float)cz);
    }

    /// <summary>How far in from each side its true centre is held: half its longest side and a cell, the same both ways so it can turn.</summary>
    (float X, float Z) EdgeBounds()
    {
        IntVec2 footprint = Vehicle.VehicleDef.Size;
        float edge = Mathf.Max(footprint.x, footprint.z) / 2f + 1f;
        return (edge, edge);
    }

    /// <summary>
    /// Puts the vehicle on the cell beneath its true centre, facing the nearest of its headings, when either changes: Vehicle Framework then
    /// claims the footprint again. The picture's turn between headings is the transform's extra rotation.
    /// </summary>
    void SyncPosition()
    {
        VehiclePawn v = Vehicle;
        CellRect was = v.OccupiedRect();
        Rot8 rot = FlightRules.RotFor(FlightPathRule.NearestOfEight(heading));
        if (v.FullRotation != rot) v.FullRotation = rot;
        // Framework 0.876.0 (AR9): beyond the edge on an attack run her body stays on the map, at the nearest place it may stand.
        (float cx, float cz) = Clamped(x, z);
        IntVec3 cell = FlightRules.CellFor(v, cx, cz, v.FullRotation);
        if (cell != v.Position && cell.InBounds(v.Map))
        {
            v.Position = cell;
            v.vehiclePather.ResetToCurrentPosition();
        }
        // Fault-read F7: the cells it has left are worked out again, as Vehicle Framework's own mover does; those it has entered only once it
        // settles into a hover (the design: a passing aircraft slows nobody).
        CellRect now = v.OccupiedRect();
        if (now != was)
        {
            foreach (IntVec3 c in was)
            {
                if (!now.Contains(c) && c.InBounds(v.Map)) v.Map.pathing.RecalculatePerceivedPathCostAt(c);
            }
            hoverCosted = false;
        }
        ApplyTurn();
    }

    /// <summary>Works out the path cost of every cell of a rect again.</summary>
    static void RecalculatePathCost(VehiclePawn v, CellRect rect)
    {
        Map map = v.Map;
        if (map == null) return;
        foreach (IntVec3 c in rect)
        {
            if (c.InBounds(map)) map.pathing.RecalculatePerceivedPathCostAt(c);
        }
    }

    /// <summary>Settled into a hover (or at its lines), the cells beneath it slow people crossing, as any vehicle's do; worked out once.</summary>
    void HoverPathCost(VehiclePawn v)
    {
        bool hovering = state is FlightState.Hover or FlightState.LineWork;
        if (!hovering)
        {
            hoverCosted = false;
            return;
        }
        if (hoverCosted) return;
        hoverCosted = true;
        RecalculatePathCost(v, v.OccupiedRect());
    }

    /// <summary>The picture's angle away from the heading Vehicle Framework draws (read back, so four headings work as eight do).</summary>
    void ApplyTurn() => Vehicle.Transform.rotation = (float)FlightPathRule.Turn(Vehicle.FullRotation.AsAngle, heading);

    bool FootprintRoofed(IntVec3 cell, Rot4 rot)
    {
        Map map = Vehicle.Map;
        foreach (IntVec3 c in Vehicle.VehicleRect(cell, rot))
        {
            if (c.InBounds(map) && c.Roofed(map)) return true;
        }
        return false;
    }

    // ---- What it shows ----

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (!Vehicle.Spawned || Vehicle.Faction != Faction.OfPlayer || !Active) yield break;
        foreach (Gizmo gizmo in FlightGizmos.For(this)) yield return gizmo;
        foreach (Gizmo gizmo in CameraButtons.For(this)) yield return gizmo;
        if (PilotView.MissingButton(Vehicle) is { } missing) yield return missing.In(BarFamilyDefOf.PhobosBar_Radio, "view.allRound");
    }

    public override string CompInspectStringExtra()
    {
        if (!Airborne) return GroundInspect() ?? base.CompInspectStringExtra();
        string text = FlightText.Inspect(this);
        if (EmergencyInspect() is { } comingDown) text += "\n" + comingDown;
        if (RunInspect() is { } onRun) text += "\n" + onRun;
        if (CircleInspect() is { } toLetGo) text += "\n" + toLetGo;
        if ((HeavyInspect() ?? HomeInspect() ?? MissionInspect()) is { } errand) text += "\n" + errand;
        if (state == FlightState.Orbit && SideGuns.Inspect(Vehicle) is { } sideGun) text += "\n" + sideGun;
        if (CameraInspect() is { } camera) text += "\n" + camera;
        if (PilotView.Inspect(Vehicle) is { } view) text += "\n" + view;
        return text;
    }

    /// <summary>The state a design's own picture of its open lift system is shown by (<see cref="NodeLook.when"/>; Framework 0.1003.0): the doors over a
    /// lift fan, a nozzle turned down.</summary>
    public const string LiftOpenLook = "PhobosLiftOpen";
    // Whether that picture is shown now; not saved.
    bool liftShown;

    public bool ShowsLook(string when) => when == LiftOpenLook && LiftOpen;

    /// <summary>Whether her lift system holds her up, or helps to: in a hover, going straight up or down, and on a short take-off roll. Never on a glide.</summary>
    bool LiftOpen => (state is FlightState.LiftingOff or FlightState.Hover or FlightState.Settling or FlightState.LineWork
            || (state == FlightState.ComingDown && down == DownHow.None) || (state == FlightState.TakeoffRoll && rollWay != TakeoffWay.RunwayRoll))
        && Train is { LiftsByThrust: true };

    /// <summary>Draws its shadow on the ground beneath it while it is up.</summary>
    public override void PostDraw()
    {
        base.PostDraw();
        LookStates.Follow(Vehicle, ref liftShown, LiftOpen);
        if (Airborne)
        {
            FlightDrawing.Shadow(this);
            DrawLines();
            DrawCamera();
        }
        else if (Vehicle.Spawned && Active && Find.Selector.IsSelected(Vehicle)) FlightDrawing.Strip(this);
    }

    /// <summary>
    /// How far forward the nacelles of a tiltrotor should lean now, 0 upright to 1 fully forward, from its speed over the map (for D'thorga
    /// Vehicles' tiltrotor renderer; 0 on the ground and in a hover). Flying about a map, at most half way (45 degrees); on the way out to the
    /// edge or in from it, all the way, as the design says (Framework 0.162.0, fault-read T3: before, the cap kept it to 30 degrees drawn).
    /// </summary>
    public float ForwardTiltShare => state is FlightState.Moving or FlightState.Orbit
        ? Mathf.Clamp01(speed / Props.speedCellsPerSecond) * (InTransit ? 1f : 0.5f) : 0f;

    /// <summary>Whether it is on its way out over the map's edge, or in from it (derived, not saved: after a load it reads as flying about).</summary>
    bool InTransit => Departing || inTransit || raider is { stage: RaiderStage.Leaving };

    // Set as it comes in over the edge, cleared when it first reaches a point.
    bool inTransit;

    /// <summary><see cref="ForwardTiltShare"/> for any vehicle; 0 for one without our flight.</summary>
    public static float ForwardTiltShareOf(VehiclePawn vehicle) => FlightRegistry.Get(vehicle)?.ForwardTiltShare ?? 0f;
}
