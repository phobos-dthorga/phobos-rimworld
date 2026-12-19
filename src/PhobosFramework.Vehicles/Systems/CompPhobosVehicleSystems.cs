using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Debug;
using Phobos.Framework.Defs;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// One vehicle's systems: the saved quantities, the stages they are in, and what those stages do. Runs on the rare tick (every 250
/// ticks, which Vehicle Framework calls on every comp) and on the vehicle's own events, catching up on the hours since it last ran.
/// Draft and move refusals, stat factors, inspect text and gizmos all read the state; the schema's effects change it.
/// Since Framework 0.804.1 (the owner's card rv-systems-file, "Yes, into classes of their own") each concern lives in a class of its
/// own that the comp holds: <see cref="VehicleAir"/>, <see cref="VehicleEngineLoads"/>, <see cref="VehicleAccessoryPower"/>,
/// <see cref="VehicleChargeReserve"/>, <see cref="VehicleLoadSwitches"/>, <see cref="VehicleHookUp"/>, <see cref="VehicleStatFactors"/>,
/// <see cref="VehiclePartWatch"/>, <see cref="VehicleCapacityMemory"/>, <see cref="VehicleServicing"/>, <see cref="VehicleJumpStarts"/>
/// and <see cref="VehicleSystemsGizmos"/>. The comp keeps the saving (every saved field and key, in their order), the lifecycle, the
/// update and the machine host, and forwards each public member other code reads.
/// </summary>
public class CompPhobosVehicleSystems : VehicleComp, VehiclePipes.IHost, Phobos.Framework.Persistence.ILogbookHolder, IVehicleLookSwitch, IMachineHost, IMachineStageWatcher, IMachineNotices, IMachineSignals, IMachineDrive
{
    // ---- The machine host (Framework 0.625.0; docs/development/machine-systems.md, MS3): what the shared inputs, conditions and effects
    // read. Each answers as the comp's own member of that name did before, so nothing a vehicle does changes.

    Thing IMachineHost.Thing => Vehicle;
    float IMachineHost.RoleEfficiency(string role, float missing) => DriveShare(role, missing);
    void IMachineHost.WearRole(string role, float amount, float shareOfHealth) => WearRole(role, amount, shareOfHealth);
    bool IMachineHost.FlagOn(string setting) => VehicleSystemsMod.Settings.FlagOn(setting);
    bool IMachineHost.FiguresOnly => VehicleSystemsMod.Settings.showOnly;
    double IMachineHost.StepHours => Rules.stepHours;

    /// <summary>The looks its fittings' states show (slice 21 of the 6 Dec 2026 round): a carried radar's mast while it is up.</summary>
    public bool ShowsLook(string when) => when == CarriedRadars.MastRaisedLook && CarriedRadars.Raised(Vehicle);

    internal List<SystemState>? states;
    Dictionary<string, float> savedValues = new();
    internal Dictionary<string, bool> loadSwitches = new();
    Dictionary<string, float> savedPartHealth = new();
    Dictionary<string, int> lastNotice = new();

    // ---- Stat factors from the stages in force: VehicleStatFactors (Framework 0.804.1, split by concern) ----

    // Holds working state only, made again when first asked and never saved: what is saved stays in PostExposeData here.
    VehicleStatFactors? factors;

    /// <summary>The factors the stages in force put on the vehicle's stats, charging, fuel and power.</summary>
    internal VehicleStatFactors Factors => factors ??= new VehicleStatFactors(this);

    public float StatFactor(VehicleStatDef stat) => Factors.StatFactor(stat);
    public float ChargeFactor => Factors.ChargeFactor;
    public float FlightFuelFactor => Factors.FlightFuelFactor;
    public float EngineFuelFactor => Factors.EngineFuelFactor;
    public float EnginePowerFactor => Factors.EnginePowerFactor;
    public bool PowerLossInModel => Factors.PowerLossInModel;
    public IEnumerable<string> StatFactorReasons(VehicleStatDef stat) => Factors.StatFactorReasons(stat);
    internal readonly HashSet<string> servicedThisRequest = new();
    List<string> servicedSaved = new();
    internal int lastUpdateTick = -1;
    internal bool serviceRequested;
    bool updating;
    bool healthsRestored;
    /// <summary>Whether the stages have been taken from the first real update since the states were made (Framework 0.114.1; never saved).
    /// Made at load, before the systems' first proper update, the derived readings were not yet true, so every vehicle passed through
    /// "too weak to start", "oil pressure gone" and "hydraulics too low" for one update (the owner's verbose log, 16 Nov 2026).</summary>
    bool stagesSettled;
    /// <summary>Whether the detail tier has been read once, so the first reading after a load is not logged as a change.</summary>
    bool tierRead;

    // ---- Presentation (reads only): VehicleSystemsGizmos (Framework 0.804.1, split by concern) ----

    // Holds working state only, made again when first asked and never saved: what is saved stays in PostExposeData here.
    VehicleSystemsGizmos? presentation;

    /// <summary>The vehicle's buttons, its stopped notice and its dev description: presentation, which only reads.</summary>
    internal VehicleSystemsGizmos Presentation => presentation ??= new VehicleSystemsGizmos(this);

    public string DebugDescription() => Presentation.DebugDescription();

    // Derived, never saved: whether the vehicle events are registered (EventRegistration does it again after a load), and the
    // powertrain, built from the Def when first asked.
    bool registered;
    Powertrain? powertrain;
    bool powertrainBuilt;
    internal VehicleConditions? conditions;
    /// <summary>The kind of damage the reactor last saw on each part, until the health it cost is counted; derived, never saved.</summary>
    internal readonly Dictionary<string, DamageDef> recentDamage = new();
    /// <summary>Whether the last blow to a bound part was a blast, and its tick: a wreck cracks a carried generator by it (RC8). Not saved.</summary>
    internal bool lastBlowExplosive;
    internal int lastBlowTick = -1000;

    VehicleRepairs? repairs;

    /// <summary>Repairs that need supplies: destroyed parts, serious conditions, field fixes (slice 3 of the vehicle health design).</summary>
    public VehicleRepairs Repairs => repairs ??= new VehicleRepairs(this);

    internal VehicleFittings? fittings;

    /// <summary>This vehicle's fittings and tunes (docs/development/vehicle-tuning-and-upgrades.md).</summary>
    public VehicleFittings Fittings => fittings ??= new VehicleFittings(this);

    /// <summary>A cache, never saved: worked out again from the cargo.</summary>
    CarriedGenerators? carriedGenerators;

    /// <summary>The radioisotope generators it carries in its cargo, and what they give now (Framework 0.707.0; docs/development/rtg-carried.md).</summary>
    public CarriedGenerators CarriedGenerators => carriedGenerators ??= new CarriedGenerators(this);

    // ---- The electrical loads, their switches, shorts and automatic switching: VehicleLoadSwitches (Framework 0.804.1, split by concern) ----

    // Holds working state only, made again when first asked and never saved: what is saved stays in PostExposeData here.
    VehicleLoadSwitches? switches;

    /// <summary>The vehicle's electrical loads: which are fitted, switched on, shorted or switched automatically, and whether each runs.</summary>
    internal VehicleLoadSwitches Switches => switches ??= new VehicleLoadSwitches(this);

    public IReadOnlyList<ElectricalLoadSpec> Loads => Switches.Loads;
    public bool SwitchOn(string name) => Switches.SwitchOn(name);
    public ElectricalLoadSpec? LoadNamed(string name) => Switches.LoadNamed(name);
    public bool LoadActive(string name) => Switches.LoadActive(name);
    public LoadState StateOf(ElectricalLoadSpec load) => Switches.StateOf(load);
    public bool LoadCouldRun(string name) => Switches.LoadCouldRun(name);
    public bool LoadAvailable(ElectricalLoadSpec load) => Switches.LoadAvailable(load);
    public bool IsShorted(ElectricalLoadSpec load) => Switches.IsShorted(load);
    public bool IsOn(ElectricalLoadSpec load) => Switches.IsOn(load);
    public bool LoadSwitchedOn(string name) => Switches.LoadSwitchedOn(name);
    public bool Automatic(ElectricalLoadSpec load) => Switches.Automatic(load);
    public void SetSwitch(ElectricalLoadSpec load, bool on) => Switches.SetSwitch(load, on);

    /// <summary>What the hydraulic fluid can give a vehicle's hydraulic work, 0 to 1; 1 for a vehicle with no hydraulics (T1, Framework 0.73.0).</summary>
    public float HydraulicSupply => TryGetQuantity("hydraulicSupply", out float supply) ? supply : 1f;

    /// <summary>
    /// How much of its power to work the vehicle has, 0 to 1 (Framework 0.784.0): the one question its mast, boom and tipping body ask, in place
    /// of reading its hydraulic supply. The shared hydraulics answer it from their fluid, their oil's heat and their filter; a vehicle with no
    /// system that says works at full power (<see cref="MachineWorkPower"/>).
    /// </summary>
    public float PowerToWork => MachineWorkPower.Of(this);

    /// <summary>What one job gets of that power, with its other hydraulic jobs at once sharing the pump's flow (Framework 0.785.0, card
    /// wm-flow-sharing): what a mast's, boom's, body's or grab's pace reads. The same as <see cref="PowerToWork"/> with one job at a time.</summary>
    public float PowerToWorkEach => MachineWorkPower.Each(this);

    /// <summary>Why its working gear cannot work now, or null: too little hydraulic fluid left, or oil too hot or a filter too blocked to work.</summary>
    public string? HydraulicRefusal()
    {
        if (PowerToWork >= Rules.hydraulicWorkFloor) return null;
        return HydraulicSupply < Rules.hydraulicWorkFloor
            ? "PhobosVehicleSystems_HydraulicsDry".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve()
            : "PhobosVehicleSystems_HydraulicsResting".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
    }

    VehicleDiagnostics? diagnostics;

    /// <summary>A diagnosis at a tuning rig: asked for, worked by a mechanic, reported in a letter (Framework 0.73.0).</summary>
    public VehicleDiagnostics Diagnostics => diagnostics ??= new VehicleDiagnostics(this);

    /// <summary>The conditions on this vehicle's parts (slice 2 of the vehicle health design).</summary>
    public VehicleConditions Conditions => conditions ??= new VehicleConditions(this);

    Phobos.Framework.Persistence.Logbook? book;

    /// <summary>The vehicle's lasting logbook (Framework 0.181.0, EM23): journeys, repairs, faults with their causes, close calls.</summary>
    public Phobos.Framework.Persistence.Logbook Book => book ??= new Phobos.Framework.Persistence.Logbook();

    /// <summary>The logbook tab shows the player's vehicles' logbooks only: another faction's is never written.</summary>
    Phobos.Framework.Persistence.Logbook? Phobos.Framework.Persistence.ILogbookHolder.Logbook => Vehicle?.Faction == Faction.OfPlayer ? Book : null;

    /// <summary>When a hit last came, so a fight is one "came under fire" entry, not one a bullet (Framework 0.181.0). Saved.</summary>
    public int LastUnderFireTick = -1;

    /// <summary>The journey under way away from any map, or null (Framework 0.181.0, EM25). Saved while it lasts.</summary>
    public VehicleTrip? Trip;

    /// <summary>Rolling on past where it meant to stop, with no brakes (Framework 0.188.0, EM29(b)); derived, never saved.</summary>
    internal BrakeOverrun? Overrun;

    /// <summary>Who has driven it, for how long, and whether it is lost (Framework 0.190.0, EM11 and EM12). Saved.</summary>
    public readonly VehicleDriverHours Practised = new();

    /// <summary>Whether another faction's vehicle has had its arrival fuel set (Framework 0.192.0, EM5). Saved, so it is set once.</summary>
    public bool ArrivalFuelSet;

    /// <summary>Whether a stage in force says the brakes are gone (Framework 0.188.0): the player's vehicles on the full model only.</summary>
    public bool NoBrakes()
    {
        if (states == null || Tier != DetailTier.Full || Vehicle.Faction != Faction.OfPlayer) return false;
        foreach ((SystemContext context, StageSpec stage, string _) in StagesInForce())
        {
            foreach (MachineEffect effect in stage.effects)
            {
                if (effect is Effect_NoBrakes && effect.Active(context)) return true;
            }
        }
        return false;
    }

    VehicleEventLog? events;

    /// <summary>What happened to the vehicle, for the marks on its graphs (Framework 0.84.0). Kept for the player's vehicles only.</summary>
    public VehicleEventLog Events => events ??= new VehicleEventLog();

    /// <summary>Marks an event on the vehicle's graphs, if it is the player's: nobody reads another faction's graphs.</summary>
    internal void RecordEvent(VehicleEventKind kind, string system, string detail = "", int stage = -1)
    {
        if (Vehicle?.Faction == Faction.OfPlayer) Events.Record(kind, system, detail, stage);
    }

    /// <summary>Spawned vehicles with this comp, for the per-tick speed cap (one dictionary read instead of a comp search).</summary>
    // Weak: loading a game despawns nothing, and a plain dictionary would keep the last game's vehicles.
    static readonly ConditionalWeakTable<VehiclePawn, CompPhobosVehicleSystems> spawned = new();

    /// <summary>
    /// The vehicle's systems from the table of vehicles on a map (one table read): only for a vehicle spawned on a map, and only with systems
    /// that are usable. Use it on hot paths that run on a map (ticks, the path follower, draft and fuel patches). Wherever the vehicle may be off
    /// a map (in a caravan, in flight on the world map, a fitting or upgrade being worked out) use <see cref="Anywhere"/>.
    /// </summary>
    public static CompPhobosVehicleSystems? Of(VehiclePawn vehicle) => spawned.TryGetValue(vehicle, out CompPhobosVehicleSystems? comp) ? comp : null;

    /// <summary>
    /// The vehicle's systems, on a map or off it (Framework 0.399.0): the table first, then the comp search, so a vehicle in a caravan or in
    /// flight on the world map is found too. Before, callers off the map asked <see cref="Of"/> and found nothing (a galley in a caravan never
    /// cooked). Null for no vehicle, or one without systems.
    /// </summary>
    public static CompPhobosVehicleSystems? Anywhere(VehiclePawn? vehicle) => vehicle == null ? null : Of(vehicle) ?? vehicle.GetComp<CompPhobosVehicleSystems>();

    /// <summary>The vehicle's drivetrain or turbine, built on first use from its loadout; null when it has none.</summary>
    public Powertrain? Powertrain
    {
        get
        {
            if (!powertrainBuilt && Vehicle != null)
            {
                powertrainBuilt = true;
                powertrain = Powertrain.For(this);
            }
            return powertrain;
        }
    }

    /// <summary>The share of its speed the vehicle may use this tick (the path follower's patch reads it): the drivetrain model's, and a
    /// tow's on the plain rule where the model does not work the tow out (Framework 0.101.0).</summary>
    public float SpeedCap => Usable ? (Powertrain?.SpeedCap ?? 1f) * (Hitch?.PlainSpeedCap ?? 1f) * (Hitch?.CrawlCap ?? 1f) * (BatteryDrive is { OnBattery: true } drive ? drive.SpeedFactor : 1f)
        * Glass.ViewFactor(Vehicle) : 1f;

    IVehicleBatteryDrive? batteryDrive;
    bool batteryDriveFound;

    /// <summary>The vehicle's battery drive (the generator set's hybrid, Framework 0.104.0), if it has one. Found once: the speed cap and
    /// the fuel patch ask every tick.</summary>
    public IVehicleBatteryDrive? BatteryDrive
    {
        get
        {
            if (!batteryDriveFound && Vehicle != null)
            {
                batteryDriveFound = true;
                batteryDrive = Vehicle.AllComps.OfType<IVehicleBatteryDrive>().FirstOrDefault();
            }
            return batteryDrive;
        }
    }

    CompPhobosHitch? hitch;
    bool hitchFound;

    /// <summary>The vehicle's hitch, if it has one (found once: the speed cap asks every tick).</summary>
    public CompPhobosHitch? Hitch
    {
        get
        {
            if (!hitchFound && Vehicle != null)
            {
                hitchFound = true;
                hitch = Vehicle.GetComp<CompPhobosHitch>();
            }
            return hitch;
        }
    }
    /// <summary>What the engine burns, for its sounds (diesel unless its drivetrain says petrol).</summary>
    public EngineFuel EngineFuel => Powertrain?.Def?.engine.fuel ?? EngineFuel.Diesel;

    /// <summary>Engine running by Vehicle Framework's own signs (drafted, caravan moving, in flight), before any flight phase.</summary>
    public bool EngineRunningRaw { get; private set; }

    /// <summary>A set-up vehicle's work is driving the engine now, whether or not someone also holds it on: its load is the work's, not the drivetrain's.</summary>
    public bool WorkTurningEngine { get; private set; }
    /// <summary>This vehicle's home bay, on its map. Read on the rare tick, never saved: the bay holds the assignment.</summary>
    internal CompPhobosDepotBay? homeBay;
    /// <summary>True from a "go to bay" order until it arrives. Not saved: at worst a load leaves the vehicle drafted on its pad.</summary>
    public bool GoingToBay;

