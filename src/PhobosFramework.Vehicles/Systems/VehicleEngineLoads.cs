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
/// The engine-load ledger (Framework 0.131.0; docs/development/vehicle-engine-loads.md): what turns on the engine's shaft, the alternator
/// and the belt that drives it, what the battery takes in, and the amps each load draws. Split out of
/// <see cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.1, the owner's card rv-systems-file); the comp holds one and
/// forwards what other code reads.
/// </summary>
internal sealed class VehicleEngineLoads
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleEngineLoads(CompPhobosVehicleSystems comp) => this.comp = comp;

    // ---- The engine-load ledger (Framework 0.131.0; docs/development/vehicle-engine-loads.md) ----

    readonly List<ShaftLoadNow> shaftLoads = new();

    /// <summary>What the engine drives besides the wheels at the last look, each with the shaft power it took: the alternator first, then
    /// every <see cref="PhobosVehicleShaftLoadDef"/> working. Derived, never saved.</summary>
    public IReadOnlyList<ShaftLoadNow> ShaftLoads => shaftLoads;

    /// <summary>All of it together, kW.</summary>
    public float LedgerKw { get; private set; }

    /// <summary>The part that comes off the power left for driving, kW: everything but the baseline loads a rated figure already includes.</summary>
    public float LedgerExtraKw { get; private set; }

    /// <summary>The same as a share of the engine's rated power, for the world map's range.</summary>
    public float LedgerExtraShare { get; private set; }

    /// <summary>The share of what it is asked to carry that the drive belt passes now: 1 gripping, less slipping, 0 snapped.</summary>
    public float BeltGrip { get; private set; } = 1f;

    /// <summary>What the alternator or generator takes at the shaft now, kW (Framework 0.132.0): an aircraft's turbine counts it into
    /// its demand. 0 with the engine stopped.</summary>
    public float GeneratorKw { get; private set; }

    /// <summary>What the alternator takes at the shaft now before the belt's grip, kW (Framework 0.243.0, for the fuel line): what it makes,
    /// at the charging voltage, and its drag. 0 with the engine stopped.</summary>
    public float AlternatorKw { get; private set; }

    static string? reactionLabel, cabinAirLabel;

    internal const string BeltRole = "Belt";
    internal const string AlternatorRole = "Alternator";
    static string? alternatorLabel;

    /// <summary>
    /// Works the ledger out for this look and returns its share of the engine's rated power: 0 with the player's setting off, the engine
    /// stopped, no rated power known, or an electric vehicle (its loads draw on the traction battery). The alternator is charged for the
    /// amps it actually makes: what the loads draw and what the batteries take, never more than it can give at this speed.
    /// </summary>
    internal float ReadLedger(float rpm)
    {
        shaftLoads.Clear();
        LedgerKw = 0f;
        LedgerExtraKw = 0f;
        LedgerExtraShare = 0f;
        BeltGrip = 1f;
        GeneratorKw = 0f;
        AlternatorKw = 0f;
        Powertrain? train = comp.Powertrain;
        if (!VehicleSystemsMod.Settings.accessoriesLoadEngine || !comp.EngineRunning || train == null || comp.states == null || comp.states.Count == 0) return 0f;
        if (comp.Vehicle.CompFueledTravel?.Props.electricPowered == true) return 0f;
        double rated = train.Spec.RatedPowerKw;
        if (rated <= 0) return 0f;
        PhobosVehicleRulesDef rules = CompPhobosVehicleSystems.Rules;
        // Framework 0.243.0 (the owner's report of 23 Nov 2026; docs/development/vehicle-engine-loads.md, the second round): priced at the
        // charging voltage, with its drag while it turns, and split into the standing part (the engine's own electronics and that drag, which a
        // rated power and the author's fuel rate already allow for) and the rest, which comes off driving.
        double efficiency = rules.alternatorEfficiency.Evaluate(AlternatorRpm());
        double chargingVolts = ElectricalVolts() * rules.chargingVoltsFactor;
        double outputAmps = ShaftLoadRule.AlternatorOutputAmps(AlternatorSupplyAmps(), comp.loadAmps + comp.AccessoryPower.CampLoadAmps, ChargingAmps());
        double dragKw = ShaftLoadRule.AlternatorDragKilowatts(AlternatorRatedAmps(), chargingVolts, rules.alternatorDragShare);
        double alternatorKw = ShaftLoadRule.AlternatorKilowatts(outputAmps, chargingVolts, efficiency) + dragKw;
        double alternatorBaselineKw = ShaftLoadRule.AlternatorKilowatts(System.Math.Min(outputAmps, BaselineLoadAmps), chargingVolts, efficiency) + dragKw;
        AlternatorKw = (float)alternatorKw;
        if (BaselineLoadAmps > 0f && dragKw > 0 && Seen.Wants("vehicles.alternator-sized", comp.Vehicle))
        {
            Seen.Note("vehicles.alternator-sized", comp.Vehicle, alternatorKw.ToString("0.00") + " kW, standing " + alternatorBaselineKw.ToString("0.00") + " kW");
        }
        // An aircraft's generator is on its engine's gearbox and its other loads are bleed air (the turbine design), listed below.
        bool ground = train.Ground && !train.IsAircraft;
        double beltKw = alternatorKw, otherKw = 0, baselineKw = ground ? alternatorBaselineKw : 0;
        if (alternatorKw > 0) shaftLoads.Add(new ShaftLoadNow(alternatorLabel ??= "PhobosVehicleLedger_Alternator".Translate().Resolve(), (float)alternatorKw));
        int firstDef = shaftLoads.Count;
        if (ground)
        {
            var context = comp.ReadingContext(comp.states[0]);
            List<PhobosVehicleShaftLoadDef> defs = ShaftLoadDefs;
            for (int i = 0; i < defs.Count; i++)
            {
                PhobosVehicleShaftLoadDef def = defs[i];
                double kw = ShaftKilowatts(def, context, rpm, train);
                if (kw <= 0) continue;
                if (def.beltDriven) beltKw += kw;
                else otherKw += kw;
                if (def.baseline) baselineKw += kw;
                shaftLoads.Add(new ShaftLoadNow(def.label, (float)kw));
                // Framework 0.249.0: which load was seen taking what, by its defName, so a test row can name one.
                if (Seen.Wants("vehicles.shaft-load", comp.Vehicle, def.defName))
                {
                    Seen.Note("vehicles.shaft-load", comp.Vehicle, kw.ToString("0.00") + " kW of " + train.Spec.RatedPowerKw.ToString("0") + " kW rated", def.defName);
                }
                beltDrivenNow.Add(def.beltDriven);
            }
        }
        else if (train.IsAircraft)
        {
            // Gap T-2 and step S7 (Framework 0.132.0): bleed air in the ledger's shape. Each is the share of flying's work the engines
            // give up as air, so in kilowatts it grows with how hard they fly.
            double flying = train.FlightDemand * rated;
            double reaction = train.ReactionBleedShare * flying, cabin = train.CabinBleedShare * flying;
            if (reaction > 0)
            {
                otherKw += reaction;
                shaftLoads.Add(new ShaftLoadNow(reactionLabel ??= "PhobosVehicleLedger_ReactionControl".Translate().Resolve(), (float)reaction));
                beltDrivenNow.Add(false);
            }
            if (cabin > 0)
            {
                otherKw += cabin;
                shaftLoads.Add(new ShaftLoadNow(cabinAirLabel ??= "PhobosVehicleLedger_CabinAir".Translate().Resolve(), (float)cabin));
                beltDrivenNow.Add(false);
            }
        }
        // The belt passes only what it can carry (a slipping belt underdrives everything on it; a snapped one drives nothing).
        float beltCondition = comp.PartEfficiency(BeltRole, -1f);
        NoticeBeltSnap(beltCondition);
        double grip = beltCondition < 0f ? 1 : ShaftLoadRule.BeltGrip(beltKw, rules.beltCapacityShare, rated, beltCondition);
        if (grip < 1)
        {
            int flag = 0;
            for (int i = 0; i < shaftLoads.Count; i++)
            {
                bool onBelt = i < firstDef || beltDrivenNow[flag++];
                if (onBelt) shaftLoads[i] = new ShaftLoadNow(shaftLoads[i].Label, (float)(shaftLoads[i].Kilowatts * grip));
            }
            NoticeBeltSlip((float)grip, beltCondition);
        }
        beltDrivenNow.Clear();
        BeltGrip = (float)grip;
        GeneratorKw = (float)(alternatorKw * grip);
        // The baseline loads are all on the belt or steady; a slipping belt takes their share down with the rest.
        double total = beltKw * grip + otherKw;
        double baselineTaken = baselineKw * grip;
        LedgerKw = (float)total;
        LedgerExtraKw = (float)System.Math.Max(0, total - baselineTaken);
        LedgerExtraShare = (float)System.Math.Min(1, LedgerExtraKw / rated);
        if (LedgerExtraKw > 0f && SeenInPlay.On) Seen.Note("vehicles.engine-loads", comp.Vehicle, LedgerKw.ToString("0.0") + " kW");
        return (float)System.Math.Min(1, total / rated);
    }

    /// <summary>Whether each ledger entry after the alternator is on the belt, in step with <see cref="shaftLoads"/> while a look is worked out.</summary>
    readonly List<bool> beltDrivenNow = new();

    static List<PhobosVehicleShaftLoadDef>? shaftLoadDefs;

    /// <summary>Every shaft load Def, in the order the Systems tab lists them.</summary>
    static List<PhobosVehicleShaftLoadDef> ShaftLoadDefs =>
        shaftLoadDefs ??= DefDatabase<PhobosVehicleShaftLoadDef>.AllDefsListForReading.OrderBy(d => d.order).ThenBy(d => d.defName).ToList();

    static double ShaftKilowatts(PhobosVehicleShaftLoadDef def, SystemContext context, double rpm, Powertrain train)
    {
        if (def.available != null && !def.available.Holds(context)) return 0;
        if (def.when != null && !def.when.Holds(context)) return 0;
        double inputs = 1;
        for (int i = 0; i < def.inputs.Count && inputs > 0; i++) inputs *= def.inputs[i].Evaluate(context);
        return ShaftLoadRule.Kilowatts(def.kilowatts, def.shareOfRated, train.Spec.RatedPowerKw, rpm, train.Spec.RatedRpm, def.speedExponent, inputs);
    }

    /// <summary>
    /// What the baseline loads take at an engine speed, kW: the standing set a rated figure already includes, which the fuel model counts
    /// into its nominal cruise so that a cruise still burns the author's rate. 0 with the player's setting off or on an electric vehicle.
    /// </summary>
    public double BaselineShaftKwAt(double rpm)
    {
        Powertrain? train = comp.Powertrain;
        if (!VehicleSystemsMod.Settings.accessoriesLoadEngine || train == null || !train.Ground || train.IsAircraft || comp.states == null || comp.states.Count == 0) return 0;
        if (comp.Vehicle.CompFueledTravel?.Props.electricPowered == true) return 0;
        var context = comp.ReadingContext(comp.states[0]);
        double total = 0;
        List<PhobosVehicleShaftLoadDef> defs = ShaftLoadDefs;
        for (int i = 0; i < defs.Count; i++)
        {
            PhobosVehicleShaftLoadDef def = defs[i];
            if (!def.baseline || (def.available != null && !def.available.Holds(context))) continue;
            total += ShaftLoadRule.Kilowatts(def.kilowatts, def.shareOfRated, train.Spec.RatedPowerKw, rpm, train.Spec.RatedRpm, def.speedExponent, 1);
        }
        // Framework 0.243.0: the alternator's standing part (the engine's electronics and its drag), so that a cruise with nothing switched on
        // still burns the author's rate.
        PhobosVehicleRulesDef rules = CompPhobosVehicleSystems.Rules;
        double volts = ElectricalVolts() * rules.chargingVoltsFactor;
        float alternatorRpm = (float)(rpm * train.AlternatorRatio);
        double supply = AlternatorRatedAmps() * rules.alternatorOutput.Evaluate(alternatorRpm);
        total += ShaftLoadRule.AlternatorKilowatts(System.Math.Min(supply, BaselineLoadAmpsRunning(context)), volts, rules.alternatorEfficiency.Evaluate(alternatorRpm))
            + ShaftLoadRule.AlternatorDragKilowatts(AlternatorRatedAmps(), volts, rules.alternatorDragShare);
        return total;
    }

    /// <summary>What the standing loads draw with the engine running, whatever is switched on now, in amps: the figure the nominal cruise
    /// counts (Framework 0.243.0).</summary>
    float BaselineLoadAmpsRunning(SystemContext context)
    {
        float amps = 0f;
        foreach (ElectricalLoadSpec load in comp.Switches.Loads)
        {
            if (!load.baseline || (load.available != null && !load.available.Holds(context))) continue;
            amps += AmpsNow(load, context);
        }
        return amps;
    }

    /// <summary>
    /// An electric vehicle's converter (Framework 0.243.0; the report of 23 Nov 2026 found its 12 V loads cost the drive battery nothing): while
    /// it is switched on, what the converter gives the lights, winch, outlet and 12 V battery comes out of the drive battery, at the converter's
    /// efficiency, as a share of the pack an hour. Its heaters and air conditioner draw on the pack already, in Systems_Electric.xml.
    /// </summary>
    internal void ApplyConverterDraw(double hours)
    {
        if (!comp.EngineRunning || hours <= 0 || comp.Vehicle.CompFueledTravel is not { Props.electricPowered: true } fuel || fuel.EmptyTank) return;
        PhobosVehicleRulesDef rules = CompPhobosVehicleSystems.Rules;
        double amps = ShaftLoadRule.AlternatorOutputAmps(AlternatorSupplyAmps(), comp.loadAmps + comp.AccessoryPower.CampLoadAmps, ChargingAmps());
        double share = ShaftLoadRule.ConverterPackSharePerHour(amps, ElectricalVolts() * rules.chargingVoltsFactor, rules.converterEfficiency,
            rules.tractionPackKilowattHours);
        if (share <= 0) return;
        VehicleFuel.Burn(comp.Vehicle, (float)(share * fuel.FuelCapacity * hours), FuelUse.Electrics, comp);
        if (Seen.Wants("vehicles.converter-draw", comp.Vehicle)) Seen.Note("vehicles.converter-draw", comp.Vehicle, amps.ToString("0") + " A");
    }

    /// <summary>What the alternator can give now, in amps: its rating, by its own and its belt's condition and its speed.</summary>
    double AlternatorSupplyAmps() => AlternatorRatedAmps() * AlternatorOutputShare();

    /// <summary>The alternator's rating in amps, by its own and its belt's condition; 0 without one.</summary>
    double AlternatorRatedAmps()
    {
        if (comp.states == null) return 0;
        foreach (SystemState state in comp.states)
        {
            if (!comp.Enabled(state) || !state.system.parameters.ContainsKey(AlternatorAmpsParameter)) continue;
            return comp.ReadingContext(state).Parameter(AlternatorAmpsParameter) * comp.PartEfficiency(AlternatorRole, 1f) * comp.PartEfficiency(BeltRole, 1f);
        }
        return 0;
    }

    /// <summary>
    /// What an aircraft's generator takes in a cruise for the loads switched on now, kW (Framework 0.132.0): the steady loads alone,
    /// with the generator at full speed and no battery to refill, because the figure is held for a whole flight between tiles, where
    /// nothing ticks. 0 with the player's "accessories load the engine" setting off.
    /// </summary>
    public double CruiseGeneratorKw()
    {
        if (!VehicleSystemsMod.Settings.accessoriesLoadEngine || comp.states == null || comp.states.Count == 0) return 0;
        double amps = System.Math.Min(comp.loadAmps + comp.AccessoryPower.CampLoadAmps, AlternatorRatedAmps());
        double volts = ElectricalVolts() * CompPhobosVehicleSystems.Rules.chargingVoltsFactor;
        return ShaftLoadRule.AlternatorKilowatts(amps, volts, CompPhobosVehicleSystems.Rules.alternatorEfficiency.Evaluate(CompPhobosVehicleSystems.Rules.generatorRatedRpm))
            + ShaftLoadRule.AlternatorDragKilowatts(AlternatorRatedAmps(), volts, CompPhobosVehicleSystems.Rules.alternatorDragShare);
    }

    const string AlternatorAmpsParameter = "alternatorAmps";

    /// <summary>What the batteries were taking from the alternator at the last update, in amps: the flows into the starting battery and
    /// the house battery, which with the engine running are the alternator's alone (shore charging runs only with it stopped).</summary>
    double ChargingAmps() => IntoAmps("charge", "batteryAmpHours") + HouseIntoAmps();

    /// <summary>The amps flowing into the house battery at the last update: its charge's rate times its ampere-hours times what a worn
    /// battery still holds (Framework 0.344.0: its flows run faster by the lost capacity, so the amps are the rate times what is left).</summary>
    internal double HouseIntoAmps() => IntoAmps(VehicleAccessoryPower.HouseChargeQuantity, "houseAmpHours") * (comp.TryGetQuantity(HouseCapacityQuantity, out float capacity) ? capacity : 1f);

    const string HouseCapacityQuantity = "houseCapacity";

    double IntoAmps(string quantity, string ampHoursParameter)
    {
        if (comp.states == null) return 0;
        foreach (SystemState state in comp.states)
        {
            int q = state.Def.QuantityIndex(quantity);
            if (q < 0 || !comp.Enabled(state)) continue;
            double perHour = 0;
            foreach (FlowSample sample in state.samples)
            {
                if (sample.Quantity == q && sample.Kind == FlowKind.Into) perHour += sample.Rate;
            }
            return perHour * comp.ReadingContext(state).Parameter(ampHoursParameter);
        }
        return 0;
    }

    /// <summary>A role's working share for what it drives (Framework 0.131.0): its parts' condition, and for the drive belt what a slipping
    /// belt still passes. The alternator's supply and the water pump's flow read this, so a loaded, worn belt underdrives both.</summary>
    public float DriveShare(string role, float missing = 1f) => comp.PartEfficiency(role, missing) * (role == BeltRole ? BeltGrip : 1f);

    void NoticeBeltSlip(float grip, float beltCondition)
    {
        if (grip >= BeltSlipNoticed || beltCondition <= 0f || comp.Vehicle?.Faction != Faction.OfPlayer) return;
        if (Seen.Wants("vehicles.belt-slipping", comp.Vehicle)) Seen.Note("vehicles.belt-slipping", comp.Vehicle, grip.ToStringPercent());
        if (!comp.MayNotify("beltSlip", CompPhobosVehicleSystems.Rules.messageCooldownHours)) return;
        VehicleNotices.Send("PhobosVehicleSystems_MsgBeltSlipping".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve(), comp.Vehicle,
            MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>A belt passing less than this share of its load is worth telling the player about (authored).</summary>
    const float BeltSlipNoticed = 0.9f;

    /// <summary>The belt's condition at the last look, to hear it snap (Framework 0.270.0, S111): below nothing until first read, and never
    /// saved, so a save loaded with the belt already snapped stays quiet.</summary>
    float lastBeltCondition = -1f;

    /// <summary>A belt that was turning and has just snapped squeals and slaps loose (S111, the owner's pick of 23 Nov 2026).</summary>
    void NoticeBeltSnap(float beltCondition)
    {
        if (lastBeltCondition > 0f && beltCondition == 0f && comp.Vehicle is { Spawned: true })
        {
            VehicleSystemSounds.PlayOnce(comp, VehicleSystemSoundDefOf.PhobosVehicleSystems_BeltSnap);
            if (Seen.Wants("vehicles.sound.belt-snap", comp.Vehicle)) Seen.Note("vehicles.sound.belt-snap", comp.Vehicle);
        }
        lastBeltCondition = beltCondition;
    }

    /// <summary>How fast the alternator turns now, in rpm: the engine's speed times its Def's alternator ratio (check C4). A turbine's
    /// generator sits on its accessory gearbox, geared to its own speed (gap T-4, Framework 0.132.0): the rules Def's rated speed at full
    /// spool, not the spool's tens of thousands of rpm times a pulley ratio. Derived.</summary>
    public float AlternatorRpm()
    {
        Powertrain? train = comp.Powertrain;
        if (train?.Turbine != null) return comp.EngineRunning ? (float)(train.TurbineNow.SpeedPercent / 100) * CompPhobosVehicleSystems.Rules.generatorRatedRpm : 0f;
        return comp.EngineRpm(AlternatorFallbackIdleRpm, AlternatorFallbackCruiseRpm) * (float)(train?.AlternatorRatio ?? EngineXml.DefaultAlternatorRatio);
    }

    /// <summary>The engine speeds assumed without a drivetrain model, as the engine-speed input's defaults have always been (authored).</summary>
    internal const float AlternatorFallbackIdleRpm = 800f, AlternatorFallbackCruiseRpm = 2000f;

    /// <summary>The alternator's (or a turbine's generator's) output as a share of its rating now (step S5): the rules Def's one curve.</summary>
    public float AlternatorOutputShare()
    {
        Powertrain? train = comp.Powertrain;
        if (train?.Turbine != null)
        {
            (int working, int engines) = train.Engines();
            return (float)ElectricsRule.GeneratorShare(CompPhobosVehicleSystems.Rules.generatorSpoolOutput.Evaluate((float)train.TurbineNow.SpeedPercent), working, engines);
        }
        return CompPhobosVehicleSystems.Rules.alternatorOutput.Evaluate(AlternatorRpm());
    }

    /// <summary>The electrical system's voltage: its <c>systemVolts</c> figure (12, or 24 on heavy vehicles), 12 when no system has one.</summary>
    internal float ElectricalVolts()
    {
        const float DefaultVolts = 12f;
        if (comp.states == null) return DefaultVolts;
        foreach (SystemState state in comp.states)
        {
            if (comp.Enabled(state) && state.system.parameters.ContainsKey("systemVolts")) return comp.ReadingContext(state).Parameter("systemVolts");
        }
        return DefaultVolts;
    }

    internal float SumLoads(SystemContext context)
    {
        float amps = 0f;
        float camp = 0f;
        float baseline = 0f;
        float held = 0f;
        comp.AccessoryPower.switchedLoadsOn.Clear();
        comp.AccessoryPower.shedLoads.Clear();
        comp.AccessoryPower.deadLoads.Clear();
        comp.Reserve.keptForStartLoads.Clear();
        foreach (ElectricalLoadSpec load in comp.Switches.Loads)
        {
            if (load.toggle && !comp.Switches.IsOn(load)) continue;
            if (!comp.Switches.AutoHolds(load)) continue;
            if (load.available != null && !load.available.Holds(context)) continue;
            if (load.when != null && !load.when.Holds(context)) continue;
            if (comp.Switches.IsShorted(load)) continue;
            // A camp load with a house battery fitted draws on that battery alone, and stops at its cut-off rather than by the shedding order
            // (Framework 0.129.0, vehicle accessories).
            if (comp.AccessoryPower.OnHouseBattery(load))
            {
                if (!comp.AccessoryPower.HouseBatteryRuns) continue;
                camp += AmpsNow(load, context);
                if (load.toggle) comp.AccessoryPower.switchedLoadsOn.Add(load.label);
                continue;
            }
            // Framework 0.276.3: a load that keeps the start back draws nothing below its line, and is named for the notice.
            if (comp.Reserve.KeptForStart(load))
            {
                comp.Reserve.keptForStartLoads.Add(load.label);
                held += AmpsNow(load, context);
                continue;
            }
            if (ElectricsRule.IsShed(load.shedOrder, comp.AccessoryPower.ShedDepth))
            {
                comp.AccessoryPower.shedLoads.Add(load.label);
                continue;
            }
            // Check C1 (Framework 0.129.1): on a dead battery a load draws nothing, but a switch left on is still named, so the player
            // knows what will come back on.
            if (!comp.AccessoryPower.LoadsPowered)
            {
                if (load.toggle) comp.AccessoryPower.deadLoads.Add(load.label);
                continue;
            }
            float now = AmpsNow(load, context);
            amps += now;
            if (load.baseline) baseline += now;
            if (load.toggle) comp.AccessoryPower.switchedLoadsOn.Add(load.label);
        }
        comp.AccessoryPower.CampLoadAmps = camp;
        BaselineLoadAmps = baseline;
        WantedLoadAmps = amps + held;
        return amps;
    }

    /// <summary>How hard the power steering works now, 0 to 1 (Framework 0.249.0), and the heading it was read against. Derived, never saved.</summary>
    public float SteeringWork { get; internal set; }
    internal double lastHeading = double.NaN;

    /// <summary>
    /// How bright lamps on the starting battery burn now, against full (Framework 0.249.0): full while the engine runs and the alternator
    /// carries every load; otherwise at the battery's voltage by its charge (HeadlightRule.LampShare); nothing on a dead battery.
    /// </summary>
    public float LampShare
    {
        get
        {
            if (!comp.AccessoryPower.LoadsPowered) return 0f;
            bool carries = comp.EngineRunning && AlternatorSupplyAmps() >= comp.loadAmps;
            float charge = comp.TryGetQuantity("charge", out float c) ? c : 1f;
            return (float)HeadlightRule.LampShare(carries, charge);
        }
    }

    /// <summary>What the standing loads of a running engine draw now (Framework 0.243.0: its electronics), in amps: part of the loads' sum.
    /// Derived, never saved.</summary>
    public float BaselineLoadAmps { get; private set; }

    /// <summary>What the loads on the starting battery would draw now with none held out by the reserves, in amps (Framework 0.670.1), so a
    /// hook-up is asked whether it carries all of them (ElectricsRule.GridCarriesAll). Derived, never saved.</summary>
    public float WantedLoadAmps { get; private set; }

    /// <summary>What a load draws now: its amps, times its inputs where it has any (a fridge by the heat, an outlet by what the camp asks).</summary>
    public float AmpsNow(ElectricalLoadSpec load, SystemContext context)
    {
        float amps = load.amps;
        for (int i = 0; i < load.ampsInputs.Count; i++) amps *= load.ampsInputs[i].Evaluate(context);
        return amps;
    }

    /// <summary>What a load draws now, for the tabs and its switch.</summary>
    public float AmpsNow(ElectricalLoadSpec load) => comp.states == null || comp.states.Count == 0 ? load.amps : AmpsNow(load, comp.ReadingContext(comp.states[0]));
}
