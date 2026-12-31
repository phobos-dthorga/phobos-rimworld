using System;

namespace Phobos.Industry.Rules;

/// <summary>What a gas works made in some hours, in kilograms: what it used, the char and gas that came of it, and the gas it had no room for and burnt under its own retorts.</summary>
public readonly record struct GasRun(double Used, double Char, double Gas, double Burnt);

/// <summary>What the works beside a pit get of the power they want: from the pit's own station, what they ask of the lines, and what is left for the lines.</summary>
public readonly record struct PitCurrent(double Own, double FromLines, double ForLines);

/// <summary>
/// The gas works beside a pit, and who gets the pit's power first (D'thorga Industry 0.17.0; docs/development/world/open-cut.md, HM382 and HM383). Game-free, with tests.
/// </summary>
public static class PitGasRule
{
    /// <summary>Some hours of it.</summary>
    /// <param name="fed">The briquettes that lie there, in kilograms.</param>
    /// <param name="perDay">The most it takes in a day.</param>
    /// <param name="share">The part of the power it wants that it gets, 0 to 1.</param>
    /// <param name="charEach">Char from a kilogram; 0 when it makes gas alone.</param>
    /// <param name="gasEach">Gas from a kilogram.</param>
    public static GasRun Run(double fed, double perDay, double hours, double share, double charEach, double gasEach, double charRoom, double gasRoom)
    {
        double used = Math.Max(0.0, Math.Min(fed, perDay * hours / 24.0 * Math.Clamp(share, 0.0, 1.0)));
        gasRoom = Math.Max(0.0, gasRoom);
        // Char is what it is run for, so it goes on with nowhere for the gas to go; run for gas, it waits for room.
        if (charEach > 0.0) used = Math.Min(used, Math.Max(0.0, charRoom) / charEach);
        else if (gasEach > 0.0) used = Math.Min(used, gasRoom / gasEach);
        double gas = used * gasEach, kept = Math.Min(gas, gasRoom);
        return new GasRun(used, used * charEach, kept, gas - kept);
    }

    /// <summary>The pit's own station serves the pit first, and the lines get what is over; what it cannot give is asked of the lines.</summary>
    public static PitCurrent Current(double station, double wanted)
    {
        double own = Math.Min(Math.Max(0.0, station), Math.Max(0.0, wanted));
        return new PitCurrent(own, Math.Max(0.0, wanted) - own, Math.Max(0.0, station) - own);
    }
}
