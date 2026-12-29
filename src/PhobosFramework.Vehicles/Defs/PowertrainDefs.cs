using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A turbine rating as written in XML (see <see cref="TurbineRating"/>).</summary>
public class TurbineRatingXml
{
    public string name = "";
    /// <summary>What the player reads for the rating ("maximum continuous"); the name in plain words when empty.</summary>
    [MustTranslate] public string label = "";
    public float share = 1f;
    public float speedPercent = 100f;
    public float temperatureLimit = 775f;
    public float minutes;
    public float thrustKilonewtons;
    public bool wet;
    /// <summary>Allowed only with another engine out (Framework 0.250.0): a twin's one-engine-out contingency.</summary>
    public bool engineOutOnly;
    /// <summary>Allowed only flying forward and only while it is opened (Framework 0.918.0): an afterburner. A hover never counts it.</summary>
    public bool forwardOnly;
    /// <summary>Allowed only in a hover (Framework 0.918.0): a lift system's thrust. With one, the hover is judged by it alone.</summary>
    public bool liftOnly;
    /// <summary>How many times the fuel its share of the work would burn (Framework 0.918.0): 1, or about 2 for an afterburner.</summary>
    public float fuelFactor = 1f;
}

public class WaterInjectionXml
{
    public float tankKilograms = 227f;
    public float kilogramsPerSecond = 2.65f;
}

public class TurbineXml
{
    public float idleSpeedPercent = 60f;
    public float idleTemperatureAboveAmbient = 363f;
    public float deratePerDegree = 0.007f;
    public float startSpeedPercent = 15f;
    public List<TurbineRatingXml> ratings = new();
    public WaterInjectionXml? waterInjection;
    /// <summary>What the rotor drive accepts, as a share of all engines' combined maximum-continuous output (NaN: no limit). Its
    /// RotorDrive parts' condition scales it; demand above it is over-torque.</summary>
    public float transmissionLimit = float.NaN;
    /// <summary>Thrust-lifted craft: thrust on every thruster as a multiple of maximum gross weight (empty, full cargo, full fuel). Sets
    /// every rating's thrust (NaN: use thrustKilonewtons).</summary>
    public float liftToWeightAtMaxGross = float.NaN;
}

/// <summary>What a piston engine burns, for what it sounds like (a failed start, a knock) and, since Radio 0.564.0, for its ignition: petrol's sparks are radio noise
/// (<c>IgnitionNoise</c>), and a diesel has none.</summary>
public enum EngineFuel { Diesel, Petrol }

public class EngineXml
{
    public EngineKind kind = EngineKind.Piston;
    public EngineFuel fuel = EngineFuel.Diesel;
    public float idleRpm = 700f;
    public float launchRpm = 1100f;
    public float ratedRpm = 3000f;
    public float kilowattsPerTonne = 30f;
    /// <summary>A real engine's rated power in kW, used instead of kilowattsPerTonne (NaN: from the mass).</summary>
    public float ratedKilowatts = float.NaN;
    public SimpleCurve? torqueCurve;
    public float frictionConstant = 0.03f;
    public float frictionLinear = 0.04f;
    public float frictionQuadratic = 0.08f;
    public float indicatedEfficiency = 0.40f;
    public float coolantHeatShare = 0.28f;
    public float idleFuelShare;
    /// <summary>How many times faster than the crankshaft the alternator turns, through its pulley or gears (check C4, Framework 0.129.1).
    /// 2.5 suits a road engine (MOTOR magazine, 2000: "two to three times the speed of the engine"); a slow engine needs more, or its
    /// alternator idles below the speed it starts charging at.</summary>
    public float alternatorRatio = DefaultAlternatorRatio;
    public const float DefaultAlternatorRatio = 2.5f;
    /// <summary>
    /// How much electricity the engine itself needs to run, against a modern electronically controlled one (Framework 0.249.0; the owner's
    /// go-ahead of 23 Nov 2026): 1 for an engine run by a control unit, with electronic injectors and an electric fuel pump; about a quarter
    /// for an old mechanically injected diesel, which needs little more than its instruments and a stop solenoid (authored, approximate). The
    /// "engine electronics and instruments" load is multiplied by it.
    /// </summary>
    public float electronicsShare = 1f;
    /// <summary>
    /// A compression ("Jake") brake built into the engine, as a share of its rated power it holds back at rated speed on a descent (Framework
    /// 0.251.0): 1 for one, 0 for none, below 0 to follow the rule: every diesel of DescentRule.CompressionBrakeFromKw or more has one.
    /// </summary>
    public float compressionBrakeShare = -1f;
    /// <summary>Whether a piston engine is turbocharged or supercharged as built (Framework 0.132.0): it then holds its rated power in thin
    /// air up to <see cref="holdsPowerToMetres"/>. A naturally aspirated engine loses power from the sea up; fitting a turbocharger gives it
    /// the same hold. Turbines and electric motors do not read it.</summary>
    public bool turbocharged;
    /// <summary>The height a turbocharged engine holds its rated power to, in metres (NaN: the rules Def's turbochargerHoldsToMetres).</summary>
    public float holdsPowerToMetres = float.NaN;
    public TurbineXml? turbine;
}

