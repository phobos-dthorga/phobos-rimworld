using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Debug;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>Whether the drivetrain runs, only shows its figures, or also feeds load, heat and the speed cap.</summary>
public enum DrivetrainMode
{
    Off,
    DisplayOnly,
    Full,
}

/// <summary>
/// One vehicle's drivetrain or turbine, as the designs describe (vehicle-drivetrain-design.md, vehicle-turbine-design.md): sampled
/// on Vehicle Framework's ScanShort (every 60 ticks) while the vehicle moves or flies, worked out by the game-free models, and read by
/// the systems (load, rpm, heat), the speed cap and the inspect line. Nothing here is saved: it is rebuilt from the vehicle after a
/// load.
/// </summary>
public sealed class Powertrain
{
    /// <summary>Metres per cell for speed (the action clock: 60 ticks are a second, a cell is a metre; map scale research).</summary>
    public const double MetresPerCell = 1.0;
    const int TicksPerSecond = 60;

    readonly CompPhobosVehicleSystems comp;
    public readonly PhobosVehicleDrivetrainDef? Def;
    public readonly PhobosVehicleFlightProfileDef? Profile;
    public readonly DrivetrainSpec Spec;
    public readonly TurbineSpec? Turbine;
    readonly TurbineSpec? dryTurbine;
    readonly double fullLoadHeatKw;
    /// <summary>The engine power and speed at the nominal cruise (step S6: what the world map's range assumes). Derived, never saved.</summary>
    readonly double cruiseEngineKw, cruiseRpm;
    readonly double fuelKgFull;
    readonly double waterTankKg;
    readonly double waterKgPerSecond;
    readonly double transmissionLimit;
    /// <summary>The heaviest it is built to take off at, where its drivetrain or loadout gives a figure (NaN for none), and what a hover then asks.</summary>
    readonly double maxTakeoffKg, hoverAtMaxGross;
    readonly double fixedRolling;
    readonly double fixedGrip;
    public readonly double KerbKg;
    /// <summary>How many times faster than the crankshaft the alternator turns (check C4, Framework 0.129.1), from the engine's Def.</summary>
    public readonly double AlternatorRatio;
    /// <summary>How much electricity the engine needs to run, against a modern electronic one (Framework 0.249.0), from the engine's Def.</summary>
    public readonly double ElectronicsShare;
    /// <summary>A compression brake's share of rated power at rated speed (Framework 0.251.0): from the engine's Def, or by the rule (every
    /// diesel of DescentRule.CompressionBrakeFromKw or more).</summary>
    public readonly double CompressionBrakeShare;
    /// <summary>What a fitting grants that fits an exhaust brake (Framework 0.251.0).</summary>
    public const string ExhaustBrakeGrant = "ExhaustBrake";
    /// <summary>The vehicle's mass with anything it tows, at the last sample, kg (Framework 0.251.0: what the brakes' heat is set against).</summary>
    public double LastTrainKg { get; private set; } = 1000;
    /// <summary>Whether air is forced into a piston engine (Framework 0.132.0): turbocharged as built, or with a fitting that grants
    /// <see cref="ForcedInductionGrant"/>. It then holds its rated power in thin air up to <see cref="HoldsPowerToMetres"/>.</summary>
    public readonly bool ForcedInduction;
    public readonly double HoldsPowerToMetres;
    /// <summary>What a fitting grants that forces air into the engine (the turbocharger's boost).</summary>
    public const string ForcedInductionGrant = "Boost";
    /// <summary>The roles that count as engines: Engine1, Engine2 and so on when a loadout binds them, else the one Engine.</summary>
    readonly string[] engineRoles;

    /// <summary>The roles the engines are bound to, one an engine (Engine1, Engine2...), or the one Engine.</summary>
    public IReadOnlyList<string> EngineRoles => engineRoles;

    public DriveResult Result;
    public TurbineState TurbineNow;
    public string? Phase;
    public FlightPhaseSpec? PhaseSpec;
    public double Cap = 1;
    public bool HoverWet;
    double massKg = -1;
    int massTick = -1;
    Vector3 lastPosition;
    int lastTick = -1;
    double lastSpeed;
    IntVec3 groundCell = IntVec3.Invalid;
    Map? groundMap;
    double groundRolling = 0.012;
    double groundGrip = 0.8;

    Powertrain(CompPhobosVehicleSystems comp, PhobosVehicleDrivetrainDef? def, ParameterSet? overrides, PhobosVehicleFlightProfileDef? profile)
    {
        this.comp = comp;
        Def = def;
        Profile = profile;
        VehicleDef vehicleDef = comp.Vehicle.VehicleDef;
        float Get(string name, float fallback) => overrides != null && overrides.values.TryGetValue(name, out float v) ? v : fallback;
        MassXml mass = def?.mass ?? new MassXml();
        KerbKg = KerbOf(vehicleDef);
        fuelKgFull = Get("fuelKilogramsFull", mass.fuelKilogramsFull);
        maxTakeoffKg = Get("maxTakeoffKilograms", mass.maxTakeoffKilograms);
        hoverAtMaxGross = Get("hoverPowerAtMaxGross", profile?.hoverPowerAtMaxGross ?? 0f);
        EngineXml engine = def?.engine ?? new EngineXml();
        AlternatorRatio = Get("alternatorRatio", engine.alternatorRatio);
        ElectronicsShare = Get("electronicsShare", engine.electronicsShare);
        // The engine's rated power before fittings, by the vehicle's own figure, its loadout's, or its class's per tonne: one answer for the
        // drivetrain and the compression brake (fault-read 25 Nov 2026, E2: the brake read only the loadout's, NaN on a class drivetrain).
        double ratedKw = vehicleDef.GetModExtension<PhobosVehicleFiguresExtension>() is { } own && PhobosVehicleFiguresExtension.Given(own.ratedKilowatts)
            ? own.ratedKilowatts
            : Get("ratedKilowatts", engine.ratedKilowatts) is float rated && !float.IsNaN(rated) && rated > 0 ? rated
            : Get("kilowattsPerTonne", engine.kilowattsPerTonne) * KerbKg / 1000;
        double compression = Get("compressionBrakeShare", engine.compressionBrakeShare);
        CompressionBrakeShare = compression >= 0 ? compression
            : engine.kind == EngineKind.Piston && engine.fuel == EngineFuel.Diesel && engine.idleFuelShare <= 0
              && ratedKw >= DescentRule.CompressionBrakeFromKw ? 1 : 0;
        // Fittings and tunes move only piston engines' figures (their Defs say so); a change builds the powertrain again.
        VehicleFittings fittings = comp.Fittings;
        ForcedInduction = engine.turbocharged || fittings.Grants(ForcedInductionGrant);
        float holds = Get("holdsPowerToMetres", engine.holdsPowerToMetres);
        HoldsPowerToMetres = !float.IsNaN(holds) && holds > 0 ? holds : PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().turbochargerHoldsToMetres;
        Spec = new DrivetrainSpec
        {
            Engine = engine.kind,
            Transmission = def?.transmission.kind ?? TransmissionKind.None,
            IdleRpm = engine.idleRpm,
            LaunchRpm = engine.launchRpm,
            RatedRpm = engine.ratedRpm,
            // An inlet barrier's filter costs a share of the power (Framework 0.150.0); fitted or not, read when the systems are built.
            RatedPowerKw = fittings.PowerFactor * (1f - comp.Vehicle.GetStatValue(AircraftUpgradeDefOf.Phobos_InletBarrierLoss)) * ratedKw,
            FrictionConstant = engine.frictionConstant,
            FrictionLinear = engine.frictionLinear,
            FrictionQuadratic = engine.frictionQuadratic,
            IndicatedEfficiency = engine.indicatedEfficiency,
            CoolantHeatShare = engine.coolantHeatShare,
            IdleFuelShare = Get("idleFuelShare", engine.idleFuelShare),
            FinalDrive = (def?.transmission.finalDrive ?? 1) * fittings.FinalDriveFactor,
            UpshiftRpm = def?.transmission.upshiftRpm ?? 2400,
            DownshiftRpm = def?.transmission.downshiftRpm ?? 1300,
            Efficiency = Get("efficiency", def?.transmission.efficiency ?? 0.9f),
            WheelRadius = Get("wheelRadius", def?.running.wheelRadius ?? 0.38f),
            DrivenShare = Get("drivenShare", def?.running.drivenShare ?? 0.5f),
            DragArea = Get("dragArea", def?.running.dragArea ?? 2.4f),
            DesignSpeed = LoadoutSelector.BaseStat(vehicleDef, DefDatabase<VehicleStatDef>.GetNamedSilentFail("MoveSpeed")) * MetresPerCell,
            MaxTractiveEffortN = (def?.transmission.maxTractiveEffortKilonewtons ?? 0) * 1000,
            ContinuousTractiveEffortN = (def?.transmission.continuousTractiveEffortKilonewtons ?? 0) * 1000,
        };
        fixedRolling = def?.running.fixedRollingResistance ?? float.NaN;
        fixedGrip = def?.running.fixedGrip ?? float.NaN;
        engineRoles = EngineRolesOf(comp);
        if (def != null && def.transmission.gears.Count > 0) Spec.Gears = def.transmission.gears.Select(g => (double)g).ToArray();
        if (engine.torqueCurve != null && engine.torqueCurve.Points.Count >= 2)
        {
            Spec.TorqueX = engine.torqueCurve.Points.Select(p => (double)p.x).ToArray();
            Spec.TorqueY = engine.torqueCurve.Points.Select(p => (double)p.y).ToArray();
        }
        fullLoadHeatKw = Math.Max(0.1, DrivetrainModel.FuelPowerKw(Spec, Spec.RatedPowerKw, Spec.RatedRpm) * Spec.CoolantHeatShare);
        if (Spec.Transmission != TransmissionKind.None)
        {
            var cruise = new DriveConditions
            {
                Speed = Spec.DesignSpeed, MassKg = KerbKg * 1.15, RollingResistance = 0.012, Grip = 0.8, EngineRunning = true,
                ClutchCapacity = 1, DrivenWheelsWorking = 1,
            };
            // Measured on the engine as built, or a tune's saving at a cruise would cancel itself out.
            double tunedPower = Spec.RatedPowerKw, tunedDrive = Spec.FinalDrive;
            Spec.RatedPowerKw = tunedPower / fittings.PowerFactor;
            Spec.FinalDrive = tunedDrive / fittings.FinalDriveFactor;
            DriveResult atCruise = DrivetrainModel.Evaluate(Spec, cruise);
            cruiseEngineKw = atCruise.EnginePowerKw;
            cruiseRpm = atCruise.Rpm;
            Spec.RatedPowerKw = tunedPower;
            Spec.FinalDrive = tunedDrive;
        }
        transmissionLimit = double.PositiveInfinity;
        if (engine.turbine is { } t)
        {
            Turbine = MakeTurbine(t, includeWet: true);
            dryTurbine = MakeTurbine(t, includeWet: false);
            waterTankKg = t.waterInjection?.tankKilograms ?? 0;
            waterKgPerSecond = t.waterInjection?.kilogramsPerSecond ?? 0;
            float limit = Get("transmissionLimit", t.transmissionLimit);
            if (!float.IsNaN(limit) && limit > 0) transmissionLimit = limit;
            float liftToWeight = Get("liftToWeightAtMaxGross", t.liftToWeightAtMaxGross);
            if (!float.IsNaN(liftToWeight) && liftToWeight > 0)
            {
                // Thrust-lifted craft: every rating's thrust follows from the authored lift-to-weight at maximum gross weight.
                double thrust = TurbineModel.ThrustForLiftToWeight(liftToWeight, MaxGrossKg());
                foreach (TurbineSpec turbine in new[] { Turbine, dryTurbine })
                {
                    double top = turbine.Top.Share;
                    foreach (TurbineRating rating in turbine.Ratings) rating.ThrustKn = thrust * rating.Share / Math.Max(0.01, top);
                }
            }
            // A re-engining or a hotter engine (aircraft service-life upgrades): a change of fittings builds the powertrain again. After the
            // thrust a lift-to-weight sets, so a thrust-lifted craft keeps its fittings' thrust (fault-read 25 Nov 2026, E5).
            foreach (TurbineSpec turbine in new[] { Turbine, dryTurbine }) ApplyFittings(turbine, fittings);
        }
    }

