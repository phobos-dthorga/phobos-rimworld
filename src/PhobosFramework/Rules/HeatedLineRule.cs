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
}

/// <summary>
/// How a heated line keeps warm and when it sets (Framework 0.758.0; docs/development/tank-farm.md, TF8). Each cell warms and cools by itself, by Newton's law
/// of cooling [C] (<see cref="HeatedStoreRule"/>'s sums with a cell's figures), so a length laid new and cold must warm before the line runs, and a line runs only
/// while every cell of it is warm enough: one cold length stops the whole. The cable draws its power through the machines the line joins, shared evenly among
/// those with power of their own, as a real trace is fed from a panel at one end. Game-free.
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
    public static double HoursToSet(HeatedLineSpec spec, double coldestKelvin, double airKelvin) =>
        HeatedStoreRule.HoursToCool(coldestKelvin, PlantSpec.Kelvin(spec.flowsCelsius), airKelvin, spec.kjPerKelvin * 1000, spec.lossWattsPerKelvin);

    /// <summary>The problems with a heated line's figures, or none.</summary>
    public static string? Problem(HeatedLineSpec spec)
    {
        if (spec.wattsPerCell <= 0) return "has a heating cable of no rating";
        if (spec.lossWattsPerKelvin <= 0) return "loses no heat through its lagging, so it would never set";
        if (spec.kjPerKelvin <= 0) return "holds no heat, so it would warm and set at once";
        if (spec.flowsCelsius >= spec.setCelsius) return "runs only above the heat its thermostat holds it at";
        return null;
    }
}