public class TransmissionXml
{
    public TransmissionKind kind = TransmissionKind.Automatic;
    public List<float> gears = new();
    public float finalDrive = 4.1f;
    public float upshiftRpm = 2400f;
    public float downshiftRpm = 1300f;
    public float efficiency = 0.88f;
    /// <summary>Diesel-electric: the traction motors' most pull (starting tractive effort), kN; 0 for no cap.</summary>
    public float maxTractiveEffortKilonewtons;
    /// <summary>Diesel-electric: the pull the motors hold indefinitely (continuous tractive effort), kN; above it they heat.</summary>
    public float continuousTractiveEffortKilonewtons;
}

public class RunningXml
{
    public float wheelRadius = 0.38f;
    public float drivenShare = 0.5f;
    /// <summary>Running gear on its own surface (steel wheels on rails): rolling resistance and grip that ignore the terrain (NaN: read
    /// the terrain).</summary>
    public float fixedRollingResistance = float.NaN;
    public float fixedGrip = float.NaN;
    public float dragArea = 2.4f;
}

public class MassXml
{
    /// <summary>Kilograms of vehicle per unit of Vehicle Framework's Mass (authored: 12), unless an empty mass is given.</summary>
    public float kilogramsPerVehicleMass = 12f;
    /// <summary>The real empty mass in kilograms, for a vehicle with a source (the Harrier's).</summary>
    public float emptyKilograms = float.NaN;
    /// <summary>Fuel mass with a full tank, kilograms (authored where unknown).</summary>
    public float fuelKilogramsFull;
    /// <summary>The heaviest the aircraft is built to take off at, kilograms, with everything aboard and on its hook: its published maximum take-off
    /// weight, which its hover and its cruising height are judged against (Framework 0.995.0). NaN: worked out from what it can carry
    /// (<see cref="Phobos.Framework.Vehicles.Rules.TakeoffWeightRule"/>).</summary>
    public float maxTakeoffKilograms = float.NaN;
}

