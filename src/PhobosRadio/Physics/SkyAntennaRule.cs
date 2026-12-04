using System;

namespace Phobos.Radio.Physics;

/// <summary>How an antenna's gain goes with the height of what it is heard by.</summary>
public enum SkyShape
{
    /// <summary>Upright, on VHF and up: the more it gains along the ground, the less it hears overhead.</summary>
    Upright,
    /// <summary>Alike at any height: it is pointed or tilted at the other end.</summary>
    Even,
    /// <summary>Over the whole sky alike, but for a fall towards the horizon: a sky antenna.</summary>
    Domed,
    /// <summary>A flat plate that looks straight up and is not turned (Radio 0.183.0): its gain falls evenly from overhead to the horizon.</summary>
    Flat,
    /// <summary>A flat wire on HF, its ground's reflection in it.</summary>
    HfFlat,
    /// <summary>An upright on HF.</summary>
    HfUpright,
}

/// <summary>
/// One antenna's gain by how high the other end stands (Radio 0.155.0; docs/development/radio-orbit-gear.md, SG1). Game-free.
/// <paramref name="EdgeLossDb"/> is a domed or flat antenna's fall at the horizon; <paramref name="BeamWidthDegrees"/> an HF beam's half-power width, 0 for none.
/// </summary>
public readonly record struct SkyPattern(SkyShape Shape, double GainDbi, double EdgeLossDb = 0, double HeightMetres = 0, double MHz = 0, double BeamWidthDegrees = 0,
    double FrontToBackDb = 0, double OverheadDb = 0)
{
    /// <summary>The gain towards something this many degrees above the horizon, in dBi.</summary>
    public double GainAt(double elevationDegrees) => Shape switch
    {
        SkyShape.Upright => SkyAntennaRule.UprightGainDbi(GainDbi, elevationDegrees),
        SkyShape.Domed => SkyAntennaRule.DomedGainDbi(GainDbi, EdgeLossDb, elevationDegrees),
        SkyShape.Flat => SkyAntennaRule.FlatGainDbi(GainDbi, EdgeLossDb, elevationDegrees),
        SkyShape.HfFlat => (BeamWidthDegrees > 0 ? BeamRule.GainDbi(GainDbi, 0, elevationDegrees, BeamWidthDegrees, FrontToBackDb) : GainDbi)
            + Skywave.ElevationDb(true, HeightMetres, MHz, elevationDegrees) + WireAntennaRule.TowardDb(OverheadDb, elevationDegrees),
        SkyShape.HfUpright => GainDbi + Skywave.ElevationDb(false, HeightMetres, MHz, elevationDegrees),
        _ => GainDbi,
    };
}

/// <summary>
/// How antennas hear something above them (Radio 0.155.0, SG1; the owner, 3 Dec 2026: "I only want the more realistic option"). Game-free.
/// <para>
/// An upright antenna's shape is Recommendation ITU-R F.1336-5's (January 2019, recommends 2.2): the average side-lobe pattern of antennas alike all
/// round, with its k of 0.7 for ordinary ones. It is stated for 400 MHz to 70 GHz; using it on 2 m is ours.
/// </para>
/// </summary>
public static class SkyAntennaRule
{
    /// <summary>The recommendation's side-lobe factor for an ordinary antenna.</summary>
    public const double K = 0.7;
    /// <summary>What a straight antenna loses to a round wave, or the reverse, in dB: half of it.</summary>
    public const double PolarisationLossDb = 3.0;
    /// <summary>The warm ground a receiver's noise figure is stated against, in kelvin.</summary>
    public const double GroundKelvin = 290.0;

    /// <summary>The half-power width of an upright antenna's pattern in height, in degrees: 107.6 x 10^(-gain / 10).</summary>
    public static double UprightWidthDegrees(double gainDbi) => 107.6 * Math.Pow(10.0, -0.1 * gainDbi);

    /// <summary>An upright antenna's gain this many degrees above the horizon, in dBi.</summary>
    public static double UprightGainDbi(double gainDbi, double elevationDegrees)
    {
        double angle = Math.Min(90.0, Math.Abs(elevationDegrees)), width = UprightWidthDegrees(gainDbi), off = angle / width;
        if (off < Math.Sqrt(1.25 - Math.Log10(K + 1.0) / 1.2)) return gainDbi - 12.0 * off * off;
        return gainDbi - 15.0 + 10.0 * Math.Log10(off < 1.0 ? K + 1.0 : Math.Pow(off, -1.5) + K);
    }

    /// <summary>A sky antenna's gain: its own overhead, and <paramref name="edgeLossDb"/> less at the horizon, most of the fall low down [authored shape].</summary>
    public static double DomedGainDbi(double gainDbi, double edgeLossDb, double elevationDegrees)
    {
        double low = 1.0 - Math.Sin(Math.Clamp(elevationDegrees, 0.0, 90.0) * Math.PI / 180.0);
        return gainDbi - edgeLossDb * low * low;
    }

    /// <summary>A flat antenna's gain: its own overhead, and <paramref name="edgeLossDb"/> less at the horizon, so much for each degree between. Within 0.6 dB of a
    /// real one for vehicles on the move, measured at three heights (docs/development/radio-orbit-gear.md, S6).</summary>
    public static double FlatGainDbi(double gainDbi, double edgeLossDb, double elevationDegrees) =>
        gainDbi - edgeLossDb * (1.0 - Math.Clamp(elevationDegrees, 0.0, 90.0) / 90.0);

    /// <summary>
    /// How hot the sky is to an antenna that looks up, in kelvin: the Galaxy's noise, falling as the frequency to the power 2.75 from what it is at
    /// 408 MHz (Recommendation ITU-R P.372-15, section 4.1), the 2.7 K behind it, and the warm ground that leaks into any antenna [authored].
    /// </summary>
    public static double SkyKelvin(double mhz, double kelvinAt408, double groundLeakKelvin) => kelvinAt408 * Math.Pow(mhz / 408.0, -2.75) + 2.7 + groundLeakKelvin;

    /// <summary>
    /// A receiver's noise figure as the link budget takes it, with what its antenna looks at and any preamplifier at the antenna, in dB. Friis's formula
    /// for a chain, in temperatures: the cable is at the ground's. With warm ground and no preamplifier it is the receiver's own figure, whatever the
    /// cable. With a preamplifier it is stated at the antenna, so the cable's loss is in it and must not be taken from the signal as well.
    /// </summary>
    public static double NoiseFigureDb(double receiverDb, double cableLossDb, double antennaKelvin, double preampGainDb, double preampNoiseFigureDb)
    {
        double receiver = Math.Pow(10.0, receiverDb / 10.0), loss = Math.Pow(10.0, cableLossDb / 10.0), kelvin;
        if (preampGainDb <= 0)
            kelvin = antennaKelvin / loss + GroundKelvin * (1.0 - 1.0 / loss) + GroundKelvin * (receiver - 1.0);
        else
            kelvin = antennaKelvin + GroundKelvin * (Math.Pow(10.0, preampNoiseFigureDb / 10.0) - 1.0)
                + GroundKelvin * (loss * receiver - 1.0) / Math.Pow(10.0, preampGainDb / 10.0);
        return 10.0 * Math.Log10(kelvin / GroundKelvin);
    }
}
