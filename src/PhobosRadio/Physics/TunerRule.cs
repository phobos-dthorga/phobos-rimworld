using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// An antenna's match to its cable, and what the tuner makes of it (Radio 0.97.0; docs/development/radio-hf-upgrades.md, the owner's card
/// of 30 Nov 2026, "the tuner and an SWR meter"). A multi-band antenna is not resonant everywhere: its standing-wave ratio (SWR) on a band
/// says how much of the power comes back. The cable's loss then rises (the mismatched-line loss in the ARRL Antenna Book, **unverified**
/// here); a tuner at the set hides the mismatch from the transmitter up to its range (3:1 is common for built-in tuners, **unverified**),
/// and beyond it the reflected power is lost as well. A tuner at the antenna matches it there, so the cable sees no mismatch and only the
/// tuner's own small loss is paid. Game-free; every figure is the caller's.
/// </summary>
public static class TunerRule
{
    /// <summary>The share of the voltage reflected, |Γ|, for an SWR (1 or more): 0 when matched.</summary>
    public static double Reflection(double swr)
    {
        double s = Math.Max(1, swr);
        return (s - 1) / (s + 1);
    }

    /// <summary>The share of the power reflected, |Γ|².</summary>
    public static double ReflectedShare(double swr)
    {
        double g = Reflection(swr);
        return g * g;
    }

    /// <summary>
    /// The cable's whole loss, in dB, with a mismatch at its far end: 10·log10((a² − |Γ|²) / (a·(1 − |Γ|²))), where a is its matched loss as
    /// a power ratio. Equal to the matched loss when matched; never less.
    /// </summary>
    public static double MismatchedLineLossDb(double matchedLossDb, double swr)
    {
        double ml = Math.Max(0, matchedLossDb);
        double g2 = ReflectedShare(swr);
        if (g2 <= 0) return ml;
        double a = Math.Pow(10, ml / 10);
        return Math.Max(ml, 10 * Math.Log10((a * a - g2) / (a * (1 - g2))));
    }

    /// <summary>What a mismatch costs on top when nothing tunes it out, in dB: the reflected power, −10·log10(1 − |Γ|²).</summary>
    public static double MismatchLossDb(double swr) => -10 * Math.Log10(1 - Math.Min(0.999999, ReflectedShare(swr)));

    /// <summary>
    /// The feed's whole loss on a band, in dB: with a tuner at the antenna (<paramref name="atAntenna"/>), the matched loss and the tuner's
    /// own; else the mismatched line, plus the mismatch itself when the SWR is beyond the set's tuner (<paramref name="tunerMaxSwr"/>, 0 or
    /// below 1 for a set with none).
    /// </summary>
    public static double FeedLossDb(double matchedLossDb, double swr, double tunerMaxSwr, bool atAntenna, double antennaTunerLossDb)
    {
        double ml = Math.Max(0, matchedLossDb);
        if (atAntenna) return ml + Math.Max(0, antennaTunerLossDb);
        if (swr <= 1) return ml;
        double line = MismatchedLineLossDb(ml, swr);
        return swr <= tunerMaxSwr ? line : line + MismatchLossDb(swr);
    }
}