/// <summary>
/// The engine, transmission and running gear of one kind of vehicle (design: docs/development/vehicle-drivetrain-design.md), or the
/// engine of an aircraft (vehicle-turbine-design.md). Named in a loadout's <c>drivetrain</c>; nothing it produces is saved.
/// </summary>
public class PhobosVehicleDrivetrainDef : Def
{
    public EngineXml engine = new();
    public TransmissionXml transmission = new();
    public RunningXml running = new();
    public MassXml mass = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (transmission.kind == TransmissionKind.Automatic)
        {
            if (transmission.gears.Count == 0) yield return "an automatic transmission has no gears";
            for (int i = 1; i < transmission.gears.Count; i++)
            {
                if (transmission.gears[i] >= transmission.gears[i - 1]) yield return "gears must fall from first to top";
            }
            if (transmission.upshiftRpm <= transmission.downshiftRpm) yield return "the upshift rpm must be above the downshift rpm";
        }
        if (engine.kind == EngineKind.Piston && (engine.launchRpm < engine.idleRpm || engine.launchRpm > engine.ratedRpm))
        {
            yield return "the launch rpm must lie between idle and rated";
        }
        if (engine.torqueCurve != null && engine.torqueCurve.Points.Count > 0 && engine.torqueCurve.Points[engine.torqueCurve.Points.Count - 1].y != 0f)
        {
            yield return "the torque curve must end at zero";
        }
        if (mass.maxTakeoffKilograms <= mass.emptyKilograms + mass.fuelKilogramsFull) yield return "maxTakeoffKilograms is no more than the vehicle weighs empty with full tanks";
        if (engine.turbine != null)
        {
            if (engine.turbine.ratings.Count == 0) yield return "a turbine has no ratings";
            for (int i = 1; i < engine.turbine.ratings.Count; i++)
            {
                TurbineRatingXml rating = engine.turbine.ratings[i];
                if (rating.share < engine.turbine.ratings[i - 1].share) yield return "turbine ratings must rise";
                if (rating.minutes <= 0f) yield return "the rating " + rating.name + " above maximum continuous needs a time limit";
            }
            if (engine.turbine.ratings.Count > 0 && (engine.turbine.ratings[0].forwardOnly || engine.turbine.ratings[0].liftOnly))
                yield return "the first rating is what the engine gives for as long as it likes, so it may not be forwardOnly or liftOnly";
            foreach (TurbineRatingXml rating in engine.turbine.ratings)
            {
                if (rating.forwardOnly && rating.liftOnly) yield return "the rating " + rating.name + " may not be both forwardOnly and liftOnly";
                if (rating.liftOnly && rating.thrustKilonewtons <= 0f && float.IsNaN(engine.turbine.liftToWeightAtMaxGross))
                    yield return "the rating " + rating.name + " is liftOnly, so it needs thrustKilonewtons";
                if (rating.fuelFactor <= 0f) yield return "the rating " + rating.name + " needs a fuelFactor above 0";
            }
            if (engine.turbine.ratings.Any(r => r.wet) && engine.turbine.waterInjection == null) yield return "a wet rating needs water injection";
        }
    }
}

/// <summary>A drivetrain in a loadout, with overrides by name (kilowattsPerTonne, ratedKilowatts, drivenShare, wheelRadius, dragArea,
/// kilogramsPerVehicleMass, emptyKilograms, fuelKilogramsFull, maxTakeoffKilograms, idleFuelShare, efficiency; for a gas turbine
/// transmissionLimit and liftToWeightAtMaxGross; and for a helicopter the flight profile's hoverPowerAtMaxGross).</summary>
public class LoadoutDrivetrain
{
    public PhobosVehicleDrivetrainDef? def;
    public ParameterSet? set;
}

/// <summary>One flight phase and what it asks of the engines.</summary>
public class FlightPhaseSpec
{
    public string phase = "";
    /// <summary>What the inspect line calls it ("on station", "vertical landing").</summary>
    [MustTranslate] public string label = "";
    /// <summary>Demand as a share of maximum continuous output.</summary>
    public float demand;
    /// <summary>The demand is the hover check (weight against hover thrust) rather than a figure.</summary>
    public bool hover;
    /// <summary>The demand is the authored figure at the heaviest weight in sea-level air at 15 °C, and follows what a hover needs from there,
    /// with weight, heat and height (Framework 0.141.0): for phases flown on the rotors that are not a hover, such as on station or forward
    /// flight. The authored figure stays the one the on-map fuel rate stands for.</summary>
    public bool followsHover;
    /// <summary>The demand is the hover figure times the profile's forward-flight share (Framework 0.147.0, our own flight's forward phase):
    /// flying forward on the rotors, following weight, heat and height as the hover does.</summary>
    public bool forwardFlight;
    /// <summary>Whether the engines run in this phase (false for parked).</summary>
    public bool running = true;
    /// <summary>Whether the aircraft is moving in this phase (false for idling on the pad), for the systems' airflow and wear.</summary>
    public bool moving = true;
    /// <summary>The afterburner is open in this phase (Framework 0.918.0): the engine's forwardOnly rating may be used, and its fuel is burned.</summary>
    public bool afterburner;
}

