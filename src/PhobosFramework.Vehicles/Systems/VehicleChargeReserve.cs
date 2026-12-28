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
/// Keeping the start (Framework 0.276.3; the owner's card of 24 Nov 2026, "House battery, plus a floor") and the charge reserve
/// (Framework 0.563.0; the owner's shared design rule of 9 Dec 2026, "Stored charge is never flattened by
/// accessories"): which loads are held back so the engines can still start and life aboard still runs, and the battery's state
/// in words. Split out of <see cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.1, the owner's card rv-systems-file);
/// the comp holds one and forwards what other code reads.
/// </summary>
internal sealed class VehicleChargeReserve
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleChargeReserve(CompPhobosVehicleSystems comp) => this.comp = comp;

    // ---- Keeping the start (Framework 0.276.3; the owner's card of 24 Nov 2026, "House battery, plus a floor") ----

    /// <summary>The readings (a starting power) held below their line now, so the loads that keep them clear are out. Derived at each
    /// update from the reading, its stages and the battery's trend at the last look, never saved.</summary>
    readonly HashSet<string> startHeld = new();
    /// <summary>Each reading's line, read once from its stages (<see cref="StartReserveRule.Line"/>); NaN where none refuses a start.</summary>
    readonly Dictionary<string, double> startLines = new();
    /// <summary>The labels of the wanted loads out to keep the start, from the last sum. Derived, never saved.</summary>
    internal readonly List<string> keptForStartLoads = new();
    bool keptForStartBefore;
    bool keptForStartLookedOnce;

    /// <summary>Whether this load is out now to keep enough in the starting battery to start the engine: it keeps a reading clear, draws
    /// on the starting battery (not a house battery), and that reading is held below its line.</summary>
    internal bool KeptForStart(ElectricalLoadSpec load) =>
        !comp.AccessoryPower.OnHouseBattery(load) && ((load.startReserve != null && startHeld.Contains(load.startReserve)) || HeldByReserve(load));

    // ---- The charge reserve (Framework 0.563.0; the owner's shared design rule of 9 Dec 2026, "Stored charge is never flattened by
    // surprise"): every ranked load on the starting battery goes out in its shed order before the battery is too low to start the engine,
    // parked or not, so a vehicle left with its radar, fridge and radios on is never found flat. ChargeReserveRule decides. ----

    /// <summary>How many shed ranks the charge reserve holds out now (<see cref="ChargeReserveRule.Depth"/>). Derived at each update from the
    /// starting power (or, with no starter that refuses a start, the charge) and the battery's trend, never saved.</summary>
    public int ReserveDepth { get; private set; }
    /// <summary>The reserve reads the charge against an authored floor, not the starting power: these electrics have no starter that refuses
    /// a start (an electric vehicle), so the Systems tab says "to keep the battery from running flat" rather than "to start the engine".</summary>
    public bool ReserveOnCharge { get; private set; }
    /// <summary>Loads the player switched back on while the reserve held them (the shared rule: the player's order is obeyed, with the
    /// warning). Cleared once the reserve lets go. Not saved: after a load the reserve may hold them again, which errs toward the battery.</summary>
    readonly HashSet<string> reserveOverridden = new();
    /// <summary>The labels of the loads kept running for the people aboard though the reserve would hold them, from the last update.</summary>
    readonly List<string> keptForLifeLoads = new();
    bool keptForLifeBefore;
    /// <summary>The labels of the safety lights burning while the reserve holds other loads out (Framework 0.809.0, the hazard lamps), from the
    /// last update. Derived, never saved.</summary>
    readonly List<string> keptAsSafetyLoads = new();
    bool keptAsSafetyBefore;

    /// <summary>Whether the charge reserve holds this load out now: it has a shed rank, its rank is out, the player has not ordered it back
    /// on, and it is not keeping anyone aboard alive (<see cref="ElectricalLoadSpec.keepWhileAboard"/>).</summary>
    bool HeldByReserve(ElectricalLoadSpec load) =>
        ChargeReserveRule.IsOut(load.shedOrder, ReserveDepth) && !reserveOverridden.Contains(load.name) && !KeptForLife(load);

    bool KeptForLife(ElectricalLoadSpec load) => load.keepWhileAboard && comp.Vehicle != null && comp.Vehicle.AllPawnsAboard.Any();

    void UpdateChargeReserve(bool charging, bool carried)
    {
        int ranks = carried ? 0 : comp.AccessoryPower.shedRanks ?? 0;
        double reading = double.NaN, floor = double.NaN;
        ReserveOnCharge = false;
        if (ranks > 0 && comp.TryGetQuantity("startingPower", out float starting) && !double.IsNaN(StartLine("startingPower")))
        {
            reading = starting;
            floor = StartLine("startingPower");
        }
        else if (ranks > 0 && !comp.AccessoryPower.GeneratorOnly && comp.TryGetQuantity("charge", out float charge))
        {
            reading = charge;
            floor = CompPhobosVehicleSystems.Rules.reserveFloorCharge;
            ReserveOnCharge = true;
        }
        int before = ReserveDepth;
        ReserveDepth = ChargeReserveRule.Depth(reading, floor, ranks, ReserveDepth, charging, CompPhobosVehicleSystems.Rules.reserveHeadroom, CompPhobosVehicleSystems.Rules.reserveRecoveryMargin);
        if (before == 0 && ReserveDepth > 0 && comp.Vehicle?.Faction == Faction.OfPlayer)
            Seen.Note("vehicles.charge-reserve", comp.Vehicle, ReserveOnCharge ? "charge" : "start");
        if (ReserveDepth == 0) reserveOverridden.Clear();
        keptForLifeLoads.Clear();
        keptAsSafetyLoads.Clear();
        if (ReserveDepth == 0) return;
        IReadOnlyList<ElectricalLoadSpec> loads = comp.Switches.Loads;
        for (int i = 0; i < loads.Count; i++)
        {
            ElectricalLoadSpec load = loads[i];
            if (KeptForLife(load) && ChargeReserveRule.IsOut(load.shedOrder, ReserveDepth) && comp.Switches.LoadActive(load.name)) keptForLifeLoads.Add(load.label);
            // Framework 0.809.0: a safety light is never shed (shed order 0), so it is told while it burns against a low battery.
            if (load.safetyLight && comp.Switches.LoadActive(load.name)) keptAsSafetyLoads.Add(load.label);
        }
    }

    /// <summary>The player switches a load on (<see cref="SetSwitch"/>): if the reserve holds it, the order is obeyed, and the player is told
    /// the battery may now run flat.</summary>
    internal void OverrideReserve(ElectricalLoadSpec load)
    {
        if (comp.AccessoryPower.OnHouseBattery(load) || !ChargeReserveRule.IsOut(load.shedOrder, ReserveDepth) || !reserveOverridden.Add(load.name)) return;
        if (comp.Vehicle?.Faction != Faction.OfPlayer) return;
        VehicleNotices.Send("PhobosVehicleSystems_MsgReserveOverridden".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), load.label.Named("LOAD")).Resolve(),
            comp.Vehicle, MessageTypeDefOf.CautionInput);
    }

    /// <summary>One warning when loads keeping people aboard alive stay on against the reserve, for the player's vehicles.</summary>
    internal void NotifyKeptForLife()
    {
        NotifyKeptAsSafety();
        bool was = keptForLifeBefore;
        keptForLifeBefore = keptForLifeLoads.Count > 0;
        if (was || !keptForLifeBefore || comp.Vehicle?.Faction != Faction.OfPlayer) return;
        string loads = keptForLifeLoads.ToCommaList(useAnd: true);
        Seen.Note("vehicles.reserve-kept-for-life", comp.Vehicle, loads);
        VehicleNotices.Send("PhobosVehicleSystems_MsgReserveKeptForLife".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), loads.Named("LOADS")).Resolve(),
            comp.Vehicle, MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>One warning when a safety light (the hazard lamps of a broken-down vehicle) burns on against a low battery, for the player's
    /// vehicles (Framework 0.809.0, FX28; the shared rule: what keeps people safe stays on, and the player is warned instead). Asked with
    /// <see cref="NotifyKeptForLife"/>, at each update.</summary>
    void NotifyKeptAsSafety()
    {
        bool was = keptAsSafetyBefore;
        keptAsSafetyBefore = keptAsSafetyLoads.Count > 0;
        if (was || !keptAsSafetyBefore || comp.Vehicle?.Faction != Faction.OfPlayer) return;
        string loads = keptAsSafetyLoads.ToCommaList(useAnd: true);
        Seen.Note("vehicles.reserve-kept-as-safety", comp.Vehicle, loads);
        VehicleNotices.Send("PhobosVehicleSystems_MsgReserveKeptAsSafety".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), loads.Named("LOADS")).Resolve(),
            comp.Vehicle, MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>The Systems tab's words for a load out to keep the start, or out to keep the battery from running flat.</summary>
    public string KeptForStartKey => ReserveOnCharge ? "PhobosVehicleSystems_SysLoadKeptForCharge" : "PhobosVehicleSystems_SysLoadKeptForStart";

    /// <summary>The line a load keeping this reading clear goes out at: from the reading's own stages in the system that has it, never a
    /// figure of its own (the electrical system's starting power: the top of "barely enough to start", 0.2).</summary>
    double StartLine(string quantity)
    {
        if (startLines.TryGetValue(quantity, out double known)) return known;
        double line = double.NaN;
        if (comp.states != null)
        {
            foreach (SystemState state in comp.states)
            {
                int index = state.Def.QuantityIndex(quantity);
                if (index < 0) continue;
                List<StageSpec> stages = state.Def.quantities[index].stages;
                var read = new StartReserveRule.Stage[stages.Count];
                for (int i = 0; i < stages.Count; i++)
                {
                    read[i] = new StartReserveRule.Stage(stages[i].from, stages[i].to, stages[i].effects.Any(e => e is Effect_RefuseDraft));
                }
                line = StartReserveRule.Line(read);
                break;
            }
        }
        startLines[quantity] = line;
        return line;
    }

    internal void UpdateStartReserve()
    {
        bool charging = Electrics.Trend is ElectricalTrend.Charging or ElectricalTrend.ChargingFromGrid;
        // Framework 0.573.2: while a grid or the engine's working generator carries the loads, the battery is not running flat, so neither
        // reserve holds anything out (ElectricsRule.SupplyCarries); a generator that cannot keep up is UpdateShedding's to answer.
        // Framework 0.670.1: a grid only while its hook-up's rating covers every load wanted; past it the battery pays the rest and runs flat.
        bool gridCarriesAll = ElectricsRule.GridCarriesAll(comp.HookUp.GridCarriesLoads, comp.EngineLoads.WantedLoadAmps, CompPhobosVehicleSystems.Rules.hookUpRatingAmps);
        bool carried = ElectricsRule.SupplyCarries(comp.EngineRunning, comp.AccessoryPower.GeneratorShare(), gridCarriesAll, CompPhobosVehicleSystems.Rules.shedGeneratorLost);
        if (carried && (startHeld.Count > 0 || ReserveDepth > 0) && comp.Vehicle?.Faction == Faction.OfPlayer)
            Seen.Note("vehicles.reserve-carried", comp.Vehicle, comp.EngineRunning ? "engine" : "grid");
        IReadOnlyList<ElectricalLoadSpec> loads = comp.Switches.Loads;
        for (int i = 0; i < loads.Count; i++)
        {
            if (loads[i].startReserve is not { } quantity) continue;
            bool held = !carried && comp.TryGetQuantity(quantity, out float reading)
                && StartReserveRule.Held(comp.AccessoryPower.OnHouseBattery(loads[i]), reading, StartLine(quantity), charging, startHeld.Contains(quantity));
            if (held) startHeld.Add(quantity);
            else startHeld.Remove(quantity);
        }
        UpdateChargeReserve(charging, carried);
    }

    /// <summary>The words for the loads kept off to save the start, for the player's vehicle, or null when none are: said by the
    /// "Vehicles need attention" alert while they stay off (Framework 0.585.0; until then a message when they went off).</summary>
    public string? KeptForStartText
    {
        get
        {
            if (keptForStartLoads.Count == 0 || comp.Vehicle?.Faction != Faction.OfPlayer) return null;
            NamedArgument loads = keptForStartLoads.ToCommaList(useAnd: true).Named("LOADS");
            return (ReserveOnCharge ? "PhobosVehicleSystems_MsgKeptForCharge".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), loads)
                : "PhobosVehicleSystems_MsgKeptForStart".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), loads)).Resolve();
        }
    }

    /// <summary>A seen-in-play note when wanted loads go out to keep the start, for the player's vehicles; none at the first look after a
    /// load. The alert says it to the player (<see cref="KeptForStartText"/>).</summary>
    internal void NotifyStartReserve()
    {
        bool was = keptForStartBefore;
        keptForStartBefore = keptForStartLoads.Count > 0;
        if (!keptForStartLookedOnce)
        {
            // Framework 0.578.1: the loads are counted before UpdateStartReserve fills startHeld (never saved), so at the first look
            // after a load nothing is counted yet; a held reserve counts as kept here, or every low vehicle told it on the second look.
            keptForStartBefore |= startHeld.Count > 0;
            keptForStartLookedOnce = true;
            return;
        }
        if (was || !keptForStartBefore || comp.Vehicle?.Faction != Faction.OfPlayer) return;
        if (Seen.Wants("vehicles.kept-for-start", comp.Vehicle)) Seen.Note("vehicles.kept-for-start", comp.Vehicle, keptForStartLoads.ToCommaList(useAnd: true));
    }

    /// <summary>Why this vehicle's load of this name is out to keep the start, in the player's words, or null when it is not (for a camp
    /// light's inspect line).</summary>
    public string? KeptForStartWhy(string name) =>
        comp.Switches.LoadNamed(name) is { } load && comp.Switches.StateOf(load) == LoadState.KeptForStart ? "PhobosVehicleSystems_KeptForStartWhy".Translate().Resolve() : null;

    /// <summary>The battery's state in words for the inspect line (Framework 0.104.0; owner, 12 Nov 2026: "in words", in every display
    /// mode), worked out at each update so the inspect line only reads it. Derived, never saved.</summary>
    public ElectricalStatus Electrics { get; internal set; }

    /// <summary>A change of charge smaller than this a game hour reads as steady (authored: about a 45 Ah battery's 0.1 A).</summary>
    const double SteadyChargePerHour = 0.002;
    /// <summary>Above this charge a battery still taking a little reads as full, not charging (authored).</summary>
    const float NearlyFull = 0.98f;

    internal ElectricalStatus ReadElectrics()
    {
        if (comp.states == null || comp.Vehicle?.Faction != Faction.OfPlayer) return default;
        // Check C1 (Framework 0.129.1): nothing draws on a dead battery, so it reads as flat, naming any switches left on.
        if (!comp.AccessoryPower.LoadsPowered) return new ElectricalStatus(ElectricalTrend.Flat, 0f, comp.AccessoryPower.deadLoads.Count == 0 ? "" : comp.AccessoryPower.deadLoads.ToCommaList(useAnd: true));
        foreach (SystemState state in comp.states)
        {
            int q = state.Def.QuantityIndex("charge");
            if (q < 0 || !comp.Enabled(state)) continue;
            double net = 0;
            foreach (FlowSample sample in state.samples)
            {
                if (sample.Quantity != q) continue;
                if (sample.Kind == FlowKind.Into) net += sample.Rate;
                else if (sample.Kind == FlowKind.From) net -= sample.Rate;
            }
            float ampHours = comp.ReadingContext(state).Parameter("batteryAmpHours");
            float amps = (float)(System.Math.Abs(net) * ampHours);
            string loads = comp.AccessoryPower.switchedLoadsOn.Count == 0 ? "" : comp.AccessoryPower.switchedLoadsOn.ToCommaList(useAnd: true);
            string shed = comp.AccessoryPower.shedLoads.Count == 0 ? "" : comp.AccessoryPower.shedLoads.ToCommaList(useAnd: true);
            if (net < -SteadyChargePerHour)
            {
                // The battery clock (avionics A6, Framework 0.106.0): how long the charge lasts at this drain, in game hours.
                float hours = (float)ElectricsRule.HoursLeft(state.values[q], ampHours, amps);
                return new ElectricalStatus(ElectricalTrend.RunningDown, amps, loads, shed, hours);
            }
            if (net > SteadyChargePerHour && state.values[q] < NearlyFull)
            {
                return new ElectricalStatus(comp.EngineRunning ? ElectricalTrend.Charging : ElectricalTrend.ChargingFromGrid, amps, loads, shed);
            }
            ChargingGap gap = comp.HookUp.WhyNotCharging(state.values[q] < NearlyFull, net > SteadyChargePerHour);
            if (gap != ChargingGap.None)
            {
                if (Seen.Wants("vehicles.not-charging-why", comp.Vehicle, gap.ToString()))
                    Seen.Note("vehicles.not-charging-why", comp.Vehicle, ((float)state.values[q]).ToStringPercent(), gap.ToString());
                return new ElectricalStatus(gap, (float)state.values[q], shed);
            }
            return shed.Length > 0 ? new ElectricalStatus(ElectricalTrend.None, amps, loads, shed) : default;
        }
        return default;
    }

    /// <summary>
    /// A reading kept clear by start-reserve loads, and the line it is kept above (from its own stages; NaN where none refuses a start), for
    /// what else keeps clear of it (a visitor's radio, Framework 0.289.0). False when the vehicle has no such reading.
    /// </summary>
    public bool TryStartLine(string quantity, out float reading, out double line)
    {
        line = double.NaN;
        if (!comp.TryGetQuantity(quantity, out reading)) return false;
        line = StartLine(quantity);
        return true;
    }
}
