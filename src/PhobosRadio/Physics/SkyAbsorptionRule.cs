using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// A large nuclear burst's darkened sky, as added loss on HF (Radio 0.276.0; docs/development/nuclear-pulse-and-radio.md, PU8). The ionised low
/// layer soaks up a signal by the inverse square of its frequency (Glasstone and Dolan 1977, §10.78), so 3.5 MHz takes about eight times what
/// 10 MHz does and the low bands come back last (§10.102). Over the burst the loss is its peak; it falls as one less the square of the share of
/// the way to the edge, and fades by an e-fold every <c>fadeHours</c> [authored shapes, after the sources' ranges].
/// </summary>
public static class SkyAbsorptionRule
{
    /// <summary>The frequency the peak is written for, in MHz.</summary>
    public const double ReferenceMHz = 10.0;

    /// <summary>How much more than at <see cref="ReferenceMHz"/> a signal of <paramref name="mhz"/> takes: (10/f)².</summary>
    public static double FrequencyFactor(double mhz) => mhz <= 0 ? 0 : ReferenceMHz * ReferenceMHz / (mhz * mhz);

    /// <summary>The added loss, in dB, <paramref name="hours"/> after the burst, at <paramref name="km"/> from it, on <paramref name="mhz"/>.</summary>
    public static double Db(double peakDbAtReference, double mhz, double km, double radiusKm, double hours, double fadeHours)
    {
        if (hours < 0 || km >= radiusKm || radiusKm <= 0 || fadeHours <= 0) return 0;
        double share = Math.Max(0, km) / radiusKm;
        return peakDbAtReference * FrequencyFactor(mhz) * (1 - share * share) * Math.Exp(-hours / fadeHours);
    }

    /// <summary>The hours until a loss of <paramref name="nowDb"/> fades under <paramref name="underDb"/>; 0 if it already has.</summary>
    public static double HoursUntilUnder(double nowDb, double underDb, double fadeHours) =>
        nowDb <= underDb || underDb <= 0 ? 0 : fadeHours * Math.Log(nowDb / underDb);
}