/// <summary>
/// How an aircraft flies between tiles (Framework 0.141.0; docs/development/vehicle-flight-over-the-map.md, "A cruising height between
/// tiles"): the height its author's speed and range are for, the ceiling it is published with, and who aboard needs oxygen. Written on the
/// aircraft's loadout, where the figures are its own, or on its flight profile for every aircraft that shares it. With none, a leg is
/// flown as its author made it.
/// </summary>
public class CruiseSpec
{
    /// <summary>The height the aircraft is built to cruise at, metres: where its author's speed and fuel rate hold exactly.</summary>
    public float designMetres = float.NaN;
    /// <summary>Its published service ceiling, metres, taken as at its heaviest weight with every engine. Above 11,000 m reads as 11,000.</summary>
    public float ceilingMetres = float.NaN;
    /// <summary>What holds it up between tiles: Rotor, Jet or Propeller.</summary>
    public CruiseLift lift = CruiseLift.Rotor;
    /// <summary>The height above which anyone aboard without oxygen keeps it down, metres (NaN: the rule's 3,810 m, 12,500 ft).</summary>
    public float oxygenLineMetres = float.NaN;
    /// <summary>A pressurised cabin: nobody aboard needs oxygen at any height.</summary>
    public bool pressurised;
    /// <summary>
    /// The constant of its range sum, kilometres (Framework 0.928.0, slice f35-s3.1; <see cref="WorldRangeRule"/>): given, how far it reaches between
    /// tiles follows what it weighs and what hangs outside it. 0 (the default): its author's fuel for a tile, whatever it carries. Worked out from
    /// a published radius: the kilometres out and back, times 2, over the natural log of (weight as it leaves, over that weight less the fuel burnt).
    /// </summary>
    public float rangeConstantKm;
    /// <summary>
    /// How far it glides between places with every engine out, metres forward for each metre down, and how fast, metres a second (Framework 0.979.0; AM1 in
    /// docs/development/airmanship.md). Left out: its flight's own (<c>glideFigure</c> on CompProperties_PhobosFlight) where it flies on ours; else 14 at 62
    /// on wings, 4 at 30 on rotors (all authored).
    /// </summary>
    public float glideFigure = float.NaN;
    public float glideMetresPerSecond = float.NaN;
    /// <summary>
    /// How far above its cruising speed it can be pushed to keep its fuel from freezing, as a share (Framework 0.988.0; AM5 in docs/development/airmanship.md):
    /// 1.08 is 8% faster, 1 never. Left out: 1.08 for a jet, 1.04 for a propeller, 1 for rotors (all authored; <see cref="Phobos.Framework.Vehicles.Rules.ColdFuelRule.FastShare"/>).
    /// </summary>
    public float fastShare = float.NaN;

    /// <summary>
    /// The height below which an engine that stopped in the air can be relit, metres over the sea (Framework 0.989.0; AM7 in docs/development/airmanship.md). Left out:
    /// 6,000 for a jet, and any height for a propeller or rotors (authored; <see cref="Phobos.Framework.Vehicles.Rules.RelightRule.Metres"/>).
    /// </summary>
    public float relightMetres = float.NaN;

    public double RelightMetres => float.IsNaN(relightMetres) ? Phobos.Framework.Vehicles.Rules.RelightRule.Metres(lift) : relightMetres;

    public double FastShare => float.IsNaN(fastShare) ? Phobos.Framework.Vehicles.Rules.ColdFuelRule.FastShare(lift) : fastShare;

    public bool Given => !float.IsNaN(designMetres) && designMetres > 0 && !float.IsNaN(ceilingMetres) && ceilingMetres > 0;

    public double OxygenLine => float.IsNaN(oxygenLineMetres) ? CruiseRule.DefaultOxygenLineMetres : oxygenLineMetres;

    public IEnumerable<string> ConfigErrors(string owner)
    {
        if (!Given) yield return owner + "'s cruise needs designMetres and ceilingMetres, both positive";
        else if (designMetres > ceilingMetres) yield return owner + "'s cruise designMetres is above its ceilingMetres";
        if (rangeConstantKm < 0f) yield return owner + "'s cruise rangeConstantKm is below nothing";
        if (glideFigure <= 0f || glideMetresPerSecond <= 0f) yield return owner + "'s cruise glideFigure and glideMetresPerSecond must be above nothing";
        if (relightMetres <= 0f) yield return owner + "'s cruise relightMetres must be above nothing: it is how low an engine can be relit";
        if (fastShare < 1f) yield return owner + "'s cruise fastShare is below 1: it is how far above its cruising speed it can be pushed";
    }
}

