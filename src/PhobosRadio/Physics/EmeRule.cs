using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// A bounce off an object in orbit (Radio 0.132.0; docs/development/radio-eme-sstv-propaganda.md, EM1), game-free. A passive reflector is not a
/// relay: it sends nothing of its own, so the loss is the radar's bistatic sum, both ranges and the object's radar size together:
/// <c>loss = 30·log10(4π) + 20·log10(R1) + 20·log10(R2) − 20·log10(λ) − 10·log10(σ)</c>, in dB, the received power being
/// <c>transmit + gain(tx) + gain(rx) − loss</c>. The same sum two hops make through a reflector whose equivalent gain is
/// <c>5·log10(4πσ/λ²)</c> each way (<see cref="EquivalentGainDbi"/>).
/// </summary>
public static class EmeRule
{
    /// <summary>The speed of light, m/s.</summary>
    public const double SpeedOfLight = 299_792_458.0;

    /// <summary>The wavelength at a frequency, in metres.</summary>
    public static double WavelengthMetres(double mhz) => SpeedOfLight / (mhz * 1e6);

    /// <summary>The loss between two ends through a passive reflector of <paramref name="squareMetres"/> at slant ranges <paramref name="r1"/> and <paramref name="r2"/>, dB.</summary>
    public static double LossDb(double mhz, double squareMetres, double r1, double r2)
    {
        if (mhz <= 0 || squareMetres <= 0 || r1 <= 0 || r2 <= 0) return double.PositiveInfinity;
        double lambda = WavelengthMetres(mhz);
        return 30.0 * Math.Log10(4.0 * Math.PI) + 20.0 * Math.Log10(r1) + 20.0 * Math.Log10(r2) - 20.0 * Math.Log10(lambda) - 10.0 * Math.Log10(squareMetres);
    }

    /// <summary>
    /// The gain a reflector of this radar size acts with, each way, dBi (for the link sheet's words): a radar size is the square of that
    /// gain times λ²/4π (σ = G²λ²/4π), so the gain is half the decibels of 4πσ/λ².
    /// </summary>
    public static double EquivalentGainDbi(double mhz, double squareMetres)
    {
        double lambda = WavelengthMetres(mhz);
        return 5.0 * Math.Log10(4.0 * Math.PI * squareMetres / (lambda * lambda));
    }
}
