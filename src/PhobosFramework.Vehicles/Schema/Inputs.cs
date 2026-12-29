using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A number a flow or a derived quantity reads from the vehicle itself: its engine, drive, electrics, flight. Subclass it in any mod and name
/// it in XML with Class="Namespace.ClassName". Since Framework 0.625.0 a kind of the core's <see cref="MachineInput"/> (the one systems model,
/// docs/development/machine-systems.md), which also carries the inputs any machine has (a constant, a parameter, the air, a quantity). On a
/// machine that is no vehicle it reads 0.
/// </summary>
public abstract class VehicleSystemInput : MachineInput
{
    protected sealed override float Raw(MachineContext context) => context is SystemContext vehicle ? Raw(vehicle) : 0f;

    protected abstract float Raw(SystemContext context);
}

/// <summary>
/// How well the air around the vehicle carries heat away, as a share of sea level's (Framework 0.132.0): 1 at the sea, less in the thin
/// air of high country (0.86 at 1,500 m), 1 with the player's thin-air setting off. A radiator's flow multiplies by it.
/// </summary>
public class Input_AirCooling : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Comp.AirCooling;
}

/// <summary>
/// The temperature oil settles at with no coolant to follow (a gas turbine, an air-cooled engine): the air while the engine is off,
/// running, from <c>idleCelsius</c> at no load to <c>fullCelsius</c> at full load.
/// </summary>
public class Input_OilWithoutCoolant : VehicleSystemInput
{
    public float idleCelsius = 55f;
    public float fullCelsius = 95f;

    protected override float Raw(SystemContext context) =>
        (float)DriveHeatRules.OilTargetWithoutCoolant(context.Comp.EngineRunning, context.Comp.Ambient, context.Comp.EngineLoad, idleCelsius, fullCelsius);
}

/// <summary>
/// The share of a gearbox's full-work heat being made now: 0 with the engine off, <c>stopped</c> standing with it running; on the move
/// <c>flatOut</c> without the drivetrain model, and with it from <c>cruising</c> at no load to <c>flatOut</c> at full load.
/// </summary>
public class Input_GearboxWork : VehicleSystemInput
{
    public float stopped = 0.1f;
    public float cruising = 0.7f;
    public float flatOut = 1f;

    protected override float Raw(SystemContext context)
    {
        Powertrain? train = context.Comp.Powertrain;
        return (float)DriveHeatRules.GearboxWork(context.Comp.EngineRunning, context.Comp.Moving, train != null && train.Full && train.Ground,
            context.Comp.EngineLoad, stopped, cruising, flatOut);
    }
}

/// <summary>Whether the engine is running: the vehicle is drafted (or its caravan is moving, or it is flying) with fuel aboard.</summary>
public class Input_EngineRunning : VehicleSystemInput
{
    public float running = 1f;
    public float off;
    protected override float Raw(SystemContext context) => context.Comp.EngineRunning ? running : off;
}

/// <summary>
/// How hard the engine works, 0 to 1: 0 off, 0.5 idling, 1 moving or flying. It follows Vehicle Framework's own fuel use, which
/// burns half as much idling.
/// </summary>
public class Input_EngineLoad : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Comp.EngineLoad;
}

/// <summary>
/// Engine speed in rpm from the drivetrain or turbine model, times a <c>multiplier</c> (an alternator's pulley ratio, 2.5 in Delco
/// Remy's example). Without a model it reads <c>idle</c> or <c>cruise</c> while the engine runs, and 0 when it is off.
/// </summary>
public class Input_EngineRpm : VehicleSystemInput
{
    public float multiplier = 1f;
    public float idle = 800f;
    public float cruise = 2000f;
    /// <summary>The alternator's speed instead of the engine's (check C4, Framework 0.129.1): times the engine's own alternator ratio where
    /// the vehicle has a drivetrain, otherwise times <see cref="multiplier"/>.</summary>
    public bool alternatorSpeed;

    protected override float Raw(SystemContext context)
    {
        float rpm = context.Comp.EngineRpm(idle, cruise);
        return alternatorSpeed && context.Comp.Powertrain is { } train ? rpm * (float)train.AlternatorRatio : rpm * multiplier;
    }
}

/// <summary>
/// The engine's rated power in kW, from the drivetrain model (Framework 0.243.0): a running engine's own electronics grow with its size, so a
/// dirtbike's draw far less than a truck's. Without a model it reads 100, so a figure written for an ordinary car is used as written.
/// </summary>
public class Input_RatedPower : VehicleSystemInput
{
    /// <summary>What it reads with no drivetrain model, kW.</summary>
    public const float Unknown = 100f;

    protected override float Raw(SystemContext context) =>
        context.Comp.Powertrain is { } train && train.Spec.RatedPowerKw > 0 ? (float)train.Spec.RatedPowerKw : Unknown;
}

/// <summary>
/// What the service brakes take on a descent (Framework 0.251.0; docs/development/world-elevation-and-descents.md): the drivetrain model's
/// overrun, as the power they absorb in kW, or as how fast it warms them in degrees C an hour, by the vehicle's (and any trailer's) mass. 0 off
/// a descent, without a full ground model, or on a local map, where the ground is level.
/// </summary>
public class Input_BrakeHeat : VehicleSystemInput
{
    public enum Reading
    {
        Kilowatts,
        DegreesPerHour,
    }

    public Reading reading = Reading.DegreesPerHour;

    protected override float Raw(SystemContext context)
    {
        if (context.Comp.Powertrain is not { Full: true, Ground: true } train || !train.Result.Overrun) return 0f;
        double kw = train.Result.BrakeKw;
        if (reading == Reading.Kilowatts) return (float)kw;
        // The player's setting (Framework 0.251.0): off, descents wear the brakes but never heat them.
        return VehicleSystemsMod.Settings.brakeFade ? (float)Phobos.Framework.Vehicles.Rules.DescentRule.HeatPerHour(kw, train.LastTrainKg) : 0f;
    }
}