    /// <summary>The lightest kerb mass the per-Mass rule gives, kilograms (authored floor).</summary>
    public const double MinimumKerbKg = 50;

    /// <summary>
    /// What a design weighs empty, in kilograms: the one place anything of ours asks (Framework 0.1007.3). The design is enough, so a
    /// destroyed vehicle's hull, a parts bill and an upgrade's price weigh as the vehicle on the road does: until then they asked with no
    /// loadout in hand, missed the real figure it gives, and a Ka-27PS hull weighed 78 tonnes on the hook. With the player's own figure
    /// where they set one ("Empty mass (kg)", in Vehicle Framework's settings for the vehicle).
    /// </summary>
    public static double KerbOf(VehicleDef vehicleDef)
    {
        double asBuilt = KerbAsBuilt(vehicleDef);
        double tuned = Tuning.Value(vehicleDef, Tuning.Drivetrain, Tuning.EmptyKilograms, asBuilt);
        return tuned > 0 ? tuned : asBuilt;
    }

    /// <summary>
    /// The same before the player's tuning, most specific first: the vehicle's own PhobosVehicleFiguresExtension; the emptyKilograms of the
    /// loadout chosen for it, or of that loadout's drivetrain; else Vehicle Framework's Mass times kilograms per Mass (12 by default), never
    /// below <see cref="MinimumKerbKg"/>. Only for showing what the design's own figure is; everything else asks <see cref="KerbOf"/>.
    /// </summary>
    internal static double KerbAsBuilt(VehicleDef vehicleDef)
    {
        LoadoutDrivetrain? drivetrain = VehicleSystems.LoadoutOf(vehicleDef)?.drivetrain;
        PhobosVehicleDrivetrainDef? def = drivetrain?.def;
        ParameterSet? overrides = drivetrain?.set;
        float Get(string name, float fallback) => overrides != null && overrides.values.TryGetValue(name, out float v) ? v : fallback;
        PhobosVehicleFiguresExtension? own = vehicleDef.GetModExtension<PhobosVehicleFiguresExtension>();
        if (own != null && PhobosVehicleFiguresExtension.Given(own.emptyKilograms)) return own.emptyKilograms;
        MassXml mass = def?.mass ?? new MassXml();
        float empty = Get("emptyKilograms", mass.emptyKilograms);
        if (!float.IsNaN(empty) && empty > 0) return empty;
        return Math.Max(MinimumKerbKg, LoadoutSelector.BaseStat(vehicleDef, DefDatabase<VehicleStatDef>.GetNamedSilentFail("Mass"))
            * Get("kilogramsPerVehicleMass", mass.kilogramsPerVehicleMass));
    }

    /// <summary>The most engines a loadout may bind (Engine1 to Engine8).</summary>
    public const int MaxEngines = 8;

    /// <summary>The roles a vehicle's engines are bound to: "Engine1" to "Engine8" where its loadout names them, one role per engine, else
    /// the one "Engine" role (Framework 0.158.0: shared with the landing-surface rule, which wears each engine).</summary>
    public static string[] EngineRolesOf(CompPhobosVehicleSystems comp)
    {
        string[] roles = Enumerable.Range(1, MaxEngines).Select(i => "Engine" + i).Where(role => comp.Props.roleKeys.ContainsKey(role)).ToArray();
        return roles.Length == 0 ? new[] { "Engine" } : roles;
    }

    /// <summary>The heaviest the aircraft is built to be, kilograms: what the hover and the cruising height are judged against. Its published maximum
    /// take-off weight where it has one (Framework 0.995.0), else what the design can carry (<see cref="TakeoffWeightRule"/>). A fitted kit's weight is
    /// part of the payload (its node takes the same off the cargo room), so it is added back and the heaviest stays the same (Framework 0.150.0).
    /// <para>The cargo room is read from the stat handler, not VehiclePawn.GetStatValue (Framework 0.854.1): the C-130's and C-295's mods patch
    /// that method to take the vehicle in the hold off the room left, and what an aircraft is built to lift does not change with its load.
    /// HeldMass already weighs that vehicle, so it would count twice. The method does nothing else than ask the handler.</para></summary>
    public double MaxGrossKg() => TakeoffWeightRule.Heaviest(maxTakeoffKg, KerbKg, comp.Vehicle.statHandler.GetStatValue(VehicleStatDefOf.CargoCapacity),
        KitKg, fuelKgFull, RotorBorne ? comp.Vehicle.TotalSeats * ThingDefOf.Human.BaseMass : 0, RotorBorne ? RoundsKg(full: true) : 0);

    /// <summary>Whether its rotors hold it up, on a shaft: its crew and its loaded guns are then part of the heaviest worked out for it. An aeroplane's and a
    /// jet's stay as they were (Framework 0.995.0).</summary>
    bool RotorBorne => Spec.Engine is EngineKind.Turboshaft or EngineKind.Piston && JudgesHover;

    /// <summary>The heaviest it is built to take off at, kilograms, where a real figure is given: its loadout's or drivetrain's, else the one its own flight
    /// works a take-off roll out from (an aeroplane's). Null with none.</summary>
    public double? MaxTakeoffKg =>
        maxTakeoffKg > 0 ? maxTakeoffKg : comp.Vehicle.GetComp<CompPhobosFlight>()?.Props.maxTakeoffKilograms is float roll and > 0f ? roll : null;

    /// <summary>What the rounds in its guns weigh, kilograms: those loaded now, or full guns of what is loaded.</summary>
    double RoundsKg(bool full = false)
    {
        double total = 0;
        if (comp.Vehicle.CompVehicleTurrets?.Turrets is not { } turrets) return total;
        foreach (VehicleTurret turret in turrets)
        {
            // shellCount counts shots; each item aboard gives chargePerAmmoCount of them (one, under Combat Extended's ammo).
            if (turret.loadedAmmo == null) continue;
            total += TakeoffWeightRule.RoundsKg(full ? Math.Max(turret.shellCount, turret.def.magazineCapacity) : turret.shellCount,
                turret.loadedAmmo.BaseMass, turret.def.chargePerAmmoCount);
        }
        return total;
    }

    /// <summary>Fitted armour and weapon kits, carried as cargo (owner, 19 Nov 2026: "weight counts like cargo").</summary>
    double KitKg => comp.Vehicle.GetStatValue(AircraftUpgradeDefOf.Phobos_KitKilograms);

    /// <summary>What fitted engine upgrades do to a turbine: more thrust and output, and less lost in hot air.</summary>
    static void ApplyFittings(TurbineSpec turbine, VehicleFittings fittings)
    {
        double thrust = fittings.ThrustFactor;
        turbine.OutputFactor = thrust;
        turbine.DeratePerDegree *= fittings.HotDerateFactor;
        if (thrust == 1) return;
        foreach (TurbineRating rating in turbine.Ratings) rating.ThrustKn *= thrust;
    }

    static TurbineSpec MakeTurbine(TurbineXml xml, bool includeWet)
    {
        var spec = new TurbineSpec
        {
            IdleSpeedPercent = xml.idleSpeedPercent,
            IdleTemperatureAboveAmbient = xml.idleTemperatureAboveAmbient,
            DeratePerDegree = xml.deratePerDegree,
            StartSpeedPercent = xml.startSpeedPercent,
        };
        spec.Ratings.Clear();
        foreach (TurbineRatingXml r in xml.ratings)
        {
            if (r.wet && !includeWet) continue;
            spec.Ratings.Add(new TurbineRating
            {
                Name = r.name, Label = r.label.NullOrEmpty() ? GenText.SplitCamelCase(r.name).ToLowerInvariant() : r.label, Share = r.share, SpeedPercent = r.speedPercent, TemperatureLimit = r.temperatureLimit, Minutes = r.minutes,
                ThrustKn = r.thrustKilonewtons, Wet = r.wet, EngineOutOnly = r.engineOutOnly, ForwardOnly = r.forwardOnly, LiftOnly = r.liftOnly, FuelFactor = r.fuelFactor,
            });
        }
        if (spec.Ratings.Count == 0) spec.Ratings.Add(new TurbineRating { Name = "maxContinuous", Label = "PhobosVehicleSystems_RatingMaxContinuous".Translate().Resolve() });
        return spec;
    }

    public static Powertrain? For(CompPhobosVehicleSystems comp)
    {
        CompProperties_PhobosVehicleSystems props = comp.Props;
        if (props.drivetrain?.def == null && props.flightProfile == null) return null;
        return new Powertrain(comp, props.drivetrain?.def, props.drivetrain?.set, props.flightProfile);
    }

    static DrivetrainMode Mode => VehicleSystemsMod.Settings.drivetrainMode;

    public bool IsAircraft => Profile != null;

    /// <summary>Whether thrust holds the aircraft up in a hover, rather than a rotor (Framework 0.918.0; docs/development/vehicle-f35b.md, JT1).</summary>
    public bool LiftsByThrust => Turbine is { LiftsByThrust: true };

    /// <summary>Whether its engine has an afterburner (JT10).</summary>
    public bool HasAfterburner => Turbine is { HasAfterburner: true };

    /// <summary>What the afterburner leaves of a runway roll; NaN with none (JT10).</summary>
    public double AfterburnerRollShare => Turbine?.AfterburnerRollShare ?? double.NaN;

    /// <summary>The heaviest a thrust-lifted aircraft can hover at in standard air with everything in order, kilograms; NaN for a rotor.</summary>
    public double HoverLimitKg => Turbine == null ? double.NaN : TurbineModel.HoverLimitKg(Turbine);

    /// <summary>What is left of its lift system, 0 to 1 (JT11): its worst part's, since a fan with no shaft, or a nozzle that will not swing, holds
    /// nothing up. 1 for an engine with none. Read by the hover check, never by forward flight.</summary>
    public double LiftSystemShare => Turbine is { HasLiftSystem: true } ? Math.Max(0, Math.Min(1, comp.PartWear.WeakestEfficiency(LiftSystemRoles, 1f))) : 1;

    /// <summary>The part roles a loadout binds its lift system to: one for the whole, or one for each of its parts.</summary>
    public static readonly IReadOnlyList<string> LiftSystemRoles = new[] { "LiftSystem", "LiftFan", "LiftShaft", "LiftNozzle", "RollPost", "LiftDoor" };

    /// <summary>Whether the engine breathes the air around it (Framework 0.132.0): a piston engine or a gas turbine. An electric motor
    /// and a thruster do not, and thin air takes nothing from them.</summary>
    public bool BreathesAir => Spec.Engine is EngineKind.Piston or EngineKind.Turboshaft or EngineKind.Turbofan;

    /// <summary>The share of its rated power thin air leaves this engine at a height in metres (AirRule): a naturally aspirated piston
    /// engine loses it from the sea up, a turbocharged one holds it to its limit, a turbine follows the air's pressure. A turbocharger
    /// shot or worn to nothing holds nothing (Framework 0.320.0): the engine breathes as a naturally aspirated one until it is replaced.</summary>
    public double AirPowerShare(double elevationMetres) => Spec.Engine switch
    {
        EngineKind.Piston => AirRule.PistonPower(elevationMetres, ForcedInduction && Turbochargers.Works(comp), HoldsPowerToMetres),
        EngineKind.Turboshaft or EngineKind.Turbofan => AirRule.PressureRatio(elevationMetres),
        _ => 1,
    };
    public bool Ground => Spec.Transmission != TransmissionKind.None;
    public bool Full => Mode == DrivetrainMode.Full;

    /// <summary>The speed cap the path follower applies: 1 unless the model holds the vehicle back and the player chose Full.</summary>
    public float SpeedCap => DebugCapOverride is double forced ? (float)forced : Full && Ground ? (float)Cap : 1f;

    /// <summary>A cap forced by a dev action, to check the caravan slowing; null in play.</summary>
    public double? DebugCapOverride;

    /// <summary>Forgets the terrain under the vehicle, on arrival at a map.</summary>
    public void ForgetGround()
    {
        groundCell = IntVec3.Invalid;
        groundMap = null;
    }

    /// <summary>Heat as a share of full-load heat, the unit the cooling system's flows were calibrated in.</summary>
    public double HeatShare => Result.HeatKw / fullLoadHeatKw;