    /// <summary>What a job's work is multiplied by: less on a vehicle standing in its own bay, or in a working service yard (Framework
    /// 0.210.0), the better of the two where it stands in both.</summary>
    public float BayWorkFactor => Phobos.Framework.Rules.ServiceYardRule.WorkFactor(ServiceYards.InWorkingYard(Vehicle), Rules.serviceYardWorkFactor,
        homeBay != null && homeBay.Holds(Vehicle), homeBay?.Props.workFactor ?? 1f);

    void RefreshBay()
    {
        if (!Vehicle.Spawned || Vehicle.Faction != Faction.OfPlayer)
        {
            homeBay = null;
            return;
        }
        homeBay = DepotBays.Of(Vehicle);
        if (GoingToBay && !Vehicle.vehiclePather.Moving)
        {
            GoingToBay = false;
            if (homeBay != null && homeBay.Holds(Vehicle) && Vehicle.Drafted) Vehicle.ignition.Drafted = false;
        }
    }

    /// <summary>Comps that may turn the engine while parked. Found once, never saved.</summary>
    List<IVehicleEngineDemand>? engineDemands;

    // Read once per update and by the inputs during it.
    public bool EngineRunning { get; private set; }
    public bool Moving { get; private set; }

    /// <summary>Whether the vehicle is moving now, on any tier (Framework 0.123.0): the player's from the last update, another faction's (whose
    /// update does not run) read from its pather on the map.</summary>
    public bool MovingNow => Tier == DetailTier.Lite ? Vehicle.Spawned && Vehicle.vehiclePather is { Moving: true } : Moving;

    /// <summary>Whether someone is driving it now, on any tier (Framework 0.123.0): the player's while its engine runs, another faction's while
    /// it moves on the map.</summary>
    public bool BeingDriven => Tier == DetailTier.Lite ? MovingNow : EngineRunning;
    public float EngineLoad { get; private set; }
    public float Ambient { get; private set; } = 21f;
    internal float loadAmps;

    // ---- Shore power and the grid: VehicleHookUp (Framework 0.804.1, split by concern) ----

    // Holds working state only, made again when first asked and never saved: what is saved stays in PostExposeData here.
    VehicleHookUp? hookUp;

    /// <summary>Whether the parked vehicle is hooked up to the colony's grid, and what it takes from it.</summary>
    internal VehicleHookUp HookUp => hookUp ??= new VehicleHookUp(this);

    public bool GridCarriesLoads => HookUp.GridCarriesLoads;
    public float GridWatts => HookUp.GridWatts;
    public bool ShorePowered() => HookUp.ShorePowered();

    public CompProperties_PhobosVehicleSystems Props => (CompProperties_PhobosVehicleSystems)props;

    /// <summary>Whether the service runs for this vehicle: it has systems and the player has not swept them out.</summary>
    public bool Usable => Vehicle != null && Props.systems.Count > 0 && !VehicleSystems.Swept;

    // ---- A trailer's systems (Framework 0.133.0; docs/development/vehicle-trailers.md, "A trailer's own systems") ----

    /// <summary>Whether this vehicle is a trailer: towed, with no engine, crew or hitch of its own.</summary>
    public bool IsTrailer => Props.trailer;

    /// <summary>The tractor catching this trailer up while it rides off the map in the hitch's holder, where nothing ticks it. Set only
    /// for the length of that update; never saved.</summary>
    CompPhobosVehicleSystems? catchingUpFor;

    /// <summary>Whether what tows this trailer is moving: on a map, its tractor's pather (the hitch drags the trailer cell by cell, so
    /// the trailer's own pather never moves); off the map, the tractor that is catching it up.</summary>
    bool TowMoving()
    {
        if (catchingUpFor != null) return catchingUpFor.Moving;
        // The vehicle that drives the line, not the one just in front: in a line that one is itself towed, and its own wheels never "move"
        // (the fault-read of 21 Nov 2026, H6: nothing behind an articulated tractor's rear half, or behind a plough, wore its tyres).
        return Hitches.Towing(Vehicle) != null && CompPhobosHitch.HeadOf(Vehicle) is { Spawned: true, vehiclePather.Moving: true };
    }

    /// <summary>
    /// The tractor's rare tick, while this trailer rides with it off the map (a caravan, the garage): brings the trailer's systems up to
    /// now, moving as the tractor moves. A trailer in the holder has no ticks of its own, so without this its tyres would never wear on
    /// the world map, and its next update on a map would count every hour away as standing still.
    /// </summary>
    public void CatchUpTowedBy(CompPhobosVehicleSystems tractor)
    {
        if (!IsTrailer || catchingUpFor != null) return;
        catchingUpFor = tractor;
        try { UpdateNow(); }
        finally { catchingUpFor = null; }
    }

    /// <summary>
    /// How closely this vehicle is simulated (the core's DetailTierRule; owner, 8 Nov 2026): the player's own in full; another
    /// faction's lightly while on a map (hits are counted, nothing evolves) and not at all off it. Re-read on the rare tick, so a
    /// captured vehicle wakes up on the player's settings (owner, 11 Nov 2026). Derived, never saved.
    /// </summary>
    public DetailTier Tier { get; private set; } = DetailTier.Full;

    DetailTier ReadTier() => Vehicle == null ? DetailTier.Off
        : DetailTierRule.For(Vehicle.Faction == Faction.OfPlayer, Vehicle.Spawned);

    public IReadOnlyList<SystemState> States
    {
        get
        {
            EnsureStates();
            return states ?? (IReadOnlyList<SystemState>)System.Array.Empty<SystemState>();
        }
    }

    internal static PhobosVehicleRulesDef Rules => PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();

    internal bool Enabled(SystemState state) => !VehicleSystemsMod.Settings.disabledSystems.Contains(state.Def.defName) && (!state.Def.needsClosedCab || ClosedCab)
        && (state.Def.needsGrant == null || Grants(state.Def.needsGrant))
        && (state.Def.needsStat == null || Vehicle.GetStatValue(state.Def.needsStat) > 0f);

    /// <summary>Whether the vehicle has this ability for a system's needsGrant: a fitting grants it, or the design has it built in (Framework
    /// 0.320.0: an engine turbocharged as built has its turbocharger).</summary>
    public bool Grants(string ability) => Fittings.Grants(ability) || (ability == Turbochargers.Grant && Turbochargers.BuiltIn(Props));

    /// <summary>Whether a system runs on this vehicle now (not switched off in the settings, and its cab is closed if it needs one).</summary>
    public bool IsEnabled(SystemState state) => Enabled(state);

    /// <summary>The context of one of this vehicle's systems, if it has it and it runs now (Framework 0.129.0), for an input that reads another
    /// system's figures.</summary>
    /// <summary>
    /// The state's kept context for reading (performance U2, Framework 0.625.0): a parameter, a condition, a flow. Never given a stage key, so
    /// it is the same whoever asks; a stage's entry or an event makes its own.
    /// </summary>
    public SystemContext ReadingContext(SystemState state) => state.reading ??= new SystemContext(this, state);

    public SystemContext? ContextOf(PhobosVehicleSystemDef def)
    {
        if (states == null) return null;
        foreach (SystemState state in states)
        {
            if (state.Def == def && Enabled(state)) return ReadingContext(state);
        }
        return null;
    }

    /// <summary>Counts up whenever something the Health tab shows may have changed (a hit, a repair, an update), so the tab rebuilds
    /// its rows then and only then. Derived, never saved.</summary>
    public int HealthViewVersion { get; private set; }

    /// <summary>The last day of each shown quantity, for the Systems tab's graphs.</summary>
    public QuantityHistory History { get; } = new();

    bool? closedCab;

    /// <summary>The cab's windows are down (Framework 0.233.0, hotboxing): smoke clears and the cab's air meets the outside faster. Saved.</summary>
    public bool WindowsDown;

    /// <summary>The player's "Idle to charge" switch (Framework 0.568.0, <see cref="ParkedCharging"/>): parked, the engine runs while the battery is low
    /// or the charge reserve holds anything off. Saved; set through <see cref="ParkedCharging.Set"/>.</summary>
    public bool IdleToCharge;

    /// <summary>Whether it is idling to charge now, for the start and stop lines' memory. Not saved: after a load it starts again only below the start line.</summary>
    internal bool ChargingParked;

    /// <summary>
    /// Whether colonists may use this vehicle by themselves while it is parked (Framework 0.289.0, people use parked vehicles; the owner's card
    /// of 25 Nov 2026: one switch per vehicle, on). Off keeps its stores for the road. Saved; set through <see cref="VehicleVisits.SetOpen"/>.
    /// </summary>
    public bool OpenToColony = true;

    /// <summary>
    /// What a jamming aircraft's pods jam (Framework 0.385.0; docs/development/electronic-warfare.md, EW4): radar, as before, by default. Read
    /// through <see cref="AircraftJamming"/>, which treats it as radar while D'thorga Radio Framework is not installed; set through
    /// <see cref="AircraftJamming.SetChoice"/>. Saved by name.
    /// </summary>
    public GroundJamMode AircraftJamChoice = GroundJamMode.Radar;

    /// <summary>
    /// Whether an aircraft's transponder answers every radar that asks, not friends only (slice 34 of the 6 Dec 2026 round, FDP14; the owner's
    /// card: "Two settings: friends only, or answering everyone"). Off, as before, by default. Read and set through <see cref="Transponder"/>.
    /// </summary>
    public bool AnswersEveryone;

    /// <summary>
    /// Whether the crew answers an enemy's call on guard as another faction's aircraft, not keeping radio silence (RD36; the owner's card of 15 Dec 2026). Off, as
    /// before, by default. Read and set through <see cref="GuardBluff"/>.
    /// </summary>
    public bool BluffsEnemies;

    /// <summary>Another faction's vehicle has had its one roll for arriving hotboxed (Framework 0.292.0: saved, so a load never rolls again).</summary>
    public bool RaiderHotboxRolled;

    /// <summary>Winds the windows down or up (Framework 0.253.0: the winder heard going down, S145, the owner's pick).</summary>
    public void SetWindowsDown(bool down)
    {
        if (down && !WindowsDown) VehicleSystemSounds.PlayOnce(this, VehicleSystemSoundDefOf.PhobosVehicleSystems_WindowsDown);
        WindowsDown = down;
    }

    /// <summary>Whether this vehicle's cab shelters everyone aboard (<see cref="Cabins"/>: the vehicle's own extension, its loadout's
    /// cabin block, then whether its author left every seat exposed).</summary>
    public bool ClosedCab
    {
        get
        {
            if (closedCab == null)
            {
                (bool closed, CabinReason reason) = Cabins.Judge(Vehicle?.VehicleDef, Props.loadout);
                closedCab = closed;
                if (!closed && Vehicle != null && Seen.Wants("vehicles.open-cab", Vehicle, reason.ToString()))
                    Seen.Note("vehicles.open-cab", Vehicle, Glass.PartOf(Vehicle) != null ? "open, with glass " + Glass.KindOf(Vehicle) : "open, no glass",
                        reason.ToString());
            }
            return closedCab.Value;
        }
    }

    /// <summary>Why the vehicle will not move now, cached on each update for the caravan's inspect text and Vehicle Framework's
    /// world-map checks; null when it may.</summary>
    public string? MoveRefusal { get; internal set; }

    /// <summary>Why the engine will not start now (a flat battery, a cold crank), cached beside <see cref="MoveRefusal"/> at each update
    /// (Framework 0.397.0): a halted convoy running its engines on the world map leaves such a vehicle's engine off. Null when it starts.</summary>
    public string? StartRefusal { get; private set; }

    /// <summary>
    /// Why colonists should not take this vehicle out on their own now, or null: a stage carrying <see cref="Effect_KeepFromWorkTrips"/>
    /// (boiling over, nearly out of coolant, no oil pressure; Framework 0.183.0, VW8). The player's orders are never refused by it. Cached
    /// beside <see cref="MoveRefusal"/> at every update; derived, never saved.
    /// </summary>
    public string? WorkTripRefusal { get; internal set; }

    /// <summary>The least a system's parameter may be, set by what is fitted (a large battery). Derived, never saved.</summary>
    public void SetParameterFloor(string name, float floor) => (ParameterFloors ??= new Dictionary<string, float>())[name] = floor;

    internal Dictionary<string, float>? ParameterFloors { get; private set; }

    /// <summary>
    /// Whether the cab has automatic climate control fitted: the player's setting gives it to every closed cab; otherwise the vehicle's
    /// own cab extension, its loadout's cabin block, or a spacer-tech design or later (agent rule, owner to revise).
    /// </summary>
    public bool ClimateControlFitted
    {
        get
        {
            if (!ClosedCab) return false;
            if (VehicleSystemsMod.Settings.climateControlAll) return true;
            climateFitted ??= Vehicle?.VehicleDef?.GetModExtension<PhobosVehicleCabinExtension>()?.climateControl == true
                || Props.loadout?.cabin.climateControl == true
                || (Vehicle?.VehicleDef != null && Vehicle.VehicleDef.techLevel >= TechLevel.Spacer);
            return climateFitted.Value;
        }
    }

    bool? climateFitted;

    /// <summary>Whether this vehicle tops its tank up from the caravan's cargo on the world map (Framework 0.137.0; owner, 18 Nov 2026:
    /// off until the player switches it on, so fuel carried to sell is not burned). Saved.</summary>
    public bool RefuelFromCargo;

    /// <summary>Whether the player has been told the cargo holds no more of this vehicle's fuel, so it is said once (derived, never saved).</summary>
    internal bool CargoFuelGoneTold;

    /// <summary>An aircraft set down on a journey to refuel from its cargo (Framework 0.139.0): the tick it lifts off again, 0 when it is
    /// not stopped. Saved, so a stop survives a save and load; CargoRefuel owns it.</summary>
    public int LandedRefuelUntil;
    /// <summary>The aircraft flew on the world map and has not yet been judged on arrival (avionics A4, RoughLandings). Saved, in case the game
    /// is saved in flight.</summary>
    public bool ArrivingFromWorld;
    /// <summary>Whether it was in the air over its map at the last rare tick (RoughLandings). Derived, never saved.</summary>
    public bool WasAirborneOnMap;

    /// <summary>Whether this session has already grounded the aircraft for its stop (Vehicle Framework's load puts it back in the air, so
    /// the stop is put back once after a load). Derived, never saved.</summary>
    internal bool LandedHoldApplied;

    /// <summary>Whether the player has been told the aircraft cannot set down here (water, mountains, an enemy's ground), so it is said
    /// once until it can. Derived, never saved.</summary>
    internal bool LandingRefusedTold;

    // ---- Saving ----

    /// <summary>Framework 0.247.0's each engine's hot-section life, by its role: read from older saves only, then taken into
    /// <see cref="partFigures"/> and dropped (PartFigures.Migrate).</summary>
    internal Dictionary<string, float>? engineHotSection;
    /// <summary>Each part's own figure of a quantity kept per part, by "quantity|part key" (Framework 0.248.0); null until one is kept. Saved.</summary>
    internal Dictionary<string, float>? partFigures;
    PartFigures? perPart;
    StartSequence? startSequence;
    /// <summary>Whether Vehicle Framework had it in flight at the last update, and where it stood then (StripDebris). Derived, never saved.</summary>
    internal bool debrisWasFlying;
    internal IntVec3 debrisLastCell = IntVec3.Invalid;
    SideTanks? sideTanks;
    EngineFeeds? engineFeeds;

    /// <summary>An aircraft's engines lit one after another before take-off (Framework 0.252.0). Derived, never saved.</summary>
    public StartSequence StartSequence => startSequence ??= new StartSequence(this);

    /// <summary>A twin's tank on each side and its cross-feed (Framework 0.252.0). Its split and mode are saved here.</summary>
    public SideTanks SideTanks => sideTanks ??= new SideTanks(this);

    /// <summary>Each aircraft engine's own fuel feed and oil (Framework 0.360.0, the vehicle standard's batch 3). Its sumps are saved here.</summary>
    public EngineFeeds EngineFeeds => engineFeeds ??= new EngineFeeds(this);
    FuelDirt? fuelDirt;
    /// <summary>How dirty the tank's fuel is (Framework 0.365.0, the fuel filter).</summary>
    public FuelDirt FuelDirt => fuelDirt ??= new FuelDirt(this);
    OilMetal? oilMetal;
    /// <summary>The chip detectors: metal shed into the engines' and gearboxes' oil by wear (Framework 0.365.0).</summary>
    public OilMetal OilMetal => oilMetal ??= new OilMetal(this);
    IntakeSeparator? intakeSeparator;
    /// <summary>A turbine aircraft's intake separator and its inlet barrier's clogging (Framework 0.365.0).</summary>
    public IntakeSeparator IntakeSeparator => intakeSeparator ??= new IntakeSeparator(this);