/// <summary>How hard the power steering is working now, 0 to 1 (Framework 0.249.0): the vehicle's own reading, from turning and speed.</summary>
public class Input_SteeringWork : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Comp.SteeringWork;
}

/// <summary>
/// How much electricity the engine needs to run, against a modern electronically controlled one (Framework 0.249.0): its Def's
/// <c>electronicsShare</c>, a quarter or so on an old mechanical diesel. 1 without a drivetrain model.
/// </summary>
public class Input_EngineElectronics : VehicleSystemInput
{
    protected override float Raw(SystemContext context)
    {
        float share = context.Comp.Powertrain is { } train ? (float)train.ElectronicsShare : 1f;
        if (share < 1f && context.Comp.EngineRunning && Seen.Wants("vehicles.engine-electronics", context.Vehicle))
        {
            Seen.Note("vehicles.engine-electronics", context.Vehicle, share.ToStringPercent() + " of a modern engine's");
        }
        return share;
    }
}

/// <summary>
/// The heat the cab's heater core takes from the coolant now, as a share of the engine's full-load heat (Framework 0.243.0; the owner's
/// report of 23 Nov 2026): the system's <c>heaterCoreKw</c> over the drivetrain model's full-load heat, so a flow scaled by
/// <c>heatAtFullLoad</c> takes that many kilowatts. 0 without a full ground model, which has no figure to set it against.
/// </summary>
public class Input_HeaterCore : VehicleSystemInput
{
    public string kilowattsParameter = "heaterCoreKw";

    protected override float Raw(SystemContext context)
    {
        if (context.Comp.Powertrain is not { Full: true, Ground: true } train || train.FullLoadHeatKw <= 0) return 0f;
        float share = (float)(context.Parameter(kilowattsParameter) / train.FullLoadHeatKw);
        if (share > 0f && context.Comp.EngineRunning && Seen.Wants("vehicles.heater-core", context.Vehicle))
        {
            Seen.Note("vehicles.heater-core", context.Vehicle, context.Parameter(kilowattsParameter).ToString("0") + " kW at full heat");
        }
        return share;
    }
}

/// <summary>Engine heat into the coolant as a share of full-load heat, from the drivetrain model; without one, the engine load.</summary>
public class Input_EngineHeat : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Comp.EngineHeatShare();
}

/// <summary>Power at the driven wheels in kW (0 without a drivetrain), for a gearbox's losses.</summary>
public class Input_DrivePower : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Comp.DrivePowerKw();
}

/// <summary>A reading from the turbine model: temperature, degrees over the continuous or top limit, spool speed, hot-section life
/// used per hour, demand, or engines out.</summary>
public class Input_Turbine : VehicleSystemInput
{
    public enum Reading
    {
        Temperature,
        OverContinuous,
        OverTop,
        SpeedPercent,
        LifePerHour,
        Demand,
        EnginesOut,
        /// <summary>How far demand exceeds the rotor drive's limit (demand ÷ limit − 1; −1 with no limit).</summary>
        OverTorque,
    }

    public Reading reading = Reading.Temperature;

    protected override float Raw(SystemContext context)
    {
        Powertrain? train = context.Comp.Powertrain;
        if (train?.Turbine == null)
        {
            return reading switch
            {
                Reading.Temperature => context.Comp.Ambient,
                Reading.OverContinuous or Reading.OverTop => -1000f,
                Reading.OverTorque => -1f,
                Reading.EnginesOut => train == null ? 0f : EnginesOut(train),
                _ => 0f,
            };
        }
        TurbineState state = train.TurbineNow;
        return reading switch
        {
            Reading.Temperature => (float)state.Temperature,
            Reading.OverContinuous => (float)state.OverContinuous,
            Reading.OverTop => (float)state.OverTop,
            Reading.SpeedPercent => (float)state.SpeedPercent,
            // Past a rating's time limit the hot section wears faster (Framework 0.110.0, avionics L1).
            Reading.LifePerHour => context.Comp.EngineRunning
                ? (float)(TurbineModel.LifePerHour(state.OverContinuous)
                    * RatingLimitRule.LifeFactor(train.OverRatingLimit, PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().ratingOverLimitLifeFactor))
                : 0f,
            Reading.Demand => (float)state.Demand,
            Reading.EnginesOut => EnginesOut(train),
            Reading.OverTorque => context.Comp.EngineRunning ? (float)state.OverTorque : -1f,
            _ => 0f,
        };
    }

    static float EnginesOut(Powertrain train)
    {
        (int working, int engines) = train.Engines();
        return engines - working;
    }
}

/// <summary>
/// How fast a turbine's compressor fouls now, per hour (Framework 0.300.0; CompressorFoulingRule): while its engine runs, faster on rough
/// ground in step with the loadout's intake exposure (the figure step 10's grit rule reads); nothing with the engine stopped or the setting
/// off. Off the map (a world flight) the ground counts as paving.
/// </summary>
public class Input_CompressorFouling : VehicleSystemInput
{
    protected override float Raw(SystemContext context)
    {
        CompPhobosVehicleSystems comp = context.Comp;
        if (!VehicleSystemsMod.Settings.compressorFouling || !comp.EngineRunning) return 0f;
        PhobosVehicleRulesDef rules = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();
        // Framework 0.365.0: an intake separator on keeps half the rough ground's share out.
        return (float)CompressorFoulingRule.PerHour(rules.compressorFoulingPerHour, rules.compressorFoulingRoughFactor,
            StripDebris.RoughShare(comp.Vehicle) * comp.IntakeSeparator.Reaching, comp.Props.loadout?.intakeDebris ?? 0f);
    }
}