    /// <summary>The heat into the coolant at full load, kW (Framework 0.243.0: what the heater core's draw is set against).</summary>
    public double FullLoadHeatKw => fullLoadHeatKw;

    public void MarkMassDirty() => massTick = -1;

    /// <summary>The reading that marks the gas turbine's system: its temperature.</summary>
    public const string TurbineTemperatureQuantity = "turbineTemperature";
    /// <summary>The gas turbine system's count of stopped engines.</summary>
    public const string EnginesOutQuantity = "enginesOut";

    /// <summary>Whether a system is the gas turbine's own: the one whose temperature reading the turbine shows.</summary>
    public static bool IsTurbineSystem(SystemState system) => system.Def.QuantityIndex(TurbineTemperatureQuantity) >= 0;

    /// <summary>
    /// The turbine's temperature to show: the gas turbine system's quantity, which follows the model while the engine runs and cools
    /// over about an hour after it stops; the model's own figure while that system is switched off. Limits and wear use the model's.
    /// </summary>
    public float ShownTurbineTemperature
    {
        get
        {
            IReadOnlyList<SystemState> states = comp.States;
            for (int i = 0; i < states.Count; i++)
            {
                int index = states[i].Def.QuantityIndex(TurbineTemperatureQuantity);
                if (index >= 0 && comp.IsEnabled(states[i])) return (float)states[i].values[index];
            }
            return (float)TurbineNow.Temperature;
        }
    }

    /// <summary>Whether the engines run, for an aircraft: its phase says so.</summary>
    public bool AircraftRunning => PhaseSpec?.running ?? false;

    string? ratingHeld;
    int ratingSinceTick;
    bool ratingLimitTold;

    /// <summary>Whether the turbine has held a rating above maximum continuous for longer than its time limit (Framework 0.110.0, avionics
    /// L1): the hot section then wears faster. Derived, never saved: after a load the count starts again.</summary>
    public bool OverRatingLimit { get; private set; }

    /// <summary>Times how long the turbine has held its present rating, and says once when it passes the rating's time limit.</summary>
    void TrackRating(VehiclePawn vehicle, int now)
    {
        string? name = TurbineNow.Rating;
        if (name != ratingHeld)
        {
            ratingHeld = name;
            ratingSinceTick = now;
            ratingLimitTold = false;
        }
        TurbineRating? rating = Turbine?.Ratings.FirstOrDefault(r => r.Name == name) ?? dryTurbine?.Ratings.FirstOrDefault(r => r.Name == name);
        bool running = comp.EngineRunning;
        OverRatingLimit = running && rating != null && RatingLimitRule.Over(now - ratingSinceTick, rating.Minutes, GenDate.TicksPerHour / 60.0);
        if (OverRatingLimit && !ratingLimitTold && vehicle.Faction == Faction.OfPlayer)
        {
            ratingLimitTold = true;
            Messages.Message("PhobosVehicleSystems_MsgRatingOverLimit".Translate(vehicle.LabelShort.Named("VEHICLE"), RatingLabel.Named("RATING"),
                rating!.Minutes.ToString("0.#").Named("MINUTES")), vehicle, MessageTypeDefOf.CautionInput, historical: false);
        }
    }

    /// <summary>The rating the turbine runs at now, in the player's words.</summary>
    public string RatingLabel
    {
        get
        {
            string? name = TurbineNow.Rating;
            TurbineRating? rating = Turbine?.Ratings.FirstOrDefault(r => r.Name == name) ?? dryTurbine?.Ratings.FirstOrDefault(r => r.Name == name);
            return rating != null && !rating.Label.NullOrEmpty() ? rating.Label : name ?? "";
        }
    }

    public bool AircraftMoving => PhaseSpec != null && PhaseSpec.running && PhaseSpec.moving;

    /// <summary>The working engines and how many there are: a loadout binds Engine1, Engine2 and so on (twin turboshafts, a pod's
    /// thrusters), else the one Engine counts. An engine below 20% health is out.</summary>
    public (int working, int engines) Engines()
    {
        int working = 0;
        for (int i = 0; i < engineRoles.Length; i++)
        {
            // An engine its side tank starves is out too, as the engine orders count it (fault-read 25 Nov 2026, E5).
            // Framework 0.360.0: an engine its own fuel pump or frozen fuel starves is out too (the vehicle standard, batch 3).
            // Framework 0.979.0: and every engine of one gliding for want of fuel (EngineStops says which is which).
            // Framework 0.989.0: and one that stopped in the air and has not been relit.
            if (EngineStops.Why(comp, this, i) == EngineStop.None) working++;
        }
        return (working, engineRoles.Length);
    }

    /// <summary>Each engine's working order, one a role (Framework 0.247.0, per-engine realism): what its share of the output and the pull of
    /// lopsided thrust are worked out from.</summary>
    public IReadOnlyList<double> EngineOrders()
    {
        var orders = new double[engineRoles.Length];
        for (int i = 0; i < engineRoles.Length; i++) orders[i] = comp.PartEfficiency(engineRoles[i], 1f);
        // Framework 0.252.0, any number of engines since 0.254.0: an engine whose side tank is dry behind a shut cross-feed has stopped.
        for (int i = 0; i < orders.Length; i++) if (comp.SideTanks.Starved(i)) orders[i] = 0;
        // Framework 0.360.0: each engine's own fuel pump: nothing starved (or the fuel frozen), three quarters fed poorly.
        for (int i = 0; i < orders.Length; i++) orders[i] = comp.EngineFeeds.Starved(i) ? 0 : orders[i] * comp.EngineFeeds.OrderFactor(i);
        if (comp.DryAloft) System.Array.Clear(orders, 0, orders.Length);
        // Framework 0.989.0: and one that stopped in the air until it is relit.
        for (int i = 0; i < orders.Length; i++) if (comp.Relights.Out(i)) orders[i] = 0;
        return orders;
    }

    /// <summary>The engines' output between them as a share of every engine sound: each by its own condition with the setting on (Framework
    /// 0.247.0, the default), else each in or out.</summary>
    public double EngineOutputShare() => TurbineModel.OutputShare(EngineOrders(), VehicleSystemsMod.Settings.damagedEnginesWeaker);

    /// <summary>
    /// Each engine's arm, its place across the aircraft (Framework 0.254.0): a twin's are one each side by its order, as the twin figures
    /// assume; with more engines, where each engine part's hit area sits across the vehicle, or null when any has none.
    /// </summary>
    public IReadOnlyList<double>? EngineArms()
    {
        // Framework 0.255.0: the loadout's own places first, where the design's parts do not say (VVE's thrusters each cover the body).
        if (comp.Props.loadout?.engineArms is { Count: > 0 } given && given.Count == engineRoles.Length) return given.Select(arm => (double)arm).ToArray();
        if (engineRoles.Length == 2) return AirCombatRule.TwinArms;
        if (engineRoles.Length < 2) return null;
        var arms = new double[engineRoles.Length];
        for (int i = 0; i < engineRoles.Length; i++)
        {
            if (comp.PartsOf(engineRoles[i]).FirstOrDefault()?.props.hitbox?.Hitbox is not { Count: > 0 } cells) return null;
            arms[i] = cells.Average(cell => cell.x);
        }
        return arms;
    }

    /// <summary>Which side each engine is on (Framework 0.254.0): 0 or 1, or -1 on the centreline; null where the arms are not known.</summary>
    public int[]? EngineSides() => EngineArms() is { } arms ? arms.Select(arm => arm > 0 ? 0 : arm < 0 ? 1 : -1).ToArray() : null;

    /// <summary>How lopsided the engines' thrust is now, 0 to 1 (AirCombatRule.Asymmetry); 0 where the arms are not known.</summary>
    public double ThrustAsymmetry() => EngineArms() is { } arms ? AirCombatRule.Asymmetry(EngineOutputs(), arms) : 0;

    /// <summary>What each engine gives now, 0 to 1, as <see cref="EngineOutputShare"/> counts it: by condition with the setting on, else in or out.</summary>
    public IReadOnlyList<double> EngineOutputs()
    {
        IReadOnlyList<double> orders = EngineOrders();
        bool byHealth = VehicleSystemsMod.Settings.damagedEnginesWeaker;
        var outputs = new double[orders.Count];
        for (int i = 0; i < orders.Count; i++) outputs[i] = byHealth ? TurbineModel.EngineOutput(orders[i]) : orders[i] > TurbineModel.EngineOutBelow ? 1 : 0;
        return outputs;
    }

    /// <summary>Sets what the rotor drive accepts now: its rated share times the RotorDrive parts' condition (infinite without a limit).</summary>
    void ApplyDriveLimit(TurbineSpec spec)
    {
        // Framework 0.250.0: a rating kept for an engine out opens only with another engine out.
        (int working, int engines) = Engines();
        spec.EngineOut = engines >= 2 && working < engines;
        // Framework 0.918.0 (JT4): what a damaged lift system still gives.
        spec.LiftCondition = LiftSystemShare;
        spec.DriveLimitShare = double.IsInfinity(transmissionLimit) ? double.PositiveInfinity
            : transmissionLimit * Math.Max(0.05, comp.PartEfficiency("RotorDrive", 1f));
    }

    /// <summary>The traction motors' load now: pull ÷ their continuous rating (0 without a rating).</summary>
    public double TractionMotorLoad => comp.EngineRunningRaw ? DrivetrainModel.TractionMotorLoad(Spec, Result.TractiveForceN) : 0;

    double Condition()
    {
        float life = comp.TryGetQuantity(HotSectionLifeQuantity, out float used) ? used : 0f;
        return TurbineModel.HotSectionCondition(life) * CompressorFactor();
    }

    const string HotSectionLifeQuantity = "hotSectionLife";

    // What the turbine was last worked through at, so one engine's temperature can be worked out when asked (Framework 0.382.0, F1). Derived,
    // never saved: after a load the next look fills them.
    TurbineSpec? lastTurbine;
    double lastDemand, lastShare = 1, lastAir = 1;
    bool lastRunning;

    void Evaluated(TurbineSpec spec, double demand, double share, bool running, double air)
    {
        lastTurbine = spec;
        lastDemand = demand;
        lastShare = share;
        lastRunning = running;
        lastAir = air;
    }

    /// <summary>
    /// Engine <paramref name="engine"/>'s own turbine temperature as shown (Framework 0.382.0; docs/development/vehicle-schematic.md, F1): the
    /// whole's demand against that engine's own hot section (TurbineModel.EngineShownTemperature), on a vehicle with two engines or more. False
    /// with one engine, or before the turbine has been worked through. Read by the schematic's engine tabs; limits and wear keep the whole's.
    /// </summary>
    public bool TryEngineTemperature(int engine, out float shown)
    {
        shown = 0f;
        if (lastTurbine == null || engineRoles.Length < 2 || engine < 0 || engine >= engineRoles.Length) return false;
        float life = EngineFigures.TryRead(comp, HotSectionLifeQuantity, engine, out float own) ? own
            : comp.TryGetQuantity(HotSectionLifeQuantity, out float all) ? all : 0f;
        double condition = TurbineModel.HotSectionCondition(life) * CompressorFactor();
        bool running = lastRunning && EngineOutputs()[engine] > 0;
        double model = TurbineModel.Evaluate(lastTurbine, lastDemand, comp.Ambient, condition, lastShare, running, lastAir).Temperature;
        shown = (float)TurbineModel.EngineShownTemperature(ShownTurbineTemperature, comp.Ambient, TurbineNow.Temperature, model);
        return true;
    }

    /// <summary>Framework 0.300.0: what a fouled compressor leaves of the turbine's output (CompressorFoulingRule), 1 with the setting off or
    /// with no compressor wash among the vehicle's systems.</summary>
    double CompressorFactor()
    {
        if (!VehicleSystemsMod.Settings.compressorFouling || !comp.TryGetQuantity(CompressorFouling, out float fouling)) return 1;
        return CompressorFoulingRule.ConditionFactor(fouling, PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().compressorFoulingFullLoss);
    }

    /// <summary>The compressor wash system's quantity (Systems_Turbine.xml).</summary>
    public const string CompressorFouling = "compressorFouling";

