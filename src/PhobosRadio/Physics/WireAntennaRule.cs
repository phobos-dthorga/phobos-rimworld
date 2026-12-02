using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// What height and the ground do for a wire antenna on the low bands (Radio 0.167.0; docs/development/radio-upgrades-review.md, the low bands). Game-free.
/// </summary>
public static class WireAntennaRule
{
    /// <summary>What an upright wire's ground and tuner coil lose its power to, in ohms, with the radials it comes with [authored; a modest radial field].</summary>
    public const double LossOhms = 10.0;
    /// <summary>The most an upright wire's radiation resistance counts for, in ohms: a quarter wave's.</summary>
    public const double QuarterWaveOhms = 36.0;

    /// <summary>The radiation resistance of a short upright wire with a long wire across its top, so its current is even all the way up: 160 pi squared
    /// times the height in wavelengths squared, the textbook figure, never past a quarter wave's.</summary>
    public static double RadiationOhms(double heightMetres, double mhz)
    {
        double waves = heightMetres * mhz / 299.792458;
        return Math.Min(QuarterWaveOhms, 160.0 * Math.PI * Math.PI * waves * waves);
    }

    /// <summary>What an upright wire this tall gains over the same one at its own height, in dB: more of its power leaves as signal and less warms the ground.</summary>
    public static double UprightGainDb(double heightMetres, double ownHeightMetres, double mhz) =>
        10.0 * Math.Log10(Efficiency(heightMetres, mhz) / Efficiency(ownHeightMetres, mhz));

    static double Efficiency(double heightMetres, double mhz)
    {
        double radiated = RadiationOhms(Math.Max(0.1, heightMetres), mhz);
        return radiated / (radiated + LossOhms);
    }

    /// <summary>
    /// What wires laid on the ground under a low dipole add straight up, in dB, by the ground there: about 0.2 over very good soil and nearly 2 over very poor, a
    /// full screen's figures (L. B. Cebik, W4RNL, modelled at 3.9 MHz, seen in a search summary). Generous for wires alone: his text says a few are not enough. The
    /// grounds between are ours, and so is its use on 160 m.
    /// </summary>
    public static double ReflectorDb(HfGround ground) => ground switch
    {
        HfGround.Sea or HfGround.Fresh => 0.2,
        HfGround.Wet => 0.4,
        HfGround.Medium => 1.0,
        _ => 1.9,
    };

    /// <summary>How much of it is had toward this height above the horizon: all of it overhead, none at the horizon [authored shape].</summary>
    public static double TowardDb(double overheadDb, double elevationDegrees)
    {
        double up = Math.Sin(Math.Clamp(elevationDegrees, 0.0, 90.0) * Math.PI / 180.0);
        return overheadDb * up * up;
    }
}