/// <summary>
/// The dust an inlet barrier filter stops, as the share of rough ground under its running aircraft (Framework 0.365.0;
/// docs/development/vehicle-inlet-separator.md, IS4): 0 with no barrier fitted, the engines stopped, or the "Intake separators" setting off.
/// </summary>
public class Input_BarrierDust : VehicleSystemInput
{
    protected override float Raw(SystemContext context)
    {
        CompPhobosVehicleSystems comp = context.Comp;
        if (!VehicleSystemsMod.Settings.intakeSeparators || !comp.EngineRunning) return 0f;
        if (comp.Vehicle.GetStatValue(AircraftUpgradeDefOf.Phobos_InletBarrierLoss) <= 0f) return 0f;
        return (float)StripDebris.RoughShare(comp.Vehicle);
    }
}

/// <summary>A diesel-electric's traction motors: their pull ÷ their continuous rating (above 1 they heat), 0 without a rating.</summary>
public class Input_TractionLoad : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => (float)(context.Comp.Powertrain?.TractionMotorLoad ?? 0);
}

/// <summary>Whether the vehicle is moving. <c>stoppedBonusStat</c>, when named, adds the vehicle's value of that stat to <c>stopped</c>, never
/// past <c>moving</c>: a fan that moves air through a parked vehicle's radiator as driving would (owner, 12 Nov 2026, the generator set's
/// heavy-duty fan). The stat defaults to 0, so a vehicle without such an upgrade is unchanged.</summary>
public class Input_Moving : VehicleSystemInput
{
    public float stopped;
    public float moving = 1f;
    public Vehicles.VehicleStatDef? stoppedBonusStat;

    protected override float Raw(SystemContext context)
    {
        if (context.Comp.Moving) return moving;
        if (stoppedBonusStat == null) return stopped;
        return System.Math.Min(moving, stopped + context.Vehicle.GetStatValue(stoppedBonusStat));
    }
}

/// <summary>
/// 1 while the vehicle drives through darkness with no headlights on (cross-links round three, G9; Framework 0.106.0): it is on a map,
/// moving, its headlights (if it has any) are not switched on, and the light on its own cell, as the game's light grid gives it, is below
/// <c>darkBelow</c> (0.3 is the game's own line between dark and lit). Lit roads, lamps and day cost nothing. Read on the rare tick.
/// Since Framework 0.123.0 it is read for other factions' vehicles too (the light tier's quantities): theirs burn their lights at night
/// while they move, so only one with no headlights at all is slowed.
/// </summary>
public class Input_DarkDriving : VehicleSystemInput
{
    public float darkBelow = 0.3f;

    protected override float Raw(SystemContext context)
    {
        Vehicles.VehiclePawn vehicle = context.Vehicle;
        if (!vehicle.Spawned || !context.Comp.MovingNow) return 0f;
        // A trailer has no driver to slow: the vehicle towing it is the one that sees the way (Framework 0.133.0).
        if (context.Comp.IsTrailer) return 0f;
        if (context.Comp.Beams.On) return 0f;
        return vehicle.Map.glowGrid.GroundGlowAt(vehicle.Position) < darkBelow ? 1f : 0f;
    }
}

/// <summary>
/// The driver (cross-links round three, G1 with G2; Framework 0.113.0): their fitness to drive, 0 to 1 (<see cref="DriverRule"/>: the game's
/// consciousness, sight and manipulation, and whether they are tired), or 1 while they are tired. The fittest person in a driving seat
/// counts, as the one at the wheel; with nobody there (a trailer, an autonomous vehicle, an empty one) or the engine off it reads fit and
/// rested. Read on the rare tick from the game's own cached capacities. Since Framework 0.123.0: someone in a mental break is passed over
/// (Vehicle Framework already lets nobody in a break drive, VehicleRoleHandler.CanOperateRole, so a vehicle whose only driver breaks
/// cannot move: G3 is Vehicle Framework's own), and another faction's vehicle is read while it moves (the light tier's quantities).
/// </summary>
public class Input_Driver : VehicleSystemInput
{
    public enum Reading
    {
        Fitness,
        Tired,
        /// <summary>Hours on type (Framework 0.190.0, EM11): the best practice share at this kind of vehicle among the player's people in a
        /// driving seat, 0 to just under 1 (VehiclePractice); 0 for anyone else's.</summary>
        Experience,
    }

    public Reading reading = Reading.Fitness;

    protected override float Raw(SystemContext context)
    {
        double best = -1;
        bool tired = false;
        float practised = 0f;
        string? kind = reading == Reading.Experience && context.Vehicle.Faction == Faction.OfPlayer ? VehiclePractice.KindOf(context.Vehicle) : null;
        // Only while the engine runs (drafted, a caravan on the move, flying): a parked vehicle with a tired crew aboard says nothing.
        if (context.Comp.BeingDriven && context.Vehicle.PawnsByHandlingType.TryGetValue(HandlingType.Movement, out System.Collections.Generic.List<Pawn>? drivers) && drivers != null)
        {
            foreach (Pawn pawn in drivers)
            {
                if (pawn?.health?.capacities == null || pawn.InMentalState) continue;
                if (kind != null && pawn.Faction == Faction.OfPlayer) practised = UnityEngine.Mathf.Max(practised, Phobos.Framework.Persistence.Practice.Share(pawn, kind));
                bool isTired = pawn.needs?.rest != null && pawn.needs.rest.CurCategory >= RestCategory.Tired;
                PawnCapacitiesHandler capacities = pawn.health.capacities;
                double fitness = DriverRule.Fitness(capacities.GetLevel(PawnCapacityDefOf.Consciousness), capacities.GetLevel(PawnCapacityDefOf.Sight),
                    capacities.GetLevel(PawnCapacityDefOf.Manipulation), isTired);
                if (fitness <= best) continue;
                best = fitness;
                tired = isTired;
            }
        }
        if (reading == Reading.Experience) return practised;
        if (best < 0) return reading == Reading.Fitness ? 1f : 0f;
        return reading == Reading.Fitness ? (float)best : tired ? 1f : 0f;
    }
}

