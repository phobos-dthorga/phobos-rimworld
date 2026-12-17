using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// One cell of a heated pipe (Framework 0.758.0; docs/development/tank-farm.md, TF8; the owner's card asphalt-tank-piped of 17 Dec 2026): a lagged pipe with
/// an electric heating cable along it, as real asphalt lines are traced [C]. Every figure is authored [A], a gameplay figure for the owner to revise.
/// </summary>
public class HeatedLineSpec
{
    /// <summary>The cable's rating on each cell, watts: what it draws while it warms the line.</summary>
    public double wattsPerCell = 60;
    /// <summary>What its thermostat holds the line at, °C.</summary>
    public double setCelsius = 150;
    /// <summary>Below this, °C, what the line carries no longer runs: it has set solid, and nothing goes along it until it is warm again.</summary>
    public double flowsCelsius = 100;
    /// <summary>The heat lost through each cell's lagging, watts for each kelvin it is above the air round it.</summary>
    public double lossWattsPerKelvin = 0.35;
    /// <summary>The heat each cell holds, kilojoules a kelvin: its steel, its lagging and the asphalt standing in it.</summary>
    public double kjPerKelvin = 20;
    /// <summary>
    /// The share of a joined machine's spare heat, the heat it loses through its walls, that the line takes up where it joins, as a trace fed from the
    /// machine's own hot jacket (Framework 0.764.0; the owner's answer to card tf8-line-power). The room round the machine gets that much less.
    /// </summary>
    public double spareHeatShare = 0.3;
}

/// <summary>
/// How a heated line keeps warm and when it sets (Framework 0.758.0; docs/development/tank-farm.md, TF8). Each cell warms and cools by itself, by Newton's law
/// of cooling [C] (<see cref="HeatedStoreRule"/>'s sums with a cell's figures), so a length laid new and cold must warm before the line runs, and a line runs only
/// while every cell of it is warm enough: one cold length stops the whole. The cable draws its power through the machines the line joins, shared evenly among
/// those with power of their own, as a real trace is fed from a panel at one end. Since Framework 0.764.0 (the owner's answer to card tf8-line-power, "through the
/// machines it joins and then only consume electricity if that is not sufficient") the line first takes spare heat from those machines, spread evenly over its cells
/// as the hot asphalt in it carries it along [S], and its cables draw only what that leaves; a cell is never given more heat than its cable could give it. Game-free.
/// </summary>
public static class HeatedLineRule
{
    /// <summary>One cell's heat after these seconds, with its cable powered or not; <paramref name="meanWatts"/> is what its cable drew on average.</summary>
    public static double Step(HeatedLineSpec spec, double kelvin, double airKelvin, bool powered, double seconds, out double meanWatts) =>
        HeatedStoreRule.Step(kelvin, airKelvin, spec.kjPerKelvin * 1000, powered ? spec.wattsPerCell : 0, spec.lossWattsPerKelvin, PlantSpec.Kelvin(spec.setCelsius),
            seconds, out meanWatts);

    /// <summary>What one cell's cable asks of the grid now: all its rating while below its setting, then what holding it takes.</summary>
    public static double Wants(HeatedLineSpec spec, double kelvin, double airKelvin) =>
        HeatedStoreRule.Wants(kelvin, airKelvin, spec.wattsPerCell, spec.lossWattsPerKelvin, PlantSpec.Kelvin(spec.setCelsius));

    /// <summary>One cell's cable rating at the player's heater step, watts (the setting Heaters in heated tanks and pipes; card tf8-heater-setting).</summary>
    public static double CableWatts(HeatedLineSpec spec, double times) => HeatedStoreRule.HeaterWatts(spec.wattsPerCell / 1000, times);

    /// <summary>The spare heat a line takes up from a joined machine losing these watts through its walls.</summary>
    public static double Spare(HeatedLineSpec spec, double lostWatts) => Math.Max(0, lostWatts) * Math.Clamp(spec.spareHeatShare, 0, 1);

    /// <summary>The heat a cell can be given now, watts: its cable's while the line has power, else its share of the spare heat, no more than its cable's.</summary>
    public static double Heat(double cableWatts, bool powered, double spareWatts) => powered ? Math.Max(0, cableWatts) : Math.Clamp(spareWatts, 0, Math.Max(0, cableWatts));

    /// <summary>One cell's heat after these seconds, given at most <paramref name="heatWatts"/>; <paramref name="meanWatts"/> is what it took on average.</summary>
    public static double Step(HeatedLineSpec spec, double kelvin, double airKelvin, double heatWatts, double seconds, out double meanWatts) =>
        HeatedStoreRule.Step(kelvin, airKelvin, spec.kjPerKelvin * 1000, Math.Max(0, heatWatts), spec.lossWattsPerKelvin, PlantSpec.Kelvin(spec.setCelsius),
            seconds, out meanWatts);