/// <summary>
/// Maps a flight framework's phases to engine demand. Its reader names the members to look at by name, so no Phobos assembly
/// references another mod's (the Harrier's fork, rabiosus's VTOL Vehicle framework, or stock Vehicle Framework aircraft).
/// </summary>
public class PhobosVehicleFlightProfileDef : Def
{
    public PhaseReader? reader;
    public List<FlightPhaseSpec> phases = new();
    /// <summary>For helicopters: hover power at the heaviest weight in sea-level air at 15 °C, as a share of all engines' maximum
    /// continuous power (authored). A loadout's drivetrain <c>set</c> gives a helicopter its own (Framework 0.995.0).</summary>
    public float hoverPowerAtMaxGross = 0.9f;
    /// <summary>
    /// For aircraft that lift off through Vehicle Framework's own launch (its stock helicopters and pods): check the engines can lift
    /// the aircraft before it launches, under the player's hover-limit setting.
    /// </summary>
    public bool liftCheckAtLaunch;
    /// <summary>Bleed air for reaction control (puffer jets) while hovering, as an extra share of the engine's work (Framework 0.24.0;
    /// BleedRule). 0 for none: a helicopter steers with its rotors.</summary>
    public float reactionControlBleed;
    /// <summary>How much gusty air raises the reaction control bleed, as a share of it at full gusts (0.5: half as much again).</summary>
    public float gustBleedFactor = 0.5f;
    /// <summary>Bleed air for cabin heat and air conditioning while the cab heater or climate control runs, as an extra share of the
    /// engine's work. 0 for none.</summary>
    public float cabinBleed;
    /// <summary>The phase whose demand the author's world-flight fuel rate stands for (Framework 0.132.0): a cruise. With the engines in
    /// good order and nothing switched on, flying between tiles burns exactly the author's rate.</summary>
    public string worldFuelPhase = "WorldFlight";
    /// <summary>The phase whose demand the on-map fuel rate stands for: flying about on a map. Empty: the world-flight phase.</summary>
    public string? mapFuelPhase;
    /// <summary>
    /// Where the flight framework keeps the fuel it burns each tick while flying on a map, as a dotted path of members on the vehicle
    /// (FlightProps.fuelConsumptionPerTick), read by name as the phase reader's are. Empty: Vehicle Framework's own rate, for aircraft
    /// that fly only through its launcher. Named but not found, the aircraft's fuel on a map is left alone, never guessed.
    /// </summary>
    public string? mapFuelRateMember;
    /// <summary>How every aircraft on this profile flies between tiles, unless its loadout gives its own (Framework 0.141.0); null for none.</summary>
    public CruiseSpec? cruise;
    /// <summary>
    /// The least hover margin at which an aircraft on our own flight stays in the air moving forward (Framework 0.147.0;
    /// docs/development/vehicle-flight-over-the-map.md, "three thresholds"): a rotor moving forward needs less power than one hovering.
    /// Authored at 0.6: pilots feel the change as translational lift at about 16 to 24 knots (secondary), but no textbook figure was read.
    /// Also the share of the hover figure a forward phase asks.
    /// </summary>
    public float forwardFlightShare = 0.6f;
    /// <summary>
    /// The least hover margin at which an aircraft on our own flight leaves the ground rolling along a strip (Framework 0.151.0; the design's
    /// slice 4); NaN for one that cannot roll. Worked out from two published take-off weights (RollRule): the Osprey's 0.886.
    /// </summary>
    public float rollingShare = float.NaN;

    public FlightPhaseSpec? Phase(string? name) => name == null ? null : phases.FirstOrDefault(p => p.phase == name);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (reader == null) yield return "a flight profile needs a reader";
        else
        {
            foreach (string phase in reader.Phases().Distinct())
            {
                if (Phase(phase) == null) yield return "the reader can report the phase " + phase + ", which the profile does not list";
            }
        }
        foreach (FlightPhaseSpec spec in phases)
        {
            if (spec.afterburner && spec.hover) yield return "the phase " + spec.phase + " may not be both a hover and an afterburner's";
        }
        foreach (string burning in new[] { PhaseReader_OwnFlight.Afterburner, PhaseReader_OwnFlight.Dash })
        {
            if (Phase(burning) is { afterburner: false }) yield return "the phase " + burning + " needs afterburner set to true";
        }
        if (!mapFuelPhase.NullOrEmpty() && Phase(mapFuelPhase) == null) yield return "the on-map fuel phase " + mapFuelPhase + " is not one of the profile's";
        if (cruise != null) foreach (string error in cruise.ConfigErrors("the profile")) yield return error;
        if (forwardFlightShare <= 0f || forwardFlightShare > 1f) yield return "forwardFlightShare must be above 0 and at most 1";
        if (!float.IsNaN(rollingShare) && (rollingShare <= 0f || rollingShare >= 1f)) yield return "rollingShare must be above 0 and below 1";
    }
}

