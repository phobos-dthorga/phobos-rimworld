using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// The receiver's noise floor: thermal noise in the mode's bandwidth, plus the receiver's own noise
/// figure, plus whatever the colony is radiating nearby. Narrower modes hear deeper.
/// </summary>
public static class NoiseFloor
{
    /// <summary>kT at 290 K: −173.98 dBm per Hz, quoted as −174 (radio-reference-checks.md).</summary>
    public const double ThermalDbmPerHz = -174.0;

    /// <summary>Thermal noise in a bandwidth, after the receiver's noise figure, in dBm.</summary>
    public static double ThermalDbm(double bandwidthHz, double noiseFigureDb)
    {
        if (bandwidthHz <= 0) throw new ArgumentOutOfRangeException(nameof(bandwidthHz), "Bandwidth must be positive.");
        return ThermalDbmPerHz + 10.0 * Math.Log10(bandwidthHz) + noiseFigureDb;
    }

    /// <summary>
    /// The bandwidth local noise levels are quoted in: a source's <c>noiseDbmAt1m</c> is its noise in 12.5 kHz, one voice channel
    /// (Radio 0.45.0; docs/development/electronic-warfare.md, EW2).
    /// </summary>
    public const double ReferenceBandwidthHz = 12500.0;

    /// <summary>
    /// What a receiver of this bandwidth hears of noise quoted in the reference bandwidth, in dB to add: 10 log10(B / 12.5 kHz). Morse's
    /// 500 Hz hears 14 dB less of it than voice, a 50 kHz picture 6 dB more. <b>An approximation</b>: it takes local noise as spread evenly
    /// across the band, as electrical noise and barrage jamming are; a narrow whistle would not scale so.
    /// </summary>
    public static double BandwidthScaleDb(double bandwidthHz)
    {
        if (bandwidthHz <= 0) throw new ArgumentOutOfRangeException(nameof(bandwidthHz), "Bandwidth must be positive.");
        return 10.0 * Math.Log10(bandwidthHz / ReferenceBandwidthHz);
    }

    /// <summary>
    /// The floor the receiver actually hears: thermal noise power-summed with local noise. Local noise is quoted in the reference
    /// bandwidth and scaled to the receiver's own (since Radio 0.45.0, EW2; before, it was taken as it was, whatever the mode). Local noise
    /// of −∞ (nothing nearby) leaves the thermal floor unchanged.
    /// </summary>
    public static double TotalDbm(double bandwidthHz, double noiseFigureDb, double localNoiseDbm)
    {
        var thermal = ThermalDbm(bandwidthHz, noiseFigureDb);
        return double.IsNegativeInfinity(localNoiseDbm) ? thermal : Decibels.PowerSumDbm(thermal, localNoiseDbm + BandwidthScaleDb(bandwidthHz));
    }

    /// <summary>
    /// The colony's man-made noise after a noise blanker (Radio 0.86.0; docs/development/radio-hf-upgrades.md): <paramref name="cutDb"/>
    /// less of it, as the receiver gates out its clicks. Nothing nearby (−∞) stays nothing, and no blanker (0 dB or less) cuts nothing.
    /// </summary>
    public static double BlankedDbm(double localNoiseDbm, double cutDb) =>
        double.IsNegativeInfinity(localNoiseDbm) || cutDb <= 0 ? localNoiseDbm : localNoiseDbm - cutDb;

    /// <summary>
    /// A floor with jamming added: the jamming reaching the receiver's input (after its antenna's gain and its cable's loss),
    /// power-summed with the floor it hears anyway. Jamming of −∞ (none) leaves the floor as it was.
    /// </summary>
    public static double WithJammingDbm(double floorDbm, double jammingAtInputDbm) =>
        double.IsNegativeInfinity(jammingAtInputDbm) ? floorDbm : Decibels.PowerSumDbm(floorDbm, jammingAtInputDbm);

    /// <summary>
    /// What an antenna and its cable do to noise arriving from all round, in dB to add at the receiver's input (Radio 0.158.0): the cable
    /// takes from noise what it takes from a signal, so where noise from outside is what limits a receiver, a long cable costs it little.
    /// An antenna's gain is taken only where it is a loss (a stub, a trap vertical, a short wire): gain in one direction is paid for in the
    /// others, so over noise from every side it comes to nothing. Until 0.158.0 noise was taken at the receiver as it was at the antenna.
    /// </summary>
    public static double ToInputDb(double antennaGainDbi, double receiveLossDb) => Math.Min(antennaGainDbi, 0.0) - receiveLossDb;

    /// <summary>
    /// What one source adds at a place, in milliwatts, from its milliwatts at one metre: by the inverse-square law (distances under one metre
    /// count as one), faded to nothing toward the radius it is counted to (<see cref="FadeWeight"/>). The sum over a colony's sources is taken
    /// for every cell the coverage picture paints, so this is written without a logarithm, and without a root inside the fade (Radio 0.158.0).
    /// </summary>
    public static double ReachingMilliwatts(double milliwattsAtOneMetre, double distanceCellsSquared, double metresPerCell, double radiusCells,
                                            double fadeStartFraction)
    {
        if (distanceCellsSquared >= radiusCells * radiusCells) return 0.0;
        double milliwatts = milliwattsAtOneMetre / Math.Max(distanceCellsSquared * metresPerCell * metresPerCell, 1.0);
        double start = radiusCells * fadeStartFraction;
        return distanceCellsSquared <= start * start ? milliwatts : milliwatts * FadeWeight(Math.Sqrt(distanceCellsSquared), radiusCells, fadeStartFraction);
    }

    /// <summary>
    /// The share of a source's noise kept at a distance: all of it inside the fade, then a smooth fall to none at the source's radius, so its
    /// edge is a soft glow rather than a hard ring (the owner's choice, 23 Nov 2026). It is smoothstep(1 − (d − start) / (radius − start)),
    /// beginning at <paramref name="fadeStartFraction"/> of the radius. <b>An authored simplification</b>, not physics: real noise has no
    /// radius. It keeps the radius that makes the sum cheap, with no visible edge. A fraction of 1 or more gives a hard edge.
    /// </summary>
    public static double FadeWeight(double distanceCells, double radiusCells, double fadeStartFraction)
    {
        if (radiusCells <= 0 || distanceCells >= radiusCells) return 0.0;
        var start = radiusCells * Math.Clamp(fadeStartFraction, 0.0, 1.0);
        if (distanceCells <= start) return 1.0;
        var t = (distanceCells - start) / (radiusCells - start);
        return 1.0 - t * t * (3.0 - 2.0 * t);
    }
}
