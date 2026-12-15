using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// How deep a signal is heard below the sea (Radio 0.496.0; docs/development/submarine-signals.md, VL5), for VLF and ELF alike. Game-free.
/// <para><b>The rule</b> [I: the agent's simplification of the textbook picture]: below the surface the sea weakens the signal and the sky's noise by the
/// same decibels, so their ratio does not change while that noise is still above the receiver's own. Depth costs nothing down to the
/// <b>crossover</b>, where the sky's noise has sunk to the receiver's own floor; past it each metre costs its full loss. So</para>
/// <code>crossover = sky's excess over the receiver (dB) / loss a metre;  reach = crossover + margin at the surface (dB) / loss a metre</code>
/// <para>A signal with nothing to spare at the surface is heard nowhere below it, though: there is nothing to sink.</para>
/// <para>The receiving aerial's own pick-up also falls with depth, for signal and noise alike, so it cancels in the ratio and is left out.</para>
/// </summary>
public static class SignalDepthRule
{
    /// <summary>The depth, in metres, at which the sky's noise has sunk to the receiver's own.</summary>
    public static double CrossoverMetres(double skyExcessDb, double lossDbPerMetre) =>
        lossDbPerMetre <= 0 ? double.PositiveInfinity : Math.Max(0.0, skyExcessDb) / lossDbPerMetre;

    /// <summary>
    /// The deepest a receiving aerial may be and still hear, in metres; nought where the signal is not heard at the surface (a margin below nought),
    /// as no depth makes a signal better.
    /// </summary>
    public static double ReachMetres(double surfaceMarginDb, double skyExcessDb, double lossDbPerMetre)
    {
        if (surfaceMarginDb < 0) return 0.0;
        if (lossDbPerMetre <= 0) return double.PositiveInfinity;
        return CrossoverMetres(skyExcessDb, lossDbPerMetre) + surfaceMarginDb / lossDbPerMetre;
    }

    /// <summary>Whether an aerial at <paramref name="depthMetres"/> hears a signal with so much to spare at the surface.</summary>
    public static bool Hears(double depthMetres, double surfaceMarginDb, double skyExcessDb, double lossDbPerMetre) =>
        surfaceMarginDb >= 0 && depthMetres <= ReachMetres(surfaceMarginDb, skyExcessDb, lossDbPerMetre) + 1e-9;

    /// <summary>What is left at a depth, in dB: the surface margin down to the crossover, less each metre's loss past it.</summary>
    public static double MarginAtDb(double depthMetres, double surfaceMarginDb, double skyExcessDb, double lossDbPerMetre)
    {
        double past = Math.Max(0.0, depthMetres - CrossoverMetres(skyExcessDb, lossDbPerMetre));
        return surfaceMarginDb - past * Math.Max(0.0, lossDbPerMetre);
    }
}