/// <summary>
/// 1 while a land vehicle has its engine running in a river's moving water deep enough to reach its air intake (cross-links round three,
/// G7; Framework 0.113.0; owner, 13 Nov 2026: river fording with a snorkel fitting), else 0. Since Framework 0.493.0 (slice 32 of the 6 Dec
/// 2026 round, FDP12) the water's depth, from its terrain's path cost, is weighed against the intake's height, from the vehicle's weight
/// (<see cref="Phobos.Framework.Vehicles.Rules.WadingRule"/>): in the game's own rivers that gives the answers the weight class gave before
/// (a vehicle lighter than <c>lowIntakeBelowKg</c> draws water, heavier ones ford unaided), and a mod's deeper river reaches heavier ones
/// too. The system's <c>intakeExposure</c> parameter multiplies it, so the snorkel fitting (×0) closes it off. Still water is not counted,
/// as before.
/// </summary>
public class Input_Fording : VehicleSystemInput
{
    public float lowIntakeBelowKg = 2000f;

    protected override float Raw(SystemContext context)
    {
        Vehicles.VehiclePawn vehicle = context.Vehicle;
        if (!vehicle.Spawned || !context.Comp.EngineRunning || vehicle.VehicleDef.type != VehicleType.Land) return 0f;
        TerrainDef? terrain = vehicle.Map.terrainGrid.TerrainAt(vehicle.Position);
        if (terrain == null || !terrain.IsRiver) return 0f;
        double depth = Phobos.Framework.Vehicles.Rules.WadingRule.DepthMetres(terrain.pathCost);
        double intake = Phobos.Framework.Vehicles.Rules.WadingRule.IntakeMetres(context.Comp.Repairs.Kilograms, lowIntakeBelowKg);
        if (!Phobos.Framework.Vehicles.Rules.WadingRule.Reaches(depth, intake)) return 0f;
        if (Seen.Wants("vehicles.ford-depth", vehicle))
            Seen.Note("vehicles.ford-depth", vehicle, terrain.defName + ": " + depth.ToString("0.00") + " m over an intake at " + intake.ToString("0.00") + " m");
        return context.Parameter("intakeExposure");
    }
}

/// <summary>
/// What the move asks of the brakes and the clutch (cross-links round two T4; Framework 0.123.0; BrakeWearRule): <c>Mass</c>, everything
/// aboard and behind the hitch against the empty mass, from 1 up to <c>most</c>; <c>Speed</c>, the square of the speed the vehicle was
/// last moving at against its design speed, between <c>least</c> and <c>mostSpeed</c>; or <c>Work</c>, the two multiplied. Without the
/// drivetrain model all read 1. On the world map a caravan moves at its design speed, so there the speed reads 1.
/// </summary>
public class Input_BrakeWork : VehicleSystemInput
{
    public enum Reading
    {
        Mass,
        Speed,
        /// <summary>Both: the mass's factor times the speed's, what one stop asks of the brakes.</summary>
        Work,
    }

    public Reading reading = Reading.Mass;
    /// <summary>The speed factor's floor.</summary>
    public float least = 0.25f;
    /// <summary>The mass factor's ceiling.</summary>
    public float most = 3f;
    /// <summary>The speed factor's ceiling.</summary>
    public float mostSpeed = 1.5f;

    protected override float Raw(SystemContext context)
    {
        Powertrain? train = context.Comp.Powertrain;
        if (train == null || !train.Ground) return 1f;
        double speed = context.Vehicle.Spawned ? BrakeWearRule.SpeedFactor(train.LastMovingSpeed, train.Spec.DesignSpeed, least, mostSpeed) : 1;
        if (reading == Reading.Speed) return (float)speed;
        // An articulated vehicle's own driven rear half is the vehicle's weight, not a load behind it (the fault-read of 21 Nov 2026, H8:
        // it had nearly doubled a bare tractor's brake and clutch wear).
        double towed = System.Math.Max(0, (context.Comp.Hitch?.TowedKilograms ?? 0) - (context.Comp.Hitch?.DrivenKilograms ?? 0));
        double kerb = train.KerbKg + (context.Comp.Hitch?.DrivenKilograms ?? 0);
        double mass = BrakeWearRule.MassFactor(train.MassKg() + (context.Comp.Hitch?.DrivenKilograms ?? 0), towed, kerb, most);
        return (float)(reading == Reading.Work ? mass * speed : mass);
    }
}

/// <summary>
/// 1 while a vehicle on a map moves through water its wheels can reach (shallow water, marsh or a river: the game's water terrain; land
/// vehicles keep out of deep water), else 0 (cross-links round three G6, Framework 0.123.0: wet brakes after a ford).
/// </summary>
public class Input_Wading : VehicleSystemInput
{
    protected override float Raw(SystemContext context)
    {
        Vehicles.VehiclePawn vehicle = context.Vehicle;
        if (!vehicle.Spawned || !context.Comp.MovingNow) return 0f;
        TerrainDef? terrain = vehicle.Map.terrainGrid.TerrainAt(vehicle.Position);
        return terrain != null && terrain.IsWater ? 1f : 0f;
    }
}