    /// <summary>The heat one cell gave the air round it over one <see cref="Step(HeatedLineSpec, double, double, double, double, out double)"/>, joules (TF9, card tf9-room-heat).</summary>
    public static double Lost(HeatedLineSpec spec, double kelvinBefore, double kelvinAfter, double meanWatts, double seconds) =>
        HeatedStoreRule.Lost(kelvinBefore, kelvinAfter, spec.kjPerKelvin * 1000, meanWatts, seconds);

    /// <summary>What one cell takes now, given at most <paramref name="heatWatts"/>: all of it while below its setting, then what holding it takes.</summary>
    public static double Takes(HeatedLineSpec spec, double kelvin, double airKelvin, double heatWatts) =>
        HeatedStoreRule.Wants(kelvin, airKelvin, Math.Max(0, heatWatts), spec.lossWattsPerKelvin, PlantSpec.Kelvin(spec.setCelsius));

    /// <summary>Of what a cell takes, what its spare heat gives: spare heat is used first.</summary>
    public static double FromSpare(double takes, double spareWatts) => Math.Min(Math.Max(0, takes), Math.Max(0, spareWatts));

    /// <summary>Of what a cell takes, what its cable draws from the grid: only what its spare heat does not give.</summary>
    public static double FromGrid(double takes, double spareWatts) => Math.Max(0, takes - FromSpare(takes, spareWatts));

    /// <summary>Whether a line runs: every one of its cells is at or above the heat its goods run at. A line of no cells runs, as a port joined straight does.</summary>
    public static bool Runs(HeatedLineSpec spec, IEnumerable<double> kelvins) => Coldest(kelvins) >= PlantSpec.Kelvin(spec.flowsCelsius);

    /// <summary>The coldest of a line's cells, kelvin; infinity for none.</summary>
    public static double Coldest(IEnumerable<double> kelvins)
    {
        double coldest = double.PositiveInfinity;
        foreach (double kelvin in kelvins) coldest = Math.Min(coldest, kelvin);
        return coldest;
    }

    /// <summary>Each feeder's share of what a line's cable draws: evenly among the machines with power of their own on it; nothing where none is.</summary>
    public static double Share(double watts, int feeders) => feeders <= 0 ? 0 : Math.Max(0, watts) / feeders;

    /// <summary>Hours until a line's coldest cell is warm enough to run, with power; 0 if it runs, infinity where its cable could never warm it so far.</summary>
    public static double HoursToRun(HeatedLineSpec spec, double coldestKelvin, double airKelvin) =>
        HeatedStoreRule.HoursToWarm(coldestKelvin, PlantSpec.Kelvin(spec.flowsCelsius), airKelvin, spec.kjPerKelvin * 1000, spec.wattsPerCell, spec.lossWattsPerKelvin);

    /// <summary>Hours until a line without power sets solid, as its coldest cell cools; 0 if it has, infinity where the air is warm enough to keep it running.</summary>
    public static double HoursToSet(HeatedLineSpec spec, double coldestKelvin, double airKelvin) => HoursToSet(spec, coldestKelvin, airKelvin, 0);

    /// <summary>
    /// Hours until a line sets solid given only this much heat a cell, watts; 0 if it has, infinity where that heat and the air keep it running. With a steady
    /// heat a cell cools towards the air and that heat over its loss, so that is where it ends.
    /// </summary>
    public static double HoursToSet(HeatedLineSpec spec, double coldestKelvin, double airKelvin, double heatWatts) =>
        HeatedStoreRule.HoursToCool(coldestKelvin, PlantSpec.Kelvin(spec.flowsCelsius), airKelvin + Math.Max(0, heatWatts) / Math.Max(1e-9, spec.lossWattsPerKelvin),
            spec.kjPerKelvin * 1000, spec.lossWattsPerKelvin);

    /// <summary>Hours until a line's coldest cell is warm enough to run, given this much heat a cell; 0 if it runs, infinity where that could never warm it so far.</summary>
    public static double HoursToRun(HeatedLineSpec spec, double coldestKelvin, double airKelvin, double heatWatts) =>
        HeatedStoreRule.HoursToWarm(coldestKelvin, PlantSpec.Kelvin(spec.flowsCelsius), airKelvin, spec.kjPerKelvin * 1000, Math.Max(0, heatWatts), spec.lossWattsPerKelvin);

    /// <summary>The problems with a heated line's figures, or none.</summary>
    public static string? Problem(HeatedLineSpec spec)
    {
        if (spec.wattsPerCell <= 0) return "has a heating cable of no rating";
        if (spec.lossWattsPerKelvin <= 0) return "loses no heat through its lagging, so it would never set";
        if (spec.kjPerKelvin <= 0) return "holds no heat, so it would warm and set at once";
        if (spec.flowsCelsius >= spec.setCelsius) return "runs only above the heat its thermostat holds it at";
        if (spec.spareHeatShare < 0 || spec.spareHeatShare > 1) return "takes a share of a machine's spare heat outside 0 to 1";
        return null;
    }
}