    /// <summary>Total mass now in kilograms: empty mass, cargo, passengers, ordnance in the turrets and fuel. Recomputed when cargo or
    /// passengers change, and at most every 250 ticks otherwise (fuel burns down).</summary>
    public double MassKg()
    {
        int now = Find.TickManager.TicksGame;
        if (massTick >= 0 && now - massTick < 250) return massKg;
        massTick = now;
        VehiclePawn vehicle = comp.Vehicle;
        // Framework 0.161.0: a load hanging from the hook is weight the rotors lift, for the hover and the cruise alike.
        // Framework 0.182.0: every carried load (a tank's fluid, a grain tank's grain) through CarriedLoads, where only tanks were weighed.
        double total = KerbKg + MassUtility.InventoryMass(vehicle) + CarriedLoads.Kilograms(vehicle) + KitKg
            // Framework 0.254.0: what another mod's own hold carries, where the loadout names it (the C-17's vehicles).
            + HeldMass.Kilograms(vehicle, comp.Props.loadout)
            + (vehicle.GetComp<CompPhobosSling>()?.CarriedKilograms ?? 0f)
            // Framework 0.180.0: chaff and flare cartridges loaded in the dispensers, as a turret's loaded rounds below.
            + (vehicle.GetComp<CompPhobosDispensers>()?.Kilograms ?? 0f)
            // Framework 0.929.0 (JW5): what hangs from its stations, from the moment it is on until the moment it leaves.
            + (vehicle.GetComp<CompPhobosStores>()?.Kilograms ?? 0f);
        foreach (Pawn pawn in vehicle.AllPawnsAboard) total += pawn.GetStatValue(StatDefOf.Mass);
        // Framework 0.211.1: people in its walk-in cabin are aboard as much as those seated.
        foreach (Pawn pawn in VehicleCabins.Occupants(vehicle)) total += pawn.GetStatValue(StatDefOf.Mass);
        total += RoundsKg();
        // Slice 33 of the 6 Dec 2026 round (FDP13): every unit aboard weighs the design's own, so an auxiliary or ferry tank's fuel weighs too.
        if (vehicle.CompFueledTravel is { } tank)
        {
            total += FuelMassRule.Kg(tank.Fuel, fuelKgFull, tank.Props.fuelCapacity);
            if (tank.Fuel > tank.Props.fuelCapacity + 0.5f && Seen.Wants("vehicles.extra-fuel-weighs", vehicle))
                Seen.Note("vehicles.extra-fuel-weighs", vehicle, vehicle.LabelShort, null,
                    new[] { new KeyValuePair<string, double>("extra kg", FuelMassRule.Kg(tank.Fuel - tank.Props.fuelCapacity, fuelKgFull, tank.Props.fuelCapacity)) });
        }
        massKg = total;
        return massKg;
    }

    /// <summary>Takes a sample now: once a second while the vehicle moves or flies, and on starting and stopping.</summary>
    public void Sample()
    {
        if (Mode == DrivetrainMode.Off)
        {
            Result = default;
            Cap = 1;
            return;
        }
        VehiclePawn vehicle = comp.Vehicle;
        int now = Find.TickManager.TicksGame;
        double seconds = lastTick < 0 ? 1 : Math.Max(0.01, (now - lastTick) / (double)TicksPerSecond);
        // The ticks this sample stands for, for the fuel an aircraft owes (Framework 0.132.0); none after a long gap, such as a flight.
        int gap = lastTick < 0 ? 0 : now - lastTick;
        if (IsAircraft) SampleAircraft(vehicle, seconds, gap > MaxFuelGapTicks ? 0 : gap);
        else SampleGround(vehicle, seconds);
        if (Turbine != null) TrackRating(vehicle, now);
        lastTick = now;
    }

    void SampleGround(VehiclePawn vehicle, double seconds)
    {
        bool running = comp.EngineRunningRaw;
        // Framework 0.194.0: an articulated vehicle's driven rear half grips as the vehicle's own weight (TowRule.DrivenSplit).
        (double ownKg, double towedKg) = TowRule.DrivenSplit(MassKg(), comp.Hitch?.TowedKilograms ?? 0, comp.Hitch?.DrivenKilograms ?? 0);
        var conditions = new DriveConditions
        {
            EngineRunning = running,
            MassKg = ownKg,
            // A trailer behind the hitch (Framework 0.101.0): rolled, speeded up and lifted with the vehicle, no grip.
            TowedMassKg = towedKg,
            // Framework 0.182.0: what implements working the ground drag (Draughts), its own and the trailer's behind it.
            DraughtN = Draughts.Newtons(vehicle),
            CurrentGear = Result.Gear,
            UsableGears = UsableGears(),
            ClutchCapacity = ClutchCapacity(),
            DrivenWheelsWorking = comp.PartEfficiency("Wheels", 1f),
            // Step S4 (Framework 0.130.0): what a choked filter, a warped head or a starved feed takes from the engine; and since
            // 0.132.0 what thin air at height takes.
            PowerLoss = 1 - comp.EnginePowerFactor * comp.AirPowerFactor,
            // The engine-load ledger (Framework 0.131.0): what the engine was giving to other things at the last look.
            AccessoryKw = running ? comp.LedgerExtraKw : 0,
            // Framework 0.243.0: idle-up under those loads.
            IdleUpShare = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().idleUpShare,
            IdleUpAtLoadShare = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().idleUpAtLoadShare,
            // Framework 0.251.0 (descents): what holds the vehicle back besides its brakes, and how far hot brakes have faded.
            RetarderKwAtRated = DescentRule.RetarderKw(Spec.RatedPowerKw, CompressionBrakeShare, comp.Fittings.Grants(ExhaustBrakeGrant)),
            RegenShare = Spec.Engine == EngineKind.Electric ? DescentRule.RegenShareOfRated : 0,
            DynamicBrakeShare = Spec.Transmission == TransmissionKind.DieselElectric ? DescentRule.DynamicBrakeShare : 0,
            BrakeFadeLoss = comp.TryGetQuantity("brakeTemperature", out float brakeHeat) ? DescentRule.FadeLoss(brakeHeat) : 0,
        };
        LastTrainKg = ownKg + towedKg;
        Vehicles.World.VehicleCaravan? caravan = vehicle.OwnCaravan();
        if (vehicle.Spawned && vehicle.vehiclePather != null && vehicle.vehiclePather.Moving)
        {
            Vector3 position = SubCellPosition(vehicle);
            double measured = lastTick < 0 || seconds > 5 ? Spec.DesignSpeed : (position - lastPosition).magnitude * MetresPerCell / seconds;
            lastPosition = position;
            double intended = measured / Math.Max(0.05, Cap);
            conditions.Speed = intended;
            conditions.Acceleration = Mathf.Clamp((float)((intended - lastSpeed) / seconds), -3f, 3f);
            lastSpeed = intended;
            LastMovingSpeed = measured;
            ReadGround(vehicle, out conditions.RollingResistance, out conditions.Grip);
            // Slice 31 of the 6 Dec 2026 round (FDP11): run-flat tyres roll on their inserts with far less drag.
            float flats = comp.RoleShareBelow("Wheels", FlatTyreRule.FlatBelow);
            if (flats > 0f)
            {
                double drag = RunFlats.DragPerShare(vehicle);
                conditions.RollingResistance *= FlatTyreRule.RollingFactor(flats, drag);
                if (drag < FlatTyreRule.FlatDrag && Seen.Wants("vehicles.run-flat-drives", vehicle))
                    Seen.Note("vehicles.run-flat-drives", vehicle, vehicle.LabelShort, null, new[] { new KeyValuePair<string, double>("flat share", flats) });
            }
            conditions.Grip *= TreadGrip(conditions.Grip) * WeatherGrip(vehicle);
        }
        else if (caravan != null && caravan.vehiclePather != null && caravan.vehiclePather.MovingNow)
        {
            conditions.Speed = Spec.DesignSpeed;
            PlanetTile leg = LegTile(caravan);
            WorldGround(leg, out conditions.RollingResistance, out conditions.Grade, out conditions.Grip);
            conditions.Grip *= TreadGrip(conditions.Grip);
            // Framework 0.251.0 (descents; the owner's choice of 23 Nov 2026, "Both"): a hilly tile climbs for the first half of the leg and
            // descends for the second, with the net slope from this tile's height to the next's on top.
            double progress = DescentRule.LegProgress(caravan.vehiclePather.nextTileCostLeft, caravan.vehiclePather.nextTileCostTotal);
            double net = leg.Valid && caravan.Tile.Valid && leg != caravan.Tile
                ? DescentRule.NetSlope(Find.WorldGrid[caravan.Tile].elevation, Find.WorldGrid[leg].elevation, DescentRule.TileMetres)
                : 0;
            conditions.Grade = DescentRule.LegGrade(conditions.Grade, progress, net);
            LegGradeNow = conditions.Grade;
        }
        else
        {
            lastSpeed = 0;
            if (vehicle.Spawned) lastPosition = vehicle.Position.ToVector3Shifted();
        }
        Result = DrivetrainModel.Evaluate(Spec, conditions);
        if (Result.Overrun && Seen.On)
        {
            // Framework 0.251.0: a descent's overrun seen, by what held the vehicle back besides its brakes.
            string held = Spec.Engine == EngineKind.Electric ? "regeneration" : CompressionBrakeShare > 0 ? "compression"
                : comp.Fittings.Grants(ExhaustBrakeGrant) ? "exhaust" : "engine";
            if (Seen.Wants("vehicles.descent-overrun", vehicle, held))
            {
                Seen.Note("vehicles.descent-overrun", vehicle, ((float)conditions.Grade).ToStringPercent() + " grade, engine " + Result.RetardedKw.ToString("0")
                    + " kW, brakes " + Result.BrakeKw.ToString("0") + " kW, fuel " + Result.FuelPowerKw.ToString("0") + " kW", held);
            }
        }
        if (running && conditions.Speed <= 0 && Result.Rpm > Spec.IdleRpm + 1 && Seen.Wants("vehicles.idle-up", vehicle))
        {
            Seen.Note("vehicles.idle-up", vehicle, ((int)Spec.IdleRpm) + " to " + ((int)Result.Rpm) + " rpm");
        }
        Cap = conditions.Speed > 0 ? DrivetrainModel.SmoothCap(Cap, Result.Cap) : 1;
        if (VehicleSystemsMod.DriveLog.DebugEnabled) LogDrive(vehicle, conditions);
        if (Turbine != null)
        {
            // Gap T-1 (Framework 0.132.0): what the engine gives to other things heats and wears the turbine as driving does.
            double demand = Spec.RatedPowerKw > 0 ? (Result.EnginePowerKw + (running ? comp.LedgerExtraKw : 0)) / Spec.RatedPowerKw : 0;
            double share = EngineOutputShare();
            TurbineNow = TurbineModel.Evaluate(Turbine, demand, comp.Ambient, Condition(), share, running, comp.AirPressure);
            Evaluated(Turbine, demand, share, running, comp.AirPressure);
        }
    }

    /// <summary>The flight phase as the aircraft's own framework reports it now, read by name; null for an aircraft without a profile.</summary>
    public string? PhaseNow(VehiclePawn vehicle) => Profile?.reader?.Read(vehicle);