/// <summary>
/// How dusty the air the engine breathes is, as a multiple of the ordinary (cross-links round three G8, Framework 0.123.0; DustRule): from
/// the place's yearly rainfall (a desert 3, wet country 1) and, on a map, the weather's sand while the vehicle stands in the open. On the
/// world map, the caravan's tile.
/// </summary>
public class Input_Dust : VehicleSystemInput
{
    protected override float Raw(SystemContext context)
    {
        Vehicles.VehiclePawn vehicle = context.Vehicle;
        if (vehicle.Spawned)
        {
            Map map = vehicle.Map;
            return (float)DustRule.Factor(map.TileInfo?.rainfall ?? 1000f, map.weatherManager.SandRate, vehicle.Position.Roofed(map));
        }
        Vehicles.World.VehicleCaravan? caravan = vehicle.GetVehicleCaravan();
        if (caravan == null) return 1f;
        return (float)DustRule.Factor(Find.WorldGrid[caravan.Tile]?.rainfall ?? 1000f, 0, roofed: false);
    }
}

/// <summary>
/// The battery's temperature: the air's, or at least <c>warmTo</c> while a battery warmer is fitted (the system's <c>batteryWarmerAbsent</c>
/// below 0.5) and the parked vehicle has shore power (cross-links round two T8, the battery warmer; Framework 0.123.0). Cold-climate plug-in
/// kits pair a block heater with a battery blanket (general, secondary); warmTo is authored. A simplification: the battery is warm only while
/// plugged in, and cools to the air at once when the vehicle leaves.
/// </summary>
public class Input_BatteryTemperature : VehicleSystemInput
{
    public float warmTo = 5f;
    /// <summary>Whether the battery warmer on shore power reaches this battery (the starting battery's system names it); false for a house
    /// battery, whose system has no warmer to name.</summary>
    public bool shoreWarmer = true;

    protected override float Raw(SystemContext context)
    {
        // Framework 0.707.0 (RC4): a radioisotope generator in the vehicle's cradle warms its batteries, up to the cradle's flap.
        float air = (float)CarriedRadioisotopeRule.BatteryCelsius(context.Comp.Ambient, context.Comp.CarriedGenerators.Supply.CradleHeat);
        if (!shoreWarmer || context.Parameter("batteryWarmerAbsent") >= 0.5f || context.Comp.EngineRunning || !context.Comp.ShorePowered()) return air;
        return System.Math.Max(air, warmTo);
    }
}

/// <summary>Which of a vehicle's carried radioisotope generators an input reads: those in its cradles, those loose in its cargo, or both.</summary>
public enum CarriedPlace
{
    Cradle,
    Loose,
    All,
}

/// <summary>
/// What the radioisotope generators the vehicle carries give its batteries now, in amps at its voltage (Framework 0.707.0; docs/development/
/// rtg-carried.md, RC3): their watts with their age, cradled and loose, through the charge controller, over the vehicle's volts. Day and night
/// alike, which is the difference from the solar panel. Nothing carried: 0, at the cost of one empty list.
/// </summary>
public class Input_CarriedAmps : VehicleSystemInput
{
    /// <summary>What the charge controller passes on (authored, the solar panel's own figure).</summary>
    public float efficiency = 0.85f;

    protected override float Raw(SystemContext context)
    {
        CompPhobosVehicleSystems comp = context.Comp;
        CarriedSupply supply = comp.CarriedGenerators.Supply;
        if (supply.Watts <= 0) return 0f;
        float volts = comp.ElectricalVolts();
        if (volts <= 0f) return 0f;
        float amps = (float)PowerUnits.Amps(supply.Watts * efficiency, volts);
        // Seen in play (Framework 0.707.0): a carried generator charging, from the cradle or loose.
        string place = supply.Cradled > 0 ? "cradle" : "loose";
        if (Seen.Wants("vehicles.carried-charging", comp.Vehicle, place))
            Seen.Note("vehicles.carried-charging", comp.Vehicle, amps.ToString("0.0") + " A from " + supply.Watts.ToString("0") + " W", place,
                new[] { new System.Collections.Generic.KeyValuePair<string, double>("amps", amps), new System.Collections.Generic.KeyValuePair<string, double>("watts", supply.Watts) });
        return amps;
    }
}

/// <summary>
/// The heat the vehicle's carried radioisotope generators give now, in the game's units a second (a heater gives 21; Framework 0.707.0, RC4
/// to RC6), from <c>place</c>: the cradle's warms the engine, the batteries and the cab, the loose ones' the cargo. A flow turns it into
/// degrees by its own authored factor.
/// </summary>
public class Input_CarriedHeat : VehicleSystemInput
{
    public CarriedPlace place = CarriedPlace.Cradle;

    protected override float Raw(SystemContext context)
    {
        CarriedSupply supply = context.Comp.CarriedGenerators.Supply;
        return (float)(place switch
        {
            CarriedPlace.Cradle => supply.CradleHeat,
            CarriedPlace.Loose => supply.LooseHeat,
            _ => supply.Heat,
        });
    }
}

/// <summary>The air in the vehicle's cargo space: the weather's, warmed by any radioisotope generator lying loose in it (Framework 0.707.0, RC6).</summary>
public class Input_CargoAir : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Comp.CargoAir;
}

/// <summary>The path cost of the ground under the vehicle: 0 on a road or floor, 2 on soil, 14 in mud or soft sand, more with snow
/// (crosslink 6). With <c>setting</c> named and switched off by the player, it reads as a road.</summary>
public class Input_GroundPathCost : VehicleSystemInput, Phobos.Framework.Defs.IConfigChecked
{
    public string? setting;
    public string? ConfigError() => VehicleSystemsSettings.UnknownFlag(setting, "Input_GroundPathCost");