    /// <summary>Quantities kept per part: each engine's hot-section life, each wheel's brake wear (Framework 0.248.0, PartFigures).</summary>
    public PartFigures PartFigures => perPart ??= new PartFigures(this);

    /// <summary>The part layout this vehicle's saved parts follow (Framework 0.368.0, <see cref="PartLayouts"/>): a new vehicle is made with the
    /// current one; a vehicle loaded from an older save is moved over to it by PartsOnLoad. Saved.</summary>
    public int PartLayout = PartLayouts.Current;

    public override void PostExposeData()
    {
        base.PostExposeData();
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            savedValues = new Dictionary<string, float>();
            if (states != null)
            {
                foreach (SystemState state in states)
                {
                    for (int i = 0; i < state.values.Length; i++)
                    {
                        if (!state.Def.quantities[i].Derived) savedValues[ValueKey(state, i)] = (float)state.values[i];
                    }
                }
            }
            savedPartHealth = new Dictionary<string, float>();
            if (Vehicle?.statHandler != null)
            {
                foreach (string key in Props.addedKeys)
                {
                    VehicleComponent? part = Vehicle.statHandler.GetComponent(key);
                    if (part != null) savedPartHealth[key] = part.Health;
                }
            }
            servicedSaved = servicedThisRequest.ToList();
        }
        Scribe_Collections.Look(ref savedValues, "PhobosVehicleSystems_Values", LookMode.Value, LookMode.Value);
        // Framework 0.247.0 (per-engine realism step 4) saved each engine's hot-section life by its role; 0.248.0 reads it once, into the
        // per-part figures, and writes the new key only.
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            Scribe_Collections.Look(ref engineHotSection, "PhobosVehicleSystems_EngineHotSection", LookMode.Value, LookMode.Value);
        }
        Scribe_Collections.Look(ref partFigures, "PhobosVehicleSystems_PartFigures", LookMode.Value, LookMode.Value);
        // Framework 0.252.0: a twin's side tanks (step 11): how its fuel is split, which side leaks, and its cross-feed.
        Scribe_Values.Look(ref SideTanks.imbalance, "PhobosVehicleSystems_SideTankImbalance", 0f);
        Scribe_Values.Look(ref SideTanks.leakSide, "PhobosVehicleSystems_SideTankLeak", -1);
        Scribe_Values.Look(ref SideTanks.mode, "PhobosVehicleSystems_CrossFeed", CrossFeedMode.Automatic);
        Scribe_Values.Look(ref SideTanks.crewOpened, "PhobosVehicleSystems_CrossFeedCrewOpened", false);
        // Framework 0.360.0: each aircraft engine's own sump (the vehicle standard, batch 3).
        Scribe_Collections.Look(ref EngineFeeds.oil, "PhobosVehicleSystems_EngineOil", LookMode.Value);
        // Framework 0.365.0: each engine's and gearbox's metal in its oil, by part key (the chip detectors).
        Scribe_Collections.Look(ref OilMetal.metal, "PhobosVehicleSystems_OilMetal", LookMode.Value, LookMode.Value);
        // Framework 0.365.0: the intake separator's switch.
        Scribe_Values.Look(ref IntakeSeparator.mode, "PhobosVehicleSystems_SeparatorMode", Phobos.Framework.Vehicles.Rules.SeparatorMode.Automatic);
        Scribe_Collections.Look(ref loadSwitches, "PhobosVehicleSystems_Loads", LookMode.Value, LookMode.Value);
        // The graphs' history: the owner's exception to "derived state is never saved" (8 Nov 2026), a few kilobytes per vehicle.
        History.ExposeData(Props.systems);
        Scribe_Collections.Look(ref savedPartHealth, "PhobosVehicleSystems_PartHealth", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref servicedSaved, "PhobosVehicleSystems_Serviced", LookMode.Value);
        Scribe_Collections.Look(ref pipeUnderlays, "PhobosVehicleSystems_PipeUnderlays", LookMode.Value, LookMode.Deep);
        pipeUnderlays ??= new Dictionary<string, Phobos.Framework.Persistence.PipeUnderlay>();
        Scribe_Values.Look(ref lastUpdateTick, "PhobosVehicleSystems_LastUpdate", -1);
        // Framework 0.368.0: the part layout this vehicle was saved with; a save from before has none, and reads 0 (PartsOnLoad moves it over).
        Scribe_Values.Look(ref PartLayout, "PhobosVehicleSystems_PartLayout", 0, forceSave: true);
        Scribe_Values.Look(ref WindowsDown, "PhobosVehicleSystems_WindowsDown", false);
        Scribe_Values.Look(ref IdleToCharge, "PhobosVehicleSystems_IdleToCharge", false);
        Scribe_Values.Look(ref OpenToColony, "PhobosVisit_OpenToColony", true);
        Scribe_Values.Look(ref AircraftJamChoice, "PhobosJam_AircraftChoice", GroundJamMode.Radar);
        Scribe_Values.Look(ref AnswersEveryone, "PhobosVehicleSystems_TransponderEveryone", false);
        Scribe_Values.Look(ref BluffsEnemies, "PhobosVehicleSystems_BluffEnemies", false);
        Scribe_Values.Look(ref RaiderHotboxRolled, "PhobosLifeAboard_RaiderRolled", false);
        Scribe_Values.Look(ref serviceRequested, "PhobosVehicleSystems_ServiceRequested", false);
        Scribe_Values.Look(ref RefuelFromCargo, "PhobosVehicleSystems_RefuelFromCargo", false);
        Scribe_Values.Look(ref LandedRefuelUntil, "PhobosVehicleSystems_LandedRefuelUntil", 0);
        Scribe_Values.Look(ref ArrivingFromWorld, "PhobosVehicleSystems_ArrivingFromWorld", false);
        Conditions.ExposeData();
        Repairs.ExposeData();
        Fittings.ExposeData();
        Diagnostics.ExposeData();
        Events.ExposeData();
        Book.ExposeData("PhobosVehicleSystems_Logbook");
        Scribe_Values.Look(ref LastUnderFireTick, "PhobosVehicleSystems_LastUnderFire", -1);
        Scribe_Deep.Look(ref Trip, "PhobosVehicleSystems_Trip");
        Practised.ExposeData();
        Scribe_Values.Look(ref ArrivalFuelSet, "PhobosVehicleSystems_ArrivalFuelSet", false);
        Scribe_Collections.Look(ref lastNotice, "PhobosVehicleSystems_LastNotice", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            savedValues ??= new Dictionary<string, float>();
            loadSwitches ??= new Dictionary<string, bool>();
            savedPartHealth ??= new Dictionary<string, float>();
            lastNotice ??= new Dictionary<string, int>();
            servicedSaved ??= new List<string>();
            servicedThisRequest.Clear();
            servicedThisRequest.AddRange(servicedSaved);
            states = null;
            healthsRestored = false;
        }
    }

    static string ValueKey(SystemState state, int quantity) => state.Def.defName + "/" + state.Def.quantities[quantity].name;

    // ---- Lifecycle ----

    /// <summary>A vehicle made now (never loaded): its loadout's fittings for older saves are recorded as given, as it was built with them
    /// (the owner's card of 28 Nov 2026, "per-fitting record").</summary>
    public override void PostPostMake()
    {
        base.PostPostMake();
        if (Usable) Fittings.RecordOlderSaveFittingsGiven();
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (Usable) spawned.AddOrUpdate(Vehicle, this);
        VehicleSystemSounds.Settle(this);
        engineSound ??= EngineSound.For(Vehicle);
        fittings?.ReapplyGrades();    // before anything clamps a part to its maximum
        fittings?.SyncFuelCapacity(FuelExcess.Keep);    // extra tanks, before the tank first burns and is trimmed to capacity
        RestorePartHealths();
        if (Usable && !respawningAfterLoad) Fittings.RollEnemySet();
        // Framework 0.321.0: what it throws up as it moves, drawn by its map's effects emitter (registered only; nothing is made here).
        VehicleMotionFx.Register(this);
        // Framework 0.368.0: a fitting on a bay its design has taken out comes off into the cargo, before the factory gives anything.
        if (Usable) Fittings.SettleRemovedParts();
        // Aircraft service-life upgrades: a vehicle from an older save keeps what its loadout no longer starts with.
        if (Usable) Fittings.GiveOlderSaveFittings();
        // Framework 0.395.0: an upgrade node a fitting has replaced (the remote control kit on our trucks) becomes that fitting, once.
        if (Usable) Fittings.GiveForRetiredUpgrades();
        // Framework 0.356.0: what it left the factory with (a radio on aircraft, military vehicles and boats), once per fitting.
        if (Usable) Fittings.GiveFactoryFittings();
        // Framework 0.444.0: what a wrong hit weight cost a vehicle in an older save, given back once.
        if (Usable) Fittings.ReturnLostFittings();
        // Raiders arrive with the journey behind them (Framework 0.192.0, EM5): set once, on another faction's first spawn.
        if (!respawningAfterLoad) RaidFuel.SetOnArrival(this);
        powertrain?.ForgetGround();
        // After a load, once every thing stands: the old hidden pipes earlier versions laid are taken back once and made visible, and the pipes and conduits
        // are laid as the vehicle stands. Never from here directly (AGENTS.md: nothing is spawned from PostSpawnSetup).
        if (respawningAfterLoad && Usable) LongEventHandler.ExecuteWhenFinished(SettlePipesAfterLoad);
    }

    void SettlePipesAfterLoad()
    {
        if (!Vehicle.Spawned) return;
        VehiclePipes.AfterLoad(this);
        VehiclePipes.Update(this);
    }

    /// <summary>The work lamps (the work lights family, Framework 0.103.0): their light on the map, derived and never saved.</summary>
    public WorkLamps Lamps => lamps ??= new WorkLamps(this);
    WorkLamps? lamps;

    /// <summary>The headlights' beam on the map (Framework 0.104.0): derived and never saved.</summary>
    public Headlights Beams => beams ??= new Headlights(this);

    /// <summary>A fitted searchlight's pool on the map (Framework 0.366.0, the vehicle standard's batch 4): derived and never saved.</summary>
    public Searchlight Spot => spot ??= new Searchlight(this);
    Searchlight? spot;

    bool ranWithFuel;

    /// <summary>The tank is empty and the engine was running when it last had fuel (T6): the pump ran dry.</summary>
    public bool RanDry => ranWithFuel && Vehicle?.CompFueledTravel is { EmptyTank: true };
    Headlights? beams;

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        lamps?.PutOut();
        beams?.PutOut();
        spot?.PutOut();
        // A gravship lifts its pipes along with it.
        if (mode != DestroyMode.WillReplace) VehiclePipes.Leave(this);
        VehicleSystemSounds.EndAll(this);
        engineSound?.End();
        if (Vehicle != null) VehicleMotionFx.Unregister(Vehicle, map);
        base.PostDeSpawn(map, mode);
        if (Vehicle != null) spawned.Remove(Vehicle);
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (Vehicle != null) CabClimate.Forget(Vehicle);
        // Wrecked (Framework 0.707.0, RC8): a carried radioisotope generator may crack, a blast if the last blow was one this tick or the one before.
        if (mode == DestroyMode.KillFinalize && carriedGenerators != null && Vehicle != null)
            carriedGenerators.Wrecked(previousMap, Vehicle.Position, lastBlowExplosive && Phobos.Framework.GameNow.Ticks() - lastBlowTick <= 1);
    }

    public override void EventRegistration()
    {
        base.EventRegistration();
        if (registered || !Usable) return;
        registered = true;
        var events = new HashSet<VehicleEventDef>
        {
            VehicleEventDefOf.IgnitionOn, VehicleEventDefOf.IgnitionOff, VehicleEventDefOf.MoveStart, VehicleEventDefOf.MoveStop,
        };
        foreach (ResolvedSystem system in Props.systems)
        {
            foreach (EventRule rule in system.def.onEvents)
            {
                if (rule.eventDef != null) events.Add(rule.eventDef);
            }
        }
        foreach (VehicleEventDef eventDef in events)
        {
            VehicleEventDef captured = eventDef;
            Vehicle.AddEvent(captured, () => OnVehicleEvent(captured));
        }
        // The Health tab's rows go stale on a hit or a repair (DamageTaken fires under Combat Extended too; HealthChanged does not).
        Vehicle.AddEvent(VehicleEventDefOf.DamageTaken, () => HealthViewVersion++);
        Vehicle.AddEvent(VehicleEventDefOf.Repaired, () => HealthViewVersion++);
        Vehicle.AddEvent(VehicleEventDefOf.HealthChanged, () => HealthViewVersion++);
        // Under Combat Extended a hit raises "damage taken" alone, so the part requirements are asked again here (fault-read K1).
        Vehicle.AddEvent(VehicleEventDefOf.DamageTaken, () => WeaponMounts.AfterDamage(Vehicle));
        // People use parked vehicles (Framework 0.289.0): visitors climb out as the vehicle is drafted or sets off, before it goes anywhere;
        // one still aboard as it leaves the map rides on as a rider.
        Vehicle.AddEvent(VehicleEventDefOf.IgnitionOn, () => VehicleVisits.SettingOff(Vehicle));
        Vehicle.AddEvent(VehicleEventDefOf.MoveStart, () => VehicleVisits.SettingOff(Vehicle));
        Vehicle.AddEvent(VehicleEventDefOf.Despawned, () => VehicleVisits.Left(Vehicle));
        // Taking off through Vehicle Framework's own launch need not draft it first (fault-read F7); someone getting out ends their visit (F8).
        Vehicle.AddEvent(VehicleEventDefOf.AerialVehicleLaunch, () => VehicleVisits.SettingOff(Vehicle));
        Vehicle.AddEvent(VehicleEventDefOf.PawnExited, () => VehicleVisits.Exited(Vehicle));
        // Defenders in their trucks (Framework 0.292.0): a hit on another faction's vehicle at its base brings its sitters out.
        Vehicle.AddEvent(VehicleEventDefOf.DamageTaken, () => MapComponent_PhobosBaseDefenders.Hit(Vehicle));
        // The ammunition locker (Framework 0.319.0): what it holds decides the cargo figure, so cargo coming or going works it out again.
        Vehicle.AddEvent(VehicleEventDefOf.CargoAdded, () => AmmoLocker.CargoChanged(Vehicle));
        Vehicle.AddEvent(VehicleEventDefOf.CargoRemoved, () => AmmoLocker.CargoChanged(Vehicle));
        // Carried radioisotope generators (Framework 0.707.0, RC1): the cargo is read again only when it changes, and a resting vehicle is looked at.
        Vehicle.AddEvent(VehicleEventDefOf.CargoAdded, CarriedCargoChanged);
        Vehicle.AddEvent(VehicleEventDefOf.CargoRemoved, CarriedCargoChanged);
        // An aircraft taking off hears the refusals the player set to warn only (Framework 0.110.0).
        if (Vehicle.CompVehicleLauncher != null) Vehicle.AddEvent(VehicleEventDefOf.AerialVehicleLaunch, WarnAtLaunch);
        // Framework 0.254.0: grit thrown up as it leaves the ground through Vehicle Framework's own launch.
        if (Vehicle.CompVehicleLauncher != null) Vehicle.AddEvent(VehicleEventDefOf.AerialVehicleLaunch, () => StripDebris.OnLaunch(this));
        if (Powertrain != null)
        {
            // Once a second while it moves or flies, the drivetrain or turbine takes a sample; cargo and passengers change its mass.
            Vehicle.AddEvent(VehicleEventDefOf.ScanShort, OnScanShort);
            Vehicle.AddEvent(VehicleEventDefOf.CargoAdded, () => Powertrain?.MarkMassDirty());
            Vehicle.AddEvent(VehicleEventDefOf.CargoRemoved, () => Powertrain?.MarkMassDirty());
            Vehicle.AddEvent(VehicleEventDefOf.PawnEntered, () => Powertrain?.MarkMassDirty());
            Vehicle.AddEvent(VehicleEventDefOf.PawnExited, () => Powertrain?.MarkMassDirty());
            // An aircraft lifting off through Vehicle Framework's own launch pays for a lift beyond its engines (the player's setting).
            if (Powertrain.ChecksLiftAtLaunch) Vehicle.AddEvent(VehicleEventDefOf.AerialVehicleLaunch, () => HoverLimits.OnLaunch(Vehicle));
        }
    }

    void CarriedCargoChanged()
    {
        carriedGenerators?.MarkStale();
        BreakRest();
    }

    void OnScanShort()
    {
        Powertrain? train = Powertrain;
        if (train == null || !Usable || Tier != DetailTier.Full) return;
        bool active = train.IsAircraft ? Vehicle.Drafted || train.AircraftRunning : Vehicle.Spawned && Vehicle.vehiclePather != null && Vehicle.vehiclePather.Moving;
        if (!active && train.Cap >= 1f && train.Result.Rpm <= 0) return;
        using (PhobosTiming.Measure("vehicle sample")) train.Sample();
        // The engine load the systems read follows the sample just taken, so it never lags a change of flight phase or gear by the
        // seconds until the next full update (the inspect text showed "Load 50%" beside "Engine load 100%"; owner's screenshot, 11 Nov 2026).
        // Since Framework 0.130.0 (step S1) the sample refreshes the engine's one picture, which the load is read from.
        if (train.Full && EngineRunning && !WorkTurningEngine)
        {
            Engine = Engine.WithDrive((float)train.Result.Rpm, (float)train.Result.Load);
            EngineLoad = Engine.Load;
            // Step S4 (Framework 0.130.0): a fault's lost power holding the vehicle back where power runs short.
            if (EnginePowerFactor < 1f && train.Result.Limit == DriveLimit.Power && SeenInPlay.On) Seen.Note("vehicles.engine-power-lost", Vehicle, EnginePowerFactor.ToStringPercent());
        }
    }

    /// <summary>The engine sound that follows rpm and load, for a vehicle whose Def names one (derived, never saved).</summary>
    EngineSound? engineSound;

    /// <summary>Every tick, only for a vehicle with an engine sound of ours: a few assignments that keep its pitch and blend gliding.</summary>
    public override void CompTick()
    {
        base.CompTick();
        engineSound?.Tick(this);
        beams?.Tick();
        spot?.Tick();
        Overrun?.Tick();
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        VehicleCostMeasure.CheckDone();
        // Framework 0.395.0: an upgrade half-built for a retired node is called off here, never at spawn (it sets materials down).
        fittings?.SettleRetiredHalfBuilt();
        RefreshBay();
        DetailTier was = Tier;
        Tier = ReadTier();
        bool firstRead = !tierRead;
        tierRead = true;
        if (Tier != was && !firstRead && VehicleSystemsMod.Logger.DebugEnabled)
        {
            VehicleSystemsMod.Logger.Debug(Vehicle.LabelShort + " (" + Vehicle.ThingID + ", " + (Vehicle.Faction?.Name ?? "no faction") + ") detail tier " + was + " -> " + Tier);
        }
        // A vehicle that has just become the player's (captured) starts its clock now: the hours it spent as another faction's,
        // when nothing evolved, are not caught up at once. From here it runs on the player's own settings.
        if (Tier == DetailTier.Full && was != DetailTier.Full && Current.Game != null) lastUpdateTick = Find.TickManager.TicksGame;
        // Avionics A4 (aircraft service-life upgrades): a landing since the last look, any faction's aircraft.
        RoughLandings.Watch(this);
        // Framework 0.321.0: drips under a vehicle leaking fuel, any faction's.
        VehicleFx.FuelDrips(Vehicle);
        // Walk-in cabins (Framework, vehicle cabins): close an empty one on the ground, and walk idle colonists out.
        if (Vehicle.GetComp<CompPhobosVehicleCabin>() is { } cabin) VehicleCabins.RareLook(cabin);
        // Life aboard (Framework 0.233.0): on a map here; on the road, the world component's look.
        // In flight between tiles too (Framework 0.236.0): Vehicle Framework keeps the aircraft among the world's pawns and ticks it there.
        if (Usable && (Vehicle.Spawned || Vehicle.GetAerialVehicle() != null)) LifeAboard.Look(this, null);
        switch (Tier)
        {
            case DetailTier.Full:
                using (PhobosTiming.Measure("vehicle rare tick / full"))
                {
                    // Performance U1 (Framework 0.625.0): a vehicle at rest catches the skipped hours up at its next full look.
                    if (!RestingLook()) UpdateNow();
                }
                // A trailer riding with this vehicle off the map does not tick: this vehicle catches it up (Framework 0.133.0).
                if (!Vehicle.Spawned && Hitch is { HoldsTowed: true, Trailer: { } held })
                {
                    // The vehicle held, and everything behind it in the line.
                    if (held.GetComp<CompPhobosVehicleSystems>() is { Usable: true } heldSystems) heldSystems.CatchUpTowedBy(this);
                    // Its cargo has no ticks either: without this, food in a towed trailer never aged on the road (Framework 0.216.0).
                    HeldGoods.AgeTowed(held);
                    foreach (VehiclePawn further in CompPhobosHitch.Behind(held))
                    {
                        if (further.GetComp<CompPhobosVehicleSystems>() is { Usable: true } furtherSystems) furtherSystems.CatchUpTowedBy(this);
                        HeldGoods.AgeTowed(further);
                    }
                }
                Presentation.NoticeStopped();
                // A trailer on wrecked gear behind it (Framework 0.322.0, EM42): told once, crawled, worn further.
                if (Hitch != null) TrailerFaults.Look(this, GenTicks.TickRareInterval / (float)GenDate.TicksPerHour);
                // Journeys away from any map (Framework 0.181.0, EM25): one state read on a vehicle at home.
                VehicleTrips.Look(this);
                // Hours on type and "their" vehicle (Framework 0.190.0, EM11 and EM12): a few dictionary additions while it moves.
                VehiclePractice.Look(this);
                OwnVehicles.LookHome(this);
                Lamps.Update();
                Beams.Update();
                Spot.Update();
                CookOff.RareTick(this);
                // The work store (Framework 0.272.0): what the work needs comes out of the cargo room; leftovers are set down once no work is pending.
                WorkStore?.TakeOutOfCargo(this);
                WorkStore?.SetDownLeftovers(this);
                FireWear.RareTick(this, lite: false);
                // A leaking tank feeds the fire (Framework 0.245.0, FR4; a setting, off): read only while the vehicle burns.
                LeakFire.RareTick(this);
                // Fire zones, their spread and the suppression systems (Framework 0.241.0, FR10): read only while the vehicle burns.
                if (Vehicle.GetComp<CompPhobosFireFighting>() is { } fireFighting) FireFighting.Look(fireFighting);
                // The player's crew leaves a burning vehicle once it stops (Framework 0.245.0, FR8; a setting): after suppression has had its go.
                CrewBailOut.PlayerRareTick(this);
                if (++pipeLooks >= RareTicksPerPipeLook)
                {
                    pipeLooks = 0;
                    using (PhobosTiming.Measure("vehicle pipes")) VehiclePipes.Update(this);
                }
                break;
            case DetailTier.Lite:
                // Hits are counted (Combat Extended writes part health without an event), nothing evolves.
                using (PhobosTiming.Measure("vehicle rare tick / lite"))
                {
                    if (states != null) PartWatch.SweepPartHealth();
                    UpdateLiteQuantities();
                    AdvanceLiteSystems();
                }
                Beams.Update();
                // Any faction's burning vehicle cooks off its ammunition (G13): cheap, read only while it burns.
                CookOff.RareTick(this);
                // Fire wears another faction's vehicle as it does the player's (Framework 0.221.0, FR6; a setting).
                FireWear.RareTick(this, lite: true);
                LeakFire.RareTick(this);
                // Any faction's vehicle with suppression fitted puts its fire out (Framework 0.241.0, FR10).
                if (Vehicle.GetComp<CompPhobosFireFighting>() is { } fireFightingLite) FireFighting.Look(fireFightingLite);
                // Another faction's crew leaves a burning vehicle or a dead hull (Framework 0.115.0, C2).
                CrewBailOut.RareTick(this);
                break;
            default:
                beams?.PutOut();
                spot?.PutOut();
                break;
        }
    }

    /// <summary>
    /// The few quantities another faction's vehicle keeps up on the light tier (Framework 0.123.0; owner, 17 Nov 2026: raiders feel the driver
    /// and the dark too): the rules Def's <c>liteTierQuantities</c>, today the driver's fitness (G1, G2) and driving in the dark (G9). Each is
    /// read from its own inputs and takes its stage quietly (no message, no effect on entering), so only its stat factors reach the vehicle:
    /// a raid with a hurt or tired driver, or a vehicle with no headlights at night, comes in slower. Nothing else evolves. Read on the rare
    /// tick: a few capacity reads and one light-grid look per moving vehicle.
    /// </summary>
    void UpdateLiteQuantities()
    {
        List<string> names = Rules.liteTierQuantities;
        if (names.Count == 0 || !Usable || Current.Game == null) return;
        EnsureStates();
        if (states == null) return;
        bool changed = false;
        foreach (SystemState state in states)
        {
            if (!Enabled(state)) continue;
            SystemContext? context = null;
            foreach (string name in names)
            {
                int q = state.Def.QuantityIndex(name);
                if (q < 0 || state.Def.quantities[q].derivedFrom is not { } inputs) continue;
                context ??= ReadingContext(state);
                double value = 1;
                foreach (MachineInput input in inputs) value *= input.Evaluate(context);
                state.values[q] = SystemIntegrator.Clamp(value, state.min[q], state.max[q]);
                int stage = StageOf(state, q);
                if (stage == state.stage[q]) continue;
                state.stage[q] = stage;
                changed = true;
            }
        }
        if (!changed) return;
        Factors.RecacheStatFactors();
        if (StatFactor(VehicleStatDefOf.MoveSpeed) < 1f && Seen.Wants("vehicles.lite-tier-slowed", Vehicle)) Seen.Note("vehicles.lite-tier-slowed", Vehicle, StatFactor(VehicleStatDefOf.MoveSpeed).ToString("0.##"));
    }

    /// <summary>
    /// The systems another faction's vehicle advances quietly on the light tier (Framework 0.793.0; the owner's card wm-track-captured-age of
    /// 19 Dec 2026, "Only what we saw it drive"): the rules Def's <c>liteTierSystems</c>, today the tracks and their pins. While it moves on a
    /// map, a rare tick's worth of hours of their flows runs, as the player's would; no stage is judged, so none of theirs takes effect, and a
    /// captured vehicle takes its stages quietly at its first full look (stagesSettled is never saved). A parked vehicle costs one pather read;
    /// a moving one, the listed systems' flows.
    /// </summary>
    void AdvanceLiteSystems()
    {
        List<string> names = Rules.liteTierSystems;
        if (names.Count == 0 || !Usable || Current.Game == null || !MovingNow) return;
        EnsureStates();
        if (states == null) return;
        double hours = GenTicks.TickRareInterval / (double)GenDate.TicksPerHour;
        bool any = false;
        foreach (SystemState state in states)
        {
            if (!names.Contains(state.Def.defName) || !Enabled(state)) continue;
            state.Def.Worker.Advance(ReadingContext(state), hours);
            any = true;
        }
        if (any && Seen.Wants("vehicles.lite-tier-tracks", Vehicle)) Seen.Note("vehicles.lite-tier-tracks", Vehicle);
    }

    /// <summary>
    /// Gives the appended parts back the healths saved by key, since Vehicle Framework loads them by place in the list: a part new since
    /// the save starts whole, and none is left above its maximum (PartHealthRule; Framework 0.83.1).
    /// </summary>
    void RestorePartHealths()
    {
        if (healthsRestored || Vehicle?.statHandler == null) return;
        healthsRestored = true;
        bool saveHeldParts = savedPartHealth.Count > 0;
        foreach (string key in Props.addedKeys)
        {
            VehicleComponent? part = Vehicle.statHandler.GetComponent(key);
            if (part == null) continue;
            double? saved = savedPartHealth.TryGetValue(key, out float value) ? value : null;
            // A part added one for each part of a role to an older save took the worn health of the one it replaces as it was made
            // (PartsOnLoad, Framework 0.273.3): it keeps that, rather than starting whole (fault-read 25 Nov 2026, E1).
            if (saved == null && EachPart.HealthFrom(Vehicle.VehicleDef, key) != null) saved = part.Health;
            // A spall liner starts at nothing, "not fitted", unless the save holds its health or its upgrade is fitted (Framework 0.207.0):
            // Vehicle Framework makes every part whole, which would hand a new truck a liner nobody fitted.
            // The turbocharger likewise starts at nothing on an engine without one (Framework 0.320.0).
            float health = key == Spall.LinerKey
                ? Spall.StartingHealth(Vehicle, part, saved.HasValue ? (float)saved.Value : null)
                : key == Turbochargers.Key ? Turbochargers.StartingHealth(this, part, saved.HasValue ? (float)saved.Value : null)
                : (float)PartHealthRule.Restored(saved, saveHeldParts, part.Health, part.MaxHealth);
            if (Mathf.Abs(part.Health - health) > 0.01f) part.SetHealth(health);
            PartWatch.RememberPartHealth(part);
        }
        Vehicle.statHandler.MarkAllDirty();
    }

    /// <summary>Whether its systems have been built yet (Framework 0.552.0): a reader that must not build them, such as an emitter source, asks first.</summary>
    public bool StatesBuilt => states != null;

    internal void EnsureStates()
    {
        if (states != null || !Usable) return;
        states = new List<SystemState>();
        RefreshCaches();
        foreach (ResolvedSystem system in Props.systems)
        {
            var state = new SystemState(system);
            var context = ReadingContext(state);
            system.def.Worker.Initialise(context);
            for (int i = 0; i < state.values.Length; i++)
            {
                // Framework 0.790.0: a reading that moved here from another system (readingsFormerlyIn) takes what was saved under that one,
                // once; the next save writes it under this system's name, so the conversion holds by itself.
                if (savedValues.TryGetValue(ValueKey(state, i), out float saved)
                    || (system.def.readingsFormerlyIn is { } former
                        && savedValues.TryGetValue(former + "/" + state.Def.quantities[i].name, out saved)))
                {
                    state.values[i] = SystemIntegrator.Clamp(saved, state.min[i], state.max[i]);
                }
            }
            system.def.Worker.UpdateDerived(context);
            for (int i = 0; i < state.values.Length; i++) state.stage[i] = StageOf(state, i);
            states.Add(state);
        }
        Conditions.RestoreStages();
        if (lastUpdateTick < 0 && Current.Game != null) lastUpdateTick = Find.TickManager.TicksGame;
        Factors.RecacheStatFactors();
        Capacities.RememberCapacities();
    }

    // ---- The update ----

    /// <summary>Catches the systems up to now: flows, stages and their effects. Safe to call often; does nothing twice in a tick.</summary>
    /// <param name="evenIfNoTimePassed">After a hit (Framework 0.120.5, fault-read A10): a second hit in the same tick found no time
    /// passed and read the systems as they were before it, so oxygen lost to it never counted. Forced, it advances by one tick.</param>
    public void UpdateNow(bool evenIfNoTimePassed = false)
    {
        if (updating || !Usable || Current.Game == null) return;
        updating = true;
        try
        {
            EnsureStates();
            RestorePartHealths();
            if (states == null) return;
            int now = Find.TickManager.TicksGame;
            double hours = ElapsedRule.Hours(now, lastUpdateTick, Rules.maxCatchUpHours);
            if (hours <= 0)
            {
                if (!evenIfNoTimePassed) return;
                hours = 1.0 / GenDate.TicksPerHour;
            }
            lastUpdateTick = now;
            PartWatch.SweepPartHealth();
            RefreshCaches();
            Powertrain?.ApplyFuel(hours);
            EngineLoads.ApplyConverterDraw(hours);
            // Framework 0.708.0 (rtg-carried, RC15's supply side): a carried radioisotope generator keeps the packs aboard charged, as a running engine does.
            if (EngineRunning || CarriedGenerators.Supply.Watts > 0) ChargeCarriedPacks(hours);
            // Framework 0.707.0 (RC7): a loose radioisotope generator's small dose to the people aboard.
            CarriedGenerators.DoseAboard(hours);
            foreach (SystemState state in states)
            {
                if (Enabled(state)) state.Def.Worker.Advance(ReadingContext(state), hours);
            }
            // Framework 0.247.0, generic since 0.248.0: a per-part quantity's gain shared among its parts, the figure then the worst part's,
            // before stages are judged.
            PartFigures.Sync();
            // Framework 0.252.0: grit thrown into the intakes on rough ground, and how a twin's fuel is split between its sides.
            StripDebris.Update(this, (float)hours);
            SideTanks.Update();
            // Framework 0.360.0 (the vehicle standard, batch 3): each aircraft engine's own fuel feed and oil.
            EngineFeeds.Update((float)hours);
            // Framework 0.365.0: fuel poured in since the last look, other than a depot's, is clean and thins the tank's dirt.
            FuelDirt.Update();
            // Framework 0.365.0: the chip detectors, after the services' restores and the stages' wear of the last look.
            OilMetal.Update((float)hours);
            // Framework 0.365.0: whether the intake separator is on, for the powertrain, the dust and the Dashboard until the next look.
            IntakeSeparator.Update();
            if (!stagesSettled)
            {
                // The first update: take the stages the true readings give, quietly, as where each starts (no effects on entry or exit).
                stagesSettled = true;
                foreach (SystemState state in states)
                {
                    for (int q = 0; q < state.values.Length; q++) state.stage[q] = StageOf(state, q);
                }
            }
            foreach (SystemState state in states)
            {
                // A switched-off system's values are frozen, so its stage is too: applying it would go on burning fuel or wearing a
                // part for as long as it stays off. Its stat factors are already left out (StagesInForce).
                if (Enabled(state)) EvaluateStages(state, (float)hours);
            }
            RunningWear((float)hours);
            Conditions.Advance((float)hours);
            Factors.RecacheStatFactors();
            History.Sample(states, now);
            string? refusalBefore = MoveRefusal;
            MoveRefusal = FirstRefusal(draft: false);
            StartRefusal = FirstRefusal(draft: true);
            WorkTripRefusal = FirstWorkTripRefusal();
            if (MoveRefusal != refusalBefore && VehicleSystemsMod.Logger.DebugEnabled)
            {
                VehicleSystemsMod.Logger.Debug(Vehicle.LabelShort + " (" + Vehicle.ThingID + ") " + (MoveRefusal == null ? "may move again (was: " + refusalBefore + ")" : "will not move: " + MoveRefusal));
            }
            HealthViewVersion++;
            HookUp.UpdateHookUp();
            if (ClosedCab && TryGetQuantity("cabTemperature", out float cab)) CabClimate.Set(Vehicle, cab);
            else CabClimate.Forget(Vehicle);
            SettleRest(hours);
        }
        finally
        {
            updating = false;
        }
    }

    // ---- Performance U1 (Framework 0.625.0; docs/development/performance-savings.md): a vehicle at rest. Most of the player's vehicles stand
    // parked most of the time, and their model's look changed nothing. The rest itself is the core's (MachineRest, shared with buildings
    // since Framework 0.629.0); what makes a vehicle still is said here. Only the model's part of the look is skipped: lamps, fire, pipes and
    // the rest run as before.

    readonly MachineRest rest = new();

    /// <summary>Whether this rare tick may skip the model's look: the last full look found the vehicle at rest, and nothing it stands in has
    /// changed since. Costs a few comparisons and one read of the air.</summary>
    bool RestingLook()
    {
        VehiclePawn vehicle = Vehicle;
        return rest.MaySkip(vehicle, !vehicle.Drafted && vehicle.vehiclePather is not { Moving: true }, vehicle.Spawned ? vehicle.AmbientTemperature : 0f,
            vehicle.CompFueledTravel?.Fuel ?? 0f);
    }

    /// <summary>After a full look: whether the vehicle rests, and what it rests in.</summary>
    void SettleRest(double hours) =>
        rest.Settle(Tier == DetailTier.Full && Vehicle.Spawned && !EngineRunning && !Moving && loadAmps <= 0f && (conditions == null || conditions.Count == 0),
            states!, hours, Vehicle, Ambient, Vehicle.CompFueledTravel?.Fuel ?? 0f);

    /// <summary>Something changed the vehicle from outside its look (a quantity set, a fitting, an event): it is looked at fully next time.</summary>
    internal void BreakRest() => rest.Break();

    /// <summary>
    /// A device's wear by running hours (GAT9, slice 10 of the 6 Dec 2026 round): each load with a <see cref="ElectricalLoadSpec.wearRole"/>
    /// that runs now wears that part by its share an hour, down to its floor. A load that is off, on standby, shed or without power costs
    /// nothing; the look over the loads reads no state for a load that wears nothing.
    /// </summary>
    void RunningWear(float hours)
    {
        IReadOnlyList<ElectricalLoadSpec> loads = Loads;
        float pace = -1f;
        for (int i = 0; i < loads.Count; i++)
        {
            ElectricalLoadSpec load = loads[i];
            if (load.wearRole == null || load.wearSharePerHour <= 0f || StateOf(load) != LoadState.Running) continue;
            // The wear setting (Framework 0.627.0): off, a running load wears nothing.
            if (pace < 0f) pace = (float)MachineWear.Factor;
            if (pace <= 0f) return;
            WearRole(load.wearRole, 0f, load.wearSharePerHour * hours * pace, load.wearFloorShare, shedsMetal: false);
        }
    }

    /// <summary>
    /// Booster packs and anything else with charges that recharge over time, carried in this vehicle's cargo, charge while its engine
    /// runs (the alternator's surplus; its draw on the electrical system is left out, an authored simplification).
    /// </summary>
    void ChargeCarriedPacks(double hours)
    {
        ThingOwner? cargo = Vehicle.inventory?.innerContainer;
        if (cargo == null) return;
        for (int i = 0; i < cargo.Count; i++)
        {
            if (cargo[i].TryGetComp<CompPhobosCharges>() is { } charges && charges.Props.rechargeHoursPerUse > 0 && !charges.Full) charges.Recharge(hours);
        }
    }

    void RefreshCaches()
    {
        VehiclePawn vehicle = Vehicle;
        // Framework 0.682.2: in flight, the air of the tile it is over. The game finds a flight's temperature at the flight's own Tile, the
        // last place it reached, so a whole leg was flown in the air of the place it took off from (the owner's C-17, 14 Dec 2026).
        Ambient = vehicle.ParentHolder is Vehicles.World.AerialVehicleInFlight aerial && FlightPlace.TileUnder(aerial) is { Valid: true } under
            ? GenTemperature.GetTemperatureAtTile(under)
            : vehicle.AmbientTemperature;
        CompFueledTravel? fuel = vehicle.CompFueledTravel;
        bool hasFuel = fuel == null || !fuel.EmptyTank;
        bool flying = vehicle.CompVehicleLauncher?.inFlight ?? false;
        Vehicles.World.VehicleCaravan? caravan = vehicle.GetVehicleCaravan();
        Air.RefreshAir(vehicle, caravan);
        bool caravanMoving = caravan != null && caravan.vehiclePather != null && caravan.vehiclePather.MovingNow;
        bool drafted = vehicle.Spawned && vehicle.Drafted;
        bool movingOnMap = vehicle.Spawned && vehicle.vehiclePather != null && vehicle.vehiclePather.Moving;
        // A trailer never moves under its own pather: the hitch sets its place each tick (Framework 0.133.0).
        Moving = movingOnMap || caravanMoving || flying || (IsTrailer && TowMoving());
        if (IsTrailer && Moving && SeenInPlay.On)
        {
            if (catchingUpFor != null) Seen.Note("vehicles.trailer-towed-world", vehicle);
            else Seen.Note("vehicles.trailer-towed", vehicle);
        }
        // Framework 0.397.0 (the owner's report of 1 Dec 2026): a halted convoy told to run its engines idles them on the world map, so the
        // air brakes' compressor and the hydraulic pump work without going into the map. Not a trailer (no engine), nor one that will not start.
        bool idling = caravan != null && !caravanMoving && !IsTrailer && StartRefusal == null && CaravanIdling.On(caravan);
        // Framework 0.568.0: parked on a map with its "Idle to charge" switch on, it idles while its battery needs it (ParkedCharging decides).
        idling |= !IsTrailer && StartRefusal == null && ParkedCharging.Runs(this, parked: vehicle.Spawned && !drafted && !movingOnMap && !flying);
        EngineRunning = hasFuel && (drafted || caravanMoving || flying || idling);
        EngineRunningRaw = EngineRunning;
        // Framework 0.252.0: an aircraft's engines light in turn from Vehicle Framework's own sign that the engine is on.
        StartSequence.Note(EngineRunningRaw);
        EngineLoad = EngineRunning ? (Moving ? 1f : 0.5f) : 0f;
        Powertrain? train = Powertrain;
        if (train != null && VehicleSystemsMod.Settings.drivetrainMode != DrivetrainMode.Off)
        {
            train.Sample();
            if (train.IsAircraft)
            {
                // Aircraft on a map: the flight framework's phase says whether the engines run (Vehicle Framework's flag is set only
                // while leaving the map).
                EngineRunning = hasFuel && (train.AircraftRunning || flying);
                Moving = train.AircraftMoving || flying;
            }
            if (train.Full) EngineLoad = EngineRunning ? (float)train.Result.Load : 0f;
        }
        // On the battery (the generator set's hybrid, Framework 0.104.0) the engine is off however the vehicle moves: no heat, sound, load or fuel.
        if (BatteryDrive is { OnBattery: true })
        {
            EngineRunning = false;
            EngineRunningRaw = false;
            EngineLoad = 0f;
        }
        // A set-up vehicle's work turns the engine with nobody driving. EngineRunningRaw stays as it was, so the drivetrain's fuel sum adds nothing: the work burns its own.
        // A trailer has no engine for its work to turn: its pumps and set-up run without one (Framework 0.133.0).
        engineDemands ??= IsTrailer ? new List<IVehicleEngineDemand>() : vehicle.AllComps.OfType<IVehicleEngineDemand>().ToList();
        WorkTurningEngine = false;
        bool workWanted = false;
        bool workByModel = true;
        float workPower = 0f;
        float hydraulicWork = 0f;
        int hydraulicJobs = 0;
        float groundDust = 1f;
        foreach (IVehicleEngineDemand demand in engineDemands)
        {
            if (demand.WantsEngine) workWanted = true;
            if (!demand.WantsEngine || !hasFuel || demand is CompPhobosSetUp { Stalled: true }) continue;
            EngineRunning = true;
            WorkTurningEngine = true;
            EngineLoad = Mathf.Max(EngineLoad, demand.EngineDemand);
            workPower = Mathf.Max(workPower, demand.WorkPowerShare);
            // Framework 0.784.0: how hard the working gear works, for the hydraulics' oil heat, dirt and hoses (not a generator set's turning).
            if (demand.WorksHydraulics)
            {
                hydraulicWork = Mathf.Max(hydraulicWork, demand.EngineDemand);
                // Framework 0.785.0 (card wm-flow-sharing): each such job working now shares the pump's flow.
                hydraulicJobs++;
                // Framework 0.787.0 (card wm-ground-wear): the dustiest ground a hydraulic job works, 1 for work that reads none.
                groundDust = Mathf.Max(groundDust, demand.GroundDust);
            }
            workByModel &= demand.FuelFromModel;
        }
        WorkPowerShare = WorkTurningEngine ? workPower : 0f;
        HydraulicWork = WorkTurningEngine ? hydraulicWork : 0f;
        HydraulicJobs = WorkTurningEngine ? hydraulicJobs : 0;
        HydraulicGroundDust = WorkTurningEngine ? groundDust : 1f;
        WorkFuelFromModel = WorkTurningEngine && workByModel && ModelBurnsWorkFuel;
        // T6 (Framework 0.106.0): whether the engine turned at the last look that still found fuel; frozen once the tank is empty, so a
        // tank that ran dry under a running engine is told from one drained while parked. Derived, never saved.
        if (hasFuel) ranWithFuel = EngineRunning;
        HookUp.shorePowered = null;
        HookUp.gridCarries = null;
        Switches.loadsCache = null;
        Switches.RefreshAutoSwitches();
        AccessoryPower.UpdateShedding();
        Switches.RefreshShortedLoads();
        AccessoryPower.UpdatePower();
        Reserve.UpdateStartReserve();
        loadAmps = 0f;
        if (states != null && states.Count > 0) loadAmps = EngineLoads.SumLoads(ReadingContext(states[0]));
        Reserve.Electrics = Reserve.ReadElectrics();
        AccessoryPower.NotifyShedding();
        AccessoryPower.NotifyPower();
        Reserve.NotifyStartReserve();
        Reserve.NotifyKeptForLife();
        AccessoryPower.UpdateFridge();
        // A cold box packed on a trailer in tow stays cold while its load on this vehicle runs (Framework 0.216.0).
        if (Hitch is { Trailer: not null } && AccessoryPower.LoadRuns(ColdInTow.LoadName)) ColdInTow.Chill(Vehicle);
        // A tank trailer's electric pump behind it runs while its load on this vehicle runs (Framework 0.283.0).
        if (Hitch is { Trailer: not null } && AccessoryPower.LoadRuns(TrailerPumpInTow.LoadName)) TrailerPumpInTow.Power(Vehicle);
        // A tank trailer's reverse-osmosis kit behind it treats while its load on this vehicle runs, on a map or the world map (Framework 0.318.0).
        if (Hitch is { Trailer: not null } && AccessoryPower.LoadRuns(TrailerTreatmentInTow.LoadName)) TrailerTreatmentInTow.Power(Vehicle);
        // Crosslink 5: the alternator takes shaft power for what the loads draw, so the engine works a little harder for them.
        float driveLoad = EngineLoad;
        bool wanted = drafted || caravanMoving || flying || (train?.IsAircraft == true && train.AircraftRunning) || workWanted;
        EngineWhy why = EngineStateRule.Why(BatteryDrive is { OnBattery: true }, EngineRunning, wanted, hasFuel, flying || (train?.IsAircraft == true && EngineRunning),
            Moving, WorkTurningEngine);
        // Step S1 (Framework 0.130.0): the engine's one picture, put together here and nowhere else. Since 0.131.0 the loads' share is the
        // whole ledger's: the alternator and everything else the engine drives.
        // Framework 0.249.0: steering effort, from the way the vehicle points changing since the last look while it moves.
        double heading = Vehicle.Spawned ? Phobos.VehicleSystems.CompPhobosHitch.VehicleHeading(Vehicle) : double.NaN;
        bool turning = EngineRunning && Moving && !double.IsNaN(heading) && !double.IsNaN(EngineLoads.lastHeading) && heading != EngineLoads.lastHeading;
        EngineLoads.lastHeading = heading;
        EngineLoads.SteeringWork = (float)ShaftLoadRule.SteeringWork(turning, Powertrain?.LastMovingSpeed ?? 0);
        float rpm = EngineRunning ? EngineRpm(VehicleEngineLoads.AlternatorFallbackIdleRpm, VehicleEngineLoads.AlternatorFallbackCruiseRpm) : 0f;
        Engine = new EngineState(why, rpm, driveLoad, EngineLoads.ReadLedger(rpm));
        EngineLoad = Engine.Load;
    }

    // ---- Thin air: VehicleAir (Framework 0.804.1, split by concern) ----

    // Holds working state only, made again when first asked and never saved: what is saved stays in PostExposeData here.
    VehicleAir? air;

    /// <summary>The air at this vehicle's height: its pressure and what it does to the engines and the cooling.</summary>
    internal VehicleAir Air => air ??= new VehicleAir(this);

    public float Elevation => Air.Elevation;
    public float AirPressure => Air.AirPressure;
    public float AirPowerFactor => Air.AirPowerFactor;
    public float AirCooling => Air.AirCooling;

    /// <summary>Thin air worth a line on the inspect pane: the engine has less than this share of its power left (authored).</summary>
    public const float ThinAirNoticed = 0.97f;

    /// <summary>The share of the engine's rated power standing work takes at the shaft now (Framework 0.131.0); 0 with none. Derived.</summary>
    public float WorkPowerShare { get; private set; }

    /// <summary>How hard its hydraulic working gear works now, 0 to 1 (Framework 0.784.0): the highest demand of a set-up work that runs on the
    /// hydraulics, 0 at rest. Derived each look, never saved.</summary>
    public float HydraulicWork { get; private set; }

    /// <summary>How many of its hydraulic jobs worked at the last look (Framework 0.785.0, card wm-flow-sharing): they share the pump's flow.</summary>
    public int HydraulicJobs { get; private set; }

    /// <summary>How dusty the ground its hydraulic jobs worked at the last look is, against soil at 1 (Framework 0.787.0, card wm-ground-wear):
    /// the dustiest of them. Derived each look, never saved.</summary>
    public float HydraulicGroundDust { get; private set; } = 1f;

    /// <summary>Whether a reading means anything on this vehicle, for the tabs and the diagnosis: a ground-only one does not on an aircraft.</summary>
    public bool Shows(QuantitySpec quantity) => !quantity.groundOnly || Powertrain?.IsAircraft != true;

    /// <summary>Whether the engine model burns the fuel for the standing work going on now (Framework 0.131.0): fuel follows engine load,
    /// the vehicle has a full ground drivetrain, and every work turning the engine allows it. Then the work burns no rate of its own.</summary>
    public bool WorkFuelFromModel { get; private set; }

    /// <summary>Whether this vehicle's work fuel could come from the engine model at all.</summary>
    public bool ModelBurnsWorkFuel => VehicleFittings.FuelFollowsModel && Powertrain is { Full: true, Ground: true }
        && Vehicle.CompFueledTravel?.Props.electricPowered != true;

    /// <summary>The engine's one picture (Framework 0.130.0, step S1): whether it turns and why, its speed, and the shares of its power that
    /// driving and the loads take. Put together at each update and refreshed by the once-a-second drive sample. Derived, never saved.</summary>
    public EngineState Engine { get; private set; }

    /// <summary>What this vehicle burned lately for each use (step S2), written by <see cref="VehicleFuel"/>. Derived, never saved.</summary>
    public VehicleFuelLog FuelLog { get; } = new();

    /// <summary>The share of the engine's rated power the switched-on loads take through the alternator now (crosslink 5): 0 with the
    /// player's setting off, the engine stopped, no rated power known, or an electric vehicle (its loads draw on the traction battery).
    /// Derived on each update, never saved.</summary>
    public float AccessoryShare => Engine.AccessoryShare;

    // ---- The engine-load ledger, the alternator and the belt: VehicleEngineLoads (Framework 0.804.1, split by concern) ----

    // Holds working state only, made again when first asked and never saved: what is saved stays in PostExposeData here.
    VehicleEngineLoads? engineLoads;

    /// <summary>The engine-load ledger: what turns on the engine's shaft, the alternator and its belt, and the electrical draw.</summary>
    internal VehicleEngineLoads EngineLoads => engineLoads ??= new VehicleEngineLoads(this);

    public IReadOnlyList<ShaftLoadNow> ShaftLoads => EngineLoads.ShaftLoads;
    public float LedgerKw => EngineLoads.LedgerKw;
    public float LedgerExtraKw => EngineLoads.LedgerExtraKw;
    public float LedgerExtraShare => EngineLoads.LedgerExtraShare;
    public float BeltGrip => EngineLoads.BeltGrip;
    public float GeneratorKw => EngineLoads.GeneratorKw;
    public float AlternatorKw => EngineLoads.AlternatorKw;
    public double BaselineShaftKwAt(double rpm) => EngineLoads.BaselineShaftKwAt(rpm);
    public double CruiseGeneratorKw() => EngineLoads.CruiseGeneratorKw();
    public float DriveShare(string role, float missing = 1f) => EngineLoads.DriveShare(role, missing);
    public float AlternatorRpm() => EngineLoads.AlternatorRpm();
    public float AlternatorOutputShare() => EngineLoads.AlternatorOutputShare();
    internal float ElectricalVolts() => EngineLoads.ElectricalVolts();
    public float SteeringWork => EngineLoads.SteeringWork;
    public float LampShare => EngineLoads.LampShare;
    public float BaselineLoadAmps => EngineLoads.BaselineLoadAmps;
    public float WantedLoadAmps => EngineLoads.WantedLoadAmps;
    public float AmpsNow(ElectricalLoadSpec load, SystemContext context) => EngineLoads.AmpsNow(load, context);
    public float AmpsNow(ElectricalLoadSpec load) => EngineLoads.AmpsNow(load);

    // ---- Vehicle accessories (Framework 0.129.0; docs/development/vehicle-accessories.md, the power budget) ----

    /// <summary>The ability a house battery fitting grants, and the house battery system's quantity.</summary>
    public const string HouseBatteryGrant = "HouseBattery";

    // ---- Accessories' power, the house battery, the outlet, the fridge and load shedding: VehicleAccessoryPower (Framework 0.804.1, split by concern) ----

    // Holds working state only, made again when first asked and never saved: what is saved stays in PostExposeData here.
    VehicleAccessoryPower? accessoryPower;

    /// <summary>The power budget of the vehicle's accessories: the house battery, the outlet, the fridge and which loads are shed.</summary>
    internal VehicleAccessoryPower AccessoryPower => accessoryPower ??= new VehicleAccessoryPower(this);

    public float CampLoadAmps => AccessoryPower.CampLoadAmps;
    public bool HouseBatteryFitted => AccessoryPower.HouseBatteryFitted;
    public float OutletWatts => AccessoryPower.OutletWatts;
    public bool OutletGiving => AccessoryPower.OutletGiving;
    public bool LoadRunning(string name) => AccessoryPower.LoadRunning(name);
    public bool OutletWanted => AccessoryPower.OutletWanted;
    public float? ChilledTemperature(Thing thing) => AccessoryPower.ChilledTemperature(thing);
    public float CargoAir => AccessoryPower.CargoAir;
    public float? CargoTemperature(Thing thing) => AccessoryPower.CargoTemperature(thing);
    public int ShedDepth => AccessoryPower.ShedDepth;
    public bool LoadsPowered => AccessoryPower.LoadsPowered;

    // ---- Keeping the start, the charge reserve and the battery in words: VehicleChargeReserve (Framework 0.804.1, split by concern) ----

    // Holds working state only, made again when first asked and never saved: what is saved stays in PostExposeData here.
    VehicleChargeReserve? reserve;

    /// <summary>The charge kept for the next start and for life aboard, and the battery's state in words.</summary>
    internal VehicleChargeReserve Reserve => reserve ??= new VehicleChargeReserve(this);

    public int ReserveDepth => Reserve.ReserveDepth;
    public bool ReserveOnCharge => Reserve.ReserveOnCharge;
    public string KeptForStartKey => Reserve.KeptForStartKey;
    public string? KeptForStartText => Reserve.KeptForStartText;
    public string? KeptForStartWhy(string name) => Reserve.KeptForStartWhy(name);
    public ElectricalStatus Electrics => Reserve.Electrics;
    public bool TryStartLine(string quantity, out float reading, out double line) => Reserve.TryStartLine(quantity, out reading, out line);

    /// <summary>Why this aircraft may not take off now (Framework 0.106.0: Effect_RefuseLaunch, such as flight controls too damaged to
    /// fly), from the stages at the last update; null when it may. Only the player's aircraft are refused.</summary>
    public string? LaunchRefusal()
    {
        if (!Usable || states == null || Vehicle.Faction != Faction.OfPlayer) return null;
        // Framework 0.252.0: the engines still lighting one after another.
        if (StartSequence.Refusal() is { } starting) return starting;
        foreach ((SystemContext context, StageSpec stage, string _) in StagesInForce())
        {
            foreach (MachineEffect shared in stage.effects)
            {
                // Framework 0.625.0: only a vehicle effect refuses or changes a vehicle's figures; a shared one gives the default here.
                if (shared is not VehicleSystemEffect effect) continue;
                if (!effect.Active(context)) continue;
                string? reason = effect.LaunchRefusal(context);
                if (reason != null) return reason;
            }
        }
        return null;
    }

    /// <summary>At take-off, the warnings of refusals the player set to warn only (Framework 0.110.0: blind flying), once each.</summary>
    void WarnAtLaunch()
    {
        if (!Usable || states == null || Vehicle.Faction != Faction.OfPlayer) return;
        foreach ((SystemContext context, StageSpec stage, string _) in StagesInForce())
        {
            foreach (MachineEffect shared in stage.effects)
            {
                // Framework 0.625.0: only a vehicle effect refuses or changes a vehicle's figures; a shared one gives the default here.
                if (shared is not VehicleSystemEffect effect) continue;
                if (effect.Active(context) && effect.LaunchWarning(context) is { } warning)
                {
                    Messages.Message(warning, Vehicle, MessageTypeDefOf.CautionInput, historical: false);
                }
            }
        }
    }

    int StageOf(SystemState state, int quantity) => MachineStages.StageOf(state, quantity, Enabled(state));

    internal void EvaluateStages(SystemState state, float hours)
    {
        // Performance U2 (Framework 0.625.0): the state's own staging context, set clean; a fresh one only if a stage path is already in it.
        if (state.stagingInUse)
        {
            EvaluateStages(state, hours, new SystemContext(this, state));
            return;
        }
        SystemContext context = state.staging ??= new SystemContext(this, state);
        context.StageKey = "";
        context.StageFalling = true;
        state.stagingInUse = true;
        try
        {
            EvaluateStages(state, hours, context);
        }
        finally
        {
            state.stagingInUse = false;
        }
    }

    void EvaluateStages(SystemState state, float hours, SystemContext context) => MachineStages.Evaluate(state, context, hours, Enabled(state), this);

    /// <summary>A stage changed (Framework 0.629.0: the walk itself is the core's, MachineStages): the log, the chime, the graphs and seen in play.</summary>
    void IMachineStageWatcher.StageChanged(MachineSystemState machine, int q, StageSpec? old, StageSpec? entered, int index)
    {
        SystemState state = (SystemState)machine;
        if (VehicleSystemsMod.StagesLog.DebugEnabled)
        {
            VehicleSystemsMod.StagesLog.Debug(Vehicle.LabelShort + " (" + Vehicle.ThingID + ") " + state.Def.defName + "." + state.Def.quantities[q].name
                + " = " + state.values[q].ToString("0.###") + ": " + (old?.label ?? "no stage") + " -> " + (entered?.label ?? "no stage"));
        }
        if (entered == null) return;
        // A red lamp lighting: one soft chime (the dashboard shows the same rule).
        if (entered.notable && entered.Severe && state.Def.quantities[q].telltale != null) VehicleSystemSounds.Chime(this);
        // A stage worth a look marks the graphs; not the stages a load works out again (they are not saved).
        // A logged stage (Framework 0.290.0) is kept too, for the test list's saved histories.
        if (entered.Recorded && state.staged) RecordEvent(VehicleEventKind.Stage, state.Def.defName, state.Def.quantities[q].name, index);
        // Seen in play (Framework 0.123.0): the key is built from the quantity's name; config/test-evidence.json lists it as a prefix.
        // Framework 0.138.0: the stage is the note's case, so a warning and the refusal after it are both noted, per vehicle.
        if (entered.Recorded && state.staged && Seen.On)
        {
            string key = "vehicles.stage." + state.Def.quantities[q].name;
            // A refusal straight from a warning that stood unnoted (entered at load, which notes nothing, or in an earlier
            // session): the warning is noted first, as it really stood before the refusal and its message fired when it was
            // entered (message cooldowns are not saved, so a load shows it). Without this the test list's order check read a
            // session's first refusal as one with no warning (the Abrams, 19 Nov 2026, row 69).
            if (entered.Severe && old is { notable: true, Severe: false } && Seen.Wants(key, Vehicle, old.label)) Seen.Note(key, Vehicle, old.label, old.label);
            // Framework 0.705.0: a refusal reached past its warning in one step (a fire that wrecks the battery, a start that draws a weak
            // one down at once) says so, so the order check does not read it as a missing warning (row 69, the Bang Bus and the Osprey).
            string detail = entered.Severe && SkippedWarning(state.Def.quantities[q].stages, old, index)
                ? entered.label + ", all at once"
                : entered.label;
            Seen.Note(key, Vehicle, detail, entered.label);
        }
    }

    /// <summary>Whether a warning stage lay between the stage left and the one entered (only asked with seen-in-play on, at a refusal).</summary>
    static bool SkippedWarning(List<StageSpec> stages, StageSpec? old, int entered)
    {
        if (old == null) return false;
        var warning = new bool[stages.Count];
        for (int i = 0; i < stages.Count; i++) warning[i] = stages[i].notable && !stages[i].Severe;
        return StageSkipRule.SkippedWarning(warning, stages.IndexOf(old), entered);
    }

    void OnVehicleEvent(VehicleEventDef eventDef)
    {
        BreakRest();
        if (Tier != DetailTier.Full)
        {
            // Another faction's headlights come on as it sets off and go out as it stops, without its electrics.
            if (Tier == DetailTier.Lite) Beams.Update();
            return;
        }
        if (!Usable) return;
        if (eventDef == VehicleEventDefOf.MoveStart) VehiclePipes.Leave(this);
        else if (eventDef == VehicleEventDefOf.MoveStop) VehiclePipes.Update(this);
        // Starting or stopping the engine where it stands leaves its pipes and conduits as they lie (the owner's answer of 12 Dec 2026, R5): each piece
        // taken up or laid makes the game rebuild that net, and Vehicles at Work starts a vehicle each time it sets it to work.
        UpdateNow();
        Beams.Update();
        spot?.Update();
        // The work lamps go out as the vehicle sets off and light as it stops, not at the next rare tick (Framework 0.171.0).
        if (eventDef == VehicleEventDefOf.MoveStart || eventDef == VehicleEventDefOf.MoveStop) Lamps.Update();
        if (states == null) return;
        foreach (SystemState state in states)
        {
            if (!Enabled(state)) continue;
            var context = new SystemContext(this, state) { StageKey = state.Def.defName + "/event/" + eventDef.defName };
            foreach (EventRule rule in state.Def.onEvents)
            {
                if (rule.eventDef != eventDef) continue;
                foreach (MachineEffect effect in rule.effects)
                {
                    if (effect.Active(context)) effect.OnEnter(context);
                }
            }
        }
        // Seen in play (Framework 0.301.0, row 73): a tank run dry, under a running engine (the fuel pump's damage) or drained while parked.
        if (eventDef.defName == "OutOfFuel") Seen.Note("vehicles.ran-dry", Vehicle, null, RanDry ? "running" : "parked");
    }

    // ---- What each bound part's health was when last seen, and its hits: VehiclePartWatch (Framework 0.804.1, split by concern) ----

    // Holds working state only, made again when first asked and never saved: what is saved stays in PostExposeData here.
    VehiclePartWatch? partWatch;

    /// <summary>The health each bound part had when the systems last saw it, and what a hit's loss does.</summary>
    internal VehiclePartWatch PartWatch => partWatch ??= new VehiclePartWatch(this);

    public void Notify_PartSeen(string role, VehicleComponent part, DamageDef? damage = null) => PartWatch.Notify_PartSeen(role, part, damage);
    public void RememberAllPartHealths() => PartWatch.RememberAllPartHealths();
    public string DebugPartMemory() => PartWatch.DebugPartMemory();

    /// <summary>A fitting or a tune came or went: the drivetrain is built again with them, and the stats and tabs follow.</summary>
    internal void Notify_FittingsChanged()
    {
        powertrain = null;
        powertrainBuilt = false;
        Switches.loadsCache = null;
        AccessoryPower.shedRanks = null;
        Vehicle.statHandler?.MarkAllDirty();
        Repairs.Invalidate();
        HealthViewVersion++;
        // A newly fitted extinguisher arrives full (Framework 0.241.0, FR10).
        FireFighting.FittingsChanged(this);
        // A turbocharger fitted is a new one, and one taken off leaves its part at nothing (Framework 0.320.0).
        Turbochargers.FittingsChanged(this);
        // A store kept as a share of a capacity keeps its amount when a fitting changes the capacity (Framework 0.344.0).
        Capacities.KeepAmountsThroughFittings();
    }

    // ---- Amounts kept through a change of capacity: VehicleCapacityMemory (Framework 0.804.1, split by concern) ----

    // Holds working state only, made again when first asked and never saved: what is saved stays in PostExposeData here.
    VehicleCapacityMemory? capacities;

    /// <summary>The capacities each system had before a change of fittings, so the amounts they hold keep their share.</summary>
    internal VehicleCapacityMemory Capacities => capacities ??= new VehicleCapacityMemory(this);

    internal bool PartPlays(VehicleComponent part, string role) => Props.roleKeys.TryGetValue(role, out List<string>? keys) && keys.Contains(part.props.key);

    readonly ProgressWatch freeRepairWatch = new();
    int repairsPausedUntil = -1;

    /// <summary>The watchdog has stood mechanics down from this vehicle for now. Derived, never saved: a load simply tries again.</summary>
    public bool RepairsPaused
    {
        get
        {
            if (repairsPausedUntil < 0) return false;
            int now = Find.TickManager.TicksGame;
            return now < repairsPausedUntil && repairsPausedUntil - now <= PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().repairPauseTicks;
        }
    }

    /// <summary>A step of Vehicle Framework's free repair finished: true when the steps have stopped raising the vehicle's health.</summary>
    public bool Notify_FreeRepairStep(Pawn mechanic)
    {
        PhobosVehicleRulesDef rules = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();
        float health = Vehicle.statHandler.components.Sum(part => part.Health);
        if (!freeRepairWatch.Note(Find.TickManager.TicksGame, health, rules.repairStallTicks, rules.repairStepGapTicks)) return false;
        PauseRepairs(mechanic);
        return true;
    }

    /// <summary>Stands repairs to this vehicle down for a while and says so, instead of a mechanic working for ever at nothing.</summary>
    public void PauseRepairs(Pawn? mechanic)
    {
        // Framework 0.139.1: already stood down, it is not said again (six reports of one stall, 18 Nov 2026).
        if (RepairsPaused) return;
        repairsPausedUntil = Find.TickManager.TicksGame + PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().repairPauseTicks;
        freeRepairWatch.Reset();
        VehicleSystemsMod.Logger.Warn("Repairs to " + Vehicle.LabelShort + " (" + Vehicle.def.defName + ") got nowhere for " + (mechanic?.LabelShort ?? "a mechanic") + "; standing down for now.");
        if (Vehicle.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosVehicleSystems_RepairStalled".Translate(Vehicle.LabelShort.Named("VEHICLE")), Vehicle, MessageTypeDefOf.NegativeEvent);
        }
    }

    /// <summary>A part mended away from a map (a garage), where no update will see its health rise: what a repair clears, clears now.</summary>
    public void Notify_RepairedAway(VehicleComponent part, float healthBefore)
    {
        if (healthBefore <= 0f) fittings?.LoseWith(part);
        PartWatch.RememberPartHealth(part);
        if (conditions == null || conditions.Count == 0) return;
        conditions.OnHealthRose(part, healthBefore, part.Health);
        AfterConditionsChanged();
    }

    /// <summary>Gives a part of the role the condition with a cause already written (Framework 0.187.0: a surge from the grid).</summary>
    public void AddCondition(string role, PhobosVehicleConditionDef def, float amount, string system, Phobos.Framework.Persistence.CauseNote cause)
    {
        if (!Usable || amount <= 0f) return;
        VehicleComponent? chosen = PartsOf(role).FirstOrDefault();
        if (chosen == null) return;
        Conditions.Add(def, chosen, role, system, amount, cause);
        AfterConditionsChanged();
    }

    /// <summary>Gives a part of the role the condition, or adds to it where a part already has it (Effect_AddCondition). The stage that
    /// gave it is kept as its cause (Framework 0.181.0, EM24).</summary>
    public void AddCondition(string role, PhobosVehicleConditionDef def, float amount, string system, string? causeKey = null)
    {
        if (!Usable || amount <= 0f) return;
        VehicleComponent? chosen = null;
        foreach (VehicleComponent part in PartsOf(role))
        {
            chosen ??= part;
            if (conditions != null && conditions.Holds(def, part.props.key))
            {
                chosen = part;
                break;
            }
        }
        if (chosen != null) Conditions.Add(def, chosen, role, system, amount, causeKey == null ? null : Phobos.Framework.Persistence.CauseNote.Strain(causeKey, Vehicle.Tile));
    }

    /// <summary>Uses up so many of a thing from the vehicle's work store, then its cargo; in a convoy away from any map, the whole convoy's
    /// (Framework 0.181.0, EM1). The store first (Framework 0.272.0), so supplies an older save carried in the hold are still used.</summary>
    // A building named as a supply is used up packed (PackedThings, Framework 0.265.0).
    internal void TakeFromCargo(ThingDef def, int count)
    {
        int fromStore = WorkStore?.Take(def, count, NoteTaken) ?? 0;
        if (fromStore < count) Phobos.Framework.Items.PackedThings.Take(Servicing.CargoNow(), def, count - fromStore, NoteTaken);
    }

    /// <summary>
    /// What the things just used up held, by Def (Framework 0.333.0: a house battery's charge, read from the battery a fitting was made
    /// from). Kept only for the tick it was taken in, since a fitting reads it in the same breath as its materials are paid. Never saved.
    /// </summary>
    readonly List<TakenKit> takenKits = new();
    int takenTick = -1;

    /// <summary>One thing used up: its Def, the charge it held (null when it holds none), and its health, nothing to whole (Framework
    /// 0.344.0: a lead-acid house battery's wear travels as its hit points).</summary>
    internal readonly record struct TakenKit(ThingDef Def, double? Charge, double Health);

    void NoteTaken(Thing thing)
    {
        int now = GameNow.Ticks();
        if (now != takenTick)
        {
            takenKits.Clear();
            takenTick = now;
        }
        double? charge = thing.TryGetComp<Phobos.Framework.Items.CompPhobosCharges>() is { } charges ? charges.Share : null;
        double health = thing.def.useHitPoints && thing.MaxHitPoints > 0 ? (double)thing.HitPoints / thing.MaxHitPoints : 1.0;
        for (int i = 0; i < thing.stackCount; i++) takenKits.Add(new TakenKit(thing.def, charge, health));
    }

    /// <summary>The things of these Defs used up this tick, which are then forgotten; empty when none were.</summary>
    internal List<TakenKit> TakeTakenKits(IEnumerable<ThingDef> defs)
    {
        var kits = new List<TakenKit>();
        if (takenTick != (GameNow.Ticks())) return kits;
        var wanted = new HashSet<ThingDef>(defs);
        for (int i = takenKits.Count - 1; i >= 0; i--)
        {
            if (!wanted.Contains(takenKits[i].Def)) continue;
            kits.Add(takenKits[i]);
            takenKits.RemoveAt(i);
        }
        return kits;
    }

    /// <summary>Where haulers lay out the supplies for this vehicle's own work (Framework 0.272.0): no cargo room, no weight.</summary>
    public CompPhobosWorkStore? WorkStore => workStore ??= Vehicle?.GetComp<CompPhobosWorkStore>();
    CompPhobosWorkStore? workStore;

    /// <summary>A destroyed part replaced: back to a share of its full health, from which the ordinary free repair continues.</summary>
    internal void RestorePart(VehicleComponent part, float healthShare)
    {
        part.SetHealth(Mathf.Max(1f, part.MaxHealth * healthShare));
        PartWatch.RememberPartHealth(part);
        Vehicle.statHandler.MarkAllDirty();
    }

    /// <summary>A repair finished: what depends on the parts and conditions follows now.</summary>
    internal void AfterRepair()
    {
        UpdateNow();
        AfterConditionsChanged();
    }

    /// <summary>For the dev action: sets the condition on the role's first part to a severity (0 removes it) and says what it did.</summary>
    public string DebugSetCondition(string role, PhobosVehicleConditionDef def, float severity)
    {
        UpdateNow();
        VehicleComponent? part = PartsOf(role).FirstOrDefault();
        if (part == null || states == null) return Vehicle.LabelShort + " has no part playing " + role + ".";
        Conditions.Set(def, part, role, states.Count > 0 ? states[0].Def.defName : "", severity);
        AfterConditionsChanged();
        return Vehicle.LabelShort + ": " + def.defName + " on " + part.props.key + " at " + severity.ToString("0.##") + ".";
    }

    /// <summary>A condition came, grew or went outside an update: its stages, the stat factors, the refusals and the tab follow now.</summary>
    internal void AfterConditionsChanged()
    {
        if (states == null) return;
        Conditions.EvaluateAll();
        Factors.RecacheStatFactors();
        MoveRefusal = FirstRefusal(draft: false);
        StartRefusal = FirstRefusal(draft: true);
        WorkTripRefusal = FirstWorkTripRefusal();
        HealthViewVersion++;
        // A hit that shorts the wiring (G12, Framework 0.123.0) puts its circuits out at once, not at the next update; a repair brings them back.
        if (Tier != DetailTier.Full || states.Count == 0) return;
        Switches.RefreshShortedLoads();
        loadAmps = EngineLoads.SumLoads(ReadingContext(states[0]));
        Beams.Update();
        spot?.Update();
    }

    /// <summary>Every stage in force, with the context its effects run in: the systems' quantities, then the parts' conditions. The
    /// one list the refusals, the stat factors and their reasons read, so a condition acts exactly as a system's stage does.</summary>
    internal IEnumerable<(SystemContext context, StageSpec stage, string owner)> StagesInForce()
    {
        if (states == null) yield break;
        foreach (SystemState state in states)
        {
            if (!Enabled(state)) continue;
            var context = ReadingContext(state);
            for (int q = 0; q < state.values.Length; q++)
            {
                StageSpec? stage = state.CurrentStage(q);
                if (stage != null) yield return (context, stage, state.Def.quantities[q].label);
            }
        }
        if (conditions == null) yield break;
        foreach (VehicleCondition condition in conditions.All)
        {
            StageSpec? stage = condition.CurrentStage;
            if (stage == null) continue;
            SystemContext? context = conditions.ContextFor(condition);
            if (context != null) yield return (context, stage, condition.def!.label);
        }
    }

    // ---- Quantities ----

    /// <summary>A quantity of any system running on this vehicle. A system switched off in the settings, or a cab system on an open
    /// vehicle, reads as absent: its last value is frozen, and other systems must not go on reading it (the crew kept feeling a
    /// switched-off cab's last temperature, and a cab heater would have read a switched-off cooling system's frozen coolant).</summary>
    public bool TryGetQuantity(string name, out float value)
    {
        if (states != null)
        {
            foreach (SystemState state in states)
            {
                if (!Enabled(state)) continue;
                int index = state.Def.QuantityIndex(name);
                if (index >= 0)
                {
                    value = (float)state.values[index];
                    return true;
                }
            }
        }
        value = 0f;
        return false;
    }

    public void SetQuantity(string name, float value) => ChangeQuantity(name, _ => value);

    public void AddToQuantity(string name, float amount) => ChangeQuantity(name, current => current + amount);

    void ChangeQuantity(string name, System.Func<double, double> change)
    {
        BreakRest();
        EnsureStates();
        if (states == null) return;
        foreach (SystemState state in states)
        {
            int index = state.Def.QuantityIndex(name);
            if (index < 0 || state.Def.quantities[index].Derived) continue;
            state.values[index] = SystemIntegrator.Clamp(change(state.values[index]), state.min[index], state.max[index]);
            state.Def.Worker.UpdateDerived(ReadingContext(state));
            return;
        }
    }

    // ---- Parts ----

    internal IEnumerable<VehicleComponent> PartsOf(string role)
    {
        if (Vehicle?.statHandler == null || !Props.roleKeys.TryGetValue(role, out List<string>? keys)) yield break;
        foreach (string key in keys)
        {
            VehicleComponent? part = Vehicle.statHandler.GetComponent(key);
            if (part != null) yield return part;
        }
    }

    /// <summary>The bound parts' efficiency, averaged; <paramref name="missing"/> when the role has no part.</summary>
    public float PartEfficiency(string role, float missing)
    {
        float sum = 0f;
        int count = 0;
        foreach (VehicleComponent part in PartsOf(role))
        {
            sum += part.Efficiency;
            count++;
        }
        return count == 0 ? missing : sum / count;
    }

    /// <summary>The average share of full health of the role's parts (how worn they are, where efficiency is what they still do),
    /// or <paramref name="missing"/> when the vehicle has none.</summary>
    public float PartHealthShare(string role, float missing)
    {
        float sum = 0f;
        int count = 0;
        foreach (VehicleComponent part in PartsOf(role))
        {
            sum += part.HealthPercent;
            count++;
        }
        return count == 0 ? missing : sum / count;
    }

    IntVec3 groundReadCell = IntVec3.Invalid;
    Map? groundReadMap;
    float groundReadCost;

    /// <summary>The world map's ordinary ground (open soil) when the caravan's own ground has not been read.</summary>
    const float OpenSoilPathCost = 2f;

    /// <summary>
    /// The path cost of the ground under the vehicle (crosslink 6): on a map, the cell's terrain plus its snow, read again only when the
    /// vehicle has moved to another cell; on the world map, the caravan's tile as the drivetrain reads it (open soil without one). A road
    /// or a floor is 0. 0 for running gear with its own surface (rails) and for an aircraft in flight. Derived, never saved.
    /// </summary>
    public float GroundPathCost
    {
        get
        {
            VehiclePawn vehicle = Vehicle;
            Powertrain? train = Powertrain;
            if (train != null && train.OwnSurface) return 0f;
            if (vehicle.CompVehicleLauncher?.inFlight ?? false) return 0f;
            if (!vehicle.Spawned) return train != null ? (float)train.WorldPathCost : OpenSoilPathCost;
            if (vehicle.Position != groundReadCell || vehicle.Map != groundReadMap)
            {
                groundReadCell = vehicle.Position;
                groundReadMap = vehicle.Map;
                Map map = vehicle.Map;
                groundReadCost = (map.terrainGrid.TerrainAt(groundReadCell)?.pathCost ?? 0)
                                 + WeatherBuildupUtility.MovementTicksAddOn(map.snowGrid.GetCategory(groundReadCell));
            }
            return groundReadCost;
        }
    }

    int fireShareTick = -1;
    float fireShare;

    /// <summary>
    /// How fiercely the vehicle burns now: its biggest attached fire as a share of the largest a fire grows (0 to 1). Only a fire on
    /// the vehicle's own map counts (Vehicle Framework can leave one behind when the vehicle leaves), and only the biggest, since a
    /// vehicle can carry duplicate fires the game never puts out (docs/development/temporary-patches.md, J3). A hull under water, or a
    /// vehicle off the map, does not burn. Read at most once a tick; derived, never saved.
    /// </summary>
    public float FireShare
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now != fireShareTick)
            {
                fireShareTick = now;
                fireShare = ReadFireShare();
            }
            return fireShare;
        }
    }

    float ReadFireShare()
    {
        VehiclePawn vehicle = Vehicle;
        if (vehicle == null || !vehicle.Spawned) return 0f;
        // The hidden set, not the comp (C2): every vehicle reads its fire share, and most carry no submersible comp to find.
        if (Submersibles.IsHidden(vehicle)) return 0f;
        List<AttachableThing>? attachments = vehicle.GetComp<CompAttachBase>()?.attachments;
        if (attachments == null) return 0f;
        float biggest = 0f;
        foreach (AttachableThing attachment in attachments)
        {
            if (attachment is Fire fire && fire.Spawned && fire.Map == vehicle.Map && fire.fireSize > biggest) biggest = fire.fireSize;
        }
        return Mathf.Clamp01(biggest / Fire.MaxFireSize);
    }

    /// <summary>Slow damage to one living part of the role, without armour or reactions (wear, heat). With <paramref name="neverBelowShare"/>
    /// above 0 it never takes a part below that share of its full health, and leaves alone a part already at or under it: wear that
    /// stops short of putting the part out (the landing-surface rule's dust).</summary>
    /// <param name="shedsMetal">Whether the wear happens inside, shedding metal into an engine's or gearbox's oil for its chip detector
    /// (Framework 0.365.0): true for running wear, false for a fire, dust or grit eating at it from outside.</param>
    public void WearRole(string role, float amount, float shareOfHealth = 0f, float neverBelowShare = 0f, bool shedsMetal = true)
    {
        if (amount <= 0f && shareOfHealth <= 0f) return;
        VehicleComponent? part = PartsOf(role).Where(p => p.Health > Mathf.Max(0f, neverBelowShare) * p.MaxHealth).RandomElementWithFallback();
        if (part == null) return;
        float before = part.Health;
        float health = part.Health - amount - shareOfHealth * part.MaxHealth;
        part.SetHealth(neverBelowShare > 0f ? Mathf.Max(neverBelowShare * part.MaxHealth, health) : health);
        if (shedsMetal && part.MaxHealth > 0f) OilMetal.NoteWear(part, role, (before - part.Health) / part.MaxHealth);
        PartWatch.RememberPartHealth(part);
        Vehicle.statHandler.MarkAllDirty();
        Repairs.NotifyRepairable();    // Vehicle Framework's list of vehicles to repair is fed only by real hits
    }

    /// <summary>Takes one part to nothing at once, outside any armour step, as wear does (Framework 0.245.0: a burst tyre, FR11).</summary>
    internal void BreakPart(VehicleComponent part)
    {
        part.SetHealth(0f);
        PartWatch.RememberPartHealth(part);
        Vehicle.statHandler.MarkAllDirty();
        Repairs.NotifyRepairable();
    }

    /// <summary>The role a loadout binds an aircraft's wheels, skids or landing legs to (Framework 0.140.0).</summary>
    public const string LandingGearRole = "LandingGear";

    /// <summary>A hard landing's wear (Framework 0.140.0, the rolling landing of LandingCheck): one landing-gear part loses a share of its
    /// full health, or, where the loadout binds none, one of the vehicle's outer parts, its airframe. Never below one health: wear, not
    /// a break.</summary>
    public void WearLanding(float shareOfHealth)
    {
        if (shareOfHealth <= 0f || Vehicle?.statHandler == null) return;
        // A practised pilot puts it down more gently (Framework 0.190.0, EM11).
        shareOfHealth *= VehiclePractice.LandingFactor(Vehicle);
        VehicleComponent? part = PartsOf(LandingGearRole).Where(p => p.Health > 1f).RandomElementWithFallback()
            ?? Vehicle.statHandler.components.Where(p => p.props.depth == VehicleComponent.VehiclePartDepth.External && p.Health > 1f).RandomElementWithFallback();
        if (part == null) return;
        part.SetHealth(Mathf.Max(1f, part.Health - shareOfHealth * part.MaxHealth));
        PartWatch.RememberPartHealth(part);
        Vehicle.statHandler.MarkAllDirty();
        Repairs.NotifyRepairable();
    }

    /// <summary>A sudden failure: one living part of the role loses a share of its full health. Returns the part, or null.</summary>
    public VehicleComponent? BreakRole(string role, float fraction)
    {
        VehicleComponent? part = PartsOf(role).Where(p => p.Health > 0f).RandomElementWithFallback();
        if (part == null) return null;
        BreakPart(part, fraction);
        return part;
    }

    /// <summary>Takes a share of a part's health at once, as a breakdown does.</summary>
    internal void BreakPart(VehicleComponent part, float fraction)
    {
        part.SetHealth(part.Health - fraction * part.MaxHealth);
        PartWatch.RememberPartHealth(part);
        Vehicle.statHandler.MarkAllDirty();
        Repairs.NotifyRepairable();
    }

    // ---- What the game asks ----

    public float ActiveLoadAmps() => loadAmps;

    /// <summary>Engine speed in rpm: the model's when the vehicle has a drivetrain or turbine, else idle or a cruise figure.</summary>
    public float EngineRpm(float idle, float cruise)
    {
        Powertrain? train = Powertrain;
        if (train != null && VehicleSystemsMod.Settings.drivetrainMode != DrivetrainMode.Off && EngineRunning)
        {
            // Turning for work with nobody driving: the drivetrain has not sampled it, so the speed follows the work, from idle to rated.
            if (!EngineRunningRaw || WorkTurningEngine) return Mathf.Lerp((float)train.Spec.IdleRpm, (float)train.Spec.RatedRpm, EngineLoad);
            return (float)train.Result.Rpm;
        }
        return EngineRunning ? (Moving ? cruise : idle) : 0f;
    }

    /// <summary>Engine heat as a share of full-load heat: the model's when the player chose Full, else the old load figure.</summary>
    public float EngineHeatShare()
    {
        // The drivetrain has sampled nothing for work done standing still: without this, overdrive made no heat.
        if (WorkTurningEngine) return EngineLoad;
        Powertrain? train = Powertrain;
        // The model's heat is for the drive alone; the loads' share is added, as the alternator's power is burned like any other.
        if (train != null && train.Full && train.Ground) return EngineRunning ? (float)train.HeatShare + AccessoryShare : 0f;
        return EngineLoad;
    }

    /// <summary>Power at the wheels in kW, or 0 without a drivetrain.</summary>
    public float DrivePowerKw() => (float)(Powertrain?.Result.DrivePowerKw ?? 0);

    /// <summary>The share of a role's parts below a health fraction (flat tyres, for rolling resistance).</summary>
    public float RoleShareBelow(string role, float fraction)
    {
        int below = 0, count = 0;
        foreach (VehicleComponent part in PartsOf(role))
        {
            count++;
            if (part.HealthPercent < fraction) below++;
        }
        return count == 0 ? 0f : below / (float)count;
    }

    /// <summary>Starts or stops the engine, saying which, or why it would not start. The one switch Vehicle Framework has for this is the draft.</summary>
    public void SetIgnition(bool on)
    {
        if (on)
        {
            AcceptanceReport report = Vehicle.CanDraft();
            if (!report.Accepted)
            {
                Effect_RefuseDraft? refusing = RefusingStart();
                VehicleSystemSounds.PlayOnce(this, refusing == null ? null : VehicleSystemSounds.ForEngine(this, refusing.sound, refusing.soundPetrol));
                // Framework 0.321.0: and seen, where the refusal names a cough (gelled fuel cranked through white).
                VehicleFx.Crank(Vehicle, refusing);
                Messages.Message(report.Reason, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
        }
        Vehicle.ignition.Drafted = on;
        Messages.Message((on ? "PhobosVehicleSystems_DashEngineStarted" : "PhobosVehicleSystems_DashEngineStopped").Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            Vehicle, MessageTypeDefOf.SilentInput, historical: false);
    }

    const int RareTicksPerPipeLook = 8;
    int pipeLooks;
    Dictionary<string, Phobos.Framework.Persistence.PipeUnderlay> pipeUnderlays = new();

    /// <summary>The pipes this vehicle has laid beneath it for one network, made the first time they are asked for.</summary>
    public Phobos.Framework.Persistence.PipeUnderlay Underlay(string key)
    {
        if (!pipeUnderlays.TryGetValue(key, out Phobos.Framework.Persistence.PipeUnderlay? underlay))
        {
            underlay = new Phobos.Framework.Persistence.PipeUnderlay();
            pipeUnderlays[key] = underlay;
        }
        return underlay;
    }

    /// <summary>The networks it holds pipes for whose keys start like this, for a link to take up what it no longer needs.</summary>
    public List<KeyValuePair<string, Phobos.Framework.Persistence.PipeUnderlay>> UnderlaysStartingWith(string prefix) =>
        pipeUnderlays.Where(pair => pair.Key.StartsWith(prefix, System.StringComparison.Ordinal)).ToList();

    /// <summary>What a fuel line touching the parked vehicle is doing for its tank, in words, for the inspect pane; set by the pipe link
    /// at each look, never saved.</summary>
    public string? PipeFuelLine { get; set; }

    /// <summary>
    /// Whether its pipes and conduits lie beneath it now (Framework 0.108.0; owner, 13 Nov 2026, UndersideRule): the player's, standing on a map, not moving.
    /// Framework 0.120.5 (fault-read H5): a vehicle on the recovery tow counts as moving, as a towed trailer does. On a trailer this host lays none
    /// (Framework 0.133.0): the trailer's own comp (CompPhobosTrailer) lays its pipes. Framework 0.618.1 (the owner's answer of 12 Dec 2026, R5): its
    /// engine starting no longer takes them up; only moving does.
    /// </summary>
    public bool ParkedForPipes => !IsTrailer && Phobos.Framework.Rules.UndersideRule.Lays(Vehicle.Spawned, Vehicle.Faction == Faction.OfPlayer,
        Vehicle.vehiclePather is { Moving: true } || Hitches.Towing(Vehicle) != null);

    /// <summary>The health of the engine's worst part as a share, or 1 if it has none.</summary>
    public float EngineHealthShare() => PartsOf("Engine").Select(p => p.HealthPercent).DefaultIfEmpty(1f).Min();

    public override AcceptanceReport CanDraft()
    {
        if (!Usable) return true;
        UpdateNow();
        string? reason = FirstRefusal(draft: true);
        return reason == null ? true : new AcceptanceReport(reason);
    }

    public override AcceptanceReport CanMove(FloatMenuContext context)
    {
        if (!Usable) return true;
        UpdateNow();
        string? reason = FirstRefusal(draft: false);
        return reason == null ? true : new AcceptanceReport(reason);
    }

    /// <summary>What turning the key meets now: the first refusing stage's refusal that has a sound or a cough; null if none says.</summary>
    Effect_RefuseDraft? RefusingStart()
    {
        if (states == null || Vehicle.Faction != Faction.OfPlayer) return null;
        foreach ((SystemContext context, StageSpec stage, string _) in StagesInForce())
        {
            foreach (MachineEffect effect in stage.effects)
            {
                if (effect is not Effect_RefuseDraft refusal || !refusal.Active(context) || refusal.DraftRefusal(context) == null) continue;
                if (VehicleSystemSounds.ForEngine(this, refusal.sound, refusal.soundPetrol) != null || refusal.crankPuffs > 0) return refusal;
            }
        }
        return null;
    }

    internal string? FirstRefusal(bool draft)
    {
        // Only the player's vehicles refuse: another faction's raid or caravan must never be left stranded by a flat battery.
        if (states == null || Vehicle.Faction != Faction.OfPlayer) return null;
        foreach ((SystemContext context, StageSpec stage, string _) in StagesInForce())
        {
            foreach (MachineEffect shared in stage.effects)
            {
                // Framework 0.625.0: only a vehicle effect refuses or changes a vehicle's figures; a shared one gives the default here.
                if (shared is not VehicleSystemEffect effect) continue;
                if (!effect.Active(context)) continue;
                string? reason = draft ? effect.DraftRefusal(context) : effect.MoveRefusal(context);
                if (reason != null) return reason;
            }
        }
        return null;
    }

    /// <summary>Every stage now in force that keeps the vehicle from starting, moving or, for an aircraft, taking off, with its reason (Framework 0.452.0: what a faction is asked to bring).</summary>
    internal IEnumerable<(string reason, SystemContext context, StageSpec stage)> RefusalsInForce()
    {
        if (states == null || Vehicle.Faction != Faction.OfPlayer) yield break;
        bool flies = Vehicle.CompVehicleLauncher != null;
        foreach ((SystemContext context, StageSpec stage, string _) in StagesInForce())
        {
            foreach (MachineEffect shared in stage.effects)
            {
                // Framework 0.625.0: only a vehicle effect refuses or changes a vehicle's figures; a shared one gives the default here.
                if (shared is not VehicleSystemEffect effect) continue;
                if (!effect.Active(context)) continue;
                string? reason = effect.DraftRefusal(context) ?? effect.MoveRefusal(context) ?? (flies ? (effect as Effect_RefuseLaunch)?.Standing(context) : null);
                if (reason != null) yield return (reason, context, stage);
            }
        }
    }

    internal string? FirstWorkTripRefusal()
    {
        // As FirstRefusal: only the player's vehicles, so another faction's are never held back.
        if (states == null || Vehicle.Faction != Faction.OfPlayer) return null;
        foreach ((SystemContext context, StageSpec stage, string _) in StagesInForce())
        {
            foreach (MachineEffect effect in stage.effects)
            {
                if (effect is Effect_KeepFromWorkTrips keep && keep.Active(context)) return keep.WorkTripRefusal(context);
            }
        }
        return null;
    }

    // ---- The machine's messages and letters (IMachineNotices: Effect_Message and Effect_Letter in the core since Framework 0.631.0) ----

    float IMachineNotices.MessageCooldownHours => PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().messageCooldownHours;

    float IMachineNotices.LetterCooldownHours => PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().letterCooldownHours;

    string IMachineNotices.Words(string plain, string hotAir) => HotAir.Pick(this, plain, hotAir);

    void IMachineNotices.SaidByAlert(MachineContext context)
    {
        if (Seen.Wants("vehicles.attention-alert", Vehicle, context.StageKey)) Seen.Note("vehicles.attention-alert", Vehicle, context.StageKey);
    }

    // ---- The machine's sounds and signs (IMachineSignals: Effect_Sound, Effect_SoundLoop and Effect_Fleck in the core since Framework 0.784.0) ----
    // Each answers as the vehicle's effects did before they moved: the petrol take, the settling after a load, the vehicle's size and heading.

    SoundDef? IMachineSignals.SoundFor(SoundDef? sound, SoundDef? petrol) => VehicleSystemSounds.ForEngine(this, sound, petrol);

    bool IMachineDrive.DriveRunning => EngineRunning;

    float IMachineDrive.WorkShare => HydraulicWork;

    int IMachineDrive.JobsAtOnce => Mathf.Max(1, HydraulicJobs);

    float IMachineDrive.GroundDust => HydraulicGroundDust;

    void IMachineSignals.PlayOnce(SoundDef? sound) => VehicleSystemSounds.PlayOnce(this, sound);

    void IMachineSignals.Loop(object key, SoundDef? sound, bool on) => VehicleSystemSounds.Loop(this, key, sound, on);

    void IMachineSignals.BurstSign(FxSign sign, int count)
    {
        VehicleFx.BurstSign(Vehicle, VehicleFx.Emission(Vehicle, sign.Fleck, sign.Tint, sign.At, 0f, sign.Scale, sign.Drift), count);
        NoteSign(sign);
    }

    void IMachineSignals.HoldSign(object key, FxSign sign, float perHour)
    {
        VehicleFx.HoldSign(Vehicle, key, VehicleFx.Emission(Vehicle, sign.Fleck, sign.Tint, sign.At, perHour, sign.Scale, sign.Drift));
        NoteSign(sign);
    }

    void NoteSign(FxSign sign)
    {
        // Seen in play (Framework 0.321.0, row 578): a fault's sign, by its colour.
        if (Seen.Wants("vehicles.fx-sign", Vehicle, sign.Tint.ToString())) Seen.Note("vehicles.fx-sign", Vehicle, sign.Fleck.defName + " at " + sign.At, sign.Tint.ToString());
    }

    /// <summary>Whether the comp may send the notice of this key now, and if so marks it sent.</summary>
    public bool MayNotify(string key, float cooldownHours)
    {
        int now = Find.TickManager.TicksGame;
        if (lastNotice.TryGetValue(key, out int last) && now - last < cooldownHours * ElapsedRule.TicksPerHour) return false;
        lastNotice[key] = now;
        return true;
    }

    /// <summary>The tick the work lamps' rule last saw someone of the colony within their light (<see cref="When_PeopleNear"/>), so they
    /// stay lit a while after the last leaves. Derived, never saved: after a load they wait for the next person.</summary>
    internal int PeopleNearTick = int.MinValue / 2;

    // ---- Service ----

    public bool ServiceRequested => serviceRequested;

    public void SetServiceRequested(bool requested)
    {
        serviceRequested = requested;
        servicedThisRequest.Clear();
    }

    // ---- Services due, the supplies and water they take, and finishing one: VehicleServicing (Framework 0.804.1, split by concern) ----

    // Holds working state only, made again when first asked and never saved: what is saved stays in PostExposeData here.
    VehicleServicing? servicing;

    /// <summary>Which services are due, what they take from the cargo, and finishing one.</summary>
    internal VehicleServicing Servicing => servicing ??= new VehicleServicing(this);

    public SystemState? DueService() => Servicing.DueService();
    public IEnumerable<SystemState> DueServices() => Servicing.DueServices();
    public IEnumerable<ServiceSpec> AllServices() => Servicing.AllServices();
    internal int CountInCargo(ThingDef def) => Servicing.CountInCargo(def);
    public List<(ThingDef def, int count)> MissingSupplies() => Servicing.MissingSupplies();
    internal IEnumerable<IEnumerable<(ThingDef thingDef, int count)>> SupplyNeeds() => Servicing.SupplyNeeds();
    internal IEnumerable<IEnumerable<(ThingDef thingDef, int count)>> WorkSupplyNeeds() => Servicing.WorkSupplyNeeds();
    public bool MissingSupply(out ThingDef? def, out int count) => Servicing.MissingSupply(out def, out count);
    public bool WaterReady(out string? reason) => Servicing.WaterReady(out reason);
    public bool WaterReady(SystemState? state, out string? reason) => Servicing.WaterReady(state, out reason);
    public float ServiceWater(SystemState? state) => Servicing.ServiceWater(state);
    public SystemState? ReadyService() => Servicing.ReadyService();
    public bool WaitsForRig(SystemState state) => Servicing.WaitsForRig(state);
    public SystemState? ServiceWaitingForRig() => Servicing.ServiceWaitingForRig();
    public bool CompleteService(Pawn mechanic) => Servicing.CompleteService(mechanic);
    public bool CompleteServiceByHelper(string system, string helper) => Servicing.CompleteServiceByHelper(system, helper);

    // ---- Jump-starting: VehicleJumpStarts (Framework 0.804.1, split by concern) ----

    // Holds working state only, made again when first asked and never saved: what is saved stays in PostExposeData here.
    VehicleJumpStarts? jumpStarts;

    /// <summary>A flat battery started from another vehicle, a pack, a lead or a town.</summary>
    internal VehicleJumpStarts JumpStarts => jumpStarts ??= new VehicleJumpStarts(this);

    public SystemState? JumpStartNeed() => JumpStarts.JumpStartNeed();
    public bool CanDonate(PhobosVehicleSystemDef def) => JumpStarts.CanDonate(def);
    public bool ReceiveJumpStart(CompPhobosVehicleSystems? donor, Pawn helper, Thing? pack = null) => JumpStarts.ReceiveJumpStart(donor, helper, pack);
    public bool ReceiveLeadStart(VehiclePawn source) => JumpStarts.ReceiveLeadStart(source);
    public bool ReceiveTownStart() => JumpStarts.ReceiveTownStart();
    public bool HasLeadBattery() => JumpStarts.HasLeadBattery();

    // ---- Sweep ----

    /// <summary>Forgets every quantity, switch and saved health, for the uninstall sweep.</summary>
    public void ClearForRemoval()
    {
        states = null;
        savedValues.Clear();
        loadSwitches.Clear();
        savedPartHealth.Clear();
        events?.Clear();
        Factors.statFactors.Clear();
        serviceRequested = false;
        servicedThisRequest.Clear();
        conditions?.Clear();
        recentDamage.Clear();
        fittings?.Clear();
        repairs?.Invalidate();
    }

    public override string? CompInspectStringExtra()
    {
        if (!Usable) return null;
        EnsureStates();
        var lines = new List<string>();
        // Knocked out, not destroyed (Framework 0.115.0): why it cannot move, and which weapons are slowed and why.
        if (Vehicle.Spawned && Mobility.Line(Vehicle, Props) is { } stopped) lines.Add(stopped);
        if (Vehicle.Spawned && TurretPace.Line(Vehicle) is { } slowed) lines.Add(slowed);
        if (InspectText.For(this) is { } text) lines.Add(text);
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    /// <summary>
    /// On the world map, the vehicle stuck in soft ground offers a load of stone under its wheels (Framework 0.324.0, EM43). The rules are
    /// RoadGround's; a refusal greys it with its reason. Borrows the tip button's picture until its own is drawn.
    /// </summary>
    public override IEnumerable<Gizmo> CompCaravanGizmos()
    {
        foreach (Gizmo gizmo in base.CompCaravanGizmos()) yield return gizmo;
        foreach (Gizmo gizmo in Presentation.ConvoyGizmos()) yield return gizmo;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        foreach (Gizmo gizmo in Presentation.CommandBarGizmos()) yield return gizmo;
    }
}