/// <summary>Reads which flight phase an aircraft is in. Subclass it for a framework the member reader cannot describe.</summary>
public abstract class PhaseReader
{
    public abstract string? Read(VehiclePawn vehicle);

    public virtual IEnumerable<string> Phases() => Enumerable.Empty<string>();

    /// <summary>
    /// Whether this vehicle can ever be read as in <paramref name="phase"/> (Framework 0.265.2): a profile is shared by many aircraft,
    /// and a phase may be read from a part only some have (the jump jet's vertical landing). A reader that cannot tell says it can.
    /// </summary>
    public virtual bool CanReport(VehiclePawn vehicle, string phase) => true;
}

/// <summary>
/// Reads the phase from our own flight (Framework 0.147.0; docs/development/vehicle-flight-over-the-map.md, "Flight phases for the engine
/// model"): no lookup by name, the comp's own state. Between tiles, Vehicle Framework's in-flight flag, as every profile reads it. On the
/// ground with the engines running, Idle; parked, no phase (engines off).
/// </summary>
public class PhaseReader_OwnFlight : PhaseReader
{
    public const string Idle = "Idle", Hover = "Hover", Forward = "Forward", WorldFlight = "WorldFlight", TakeoffRoll = "TakeoffRoll",
        RunwayLanding = "RunwayLanding";

    /// <summary>Two phases a profile may leave out (Framework 0.918.0; docs/development/vehicle-f35b.md, JT10): the afterburner open over a map (on
    /// a roll, or climbing out of an attack run), and a dash between tiles. Used only where the profile lists them.</summary>
    public const string Afterburner = "Afterburner", Dash = "Dash";

    public override IEnumerable<string> Phases() => new[] { Idle, Hover, Forward, WorldFlight, TakeoffRoll, RunwayLanding };

    /// <summary>Between tiles any aircraft; every other phase only on our own flight.</summary>
    public override bool CanReport(VehiclePawn vehicle, string phase) => phase == WorldFlight || vehicle.GetComp<CompPhobosFlight>() != null;

    public override string? Read(VehiclePawn vehicle)
    {
        CompPhobosFlight? flight = vehicle.GetComp<CompPhobosFlight>();
        if (vehicle.CompVehicleLauncher is { inFlight: true }) return flight is { Dashing: true } ? Dash : WorldFlight;
        if (flight == null) return null;
        if (!flight.Airborne) return vehicle.Drafted ? Idle : null;
        // Framework 0.876.0 (AR13): on an attack run, the run's own phase where the profile lists it; and since 0.918.0 the afterburner's.
        return flight.OwnFuelPhase ?? FlightStates.FuelPhase(flight.State);
    }
}

/// <summary>
/// Our own flight's phases while it answers for the aircraft, else another reader's (Framework 0.160.0): for a profile shared by stock
/// helicopters that fly on our flight only with the player's setting, and by others that never do. In the air on our flight, a hover
/// (lifting off, holding, settling, at its lines, coming down) or forward flight (flying, circling, a roll); otherwise the fallback reads.
/// </summary>
public class PhaseReader_OwnFlightOr : PhaseReader
{
    public PhaseReader? fallback;

    public override IEnumerable<string> Phases() =>
        new[] { PhaseReader_OwnFlight.Hover, PhaseReader_OwnFlight.Forward }.Concat(fallback?.Phases() ?? Enumerable.Empty<string>()).Distinct();

    /// <summary>Our flight's two phases where the vehicle has our flight; otherwise, and for every other phase, what the fallback can report.</summary>
    public override bool CanReport(VehiclePawn vehicle, string phase) =>
        (phase is PhaseReader_OwnFlight.Hover or PhaseReader_OwnFlight.Forward && vehicle.GetComp<CompPhobosFlight>() != null)
        || (fallback?.CanReport(vehicle, phase) ?? false);