    protected override float Raw(SystemContext context) =>
        setting != null && !VehicleSystemsMod.Settings.FlagOn(setting) ? 0f : context.Comp.GroundPathCost;
}

/// <summary>How fiercely the vehicle is burning: its biggest attached fire as a share of a full-grown fire, 0 when it is not burning,
/// under water or off the map (crosslink 4).</summary>
public class Input_Fire : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Comp.FireShare;
}

/// <summary>Amperes drawn by the loads that are on now.</summary>
public class Input_LoadAmps : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Comp.ActiveLoadAmps();
}

/// <summary>
/// The charging system's supply against the loads, in amperes: the alternator's rated output times its part's efficiency while the
/// engine runs, less what the loads draw (Surplus), or what the loads draw beyond it (Deficit).
/// </summary>
public class Input_ElectricalBalance : VehicleSystemInput
{
    public enum Side
    {
        Surplus,
        Deficit,
    }

    public Side side = Side.Surplus;
    public string supplyParameter = "alternatorAmps";
    public string supplyRole = "Alternator";
    /// <summary>Scales the supply: the alternator's output against its rotor speed (nothing below cut-in, full at speed).</summary>
    public MachineInput? supplyFactor;
    /// <summary>The role that turns the supplier, if any (the drive belt, Framework 0.73.0): its efficiency scales the supply; none reads as sound.</summary>
    public string? drivenByRole;
    /// <summary>Reads the supply's figures in another system (Framework 0.129.0: the house battery charges from the electrical system's
    /// alternator, whose figures a heavy vehicle's loadout sets). Null: this system's own. Not on the vehicle: nothing.</summary>
    public PhobosVehicleSystemDef? fromSystem;

    protected override float Raw(SystemContext context)
    {
        if (fromSystem != null)
        {
            if (context.Comp.ContextOf(fromSystem) is not { } other) return 0f;
            context = other;
        }
        double supply = context.Comp.EngineRunning ? context.Parameter(supplyParameter) * context.Comp.PartEfficiency(supplyRole, 1f) : 0;
        if (supply > 0 && drivenByRole != null) supply *= context.Comp.DriveShare(drivenByRole);
        if (supply > 0 && supplyFactor != null) supply *= supplyFactor.Evaluate(context);
        // The power hook-up (Framework 0.120.0): a parked vehicle on a powered grid has its loads carried up to the hook-up's rating, so only
        // what is beyond it comes from the battery. On the deficit side only: the grid's charge is the shore-charging flow's.
        if (side == Side.Deficit && context.Comp.GridCarriesLoads)
        {
            supply += PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().hookUpRatingAmps;
        }
        double demand = context.Comp.ActiveLoadAmps();
        return (float)(side == Side.Surplus ? ElectricalBalance.Surplus(supply, demand) : ElectricalBalance.Deficit(supply, demand));
    }
}

/// <summary>The outlet's draw in amps: the watts it gives now at the vehicle's voltage, through the inverter (CampRule.OutletAmps).</summary>
public class Input_OutletAmps : VehicleSystemInput
{
    protected override float Raw(SystemContext context)
    {
        PhobosVehicleRulesDef rules = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();
        return (float)CampRule.OutletAmps(context.Comp.OutletWatts, context.Comp.ElectricalVolts(), rules.inverterEfficiency);
    }
}

/// <summary>12 divided by the vehicle's voltage (Framework 0.129.0): a load authored in amps at 12 V draws half as many on a 24 V truck for the same watts.</summary>
public class Input_TwelveVoltShare : VehicleSystemInput
{
    protected override float Raw(SystemContext context)
    {
        float volts = context.Comp.ElectricalVolts();
        return volts > 0f ? 12f / volts : 1f;
    }
}

/// <summary>What the camp loads draw from the house battery now, in amps (Framework 0.129.0, Y5).</summary>
public class Input_CampLoadAmps : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Comp.CampLoadAmps;
}

/// <summary>
/// What the vehicle's solar panels give now, in amps at its voltage (Framework 0.344.0; the owner's card of 27 Nov 2026, "Solar panel"): their
/// watts times the daylight on them, through the charge controller, over the vehicle's volts. On a map the daylight is the map's own sky
/// glow, as the game's solar generator reads it (weather and eclipses included), times the share of the vehicle's cells under open sky; on
/// the world map, the sun's glow at its tile. A gameplay simplification: no panel angle, temperature or partial shade.
/// </summary>
public class Input_SolarAmps : VehicleSystemInput
{
    /// <summary>What the charge controller passes on (authored: a PWM controller's 0.75 to an MPPT one's 0.95, secondary, unverified).</summary>
    public float efficiency = 0.85f;

    protected override float Raw(SystemContext context)
    {
        CompPhobosVehicleSystems comp = context.Comp;
        float watts = comp.Fittings.SolarWatts;
        if (watts <= 0f) return 0f;
        float volts = comp.ElectricalVolts();
        if (volts <= 0f) return 0f;
        float sun = SunOn(comp.Vehicle);
        float amps = (float)PowerUnits.Amps(watts * sun * efficiency, volts);
        // Seen in play (Framework 0.344.0, row 673): the panels charging, which battery and how hard.
        if (amps >= SeenAmps)
        {
            string battery = comp.HouseBatteryFitted ? "house" : "starting";
            if (Seen.Wants("vehicles.solar-charging", comp.Vehicle, battery))
                Seen.Note("vehicles.solar-charging", comp.Vehicle, amps.ToString("0.0") + " A, sun " + sun.ToStringPercent(), battery,
                    new[] { new System.Collections.Generic.KeyValuePair<string, double>("amps", amps), new System.Collections.Generic.KeyValuePair<string, double>("sun", sun) });
        }
        return amps;
    }