    void SampleAircraft(VehiclePawn vehicle, double seconds, int ticks)
    {
        Phase = Profile!.reader?.Read(vehicle);
        PhaseSpec = Profile.Phase(Phase);
        bool running = PhaseSpec?.running ?? false;
        double share = EngineOutputShare();
        // Framework 0.247.0: an engine still running gives less than its share, by its condition.
        if (Seen.On && running && VehicleSystemsMod.Settings.damagedEnginesWeaker)
        {
            (int working, int engines) = Engines();
            if (working > 0 && share < (double)working / Math.Max(1, engines) - 0.01 && Seen.Wants("vehicles.damaged-engine-weaker", vehicle))
            {
                Seen.Note("vehicles.damaged-engine-weaker", vehicle, null, null, new[] { new KeyValuePair<string, double>("share", share) });
            }
        }
        TurbineSpec spec = Turbine ?? new TurbineSpec();
        bool water = HasWater();
        TurbineSpec usable = water ? spec : dryTurbine ?? spec;
        ApplyDriveLimit(usable);
        bool hovering = running && PhaseSpec != null && PhaseSpec.hover;
        // Framework 0.918.0 (JT4): a lift system's rating is used only in a hover, and an afterburner only in a phase that opens it.
        usable.Work = hovering ? TurbineWork.Lift : TurbineWork.Forward;
        usable.AfterburnerOpen = running && PhaseSpec is { afterburner: true };
        ReactionBleedShare = running ? ReactionBleed(vehicle, hovering) : 0;
        CabinBleedShare = running && CabinBleedOn() ? Profile.cabinBleed : 0;
        // Framework 0.365.0 (docs/development/vehicle-inlet-separator.md): the intake separator while on, and a clogged inlet barrier, ask the
        // engines for more in the same way bleed air does, so they heat, wear and burn by it.
        IntakeShare = running ? comp.IntakeSeparator.ExtraDemand : 0;
        double air = comp.AirPressure;
        // What flying asks of the engines, then what else they give (Framework 0.132.0, gap T-2 and step S7): bleed air, and the
        // generator at the vehicle's last look. All of it heats and wears the turbine and burns fuel; the ledger lists it.
        // Framework 0.141.0: a phase flown on the rotors that is not a hover follows the hover figure from its authored one.
        double flying = PhaseSpec == null ? 0 : PhaseDemand(PhaseSpec, usable);
        if (running && PhaseSpec is { followsHover: true } follows && Seen.On)
        {
            string side = flying >= follows.demand ? "above" : "below";
            if (Seen.Wants("aircraft.follows-hover", vehicle, side))
            {
                Seen.Note("aircraft.follows-hover", vehicle, Phase, side, new[]
                {
                    new KeyValuePair<string, double>("demand", flying),
                    new KeyValuePair<string, double>("authored", follows.demand),
                });
            }
        }
        double shaft = running ? ShaftShare(comp.GeneratorKw) : 0;
        double demand = BleedRule.Demand(flying, BleedShare) + shaft;
        if (hovering && running && Seen.On) NoteLoadedHover(vehicle, demand);
        double condition = Condition();
        // Framework 0.372.1 (docs/development/vehicle-schematic.md, F6): outside a hover the engine's control holds it just inside its top
        // rating, so a take-off on a hot day, a worn hot section or an engine out gives less power than asked, not an engine run past every
        // limit. A hover beyond the engines stays the player's hover-limit setting's below.
        ControlHeld = false;
        if (running && !hovering)
        {
            double held = TurbineModel.HeldDemand(usable, demand, comp.Ambient, condition, share, air);
            if (held < demand)
            {
                ControlHeld = true;
                demand = held;
                flying = Math.Max(0, demand - shaft) / (1 + BleedShare);
                if (Seen.Wants("aircraft.control-held", vehicle, Phase))
                {
                    Seen.Note("aircraft.control-held", vehicle, Phase, Phase, new[] { new KeyValuePair<string, double>("demand", demand) });
                }
            }
        }
        TurbineNow = TurbineModel.Evaluate(usable, demand, comp.Ambient, condition, share, running, air);
        bool beyond = hovering && Full && TurbineNow.OverTop > 0;
        if (beyond && VehicleSystemsMod.Settings.hoverLimit == VehicleSystemsSettings.HoverLimit.WarnOnly)
        {
            // Warn only (owner's setting, 8 Nov 2026): the engine is held at its top rating, so nothing wears past it. Since Framework 0.372.1
            // just inside it (TurbineModel.HeldDemand), so the reading never lands on the line where "over every limit" begins.
            demand = TurbineModel.HeldDemand(usable, demand, comp.Ambient, condition, share, air);
            flying = Math.Max(0, demand - shaft) / (1 + BleedShare);
            TurbineNow = TurbineModel.Evaluate(usable, demand, comp.Ambient, condition, share, running, air);
        }
        Evaluated(usable, demand, share, running, air);
        FlightDemand = running ? flying : 0;
        // Framework 0.250.0: the engine left running uses a rating kept for an engine out.
        if (running && usable.EngineOut && Seen.Wants("aircraft.engine-out-rating", vehicle)
            && usable.Ratings.FirstOrDefault(r => r.Name == TurbineNow.Rating) is { EngineOutOnly: true } contingency)
        {
            Seen.Note("aircraft.engine-out-rating", vehicle, contingency.Name);
        }
        if (beyond && !hoverWarned && vehicle.Faction == Faction.OfPlayer)
        {
            hoverWarned = true;
            string key = VehicleSystemsMod.Settings.hoverLimit == VehicleSystemsSettings.HoverLimit.WarnOnly ? "PhobosVehicleSystems_MsgHoverBeyond" : "PhobosVehicleSystems_MsgHoverStrained";
            Messages.Message(key.Translate(vehicle.LabelShort.Named("VEHICLE")), vehicle, MessageTypeDefOf.CautionInput);
        }
        if (!hovering) hoverWarned = false;
        HoverWet = usable.Ratings.Any(r => r.Wet && r.Name == TurbineNow.Rating);
        if (running && HoverWet && waterTankKg > 0) comp.AddToQuantity("injectionWater", (float)(-waterKgPerSecond * seconds / waterTankKg));
        // The load here is flying's alone since Framework 0.132.0; the bleed air and the generator are the ledger's, added by the engine's
        // one picture (EngineState), so nothing is counted twice.
        Result = new DriveResult
        {
            Load = Math.Min(1, flying),
            Rpm = TurbineNow.SpeedPercent / 100 * Spec.RatedRpm,
            Cap = 1,
        };
        Cap = 1;
        double ratingFuel = usable.FuelFactorOf(TurbineNow.Rating);
        OweFuel(vehicle, running, demand, ticks, ratingFuel);
        if (usable.AfterburnerOpen && running && ratingFuel > 1 && Seen.Wants("aircraft.afterburner", vehicle, Phase))
        {
            Seen.Note("aircraft.afterburner", vehicle, TurbineNow.Rating, Phase, new[]
            {
                new KeyValuePair<string, double>("demand", demand),
                new KeyValuePair<string, double>("fuelTimes", ratingFuel),
            });
        }
    }

    /// <summary>A helicopter counts as loaded from this share of its heaviest take-off weight, for the note below.</summary>
    const double LoadedShare = 0.75;

    /// <summary>Notes what a loaded helicopter's hover asks of its rotor gearbox, sound, as a share of what it takes for as long as it likes (Framework 0.995.0).</summary>
    void NoteLoadedHover(VehiclePawn vehicle, double demand)
    {
        if (!(maxTakeoffKg > 0) || double.IsInfinity(transmissionLimit)) return;
        double share = MassKg() / maxTakeoffKg;
        if (share < LoadedShare || !Seen.Wants("aircraft.loaded-hover", vehicle)) return;
        Seen.Note("aircraft.loaded-hover", vehicle, vehicle.def.defName, null, new[]
        {
            new KeyValuePair<string, double>("ofHeaviest", share),
            new KeyValuePair<string, double>("ofGearbox", demand / transmissionLimit),
            new KeyValuePair<string, double>("air", comp.Ambient),
        });
    }

    /// <summary>What a flight phase asks of the engines now, as a share of maximum continuous: its authored demand, or the hover's.</summary>
    double PhaseDemand(FlightPhaseSpec phase, TurbineSpec spec) =>
        phase.hover ? HoverDemand(spec)
        : phase.followsHover ? TurbineModel.FollowHover(phase.demand, HoverDemand(spec), HoverDemand(spec, MaxGrossKg(), StandardAmbient, 1))
        // Framework 0.147.0: our own flight's forward phase, the hover figure times the forward-flight share.
        : phase.forwardFlight ? HoverDemand(spec) * Profile!.forwardFlightShare
        : phase.demand;

    /// <summary>Sea-level air's standard temperature, °C: where an authored flight demand holds.</summary>
    const double StandardAmbient = 15;

    /// <summary>The share of the engine's work bled off now: reaction control in a hover (more in wind) and cabin heat (derived).</summary>
    public double BleedShare => ReactionBleedShare + CabinBleedShare + IntakeShare;

    /// <summary>The reaction controls' share of it (the puffer jets, in a hover), and the cabin's (heat or air conditioning).</summary>
    public double ReactionBleedShare { get; private set; }
    public double CabinBleedShare { get; private set; }
    /// <summary>The intake's share (Framework 0.365.0): the separator while on, and a clogged inlet barrier's extra cost.</summary>
    public double IntakeShare { get; private set; }

    /// <summary>What flying asks of an aircraft's engines now, as a share of maximum continuous: its phase's demand, or its hover's; 0
    /// with them stopped. The bleed air and the generator come on top (the ledger). Derived.</summary>
    public double FlightDemand { get; private set; }

    /// <summary>The engine's control is holding an aircraft's engines just inside their top rating, outside a hover, so they give less than
    /// flying asked (Framework 0.372.1; the schematic record's F6). Derived, at the last look.</summary>
    public bool ControlHeld { get; private set; }

    /// <summary>A shaft load as a share of the engines' rated output.</summary>
    double ShaftShare(double kilowatts) => Spec.RatedPowerKw > 0 ? Math.Max(0, kilowatts) / Spec.RatedPowerKw : 0;

    bool CabinBleedOn() => Profile != null && Profile.cabinBleed > 0 && (comp.LoadActive("cabHeater") || comp.LoadActive("climateControl"));

    double ReactionBleed(VehiclePawn vehicle, bool hovering)
    {
        if (Profile == null) return 0;
        float wind = vehicle.Spawned && vehicle.Map != null ? vehicle.Map.windManager.WindSpeed : 0f;
        return BleedRule.Share(hovering, Profile.reactionControlBleed, Profile.gustBleedFactor, wind, false, 0);
    }

    double Bleed(VehiclePawn vehicle, bool hovering) =>
        Profile == null ? 0 : ReactionBleed(vehicle, hovering) + (CabinBleedOn() ? Profile.cabinBleed : 0) + comp.IntakeSeparator.ExtraDemand;

    /// <summary>Whether this hover's over-limit message has been sent (once per hover; derived, never saved).</summary>
    bool hoverWarned;

    /// <summary>
    /// Whether this engine can judge a hover: an aircraft that checks its lift at launch, or whose flight profile has a hover phase this
    /// aircraft can ever be in. Framework 0.265.2 (seen by the owner, 23 Nov 2026: an A-10 read "cannot hover"): a profile is shared, and
    /// the fixed-wing jets' vertical landing is read from the jump jet's own part, which a runway jet does not have; before, any aircraft
    /// on a profile with a hover phase was judged. Kept once the vehicle is on a map, when all its parts are there to ask.
    /// </summary>
    public bool JudgesHover
    {
        get
        {
            if (judgesHover is bool known) return known;
            bool judged = Profile != null && (Profile.liftCheckAtLaunch
                || Profile.phases.Any(phase => phase.hover && (Profile.reader?.CanReport(comp.Vehicle, phase.phase) ?? true)));
            if (comp.Vehicle.Spawned) judgesHover = judged;
            return judged;
        }
    }

    bool? judgesHover;

    /// <summary>Whether lift-off through Vehicle Framework's own launch is checked against the engines (stock rotorcraft and pods).</summary>
    public bool ChecksLiftAtLaunch => Profile != null && Profile.liftCheckAtLaunch;

    bool HasWater() => waterTankKg > 0 && comp.TryGetQuantity("injectionWater", out float water) && water > 0.001f;

    /// <summary>The demand a hover asks, as a share of maximum continuous: weight against thrust for jets, momentum theory for rotors.</summary>
    double HoverDemand(TurbineSpec spec) => HoverDemand(spec, MassKg(), comp.Ambient, comp.AirPressure);

    double HoverDemand(TurbineSpec spec, double mass, double ambient, double pressure)
    {
        double byThrust = TurbineModel.ThrustHoverDemand(spec, mass);
        if (byThrust > 0) return byThrust;
        return TurbineModel.HoverPowerNeeded(hoverAtMaxGross, mass / Math.Max(1, MaxGrossKg()), ambient, pressure);
    }

    /// <summary>The share of its engines' output left, 0 to 1: each engine by its condition with the setting on (Framework 0.247.0).</summary>
    public double WorkingEngineShare => EngineShare();

    /// <summary>Whether the aircraft can hover now: dry, only with water, or not at all; and the best margin (1 means just enough).</summary>
    public (bool dry, bool wet, double margin) HoverCheck() => HoverCheck(MassKg(), comp.Ambient, comp.AirPressure);