    public override string? Read(VehiclePawn vehicle)
    {
        if (vehicle.CompVehicleLauncher is not { inFlight: true } && vehicle.GetComp<CompPhobosFlight>() is { Airborne: true } flight)
        {
            // Such a profile lists no roll of its own: along a strip either way, it burns as flying forward.
            return flight.OwnFuelPhase ?? (FlightStates.FuelPhase(flight.State) == PhaseReader_OwnFlight.Hover ? PhaseReader_OwnFlight.Hover : PhaseReader_OwnFlight.Forward);
        }
        return fallback?.Read(vehicle);
    }
}

/// <summary>One rule: if the member (on the vehicle, or on its comp of the named type) matches, the aircraft is in this phase.</summary>
public class PhaseRule
{
    public string phase = "";
    /// <summary>The comp's type name to look on (CompHarrier); empty for the vehicle itself.</summary>
    public string? comp;
    /// <summary>A dotted path of fields or properties, public or private: FlightState, flightController.FixedWingAttackRunActive.</summary>
    public string member = "";
    /// <summary>Matches when the value's text equals this (an enum name, True).</summary>
    public string? equals;
    /// <summary>Matches when the value is a number at least this.</summary>
    public float atLeast = float.NaN;
}

/// <summary>
/// Reads the phase from members by name, the first rule that matches winning. Accessors are built once per type and path, so a read
/// is a few cached field loads. A member that does not exist reads as no match, never an error.
/// </summary>
public class PhaseReader_Members : PhaseReader
{
    public List<PhaseRule> rules = new();

    static readonly Dictionary<(Type, string), Func<object, object?>?> accessors = new();

    public override IEnumerable<string> Phases() => rules.Select(r => r.phase);

    /// <summary>Where some rule reports the phase from the vehicle itself or from a comp it has (PhaseReachRule), by the comp's type name
    /// as <see cref="Read"/> finds it.</summary>
    public override bool CanReport(VehiclePawn vehicle, string phase) =>
        Phobos.Framework.Vehicles.Rules.PhaseReachRule.Reachable(phase, rules.Select(r => (r.phase, r.comp)), vehicle.AllComps.Select(c => c.GetType().Name).ToList());

    public override string? Read(VehiclePawn vehicle)
    {
        foreach (PhaseRule rule in rules)
        {
            object? root = vehicle;
            if (!rule.comp.NullOrEmpty())
            {
                root = vehicle.AllComps.FirstOrDefault(c => c.GetType().Name == rule.comp);
                if (root == null) continue;
            }
            object? value = Value(root, rule.member);
            if (value == null) continue;
            if (rule.equals != null && value.ToString() == rule.equals) return rule.phase;
            if (!float.IsNaN(rule.atLeast) && value is IConvertible number)
            {
                try
                {
                    if (Convert.ToSingle(number) >= rule.atLeast) return rule.phase;
                }
                catch (Exception)
                {
                    // Not a number: no match.
                }
            }
        }
        return null;
    }

    /// <summary>A number read from a dotted path of members on a vehicle, by name (Framework 0.132.0: the flight framework's own fuel
    /// rate); NaN when the path does not exist or is not a number.</summary>
    public static float Number(VehiclePawn vehicle, string path)
    {
        if (Value(vehicle, path) is not IConvertible number) return float.NaN;
        try
        {
            return Convert.ToSingle(number);
        }
        catch (Exception)
        {
            return float.NaN;
        }
    }

    static object? Value(object root, string path)
    {
        Type type = root.GetType();
        if (!accessors.TryGetValue((type, path), out Func<object, object?>? accessor))
        {
            accessor = Build(type, path);
            accessors[(type, path)] = accessor;
        }
        try
        {
            return accessor?.Invoke(root);
        }
        catch (Exception)
        {
            return null;
        }
    }

    static Func<object, object?>? Build(Type type, string path)
    {
        var steps = new List<Func<object, object?>>();
        Type? current = type;
        foreach (string name in path.Split('.'))
        {
            if (current == null) return null;
            FieldInfo? field = AccessTools.Field(current, name);
            if (field != null)
            {
                steps.Add(o => field.GetValue(o));
                current = field.FieldType;
                continue;
            }
            PropertyInfo? property = AccessTools.Property(current, name);
            if (property == null || property.GetGetMethod(true) == null) return null;
            steps.Add(o => property.GetValue(o));
            current = property.PropertyType;
        }
        return root =>
        {
            object? value = root;
            foreach (Func<object, object?> step in steps)
            {
                if (value == null) return null;
                value = step(value);
            }
            return value;
        };
    }
}