    /// <summary>The least the seen-in-play note counts as charging (testing only).</summary>
    const float SeenAmps = 0.5f;

    /// <summary>The daylight on the vehicle's roof, nothing to full.</summary>
    static float SunOn(VehiclePawn vehicle)
    {
        if (vehicle.Spawned && vehicle.Map is { } map)
        {
            int cells = 0, open = 0;
            foreach (IntVec3 cell in vehicle.OccupiedRect())
            {
                cells++;
                if (!map.roofGrid.Roofed(cell)) open++;
            }
            if (cells == 0 || open == 0) return 0f;
            return map.skyManager.CurSkyGlow * open / cells;
        }
        RimWorld.Planet.PlanetTile tile = vehicle.Tile;
        if (!tile.Valid) return 0f;
        return GenCelestial.CelestialSunGlow(tile, Find.TickManager.TicksAbs);
    }
}

/// <summary>1 when the parked vehicle stands beside a building on a powered grid (a conduit, a battery), else 0.</summary>
public class Input_ShorePower : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Comp.ShorePowered() ? 1f : 0f;
}

/// <summary>How heavily the tank's load sits on the vehicle: how full it is, times what that kind of tank weighs.</summary>
public class Input_TankLoad : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Vehicle.GetComp<CompPhobosTank>()?.WeightedLoad ?? 0f;
}

/// <summary>
/// What share of its output the generator gives at the engine's speed (avionics A5, Framework 0.106.0). A turbine's generator is driven
/// from its gearbox and follows the spool speed on <c>turbineSpool</c>, shared among the engines still working; any other engine reads
/// <c>piston</c> (the alternator's rotor speed curve). Before this, a turbine's spool speed read through the piston curve as an rpm far
/// past its top, so an aircraft's generator gave full output at idle.
/// </summary>
public class Input_GeneratorDrive : VehicleSystemInput
{
    public MachineInput? piston;
    public SimpleCurve? turbineSpool;

    protected override float Raw(SystemContext context)
    {
        Powertrain? train = context.Comp.Powertrain;
        if (train?.Turbine != null && turbineSpool != null)
        {
            (int working, int engines) = train.Engines();
            return (float)ElectricsRule.GeneratorShare(turbineSpool.Evaluate((float)train.TurbineNow.SpeedPercent), working, engines);
        }
        return piston?.Evaluate(context) ?? 1f;
    }
}

/// <summary>
/// The alternator's (or a turbine's generator's) output as a share of its rating now (Framework 0.130.0, step S5): the rules Def's one
/// curve on the alternator's own speed for a piston engine, its spool curve shared among the working engines for a turbine. Use this rather
/// than copying the curves into each system that charges a battery.
/// </summary>
public class Input_AlternatorOutput : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Comp.AlternatorOutputShare();
}

/// <summary>1 while the electrics are shedding loads to save the battery (cross-links G16, Framework 0.106.0), else 0.</summary>
public class Input_LoadShedding : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Comp.ShedDepth > 0 ? 1f : 0f;
}

/// <summary>One of Vehicle Framework's stats on this vehicle, as Vehicle Framework works it out from its parts (Framework 0.106.0).</summary>
public class Input_VehicleStat : VehicleSystemInput
{
    public VehicleStatDef? stat;
    protected override float Raw(SystemContext context) => stat == null ? 0f : context.Vehicle.GetStatValue(stat);
}

/// <summary>What the worst part bound to any of these roles still does, 0 to 1, for parts that work only together: a jet's lift system
/// (docs/development/vehicle-f35b.md, JT11). 1 where none is bound.</summary>
public class Input_WeakestPart : VehicleSystemInput, Phobos.Framework.Defs.IConfigChecked
{
    public System.Collections.Generic.List<string> roles = new();
    protected override float Raw(SystemContext context) => context.Comp.PartWear.WeakestEfficiency(roles, 1f);
    public string? ConfigError() => roles.Count == 0 ? "Input_WeakestPart names no roles" : null;
}

/// <summary>
/// Bleed air from the engines (Framework 0.119.0; avionics L3): the share of an aircraft's engines turning while they run, so a flame-out takes
/// its share of the bleed with it, and 1 while they are off (nothing is asked of the bleed, so a parked aircraft reads ready, not failed).
/// What an oxygen generator sieving engine air needs (the AV-8B's, avionics A14). A vehicle with no engine count reads 1.
/// </summary>
public class Input_Bleed : VehicleSystemInput
{
    protected override float Raw(SystemContext context)
    {
        if (!context.Comp.EngineRunning) return 1f;
        Powertrain? train = context.Comp.Powertrain;
        if (train == null) return 1f;
        (int working, int engines) = train.Engines();
        return engines <= 0 ? 1f : (float)working / engines;
    }
}

/// <summary>
/// The worst engine's reading from its own fuel and oil (Framework 0.360.0; the vehicle standard, batch 3; EngineFeeds): "fuelFeed" (its
/// fuel pump's work), "oilPressure" or "oilLevel". 1 on a vehicle with no engines.
/// </summary>
public class Input_EngineFeed : VehicleSystemInput, Phobos.Framework.Defs.IConfigChecked
{
    public string reading = EngineFeeds.FuelFeed;
    protected override float Raw(SystemContext context) => context.Comp.EngineFeeds.Worst(reading);