    /// <summary>The kilograms of fuel one unit of the tank weighs (Framework 0.140.0), so a journey's burn can be taken off the weight.</summary>
    /// <summary>Kilograms a unit of fuel weighs, from the design's full tank (FDP13: not the fitted capacity, which an extra tank enlarges).</summary>
    public double FuelKgPerUnit => comp.Vehicle.CompFueledTravel is { } fuel ? FuelMassRule.KgPerUnit(fuelKgFull, fuel.Props.fuelCapacity) : 0;

    /// <summary>The same check at another weight and in another place's air (Framework 0.140.0: the landing check at a journey's end):
    /// the destination tile's temperature and, where the engine breathes air, its pressure.</summary>
    public (bool dry, bool wet, double margin) HoverCheck(double massKg, double ambient, double pressure)
    {
        TurbineSpec spec = Turbine ?? new TurbineSpec();
        if (spec.Continuous.ThrustKn > 0 || spec.Ratings.Any(r => r.ThrustKn > 0))
        {
            ApplyDriveLimit(spec);
            (double dry, double wet) = TurbineModel.HoverMargin(spec, massKg, ambient, Condition() * EngineShare(), pressure);
            // The same thrust asks more of the engine with bleed air taken (BleedRule), so the margin shrinks by as much.
            double bled = BleedRule.Demand(1, Profile != null ? Bleed(comp.Vehicle, hovering: true) : 0);
            dry /= bled;
            wet /= bled;
            if (!HasWater()) wet = dry;
            return (dry >= 1, wet >= 1, Math.Max(dry, wet));
        }
        ApplyDriveLimit(spec);
        double needed = BleedRule.Demand(HoverDemand(spec, massKg, ambient, pressure), Profile != null ? Bleed(comp.Vehicle, hovering: true) : 0);
        double available = TurbineModel.LiftPowerAvailable(spec, ambient, Condition(), EngineShare(), pressure);
        return (available >= needed, available >= needed, available / Math.Max(0.01, needed));
    }

    double EngineShare() => EngineOutputShare();

    int UsableGears()
    {
        int gears = Spec.Gears.Length;
        float efficiency = comp.PartEfficiency("Transmission", 1f);
        if (efficiency < 0.2f) return Math.Min(2, gears);
        if (efficiency < 0.4f) return Math.Max(1, gears - 1);
        return gears;
    }

    /// <summary>The speed the vehicle was last seen moving at on a map, in metres a second, kept after it stops: what a stop's brake work reads
    /// (cross-links T4, Framework 0.123.0). Derived, never saved; 0 until it has moved.</summary>
    public double LastMovingSpeed { get; private set; }

    /// <summary>What the clutch can hold: a damaged part slips under high load (drivetrain design), and since Framework 0.123.0 (cross-links T4)
    /// a worn one too, by its wear (BrakeWearRule.ClutchHolds); the worse of the two shares multiplies.</summary>
    double ClutchCapacity()
    {
        float efficiency = comp.PartEfficiency("Clutch", 1f);
        double part = efficiency >= 0.5f ? 1 : Math.Max(0.1, efficiency / 0.5f);
        double worn = comp.TryGetQuantity("clutchWear", out float wear) ? BrakeWearRule.ClutchHolds(wear) : 1;
        return Math.Max(0.1, part * worn);
    }

    static Vector3 SubCellPosition(VehiclePawn vehicle)
    {
        VehiclePathFollower pather = vehicle.vehiclePather;
        Vector3 here = vehicle.Position.ToVector3Shifted();
        if (!pather.nextCell.IsValid || pather.nextCellCostTotal <= 0) return here;
        float progress = 1f - Mathf.Clamp01(pather.nextCellCostLeft / pather.nextCellCostTotal);
        return here + (pather.nextCell.ToVector3Shifted() - here) * progress;
    }

    /// <summary>What the tread does to the ground's grip: worn tread leaves less of it (T3, Framework 0.73.0), and tyres built for soft ground
    /// add to it the softer the going (all-terrain tyres, Framework 0.103.0). Rails, and a vehicle with no tyres or tracks system, keep it all.</summary>
    double TreadGrip(double groundGrip)
    {
        if (OwnSurface || !comp.TryGetQuantity("treadWear", out float wear)) return 1;
        // Framework 0.197.0: a node's soft-ground grip (dual wheels) adds to the fittings' factor.
        double bonus = comp.Vehicle.GetStatValue(AircraftUpgradeDefOf.Phobos_SoftGroundGripBonus);
        double worn = TreadRules.GripFactor(wear);
        double grip = worn * TreadRules.SoftGroundFactor(groundGrip, comp.Fittings.ParameterFactor(RunningGearSystem, SoftGroundGripParameter) + bonus);
        // Seen in play (Framework 0.293.0, row 35): worn tread losing grip on soft ground.
        if (worn < 1 && groundGrip < 1 && Seen.Wants("vehicles.tread-grip", comp.Vehicle))
            Seen.Note("vehicles.tread-grip", comp.Vehicle, "worn tread on soft ground", null,
                new[] { new KeyValuePair<string, double>("wear", wear), new KeyValuePair<string, double>("grip", grip) });
        return grip;
    }

    /// <summary>What rain, falling snow and ice under the wheels do to grip on a map (cross-links G5, Framework 0.113.0; WeatherGripRule): the
    /// game's own rain and snow rates, eased between weathers as the game eases them, none under a roof. Rails, and the player's "weather takes
    /// grip" setting switched off, keep it all. On the world map the tile's winter already counts in its path cost. Since Framework 0.204.0
    /// (LM2) the rain's share is the wetter of the rain falling and the ground's own wetness, so grip comes back only as the ground dries.</summary>
    double WeatherGrip(VehiclePawn vehicle)
    {
        if (OwnSurface || !VehicleSystemsMod.Settings.weatherGrip || !vehicle.Spawned || vehicle.Map == null) return 1;
        Map map = vehicle.Map;
        IntVec3 cell = vehicle.Position;
        bool open = !cell.Roofed(map);
        float ground = Phobos.Framework.Environment.MapComponent_PhobosGroundWetness.At(map, cell);
        double water = GroundWetnessRule.Underfoot(map.weatherManager.RainRate, ground, !open);
        PhobosVehicleRulesDef rules = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();
        double factor = WeatherGripRule.Factor(water, open ? map.weatherManager.SnowRate : 0,
            map.terrainGrid.TerrainAt(cell)?.IsIce == true, rules.weatherGripRain, rules.weatherGripSnow, rules.weatherGripIce);
        if (VehicleSystemsMod.StagesLog.DebugEnabled && System.Math.Abs(factor - loggedWeatherGrip) >= 0.05)
        {
            // Verbose only, and only when it moves by a twentieth: weather on grip had said nothing (the owner's verbose log, 16 Nov 2026).
            VehicleSystemsMod.StagesLog.Debug(vehicle.LabelShort + " (" + vehicle.ThingID + ") grip from the weather x" + factor.ToString("0.##") + " (rain "
                + map.weatherManager.RainRate.ToString("0.##") + ", ground wet " + ground.ToString("0.##") + ", snow " + map.weatherManager.SnowRate.ToString("0.##")
                + (open ? "" : ", under a roof") + (map.terrainGrid.TerrainAt(cell)?.IsIce == true ? ", on ice" : "") + ")");
        }
        // Seen in play (Framework 0.293.0, row 109): what took grip, by its case: ice underfoot, falling snow, falling rain.
        if (factor < 1 && Seen.On)
        {
            string? cause = map.terrainGrid.TerrainAt(cell)?.IsIce == true ? "ice" : open && map.weatherManager.SnowRate > 0f ? "snow"
                : map.weatherManager.RainRate > 0f ? "rain" : null;
            if (cause != null) Seen.Note("vehicles.weather-grip", vehicle, cause, cause);
        }
        // Seen in play (row 300): grip still short after the rain has stopped, from the wet ground alone.
        if (factor < 1 && map.weatherManager.RainRate <= 0f && ground > 0f && Seen.Wants("vehicles.wet-ground-grip", vehicle, "after-rain"))
            Seen.Note("vehicles.wet-ground-grip", vehicle, "grip short after the rain", "after-rain",
                new[] { new KeyValuePair<string, double>("wetness", ground), new KeyValuePair<string, double>("grip", factor) });
        loggedWeatherGrip = factor;
        return factor;
    }

    /// <summary>What the drive log last said (never saved): it speaks only when what holds the vehicle back changes, the cap moves by a
    /// tenth, or the clutch starts or stops slipping, so a steady drive writes nothing.</summary>
    DriveLimit loggedLimit = DriveLimit.None;
    double loggedCap = 1;
    bool loggedSlip;

    void LogDrive(VehiclePawn vehicle, DriveConditions conditions)
    {
        if (Result.Limit == loggedLimit && System.Math.Abs(Cap - loggedCap) < 0.1 && Result.ClutchSlipping == loggedSlip) return;
        loggedLimit = Result.Limit;
        loggedCap = Cap;
        loggedSlip = Result.ClutchSlipping;
        VehicleSystemsMod.DriveLog.Debug(vehicle.LabelShort + " (" + vehicle.ThingID + ") " + (conditions.Speed > 0 ? "driving" : "standing")
            + ": held by " + (Result.Limit == DriveLimit.None ? "nothing" : Result.Limit == DriveLimit.Traction ? "grip" : "power")
            + ", speed cap x" + Cap.ToString("0.##") + " (this moment x" + Result.Cap.ToString("0.##") + ")" + (Result.ClutchSlipping ? ", clutch slipping" : "")
            + "; gear " + Result.Gear + " of " + conditions.UsableGears + ", " + Result.Rpm.ToString("0") + " rpm, load " + Result.Load.ToString("0.##")
            + "; " + conditions.MassKg.ToString("0") + " kg" + (conditions.TowedMassKg > 0 ? " towing " + conditions.TowedMassKg.ToString("0") + " kg" : "")
            + ", grip " + conditions.Grip.ToString("0.##") + ", rolling " + conditions.RollingResistance.ToString("0.###") + ", grade " + conditions.Grade.ToString("0.###")
            + ", driven wheels " + conditions.DrivenWheelsWorking.ToString("0.##") + (vehicle.Spawned ? "" : " (world map)"));
    }

    /// <summary>The weather's grip factor last reported to the verbose log (never saved).</summary>
    double loggedWeatherGrip = 1;

    /// <summary>The running gear system and its soft-ground grip parameter, which a fitting moves (all-terrain tyres).</summary>
    const string RunningGearSystem = "PhobosVehicleSystem_RunningGear";
    const string SoftGroundGripParameter = "softGroundGrip";

    /// <summary>Running gear with its own surface (steel wheels on rails): the ground beneath does not touch it.</summary>
    public bool OwnSurface => !double.IsNaN(fixedRolling) && !double.IsNaN(fixedGrip);

    /// <summary>A map cell's going as a path cost: its terrain's and its snow's, the figure the ground curves read (the drive, the winch).</summary>
    public static double PathCostAt(Map map, IntVec3 cell)
    {
        double cost = map.terrainGrid.TerrainAt(cell)?.pathCost ?? 0;
        return cost + WeatherBuildupUtility.MovementTicksAddOn(map.snowGrid.GetCategory(cell));
    }

    /// <summary>
    /// "Can this pull that?" before a tow (hitch slice 3, Framework 0.104.0): the speed share this vehicle would hold at its design speed with
    /// <paramref name="towedKg"/> behind it, on the ground it stands on, from the same model and the same ground, tread and gearbox reads the
    /// drive uses (TowRule.Modelled). A forecast: hills and softer going on the way change it. The vehicle must be on a map.
    /// </summary>
    public TowVerdict ForecastTow(double towedKg, double draughtN = 0)
    {
        VehiclePawn vehicle = comp.Vehicle;
        ReadGround(vehicle, out double rolling, out double grip);
        rolling *= FlatTyreRule.RollingFactor(comp.RoleShareBelow("Wheels", FlatTyreRule.FlatBelow), RunFlats.DragPerShare(vehicle));
        grip *= TreadGrip(grip) * WeatherGrip(vehicle);
        // Framework 0.194.0: a driven rear half already on the hitch grips as the vehicle's own weight.
        (double ownKg, double behindKg) = TowRule.DrivenSplit(MassKg(), towedKg, comp.Hitch?.DrivenKilograms ?? 0);
        TowVerdict verdict = TowRule.Modelled(Spec, ownKg, behindKg, rolling, grip, comp.PartEfficiency("Wheels", 1f), UsableGears(), draughtN);
        if (VehicleSystemsMod.HitchLog.DebugEnabled)
        {
            VehicleSystemsMod.HitchLog.Debug(vehicle.LabelShort + " (" + vehicle.ThingID + ") tow forecast for " + towedKg.ToString("0") + " kg behind "
                + MassKg().ToString("0") + " kg: " + verdict.Outcome + ", speed x" + verdict.SpeedShare.ToString("0.##") + ", held by " + verdict.Limit
                + " (grip " + grip.ToString("0.##") + ", rolling " + rolling.ToString("0.###") + ")");
        }
        return verdict;
    }

