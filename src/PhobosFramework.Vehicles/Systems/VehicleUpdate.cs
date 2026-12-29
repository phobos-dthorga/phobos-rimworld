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
/// The update: catching the systems up to now (flows, stages, their effects and the cached refusals), the readings it takes first (the
/// engine's state, the air, the loads), the light tier's look at another faction's vehicle, the once-a-second drive sample, and the rest
/// that lets a parked vehicle skip the model's look (performance U1). Split out of <see cref="CompPhobosVehicleSystems"/> by concern
/// (Framework 0.804.4, the owner's card rv-systems-file); the comp holds one and forwards what other code reads.
/// </summary>
internal sealed class VehicleUpdate
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleUpdate(CompPhobosVehicleSystems comp) => this.comp = comp;

    bool updating;

    /// <summary>Whether the stages have been taken from the first real update since the states were made (Framework 0.114.1; never saved).
    /// Made at load, before the systems' first proper update, the derived readings were not yet true, so every vehicle passed through
    /// "too weak to start", "oil pressure gone" and "hydraulics too low" for one update (the owner's verbose log, 16 Nov 2026).</summary>
    bool stagesSettled;

    /// <summary>Engine running by Vehicle Framework's own signs (drafted, caravan moving, in flight), before any flight phase.</summary>
    public bool EngineRunningRaw { get; private set; }

    /// <summary>A set-up vehicle's work is driving the engine now, whether or not someone also holds it on: its load is the work's, not the drivetrain's.</summary>
    public bool WorkTurningEngine { get; private set; }

    /// <summary>Comps that may turn the engine while parked. Found once, never saved.</summary>
    List<IVehicleEngineDemand>? engineDemands;

    // Read once per update and by the inputs during it.
    public bool EngineRunning { get; private set; }
    public bool Moving { get; private set; }

    public float EngineLoad { get; private set; }
    public float Ambient { get; private set; } = 21f;

    bool ranWithFuel;

    /// <summary>The tank is empty and the engine was running when it last had fuel (T6): the pump ran dry.</summary>
    public bool RanDry => ranWithFuel && comp.Vehicle?.CompFueledTravel is { EmptyTank: true };

    internal void OnScanShort()
    {
        Powertrain? train = comp.Powertrain;
        if (train == null || !comp.Usable || comp.Tier != DetailTier.Full) return;
        bool active = train.IsAircraft ? comp.Vehicle.Drafted || train.AircraftRunning : comp.Vehicle.Spawned && comp.Vehicle.vehiclePather != null && comp.Vehicle.vehiclePather.Moving;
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
            if (comp.EnginePowerFactor < 1f && train.Result.Limit == DriveLimit.Power && SeenInPlay.On) Seen.Note("vehicles.engine-power-lost", comp.Vehicle, comp.EnginePowerFactor.ToStringPercent());
        }
    }

    /// <summary>
    /// The few quantities another faction's vehicle keeps up on the light tier (Framework 0.123.0; owner, 17 Nov 2026: raiders feel the driver
    /// and the dark too): the rules Def's <c>liteTierQuantities</c>, today the driver's fitness (G1, G2) and driving in the dark (G9). Each is
    /// read from its own inputs and takes its stage quietly (no message, no effect on entering), so only its stat factors reach the vehicle:
    /// a raid with a hurt or tired driver, or a vehicle with no headlights at night, comes in slower. Nothing else evolves. Read on the rare
    /// tick: a few capacity reads and one light-grid look per moving vehicle.
    /// </summary>
    internal void UpdateLiteQuantities()
    {
        List<string> names = CompPhobosVehicleSystems.Rules.liteTierQuantities;
        if (names.Count == 0 || !comp.Usable || Current.Game == null) return;
        comp.EnsureStates();
        if (comp.states == null) return;
        bool changed = false;
        foreach (SystemState state in comp.states)
        {
            if (!comp.Enabled(state)) continue;
            SystemContext? context = null;
            foreach (string name in names)
            {
                int q = state.Def.QuantityIndex(name);
                if (q < 0 || state.Def.quantities[q].derivedFrom is not { } inputs) continue;
                context ??= comp.ReadingContext(state);
                double value = 1;
                foreach (MachineInput input in inputs) value *= input.Evaluate(context);
                state.values[q] = SystemIntegrator.Clamp(value, state.min[q], state.max[q]);
                int stage = comp.StageOf(state, q);
                if (stage == state.stage[q]) continue;
                state.stage[q] = stage;
                changed = true;
            }
        }
        if (!changed) return;
        comp.Factors.RecacheStatFactors();
        if (comp.StatFactor(VehicleStatDefOf.MoveSpeed) < 1f && Seen.Wants("vehicles.lite-tier-slowed", comp.Vehicle)) Seen.Note("vehicles.lite-tier-slowed", comp.Vehicle, comp.StatFactor(VehicleStatDefOf.MoveSpeed).ToString("0.##"));
    }

    /// <summary>
    /// The systems another faction's vehicle advances quietly on the light tier (Framework 0.793.0; the owner's card wm-track-captured-age of
    /// 19 Dec 2026, "Only what we saw it drive"): the rules Def's <c>liteTierSystems</c>, today the tracks and their pins. While it moves on a
    /// map, a rare tick's worth of hours of their flows runs, as the player's would; no stage is judged, so none of theirs takes effect, and a
    /// captured vehicle takes its stages quietly at its first full look (stagesSettled is never saved). A parked vehicle costs one pather read;
    /// a moving one, the listed systems' flows.
    /// </summary>
    internal void AdvanceLiteSystems()
    {
        List<string> names = CompPhobosVehicleSystems.Rules.liteTierSystems;
        if (names.Count == 0 || !comp.Usable || Current.Game == null || !comp.MovingNow) return;
        comp.EnsureStates();
        if (comp.states == null) return;
        double hours = GenTicks.TickRareInterval / (double)GenDate.TicksPerHour;
        bool any = false;
        foreach (SystemState state in comp.states)
        {
            if (!names.Contains(state.Def.defName) || !comp.Enabled(state)) continue;
            state.Def.Worker.Advance(comp.ReadingContext(state), hours);
            any = true;
        }
        if (any && Seen.Wants("vehicles.lite-tier-tracks", comp.Vehicle)) Seen.Note("vehicles.lite-tier-tracks", comp.Vehicle);
    }

    // ---- The update ----

    /// <summary>Catches the systems up to now: flows, stages and their effects. Safe to call often; does nothing twice in a tick.</summary>
    /// <param name="evenIfNoTimePassed">After a hit (Framework 0.120.5, fault-read A10): a second hit in the same tick found no time
    /// passed and read the systems as they were before it, so oxygen lost to it never counted. Forced, it advances by one tick.</param>
    public void UpdateNow(bool evenIfNoTimePassed = false)
    {
        if (updating || !comp.Usable || Current.Game == null) return;
        updating = true;
        try
        {
            comp.EnsureStates();
            comp.RestorePartHealths();
            if (comp.states == null) return;
            int now = Find.TickManager.TicksGame;
            double hours = ElapsedRule.Hours(now, comp.lastUpdateTick, CompPhobosVehicleSystems.Rules.maxCatchUpHours);
            if (hours <= 0)
            {
                if (!evenIfNoTimePassed) return;
                hours = 1.0 / GenDate.TicksPerHour;
            }
            comp.lastUpdateTick = now;
            comp.PartWatch.SweepPartHealth();
            RefreshCaches();
            comp.Powertrain?.ApplyFuel(hours);
            comp.EngineLoads.ApplyConverterDraw(hours);
            // Framework 0.708.0 (rtg-carried, RC15's supply side): a carried radioisotope generator keeps the packs aboard charged, as a running engine does.
            if (EngineRunning || comp.CarriedGenerators.Supply.Watts > 0) ChargeCarriedPacks(hours);
            // Framework 0.707.0 (RC7): a loose radioisotope generator's small dose to the people aboard.
            comp.CarriedGenerators.DoseAboard(hours);
            foreach (SystemState state in comp.states)
            {
                if (comp.Enabled(state)) state.Def.Worker.Advance(comp.ReadingContext(state), hours);
            }
            // Framework 0.247.0, generic since 0.248.0: a per-part quantity's gain shared among its parts, the figure then the worst part's,
            // before stages are judged.
            comp.PartFigures.Sync();
            // Framework 0.252.0: grit thrown into the intakes on rough ground, and how a twin's fuel is split between its sides.
            StripDebris.Update(comp, (float)hours);
            comp.SideTanks.Update();
            // Framework 0.360.0 (the vehicle standard, batch 3): each aircraft engine's own fuel feed and oil.
            comp.EngineFeeds.Update((float)hours);
            // Framework 0.989.0 (AM7): an aircraft engine that stopped in the air is relit once fuel reaches it.
            comp.Relights.Update();
            // Framework 0.365.0: fuel poured in since the last look, other than a depot's, is clean and thins the tank's dirt.
            comp.FuelDirt.Update();
            // Framework 0.365.0: the chip detectors, after the services' restores and the stages' wear of the last look.
            comp.OilMetal.Update((float)hours);
            // Framework 0.365.0: whether the intake separator is on, for the powertrain, the dust and the Dashboard until the next look.
            comp.IntakeSeparator.Update();
            if (!stagesSettled)
            {
                // The first update: take the stages the true readings give, quietly, as where each starts (no effects on entry or exit).
                stagesSettled = true;
                foreach (SystemState state in comp.states)
                {
                    for (int q = 0; q < state.values.Length; q++) state.stage[q] = comp.StageOf(state, q);
                }
            }
            foreach (SystemState state in comp.states)
            {
                // A switched-off system's values are frozen, so its stage is too: applying it would go on burning fuel or wearing a
                // part for as long as it stays off. Its stat factors are already left out (StagesInForce).
                if (comp.Enabled(state)) comp.EvaluateStages(state, (float)hours);
            }
            comp.RunningWear((float)hours);
            comp.Conditions.Advance((float)hours);
            comp.Factors.RecacheStatFactors();
            comp.History.Sample(comp.states, now);
            string? refusalBefore = comp.MoveRefusal;
            comp.MoveRefusal = comp.FirstRefusal(draft: false);
            comp.StartRefusal = comp.FirstRefusal(draft: true);
            comp.WorkTripRefusal = comp.FirstWorkTripRefusal();
            if (comp.MoveRefusal != refusalBefore && VehicleSystemsMod.Logger.DebugEnabled)
            {
                VehicleSystemsMod.Logger.Debug(comp.Vehicle.LabelShort + " (" + comp.Vehicle.ThingID + ") " + (comp.MoveRefusal == null ? "may move again (was: " + refusalBefore + ")" : "will not move: " + comp.MoveRefusal));
            }
            comp.HealthViewVersion++;
            comp.HookUp.UpdateHookUp();
            if (comp.ClosedCab && comp.TryGetQuantity("cabTemperature", out float cab)) CabClimate.Set(comp.Vehicle, cab);
            else CabClimate.Forget(comp.Vehicle);
            if (Seen.On) CabClimate.NoteOnTheRoad(comp);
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
    internal bool RestingLook()
    {
        VehiclePawn vehicle = comp.Vehicle;
        return rest.MaySkip(vehicle, !vehicle.Drafted && vehicle.vehiclePather is not { Moving: true }, vehicle.Spawned ? vehicle.AmbientTemperature : 0f,
            vehicle.CompFueledTravel?.Fuel ?? 0f);
    }

    /// <summary>After a full look: whether the vehicle rests, and what it rests in.</summary>
    void SettleRest(double hours) =>
        rest.Settle(comp.Tier == DetailTier.Full && comp.Vehicle.Spawned && !EngineRunning && !Moving && comp.loadAmps <= 0f && (comp.conditions == null || comp.conditions.Count == 0),
            comp.states!, hours, comp.Vehicle, Ambient, comp.Vehicle.CompFueledTravel?.Fuel ?? 0f);

    /// <summary>Something changed the vehicle from outside its look (a quantity set, a fitting, an event): it is looked at fully next time.</summary>
    internal void BreakRest() => rest.Break();

    /// <summary>
    /// Booster packs and anything else with charges that recharge over time, carried in this vehicle's cargo, charge while its engine
    /// runs (the alternator's surplus; its draw on the electrical system is left out, an authored simplification).
    /// </summary>
    void ChargeCarriedPacks(double hours)
    {
        ThingOwner? cargo = comp.Vehicle.inventory?.innerContainer;
        if (cargo == null) return;
        for (int i = 0; i < cargo.Count; i++)
        {
            if (cargo[i].TryGetComp<CompPhobosCharges>() is { } charges && charges.Props.rechargeHoursPerUse > 0 && !charges.Full) charges.Recharge(hours);
        }
    }

    internal void RefreshCaches()
    {
        VehiclePawn vehicle = comp.Vehicle;
        // Framework 0.682.2: in flight, the air of the tile it is over. The game finds a flight's temperature at the flight's own Tile, the
        // last place it reached, so a whole leg was flown in the air of the place it took off from (the owner's C-17, 14 Dec 2026).
        Ambient = vehicle.ParentHolder is Vehicles.World.AerialVehicleInFlight aerial && FlightPlace.TileUnder(aerial) is { Valid: true } under
            ? GenTemperature.GetTemperatureAtTile(under)
            : vehicle.AmbientTemperature;
        CompFueledTravel? fuel = vehicle.CompFueledTravel;
        bool hasFuel = fuel == null || !fuel.EmptyTank;
        bool flying = vehicle.CompVehicleLauncher?.inFlight ?? false;
        // Its own convoy: one towed or carried along runs no engine of its own (Framework 0.898.1).
        Vehicles.World.VehicleCaravan? caravan = vehicle.OwnCaravan();
        comp.Air.RefreshAir(vehicle, caravan);
        bool caravanMoving = caravan != null && caravan.vehiclePather != null && caravan.vehiclePather.MovingNow;
        bool drafted = vehicle.Spawned && vehicle.Drafted;
        bool movingOnMap = vehicle.Spawned && vehicle.vehiclePather != null && vehicle.vehiclePather.Moving;
        // A trailer never moves under its own pather: the hitch sets its place each tick (Framework 0.133.0).
        Moving = movingOnMap || caravanMoving || flying || (comp.IsTrailer && comp.TrailerCatchUp.TowMoving());
        if (comp.IsTrailer && Moving && SeenInPlay.On)
        {
            if (comp.TrailerCatchUp.catchingUpFor != null) Seen.Note("vehicles.trailer-towed-world", vehicle);
            else Seen.Note("vehicles.trailer-towed", vehicle);
        }
        // Framework 0.397.0 (the owner's report of 1 Dec 2026): a halted convoy told to run its engines idles them on the world map, so the
        // air brakes' compressor and the hydraulic pump work without going into the map. Not a trailer (no engine), nor one that will not start.
        bool idling = caravan != null && !caravanMoving && !comp.IsTrailer && comp.StartRefusal == null && CaravanIdling.On(caravan);
        // Framework 0.568.0: parked on a map with its "Idle to charge" switch on, it idles while its battery needs it (ParkedCharging decides).
        idling |= !comp.IsTrailer && comp.StartRefusal == null && ParkedCharging.Runs(comp, parked: vehicle.Spawned && !drafted && !movingOnMap && !flying);
        EngineRunning = hasFuel && (drafted || caravanMoving || flying || idling);
        EngineRunningRaw = EngineRunning;
        // Framework 0.252.0: an aircraft's engines light in turn from Vehicle Framework's own sign that the engine is on.
        comp.StartSequence.Note(EngineRunningRaw);
        EngineLoad = EngineRunning ? (Moving ? 1f : 0.5f) : 0f;
        Powertrain? train = comp.Powertrain;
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
        if (comp.BatteryDrive is { OnBattery: true })
        {
            EngineRunning = false;
            EngineRunningRaw = false;
            EngineLoad = 0f;
        }
        // A set-up vehicle's work turns the engine with nobody driving. EngineRunningRaw stays as it was, so the drivetrain's fuel sum adds nothing: the work burns its own.
        // A trailer has no engine for its work to turn: its pumps and set-up run without one (Framework 0.133.0).
        engineDemands ??= comp.IsTrailer ? new List<IVehicleEngineDemand>() : vehicle.AllComps.OfType<IVehicleEngineDemand>().ToList();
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
        WorkFuelFromModel = WorkTurningEngine && workByModel && comp.ModelBurnsWorkFuel;
        // T6 (Framework 0.106.0): whether the engine turned at the last look that still found fuel; frozen once the tank is empty, so a
        // tank that ran dry under a running engine is told from one drained while parked. Derived, never saved.
        if (hasFuel) ranWithFuel = EngineRunning;
        comp.HookUp.shorePowered = null;
        comp.HookUp.gridCarries = null;
        comp.Switches.loadsCache = null;
        comp.Switches.RefreshAutoSwitches();
        comp.AccessoryPower.UpdateShedding();
        comp.Switches.RefreshShortedLoads();
        comp.AccessoryPower.UpdatePower();
        comp.Reserve.UpdateStartReserve();
        comp.loadAmps = 0f;
        if (comp.states != null && comp.states.Count > 0) comp.loadAmps = comp.EngineLoads.SumLoads(comp.ReadingContext(comp.states[0]));
        comp.Reserve.Electrics = comp.Reserve.ReadElectrics();
        comp.AccessoryPower.NotifyShedding();
        comp.AccessoryPower.NotifyPower();
        comp.Reserve.NotifyStartReserve();
        comp.Reserve.NotifyKeptForLife();
        comp.AccessoryPower.UpdateFridge();
        // A cold box packed on a trailer in tow stays cold while its load on this vehicle runs (Framework 0.216.0).
        if (comp.Hitch is { Trailer: not null } && comp.AccessoryPower.LoadRuns(ColdInTow.LoadName)) ColdInTow.Chill(comp.Vehicle);
        // A tank trailer's electric pump behind it runs while its load on this vehicle runs (Framework 0.283.0).
        if (comp.Hitch is { Trailer: not null } && comp.AccessoryPower.LoadRuns(TrailerPumpInTow.LoadName)) TrailerPumpInTow.Power(comp.Vehicle);
        // A tank trailer's reverse-osmosis kit behind it treats while its load on this vehicle runs, on a map or the world map (Framework 0.318.0).
        if (comp.Hitch is { Trailer: not null } && comp.AccessoryPower.LoadRuns(TrailerTreatmentInTow.LoadName)) TrailerTreatmentInTow.Power(comp.Vehicle);
        // Crosslink 5: the alternator takes shaft power for what the loads draw, so the engine works a little harder for them.
        float driveLoad = EngineLoad;
        bool wanted = drafted || caravanMoving || flying || (train?.IsAircraft == true && train.AircraftRunning) || workWanted;
        EngineWhy why = EngineStateRule.Why(comp.BatteryDrive is { OnBattery: true }, EngineRunning, wanted, hasFuel, flying || (train?.IsAircraft == true && EngineRunning),
            Moving, WorkTurningEngine);
        // Step S1 (Framework 0.130.0): the engine's one picture, put together here and nowhere else. Since 0.131.0 the loads' share is the
        // whole ledger's: the alternator and everything else the engine drives.
        // Framework 0.249.0: steering effort, from the way the vehicle points changing since the last look while it moves.
        double heading = comp.Vehicle.Spawned ? Phobos.VehicleSystems.CompPhobosHitch.VehicleHeading(comp.Vehicle) : double.NaN;
        bool turning = EngineRunning && Moving && !double.IsNaN(heading) && !double.IsNaN(comp.EngineLoads.lastHeading) && heading != comp.EngineLoads.lastHeading;
        comp.EngineLoads.lastHeading = heading;
        comp.EngineLoads.SteeringWork = (float)ShaftLoadRule.SteeringWork(turning, comp.Powertrain?.LastMovingSpeed ?? 0);
        float rpm = EngineRunning ? EngineRpm(VehicleEngineLoads.AlternatorFallbackIdleRpm, VehicleEngineLoads.AlternatorFallbackCruiseRpm) : 0f;
        Engine = new EngineState(why, rpm, driveLoad, comp.EngineLoads.ReadLedger(rpm));
        EngineLoad = Engine.Load;
    }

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

    /// <summary>Whether the engine model burns the fuel for the standing work going on now (Framework 0.131.0): fuel follows engine load,
    /// the vehicle has a full ground drivetrain, and every work turning the engine allows it. Then the work burns no rate of its own.</summary>
    public bool WorkFuelFromModel { get; private set; }

    /// <summary>The engine's one picture (Framework 0.130.0, step S1): whether it turns and why, its speed, and the shares of its power that
    /// driving and the loads take. Put together at each update and refreshed by the once-a-second drive sample. Derived, never saved.</summary>
    public EngineState Engine { get; private set; }

    /// <summary>Engine speed in rpm: the model's when the vehicle has a drivetrain or turbine, else idle or a cruise figure.</summary>
    public float EngineRpm(float idle, float cruise)
    {
        Powertrain? train = comp.Powertrain;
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
        Powertrain? train = comp.Powertrain;
        // The model's heat is for the drive alone; the loads' share is added, as the alternator's power is burned like any other.
        if (train != null && train.Full && train.Ground) return EngineRunning ? (float)train.HeatShare + comp.AccessoryShare : 0f;
        return EngineLoad;
    }
}
