using System;

namespace Phobos.Radio.Physics;

/// <summary>What a path by the sky carries between two plain stations.</summary>
public enum HfCarry
{
    /// <summary>Nothing: the sky does not bend it back, or too little of it is left to hear.</summary>
    None,
    /// <summary>Morse, but no speech.</summary>
    Morse,
    /// <summary>Speech, and so Morse.</summary>
    Speech,
}

/// <summary>
/// Whether a path the sky bends back is worth calling open (Radio 0.147.0; docs/development/radio-visuals.md, "The forecast counts how strong it
/// is"). VOACAP's share of days asks only whether the band is below the highest frequency the sky returns; by day the low bands always are, and
/// the same sky swallows them: 160 m to a town 12,000 km away arrives some 190 dB under the noise. So the forecast weighs the signal too, for two
/// plain stations: 100 W and a flat dipole 10 m up at each end, against the sky's noise alone. A contact is still decided by the real
/// stations' link budget, never by this. Game-free; compiled into the unit tests.
/// </summary>
public static class HfCarryRule
{
    /// <summary>The two plain stations (agent default: the HF station's own 100 W, and its first dipole on its pole).</summary>
    public const double Watts = 100, DipoleDbi = 2.15, HeightMetres = 10;

    /// <summary>The path's loss between isotropic antennas less what a plain station's antenna adds toward the sky at each end.</summary>
    public static double WithDipoles(double isotropicLossDb, double km, double mhz) =>
        isotropicLossDb - 2 * Skywave.ElevationDb(true, HeightMetres, mhz, Skywave.TakeoffDegrees(km));

    /// <summary>What gets through, <paramref name="lossDb"/> taking in the antennas' height (<see cref="WithDipoles"/>): a mode does when it is at
    /// least its spare over what it needs, above the noise in its own bandwidth.</summary>
    public static HfCarry Of(double lossDb, double speechNoiseDbm, double speechNeedsDb, double morseNoiseDbm, double morseNeedsDb, double speechSpareDb,
        double morseSpareDb)
    {
        double arriving = 10 * Math.Log10(Watts * 1000) + 2 * DipoleDbi - lossDb;
        if (arriving - speechNoiseDbm >= speechNeedsDb + speechSpareDb) return HfCarry.Speech;
        return arriving - morseNoiseDbm >= morseNeedsDb + morseSpareDb ? HfCarry.Morse : HfCarry.None;
    }
}