    void ReadGround(VehiclePawn vehicle, out double rolling, out double grip)
    {
        if (!double.IsNaN(fixedRolling) && !double.IsNaN(fixedGrip))
        {
            // Running gear with its own surface (steel wheels on rails): the ground beneath doesn't matter.
            rolling = fixedRolling;
            grip = fixedGrip;
            return;
        }
        if (vehicle.Position != groundCell || vehicle.Map != groundMap)
        {
            groundCell = vehicle.Position;
            groundMap = vehicle.Map;
            double cost = PathCostAt(vehicle.Map, groundCell);
            groundRolling = DrivetrainModel.RollingResistanceForPathCost(cost);
            groundGrip = DrivetrainModel.GripForPathCost(cost);
        }
        rolling = groundRolling;
        grip = groundGrip;
    }

    /// <summary>
    /// The tile a moving caravan's ground is read from (Framework 0.131.0, gap D5): the one it is driving into. Vehicle Framework sets a
    /// caravan's own tile only when a leg ends, so reading that had it climb the hill it had just come off. A caravan turned back
    /// mid-leg heads for its own tile, which is then the answer.
    /// </summary>
    static PlanetTile LegTile(Vehicles.World.VehicleCaravan caravan)
    {
        PlanetTile next = caravan.vehiclePather.NextTile;
        return next.Valid ? next : caravan.Tile;
    }

    /// <summary>
    /// A caravan's ground: the tile's biome (its typical terrain and difficulty), road and snow as a path cost through the same curves
    /// a map cell uses, and the grade by hilliness (WorldGroundRules; docs/development/vehicle-world-map-design.md). Rails and
    /// other running gear with their own surface keep it. Read once per tile and in-game hour (derived, never saved).
    /// </summary>
    void WorldGround(PlanetTile tile, out double rolling, out double grade, out double grip)
    {
        int now = Find.TickManager.TicksGame;
        if (tile != worldTile || now - worldTileTick >= ElapsedRule.TicksPerHour)
        {
            worldTile = tile;
            worldTileTick = now;
            if (BiomeGround.TryRead(tile, out TileGround ground))
            {
                WorldPathCost = WorldGroundRules.PathCost(ground.TerrainPathCost, ground.BiomeDifficulty, ground.Road, ground.WinterOffset);
                // Framework 0.131.0 (gaps D3 and D4): a road keeps part of the country's grade, a railway less.
                PhobosVehicleRulesDef rules = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();
                bool rails = !double.IsNaN(fixedRolling) && !double.IsNaN(fixedGrip);
                worldGrade = WorldGroundRules.Grade((int)ground.Hilliness, ground.Road, rails, rules.roadGradeFactor, rules.railGradeFactor);
                WorldGroundRead = ground;
            }
            else
            {
                WorldPathCost = 2;
                worldGrade = 0;
                WorldGroundRead = null;
            }
        }
        rolling = DrivetrainModel.RollingResistanceForPathCost(WorldPathCost);
        grip = DrivetrainModel.GripForPathCost(WorldPathCost);
        grade = worldGrade;
        if (!double.IsNaN(fixedRolling) && !double.IsNaN(fixedGrip))
        {
            rolling = fixedRolling;
            grip = fixedGrip;
        }
    }

    PlanetTile worldTile = PlanetTile.Invalid;
    int worldTileTick = -1;
    double worldGrade;

    /// <summary>The caravan tile's path cost as last read, for the dev log and the Systems tab.</summary>
    public double WorldPathCost { get; private set; } = 2;

    /// <summary>The caravan tile's ground as last read (null off the world map or before the first read), for the dev log.</summary>
    public TileGround? WorldGroundRead { get; private set; }

    /// <summary>The shaft power the engine gives now, kW (Framework 0.130.0, step S1): driving's, or standing work's when work turns the
    /// engine (the drive sample knows nothing of that), and the ledger's.</summary>
    /// <summary>The grade a caravan met at the last sample (Framework 0.251.0), a share: negative downhill. 0 off the world map.</summary>
    public double LegGradeNow { get; private set; }

    public double ShaftKwNow(EngineState engine, bool withWork = true) =>
        (engine.Why == EngineWhy.Working ? (withWork ? comp.WorkPowerShare * Spec.RatedPowerKw : 0) : Math.Max(0, Result.EnginePowerKw))
        + Math.Max(0, engine.AccessoryShare) * Spec.RatedPowerKw;

    /// <summary>The fuel power the engine burns now for that shaft power, kW: the one figure the fuel burn and the Engineer line both read
    /// (step S1). The loads cost only what they add on the Willans line, a kilowatt over the indicated efficiency, with friction counted
    /// once; before 0.130.0 they were priced at rated-power fuel, friction and all, about 15 % too much.</summary>
    /// <param name="withWork">Whether standing work's own power is counted: not in the fuel sum for work that burns a rate of its own.</param>
    public double FuelKwNow(EngineState engine, bool withWork = true) =>
        // Framework 0.251.0: on a descent's overrun the fuel is cut off (a piston engine) or held at idle (a turbine); gravity pays the loads.
        engine.Why != EngineWhy.Working && Result.Overrun ? Result.FuelPowerKw
        : DrivetrainModel.FuelPowerKw(Spec, ShaftKwNow(engine, withWork), engine.Why == EngineWhy.Working ? engine.Rpm : Result.Rpm);

    /// <summary>The fuel power at the nominal cruise, kW, that the author's rate stands for (Framework 0.131.0): the cruise's own, with the
    /// standing loads a rated figure already includes (a water pump), so that a cruise with nothing extra on burns the author's rate.</summary>
    public double NominalCruiseFuelKw =>
        Math.Max(0.1, DrivetrainModel.FuelPowerKw(Spec, cruiseEngineKw + comp.BaselineShaftKwAt(CruiseRpm), CruiseRpm));

    double CruiseRpm => Math.Max(cruiseRpm, Spec.IdleRpm);

    /// <summary>The fuel at the nominal cruise with these extra loads on, as a share of the nominal cruise (Framework 0.130.0, step S6): what
    /// the world map's range puts on Vehicle Framework's rate when the fuel follows the model. 1 with nothing extra on.</summary>
    public double CruiseFuelShare(double extraShare) =>
        DrivetrainModel.FuelPowerKw(Spec, cruiseEngineKw + comp.BaselineShaftKwAt(CruiseRpm) + Math.Max(0, extraShare) * Spec.RatedPowerKw, CruiseRpm)
        / NominalCruiseFuelKw;

    /// <summary>When the player lets fuel follow the model, or a fitting or tune changes what the engine burns: the difference between
    /// that and Vehicle Framework's own use (full rate moving, half idling), burned or given back over the hours that passed. Normalised
    /// so a nominal cruise matches.</summary>
    public void ApplyFuel(double hours)
    {
        if (IsAircraft)
        {
            ApplyAircraftFuel();
            return;
        }
        bool followsModel = VehicleFittings.FuelFollowsModel;
        // A stage's fuel factor joins the fittings' (Framework 0.123.0: a clogged air filter, cross-links G8).
        double tuned = comp.Fittings.TunedFuelFactor * comp.EngineFuelFactor;
        if (!Full || !Ground || hours <= 0) return;
        CompFueledTravel? fuel = comp.Vehicle.CompFueledTravel;
        // Framework 0.251.0: an electric drive puts a descent back into its pack, after its losses. Whatever the fuel setting: it is part of
        // descents, not of load-dependent fuel (fault-read 25 Nov 2026, E5).
        if (fuel != null && fuel.Props.electricPowered && Result.RegenKw > 0)
        {
            PhobosVehicleRulesDef rules = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();
            double share = Result.RegenKw * DescentRule.RegenEfficiency * hours / Math.Max(1, rules.tractionPackKilowattHours);
            VehicleFuel.GiveBack(comp.Vehicle, (float)(share * fuel.FuelCapacity), FuelUse.Engine, comp);
            if (Seen.Wants("vehicles.descent-regen", comp.Vehicle)) Seen.Note("vehicles.descent-regen", comp.Vehicle, Result.RegenKw.ToString("0") + " kW");
        }
        // Framework 0.397.0: a halted convoy running its engines on the world map (CaravanIdling). Vehicle Framework burns nothing for a caravan
        // that stands, so its idle is ours to burn, as Vehicle Framework would burn it idling on a map, whatever the fuel setting.
        bool idleOffMap = !comp.Vehicle.Spawned && comp.EngineRunningRaw && !comp.Moving;
        if (!followsModel && tuned == 1 && !idleOffMap) return;
        // Standing work turns the engine with nobody driving (Framework 0.131.0): the model burns for it too, where the work says it may
        // and the fuel follows the model; otherwise the work burns its own fixed rate, as before.
        bool working = comp.WorkTurningEngine && followsModel && comp.WorkFuelFromModel;
        if (fuel == null || fuel.Props.electricPowered || !(comp.EngineRunningRaw || working)) return;
        // On a map Vehicle Framework burns its daily rate while moving and half of it idling; on the world map its own per-tick world
        // rate (with the author's world multiplier) while the caravan moves, and nothing while it stands. With nobody at the controls
        // it burns nothing.
        bool onMap = comp.Vehicle.Spawned;
        double vfPerHour = onMap ? fuel.FuelEfficiency / 24.0 : FuelRules.WorldPerHour(fuel.ConsumptionRateWorldPerTick, ElapsedRule.TicksPerHour);
        double vfShare = !comp.EngineRunningRaw ? 0 : comp.Moving ? 1 : onMap ? FuelRateRule.FrameworkIdleShare : 0;
        // The ledger's shaft power is burned with the drive's, on the same Willans line (step S1).
        double modelShare = FittingRule.TunedFuelShare(followsModel ? FuelKwNow(comp.Engine, comp.WorkFuelFromModel) / NominalCruiseFuelKw
            : idleOffMap ? FuelRateRule.FrameworkIdleShare : vfShare, tuned);
        double perHour = FuelRules.ExtraPerHour(vfPerHour, vfShare, modelShare);
        // Step S2 (Framework 0.130.0): through the one fuel service, so the vehicle can say what it burns and why.
        if (perHour > 0) VehicleFuel.Burn(comp.Vehicle, (float)(perHour * hours), FuelUse.Engine, comp);
        else if (perHour < 0) VehicleFuel.GiveBack(comp.Vehicle, (float)(-perHour * hours), FuelUse.Engine, comp);
    }

    // ---- Aircraft fuel (Framework 0.132.0, gap T-3; docs/development/vehicle-altitude-and-turbines.md) ----

    /// <summary>A sample older than this many ticks is stale: nothing is owed for the gap, and the tank's loss across it is not read (an
    /// aircraft back from a flight between tiles, a load).</summary>
    const int MaxFuelGapTicks = 600;

    /// <summary>What the tank may lose to everything else beyond its frameworks' own rates before it stops counting as engine fuel
    /// (authored: a twentieth over, for rounding).</summary>
    const double SeenFuelMargin = 1.05;

    /// <summary>Whether this aircraft's fuel follows its engines: the player's own, with the setting on and the full model.</summary>
    public bool AircraftFuelFollows => IsAircraft && Full && VehicleSystemsMod.Settings.aircraftFuel && comp.Vehicle.Faction == Faction.OfPlayer
        && comp.Vehicle.CompFueledTravel is { } fuel && !fuel.Props.electricPowered;

    /// <summary>Whether the last look set this aircraft's fuel on a map to what its engines owed (derived; the fuel line reads it).</summary>
    public bool MapFuelFollowed { get; private set; }