    /// <summary>The owner's card of 28 Nov 2026, "Load checks": an unknown reading had read the oil level without a word.</summary>
    public string? ConfigError() => EngineFeeds.IsReading(reading) ? null
        : "Input_EngineFeed names the reading \"" + reading + "\", which is none of " + EngineFeeds.FuelFeed + ", " + EngineFeeds.OilPressure
          + " or " + EngineFeeds.OilLevel + ", so it reads the oil level";
}

/// <summary>
/// The air an aircraft's fuel tanks meet, °C (Framework 0.360.0; the vehicle standard, batch 3): the air around it, except on a leg flown
/// at a cruising height between tiles, where it is the air at that height (the standard atmosphere's lapse from the ground's own air, to
/// the top of the troposphere) warmed by the aircraft's speed through it (the total air temperature's ram rise, at the system's
/// <c>cruiseMach</c>, or <c>rotorMach</c> for a design with a rotor drive). Off a governed leg (the cruising-height setting off, circling,
/// on reconnaissance) the fuel meets the ground's air: a labelled simplification. Gliding with no engine, it is the air at the height it still has,
/// warmed by its gliding speed (Framework 0.979.0), so frozen fuel may thaw on the way down. The speed is the one it flies at (Framework 0.988.0): less for
/// a jet or a propeller kept low, more for one pushed faster or dashing.
/// </summary>
public class Input_FuelAir : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => Met(context);

    /// <summary>The Mach number it cruises at, at the height it is built for.</summary>
    internal static double CruiseMach(SystemContext context) => context.Parameter(context.Comp.Props.roleKeys.ContainsKey("RotorDrive") ? "rotorMach" : "cruiseMach");

    internal static float Met(SystemContext context)
    {
        CompPhobosVehicleSystems comp = context.Comp;
        if (comp.Vehicle?.ParentHolder is not Vehicles.World.AerialVehicleInFlight aerial) return comp.Ambient;
        ArrivalAction_PhobosGlide? glide = WorldGlide.Of(aerial);
        if ((glide != null ? glide.MetresNow(aerial) : CruiseHeight.Current(comp.Vehicle)?.HeightMetres) is not { } metres) return comp.Ambient;
        // Framework 0.682.2: the ground beneath it now, not the last place it reached (see FlightPlace).
        RimWorld.Planet.PlanetTile under = FlightPlace.TileUnder(aerial);
        double air = EngineFeedRule.AirAtHeight(comp.Ambient, Phobos.Framework.WorldMap.TileAir.ElevationMetres(under.Valid ? under : aerial.Tile), metres);
        double mach = glide != null ? glide.MetresPerSecond / EngineFeedRule.SoundMetresPerSecond
            : CruiseMach(context) * CruiseHeight.SpeedFactor(comp.Vehicle) * CompPhobosFlight.DashSpeedOf(comp.Vehicle);
        return (float)(air + EngineFeedRule.RamRise(air, mach));
    }
}

/// <summary>
/// The ground a track covers now, as a share of an hour at the vehicle's own design speed (Framework 0.788.0; tracks' wear and tension,
/// docs/development/vehicle-working-machines.md, section 4): 0 standing still or carried (on a low loader, or in another vehicle's hold), the
/// speed the drivetrain measured against its design speed on a map, 1 on the world map (<see cref="TrackWearRule.Travel"/>). Put first among a
/// flow's inputs, so a parked vehicle's track flows stop at this one read.
/// </summary>
public class Input_TrackTravel : VehicleSystemInput
{
    public float least = (float)TrackWearRule.LeastPace;
    public float most = (float)TrackWearRule.MostPace;

    protected override float Raw(SystemContext context)
    {
        // MovingNow (Framework 0.793.0): another faction's vehicle, advanced on the light tier, moves by its pather, as no full look runs for it.
        if (!context.Comp.MovingNow) return 0f;
        VehiclePawn vehicle = context.Vehicle;
        bool carried = TrackWearRule.Carried(vehicle.Spawned, vehicle.ParentHolder is RimWorld.Planet.Caravan || vehicle.OwnCaravan() != null);
        Powertrain? train = context.Comp.Powertrain;
        // On the light tier nobody measures its speed, so it counts at its own pace (Travel's 1 for an unmeasured speed).
        bool lite = context.Comp.Tier == DetailTier.Lite;
        double speed = vehicle.Spawned && train != null && !lite ? train.LastMovingSpeed : 0;
        double design = train?.Spec.DesignSpeed ?? 0;
        return (float)TrackWearRule.Travel(true, carried, speed, design, least, most);
    }
}

/// <summary>
/// <c>war</c> for a war vehicle (its class Military, as the vehicle standard and the factory radios judge it), <c>other</c> for anything else
/// (Framework 0.788.0): tracked war vehicles, other authors' included, wear their tracks at a third of a working machine's rate
/// (<see cref="TrackWearRule.WarShare"/>).
/// </summary>
public class Input_WarVehicle : VehicleSystemInput
{
    public float war = (float)TrackWearRule.WarShare;
    public float other = 1f;

    protected override float Raw(SystemContext context) => context.Comp.Props.vehicleClass == VehicleClass.Military ? war : other;
}

/// <summary>
/// The player's "How fast tracks wear" step as a factor: 0.5 gentler, 1 as built, 2 harsher (Framework 0.790.0; the owner's card wm-track-figures of
/// 18 Dec 2026, "As built, as a setting for the player"; <see cref="Phobos.Framework.Rules.TrackFiguresRule.Pace"/>). An input of the pins' wear and
/// the tracks' stretch, as "How hard hydraulics run" is of the hydraulics' flows.
/// </summary>
public class Input_TrackPace : VehicleSystemInput
{
    protected override float Raw(SystemContext context) =>
        (float)Phobos.Framework.Rules.TrackFiguresRule.Pace(Phobos.Framework.FrameworkMod.Settings.trackFigures);
}
