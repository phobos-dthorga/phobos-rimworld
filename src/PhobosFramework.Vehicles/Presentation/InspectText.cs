using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Vehicles.Rules;
using Vehicles;
using RimWorld;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The vehicle's inspect lines, by display mode (presentation only). Every mode names only the readings worth a look and a service that
/// is due; Operator and Engineer give those readings' figures; Engineer adds the engine's load, the electrical draw and the air
/// temperature. Every reading's figure is on the Dashboard and Systems tabs.
/// </summary>
public static class InspectText
{
    public static string? For(CompPhobosVehicleSystems comp)
    {
        DisplayMode mode = VehicleSystemsMod.Settings.displayMode;
        var parts = new List<string>();
        foreach (SystemState state in comp.States)
        {
            if (VehicleSystemsMod.Settings.disabledSystems.Contains(state.Def.defName)) continue;
            for (int q = 0; q < state.values.Length; q++)
            {
                QuantitySpec quantity = state.Def.quantities[q];
                StageSpec? stage = state.CurrentStage(q);
                // Only readings worth a look, in every mode (Framework 0.127.1; owner's screenshot, 17 Nov 2026: Engineer listed all sixteen of
                // the tanker's readings in one line, "the mess of text"). Every reading stays on the Dashboard and Systems tabs.
                if (stage == null || !stage.notable) continue;
                if (mode == DisplayMode.Plain || quantity.hidden)
                {
                    parts.Add("PhobosVehicleSystems_InspectStage".Translate(quantity.label.Named("QUANTITY"), stage.label.Named("STAGE")));
                    continue;
                }
                if (!stage.labelEngineOff.NullOrEmpty() && !comp.EngineRunning)
                {
                    // With the engine off this stage has its own word, said without the figure ("control boost ready").
                    parts.Add("PhobosVehicleSystems_InspectStage".Translate(quantity.label.Named("QUANTITY"), stage.labelEngineOff.Named("STAGE")).Resolve());
                    continue;
                }
                string figure = Format(quantity, state.values[q]);
                parts.Add("PhobosVehicleSystems_InspectFigureStage".Translate(quantity.label.Named("QUANTITY"), figure.Named("VALUE"), stage.label.Named("STAGE")).Resolve());
            }
        }
        var lines = new List<string>();
        if (parts.Count > 0) lines.Add(string.Join(", ", parts).CapitalizeFirst());
        string? waiting = WaitingLine(comp);
        if (waiting != null) lines.Add(waiting);
        string? engine = EngineLine(comp, mode);
        if (engine != null) lines.Add(engine);
        string? air = ThinAirLine(comp, mode);
        if (air != null) lines.Add(air);
        // A battery that stands half full or better is not worth a line here; the Systems tab says it whatever the charge.
        string? electrics = comp.Electrics is { Trend: ElectricalTrend.NotCharging, Charge: >= NotChargingWorthSaying } ? null : ElectricsLine(comp.Electrics, mode);
        if (electrics != null) lines.Add(electrics);
        // Framework 0.249.0: headlights burning on the battery's voltage.
        if (comp.Beams.On && comp.LampShare is var lamps && lamps > 0f && lamps < 0.95f)
        {
            lines.Add("PhobosVehicleSystems_InspectLampsDim".Translate(lamps.ToStringPercent().Named("SHARE")).Resolve());
        }
        string? fuel = FuelLine(comp, mode);
        if (fuel != null) lines.Add(fuel);
        if (comp.PipeFuelLine != null) lines.Add(comp.PipeFuelLine);
        if (mode == DisplayMode.Engineer)
        {
            // Framework 0.130.0 (step S1, check C7): the load is shown once, on the engine's line; this line keeps the electrics and the air.
            lines.Add("PhobosVehicleSystems_InspectEngineer".Translate(comp.ActiveLoadAmps().ToString("0").Named("AMPS"),
                comp.Ambient.ToStringTemperature("F0").Named("AIR")).Resolve());
        }
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    /// <summary>The battery in words (Framework 0.104.0; owner, 12 Nov 2026), in every mode: running down, with the switched loads that run
    /// it down named, or charging; nothing when it is steady. Operator and Engineer add the current. Reads the systems' cached status.</summary>
    internal static string? ElectricsLine(ElectricalStatus status, DisplayMode mode)
    {
        // Framework 0.119.1 (the owner's screenshot, 17 Nov 2026: "running down ... about 0 seconds left" on an empty battery): with under a
        // minute of charge left there is nothing to count down, so the line says the battery is flat.
        bool flat = status.Trend == ElectricalTrend.RunningDown && status.HoursLeft < 1f / 60f;
        string? line = status.Trend switch
        {
            // Check C1 (Framework 0.129.1): a battery too flat to power anything, naming the switches left on.
            ElectricalTrend.Flat when !string.IsNullOrEmpty(status.Loads) =>
                "PhobosVehicleSystems_InspectBatteryDeadWith".Translate(status.Loads.CapitalizeFirst().Named("LOADS")).Resolve(),
            ElectricalTrend.Flat => "PhobosVehicleSystems_InspectBatteryDead".Translate().Resolve(),
            ElectricalTrend.RunningDown when flat && !string.IsNullOrEmpty(status.Loads) =>
                "PhobosVehicleSystems_InspectBatteryFlatWith".Translate(status.Loads.CapitalizeFirst().Named("LOADS")).Resolve(),
            ElectricalTrend.RunningDown when flat => "PhobosVehicleSystems_InspectBatteryFlat".Translate().Resolve(),
            ElectricalTrend.RunningDown when !string.IsNullOrEmpty(status.Loads) =>
                "PhobosVehicleSystems_InspectBatteryDrainedBy".Translate(status.Loads.CapitalizeFirst().Named("LOADS")).Resolve(),
            ElectricalTrend.RunningDown => "PhobosVehicleSystems_InspectBatteryRunningDown".Translate().Resolve(),
            ElectricalTrend.Charging => "PhobosVehicleSystems_InspectBatteryCharging".Translate().Resolve(),
            ElectricalTrend.ChargingFromGrid => "PhobosVehicleSystems_InspectBatteryChargingFromGrid".Translate().Resolve(),
            // Framework 0.965.1 (29 Dec 2026): a parked battery nothing charges said nothing at all.
            ElectricalTrend.NotCharging => (status.Gap switch
            {
                Phobos.Framework.Rules.ChargingGap.LineEmpty => "PhobosVehicleSystems_InspectBatteryGridEmpty",
                Phobos.Framework.Rules.ChargingGap.NoRoom => "PhobosVehicleSystems_InspectBatteryNoRoom",
                _ => "PhobosVehicleSystems_InspectBatteryNoLine",
            }).Translate(status.Charge.ToStringPercent().Named("CHARGE")).Resolve(),
            _ => null,
        };
        if (line != null && mode != DisplayMode.Plain && status.Trend is not (ElectricalTrend.Flat or ElectricalTrend.NotCharging))
        {
            line = "PhobosVehicleSystems_InspectBatteryAmps".Translate(line.Named("LINE"), status.Amps.ToString("0.#").Named("AMPS")).Resolve();
        }
        // The battery clock (avionics A6, Framework 0.106.0), in words in every mode, while it runs down.
        if (line != null && status.Trend == ElectricalTrend.RunningDown && !flat && !float.IsInfinity(status.HoursLeft))
        {
            string time = ((int)(status.HoursLeft * GenDate.TicksPerHour)).ToStringTicksToPeriod();
            line = "PhobosVehicleSystems_InspectBatteryTimeLeft".Translate(line.Named("LINE"), time.Named("TIME")).Resolve();
        }
        // Loads shed to save the battery (cross-links G16, Framework 0.106.0).
        if (!string.IsNullOrEmpty(status.Shed))
        {
            string shed = "PhobosVehicleSystems_InspectLoadsShed".Translate(status.Shed.Named("LOADS")).Resolve();
            line = line == null ? shed : line + "\n" + shed;
        }
        return line;
    }

    /// <summary>Below this charge the inspect pane says why nothing charges a parked battery (authored).</summary>
    const float NotChargingWorthSaying = 0.5f;

    /// <summary>The one thing the vehicle waits for: a mechanic, a supply, water, or the reason it will not move; null when nothing.</summary>
    public static string? WaitingLine(CompPhobosVehicleSystems comp)
    {
        // Another faction's vehicle waits for nothing the player can give it.
        if (comp.Tier != Phobos.Framework.Rules.DetailTier.Full) return null;
        if (comp.MoveRefusal != null) return comp.MoveRefusal;
        string? repair = comp.Repairs.WaitingLine();
        if (repair != null) return repair;
        SystemState? due = comp.DueService();
        if (due?.Def.service == null) return null;
        // A service ready to do comes first; otherwise every supply every due service lacks, then any water one waits for.
        SystemState? ready = comp.ReadyService();
        if (ready?.Def.service != null) return "PhobosVehicleSystems_InspectServiceDue".Translate(ready.Def.service.label.Named("SERVICE")).Resolve();
        List<(ThingDef def, int count)> missing = comp.MissingSupplies();
        if (missing.Count > 0)
        {
            string services = comp.DueServices().Where(s => s.Def.service != null).Select(s => s.Def.service!.label).ToCommaList(useAnd: true);
            string supplies = missing.Select(m => GenLabel.ThingLabel(m.def, null, m.count)).ToCommaList(useAnd: true);
            return "PhobosVehicleSystems_InspectServiceNeeds".Translate(services.Named("SERVICE"), supplies.Named("SUPPLIES")).Resolve();
        }
        // Serious work waits for a tuning rig (cross-links S3, Framework 0.124.0): say so, as a tune waiting for one does.
        if (comp.ServiceWaitingForRig()?.Def.service is { } rigWork)
        {
            return "PhobosVehicleSystems_RepairNeedsRig".Translate(rigWork.label.CapitalizeFirst().Named("WORK"), VehicleFittings.RigReach.Named("CELLS")).Resolve();
        }
        // Work on what lies under the water waits for a drained dock (Framework 0.935.0, YD19).
        if (comp.Servicing.ServiceWaitingForDock()?.Def.service is { } dockWork)
        {
            if (Seen.Wants("vehicles.hull-refit.waits-dock", comp.Vehicle)) Seen.Note("vehicles.hull-refit.waits-dock", comp.Vehicle, dockWork.label);
            return "PhobosHullYard_WaitsForDock".Translate(dockWork.label.CapitalizeFirst().Named("WORK")).Resolve();
        }
        return !comp.WaterReady(out string? waterReason) && waterReason != null
            ? "PhobosVehicleSystems_InspectServiceWater".Translate(due.Def.service.label.Named("SERVICE"), waterReason.Named("REASON")).Resolve()
            : "PhobosVehicleSystems_InspectServiceDue".Translate(due.Def.service.label.Named("SERVICE")).Resolve();
    }

    /// <summary>An engine above this share of its load is labouring: the plain inspect line says so, and the Systems tab's load bar turns
    /// amber (authored).</summary>
    public const float LabouringLoad = 0.9f;

    /// <summary>The engine's line: Plain only when it labours or the wheels spin; Operator gear and rpm (or spool and turbine
    /// temperature); Engineer adds load and kilowatts.</summary>
    static string? EngineLine(CompPhobosVehicleSystems comp, DisplayMode mode)
    {
        Powertrain? train = comp.Powertrain;
        if (train == null || VehicleSystemsMod.Settings.drivetrainMode == DrivetrainMode.Off || !comp.EngineRunning) return null;
        Phobos.Framework.Vehicles.Rules.DriveResult r = train.Result;
        bool spinning = r.Limit == Phobos.Framework.Vehicles.Rules.DriveLimit.Traction && train.Full;
        if (mode == DisplayMode.Plain)
        {
            if (spinning) return "PhobosVehicleSystems_InspectWheelsSpinning".Translate();
            if (comp.Engine.Load > LabouringLoad) return "PhobosVehicleSystems_InspectLabouring".Translate();
            return null;
        }
        string line;
        if (train.Turbine != null)
        {
            line = "PhobosVehicleSystems_InspectTurbine".Translate(train.TurbineNow.SpeedPercent.ToString("0").Named("SPOOL"),
                train.ShownTurbineTemperature.ToStringTemperature("F0").Named("TEMPERATURE")).Resolve();
            if (train.IsAircraft && train.PhaseSpec != null && !train.PhaseSpec.label.NullOrEmpty()) line += " " + "PhobosVehicleSystems_InspectPhase".Translate(train.PhaseSpec.label.Named("PHASE")).Resolve();
        }
        else if (r.Gear > 0)
        {
            line = "PhobosVehicleSystems_InspectGear".Translate(r.Gear.Named("GEAR"), r.Rpm.ToString("N0").Named("RPM")).Resolve();
        }
        else
        {
            line = "PhobosVehicleSystems_InspectRpm".Translate(r.Rpm.ToString("N0").Named("RPM")).Resolve();
        }
        if (spinning) line += " " + "PhobosVehicleSystems_InspectWheelsSpinning".Translate().Resolve();
        if (mode == DisplayMode.Engineer && train.Turbine != null)
        {
            // A turbine's work is its demand against maximum continuous and the rating it runs at; the drivetrain's kilowatts are a piston
            // engine's and read 0 here (owner's screenshot, 11 Nov 2026).
            // The engine's whole load since Framework 0.132.0: flying or driving, and what the ledger lists on top.
            line += " " + "PhobosVehicleSystems_InspectTurbineLoad".Translate(comp.Engine.Load.ToStringPercent().Named("LOAD"), train.RatingLabel.Named("RATING")).Resolve();
        }
        else if (mode == DisplayMode.Engineer)
        {
            line += " " + PowerLine(comp, train);
            if (train.Cap < 0.99) line += " " + "PhobosVehicleSystems_InspectCap".Translate(((float)train.Cap).ToStringPercent().Named("CAP")).Resolve();
        }
        return line;
    }

    /// <summary>Thin air (Framework 0.132.0), in every mode, only while the engine runs and has lost power worth a look: how much it has
    /// left. Engineer adds the height and the air's pressure.</summary>
    public static string? ThinAirLine(CompPhobosVehicleSystems comp, DisplayMode mode)
    {
        if (ThinAirPower(comp) is not float left) return null;
        string line = "PhobosVehicleSystems_InspectThinAir".Translate(left.ToStringPercent().Named("POWER")).Resolve();
        if (mode != DisplayMode.Engineer) return line;
        return line + " " + "PhobosVehicleSystems_InspectThinAirFigures".Translate(comp.Elevation.ToString("N0").Named("METRES"),
            ((float)Phobos.Framework.Rules.AirRule.PressureRatio(comp.Elevation)).ToStringPercent().Named("PRESSURE")).Resolve();
    }

    /// <summary>The share of its power a running engine has left in thin air, or null where that is not worth a look (the engine stopped,
    /// a vehicle not followed closely, or nearly all of its power left): the one test the inspect line and the Systems tab's rows share.</summary>
    public static float? ThinAirPower(CompPhobosVehicleSystems comp)
    {
        if (!comp.EngineRunning || comp.Tier != Phobos.Framework.Rules.DetailTier.Full) return null;
        // A turbine's share is the air's pressure; a piston engine's is what its breathing leaves it.
        float left = comp.Powertrain is { Full: true, BreathesAir: true } ? comp.AirPowerFactor : 1f;
        return left >= CompPhobosVehicleSystems.ThinAirNoticed ? null : left;
    }

    static readonly List<(FuelUse use, double perDay)> fuelParts = new();

    /// <summary>What the vehicle burns now and why (Framework 0.130.0, steps S2 and S6), from the one fuel service: Operator the amount a
    /// day, Engineer the amount for each use too. Plain shows nothing; the fuel gauge is there for it.</summary>
    static string? FuelLine(CompPhobosVehicleSystems comp, DisplayMode mode)
    {
        if (mode == DisplayMode.Plain || comp.Tier != Phobos.Framework.Rules.DetailTier.Full) return null;
        CompFueledTravel? fuel = comp.Vehicle.CompFueledTravel;
        if (fuel == null || fuel.Props.fuelType == null) return null;
        double total = VehicleFuel.PerDay(comp, fuelParts);
        if (total <= VehicleFuel.MinShownPerDay) return null;
        NamedArgument amount = ((float)total).ToString("0.#").Named("AMOUNT");
        NamedArgument fuelName = fuel.Props.fuelType.label.Named("FUEL");
        if (mode != DisplayMode.Engineer || fuelParts.Count < 2) return "PhobosVehicleFuel_Burning".Translate(amount, fuelName).Resolve();
        string parts = string.Join(", ", fuelParts.Select(p => "PhobosVehicleFuel_Part".Translate(UseLabel(p.use).Named("USE"),
            ((float)p.perDay).ToString("0.#").Named("AMOUNT")).Resolve()));
        Seen.Note("vehicles.fuel-rates", comp.Vehicle, parts);
        return "PhobosVehicleFuel_BurningFor".Translate(amount, fuelName, parts.Named("PARTS")).Resolve();
    }

    static string UseLabel(FuelUse use) => use switch
    {
        FuelUse.Work => "PhobosVehicleFuel_UseWork".Translate().Resolve(),
        FuelUse.Heater => "PhobosVehicleFuel_UseHeater".Translate().Resolve(),
        FuelUse.Leak => "PhobosVehicleFuel_UseLeak".Translate().Resolve(),
        FuelUse.Flight => "PhobosVehicleFuel_UseFlight".Translate().Resolve(),
        FuelUse.Electrics => "PhobosVehicleFuel_UseElectrics".Translate().Resolve(),
        _ => "PhobosVehicleFuel_UseEngine".Translate().Resolve(),
    };

    /// <summary>The Engineer's power line (Framework 0.130.0, step S1), from the engine's one picture: its whole load, the shaft power driving
    /// and the loads take, the fuel power for it and the heat into the coolant. The inspect pane and the Systems tab both show this.</summary>
    public static string PowerLine(CompPhobosVehicleSystems comp, Powertrain train)
    {
        double fuelKw = train.FuelKwNow(comp.Engine);
        return "PhobosVehicleSystems_InspectPower".Translate(comp.Engine.Load.ToStringPercent().Named("LOAD"),
            train.ShaftKwNow(comp.Engine).ToString("0").Named("ENGINE"), fuelKw.ToString("0").Named("FUEL"),
            (fuelKw * train.Spec.CoolantHeatShare).ToString("0").Named("HEAT")).Resolve();
    }

    public static string Format(QuantitySpec quantity, double value) => MachineWords.Reading(quantity, value);
}

/// <summary>What a tab's gauge shows for a quantity: its label, how full the bar is and the figure; for a quantity with a
/// remainingLabel, what is left rather than what is used.</summary>
public readonly struct GaugeReading
{
    public readonly string Label;
    public readonly float Fill;
    public readonly string Figure;

    GaugeReading(string label, float fill, string figure)
    {
        Label = label;
        Fill = fill;
        Figure = figure;
    }

    public static GaugeReading For(SystemState state, int q) => For(state, q, state.values[q]);

    /// <summary>The same for a figure other than the system's own, read on its scale: one engine's, where each keeps its own (Framework 0.373.0).</summary>
    public static GaugeReading For(SystemState state, int q, double value)
    {
        QuantitySpec quantity = state.Def.quantities[q];
        double min = state.min[q], max = state.max[q];
        double share = (value - min) / System.Math.Max(1e-6, max - min);
        if (!quantity.remainingLabel.NullOrEmpty())
        {
            return new GaugeReading(quantity.remainingLabel!.CapitalizeFirst(), (float)(1 - share), InspectText.Format(quantity, max - (value - min)));
        }
        return new GaugeReading((quantity.detailLabel.NullOrEmpty() ? quantity.label : quantity.detailLabel!).CapitalizeFirst(), (float)share, InspectText.Format(quantity, value));
    }
}
