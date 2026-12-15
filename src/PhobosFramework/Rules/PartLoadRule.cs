using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a machine burns, or does, at part load (Framework 0.722.1): a floor while it runs with nothing asked of it, and the rest in
/// proportion to its load, the straight line engineers call a Willans line. One rule for every burner of ours: the generator hall
/// (<see cref="FuelEnergyRule.BurnShare"/>), a vehicle's generator set (<see cref="GeneratorRule"/>), and a vehicle's turbines and engines
/// (PhobosFramework.Vehicles' <c>TurbineModel</c> and <c>DrivetrainModel</c>). Game-free.
/// <para>A diesel set idling burns about a quarter to a third of its full-load fuel, a gas turbine more (general knowledge of both); the floor
/// each machine uses is its own, authored figure. The straight line is a labelled simplification: real fuel maps bow a little.</para>
/// </summary>
public static class PartLoadRule
{
    /// <summary>
    /// The share of its full-load figure at a load: <paramref name="idleShare"/> with nothing asked of it, all of it at a load of 1, straight
    /// between. Above full load it goes on rising, as far as <paramref name="maxLoad"/> (an aircraft's take-off rating); below 1 it never
    /// rises above full. A load that is not a number counts as none, and the idle share is kept between 0 and 1.
    /// </summary>
    public static double Share(double idleShare, double load, double maxLoad = 1)
    {
        double idle = Clamp(idleShare, 0, 1);
        return idle + (1 - idle) * Clamp(load, 0, Math.Max(1, maxLoad));
    }

    /// <summary>
    /// A figure at a load, written by its two ends (a generator set's fuel a day at idle and at full): <paramref name="atIdle"/> with nothing
    /// asked of it, <paramref name="atFull"/> at a load of 1, straight between; the load is kept between 0 and 1.
    /// </summary>
    public static double Between(double atIdle, double atFull, double load) => atIdle + (atFull - atIdle) * Clamp(load, 0, 1);

    static double Clamp(double value, double low, double high) => double.IsNaN(value) ? low : value < low ? low : value > high ? high : value;
}