    double fuelOwed, owedTicks, othersAtMost;
    float fuelSeen = -1f;
    int fuelSeenTick = -1;

    double MaxFuelDemand => Turbine?.TopShare ?? 1;

    double WearFuel => Turbine == null ? 1
        : TurbineModel.WearFuelFactor(Condition(), PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().turbineWearFuelPenalty) * TrimFuel();

    /// <summary>What holding a lopsided twin jet straight adds to its fuel (Framework 0.248.0; AirCombatRule.LopsidedThrustFuel): 1 for anything
    /// but a twin with a yaw figure, or with the lopsided-thrust setting off.</summary>
    double TrimFuel()
    {
        if (!VehicleSystemsMod.Settings.lopsidedThrust || comp.Props.loadout is not { engineOutYaw: > 0f } loadout) return 1;
        // Framework 0.254.0: any number of engines, by where each sits (a four-engined aircraft by wing).
        double factor = AirCombatRule.LopsidedThrustFuel(loadout.engineOutYaw, ThrustAsymmetry());
        if (factor > 1 && Seen.Wants("aircraft.lopsided-fuel", comp.Vehicle))
        {
            Seen.Note("aircraft.lopsided-fuel", comp.Vehicle, null, null, new[] { new KeyValuePair<string, double>("factor", factor) });
        }
        return factor;
    }

    /// <summary>
    /// What flying between tiles burns against the author's rate: 1 with the engines in good order and nothing switched on, more with a
    /// worn hot section, cabin air and what the generator carries. Vehicle Framework reads the figure this goes into both to burn the
    /// fuel and to say how far the aircraft can reach, so the two always agree.
    /// </summary>
    public double WorldFlightFuelShare()
    {
        if (Profile?.Phase(Profile.worldFuelPhase) is not { demand: > 0 } cruise) return 1;
        // Framework 0.918.0 (JT10): a dash asks its own phase's demand and burns the afterburner's fuel, whether or not the rest of the fuel
        // follows the engines: the speed is never free.
        FlightPhaseSpec? dash = comp.Vehicle.GetComp<CompPhobosFlight>() is { Dashing: true } ? Profile.Phase(PhaseReader_OwnFlight.Dash) : null;
        if (!AircraftFuelFollows) return dash == null ? 1 : DashFuelFactor();
        double demand = BleedRule.Demand((dash ?? cruise).demand, CabinBleedOn() ? Profile.cabinBleed : 0) + ShaftShare(comp.CruiseGeneratorKw());
        return TurbineModel.FuelShare(Spec.IdleFuelShare, demand, cruise.demand, MaxFuelDemand, WearFuel) * PhaseFuelFactor(dash);
    }

    /// <summary>What a dash burns between tiles for the same time, against her cruise (Framework 0.918.0): the figure her button shows.</summary>
    public double DashFuelFactor()
    {
        if (Profile?.Phase(Profile.worldFuelPhase) is not { demand: > 0 } cruise || Profile.Phase(PhaseReader_OwnFlight.Dash) is not { } dash) return 1;
        return TurbineModel.FuelShare(Spec.IdleFuelShare, dash.demand, cruise.demand, MaxFuelDemand, 1) * PhaseFuelFactor(dash);
    }

    /// <summary>What a phase's fuel is multiplied by for the rating it runs at (Framework 0.918.0): the afterburner's where it is open.</summary>
    double PhaseFuelFactor(FlightPhaseSpec? phase)
    {
        if (phase is not { afterburner: true } || Turbine == null) return 1;
        double most = 1;
        foreach (TurbineRating rating in Turbine.Ratings) if (rating.ForwardOnly) most = Math.Max(most, rating.FuelFactor);
        return most;
    }

    /// <summary>
    /// How hot she is from behind now, against full power without an afterburner (Framework 0.931.0, JS6; <see cref="SignatureRule.Heat"/>): by the fuel her
    /// phase burns, over a map or between tiles, and by the open flame where the afterburner is. 0 with the engines stopped, 1 for one with no turbine model.
    /// </summary>
    public double HeatBehind()
    {
        if (Turbine == null || Profile == null) return 1;
        bool overMap = comp.Vehicle.Spawned;
        if (overMap && !comp.EngineRunningRaw) return 0;
        CompPhobosFlight? flight = comp.Vehicle.GetComp<CompPhobosFlight>();
        FlightPhaseSpec? open = flight == null ? null : overMap ? (flight.Afterburning ? Profile.Phase(PhaseReader_OwnFlight.Afterburner) : null)
            : flight.Dashing ? Profile.Phase(PhaseReader_OwnFlight.Dash) : null;
        double demand = open?.demand ?? (overMap ? FlightDemand : Profile.Phase(Profile.worldFuelPhase)?.demand ?? 1);
        double factor = PhaseFuelFactor(open);
        return SignatureRule.Heat(TurbineModel.FuelShare(Spec.IdleFuelShare, demand, 1, MaxFuelDemand, 1) * factor, factor > 1);
    }

    /// <summary>The factor the last look carried a flight mod's own on-map rate by (derived, never saved; the seen-in-play note reads it).</summary>
    double flatRateFactor = 1;

    /// <summary>
    /// The fuel a second its engines burn on a map in a named phase of its flight profile (Framework 0.876.0, for an attack run's fuel check):
    /// by the phase's authored demand, as <see cref="OweFuel"/> charges; a hover, which has none, by what it asks at her weight now (Framework 0.918.0).
    /// Vehicle Framework's own rate where the engines' burn does not follow the model, the phase is not the profile's, or a flight mod's rate cannot be read.
    /// </summary>
    public double MapFuelPerSecond(VehiclePawn vehicle, string? phase)
    {
        if (vehicle.CompFueledTravel is not { } fuel) return 0;
        double plain = fuel.ConsumptionRatePerTickRaw * 60.0;
        if (!AircraftFuelFollows || Profile?.Phase(phase) is not { } spec || (spec.demand <= 0 && !spec.hover)) return plain;
        double perTick = MapFuelPerTick(vehicle, fuel);
        FlightPhaseSpec? reference = Profile.Phase(Profile.mapFuelPhase.NullOrEmpty() ? Profile.worldFuelPhase : Profile.mapFuelPhase);
        if (double.IsNaN(perTick) || reference == null || reference.demand <= 0) return plain;
        // An estimate, by the phase's authored demand: what the engines really ask moves with her weight and the air.
        double demand = spec.hover && Turbine != null ? HoverDemand(Turbine) : spec.demand;
        return perTick * 60.0 * TurbineModel.FuelShare(Spec.IdleFuelShare, demand, reference.demand, MaxFuelDemand, WearFuel) * PhaseFuelFactor(spec);
    }

    /// <summary>The fuel the flight framework itself burns each tick while flying on a map (the author's on-map rate), or Vehicle
    /// Framework's own for an aircraft with none; NaN when the profile names a place for it that cannot be read.</summary>
    double MapFuelPerTick(VehiclePawn vehicle, CompFueledTravel fuel)
    {
        // Vehicle Framework's own rate already carries its upgrades and the player's setting.
        if (Profile!.mapFuelRateMember.NullOrEmpty()) return fuel.ConsumptionRatePerTickRaw;
        float own = PhaseReader_Members.Number(vehicle, Profile.mapFuelRateMember!);
        if (float.IsNaN(own) || own <= 0f) return double.NaN;
        // A flight mod's own rate is a flat figure that no upgrade moves, so an upgrade that burns more (the Harrier's plasteel armour,
        // 20 Nov 2026) was handed back as someone else's burn. It is carried by however far Vehicle Framework's rate for this aircraft
        // stands from its Def's, so any author's fuel upgrade, or the player's own setting, moves the engines' burn on a map as it
        // already moves it between tiles; no upgrade is read by name (docs/development/vehicle-altitude-and-turbines.md).
        flatRateFactor = FuelRateRule.RateFactor(fuel.FuelEfficiency, fuel.Props.fuelConsumptionRate);
        return own * flatRateFactor;
    }

    /// <summary>Adds what the engines owe for the ticks this sample stands for, on a map: the author's on-map rate holds while flying
    /// about in good order, and a hover, a climb, an idle, the loads and a worn engine move it from there.</summary>
    void OweFuel(VehiclePawn vehicle, bool running, double demand, int ticks, double ratingFuel)
    {
        if (!running || ticks <= 0 || !vehicle.Spawned || !AircraftFuelFollows) return;
        CompFueledTravel fuel = vehicle.CompFueledTravel;
        double perTick = MapFuelPerTick(vehicle, fuel);
        FlightPhaseSpec? reference = Profile!.Phase(Profile.mapFuelPhase.NullOrEmpty() ? Profile.worldFuelPhase : Profile.mapFuelPhase);
        if (double.IsNaN(perTick) || reference == null || reference.demand <= 0) return;
        fuelOwed += perTick * ticks * TurbineModel.FuelShare(Spec.IdleFuelShare, demand, reference.demand, MaxFuelDemand, WearFuel) * ratingFuel;
        owedTicks += ticks;
        // The most everything else can have burned meanwhile: the flight framework's rate and Vehicle Framework's own.
        othersAtMost += ticks * SeenFuelMargin * ((Profile.mapFuelRateMember.NullOrEmpty() ? 0 : perTick) + fuel.ConsumptionRatePerTickRaw);
    }

    /// <summary>
    /// Settles an aircraft's fuel on a map: what its engines owed since the last look, less what the tank is seen to have lost to
    /// everything else meanwhile (Vehicle Framework's burn, the flight framework's), burned or handed back. Reading the tank rather
    /// than each framework's rules means a framework that changes when it burns is never charged twice. Our own burns are told to
    /// <see cref="NoteOwnFuel"/>, so they never count as someone else's.
    /// </summary>
    void ApplyAircraftFuel()
    {
        VehiclePawn vehicle = comp.Vehicle;
        CompFueledTravel? fuel = vehicle.CompFueledTravel;
        double owed = fuelOwed, ticks = owedTicks, atMost = othersAtMost;
        fuelOwed = 0;
        owedTicks = 0;
        othersAtMost = 0;
        MapFuelFollowed = false;
        if (fuel == null) return;
        int now = Find.TickManager.TicksGame;
        bool fresh = fuelSeenTick >= 0 && now - fuelSeenTick <= MaxFuelGapTicks;
        float before = fuelSeen;
        fuelSeen = fuel.Fuel;
        fuelSeenTick = now;
        if (!fresh || ticks <= 0 || !vehicle.Spawned || !AircraftFuelFollows) return;
        bool leaking = fuel.FuelLeaking;
        double seen = Math.Min(Math.Max(0, before - fuel.Fuel), atMost);
        double extra = TurbineModel.FuelCorrection(owed, seen, leaking);
        // What the frameworks burned counts as the engine's on the fuel line, with our correction to it.
        comp.FuelLog.Note(FuelUse.Engine, leaking ? Math.Min(seen, owed) : seen);
        if (extra > 0) VehicleFuel.Burn(vehicle, (float)extra, FuelUse.Engine, comp);
        else if (extra < 0) VehicleFuel.GiveBack(vehicle, (float)-extra, FuelUse.Engine, comp);
        MapFuelFollowed = true;
        if (Math.Abs(flatRateFactor - 1) > 0.001 && Seen.Wants("vehicles.aircraft-fuel-upgrade", vehicle))
            Seen.Note("vehicles.aircraft-fuel-upgrade", vehicle, "the flight mod's own rate carried by Vehicle Framework's "
                + fuel.FuelEfficiency.ToString("0.#") + " against its Def's " + fuel.Props.fuelConsumptionRate.ToString("0.#"),
                values: new List<KeyValuePair<string, double>> { new("factor", flatRateFactor) });
        if (SeenInPlay.On && Math.Abs(extra) > 0.0005) Seen.Note("vehicles.aircraft-fuel", vehicle, (Phase ?? "?")
            // Amounts, not a ratio (Framework 0.136.1): at lift-off nothing else had burned yet, and the ratio read "x48944".
            + ": engines owed " + owed.ToString("0.###") + ", others burned " + seen.ToString("0.###"));
    }

    /// <summary>Our own code burned this much of the tank (negative: gave it back), so it is not something the tank lost to anyone else.</summary>
    public void NoteOwnFuel(float burned)
    {
        if (fuelSeenTick >= 0) fuelSeen -= burned;
    }
}
