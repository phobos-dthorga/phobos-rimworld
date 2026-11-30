using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// A directional beam's pattern and its rotator (Radio 0.109.0; docs/development/radio-hf-upgrades.md, slice F, the owner's cards of 30 Nov
/// 2026). The pattern is the simple main-lobe shape used for directional antennas in sharing studies (as in ITU-R F.1336's reference
/// patterns, named, not read): the gain falls by 12·(θ/θ3dB)² dB off the beam's axis, never more than the front-to-back ratio. A
/// three-element tribander is about 7 dBi forward, 66° wide at its half-power points (3 dB down at ±33°) and 20 dB down behind
/// (approximate, authored from common makers' figures). Bearings are degrees clockwise from north. Game-free.
/// </summary>
public static class BeamRule
{
    /// <summary>The smallest angle between two bearings, 0 to 180 degrees.</summary>
    public static double OffAxis(double beamBearing, double targetBearing)
    {
        double d = Math.Abs(Normalise(targetBearing) - Normalise(beamBearing));
        return d > 180 ? 360 - d : d;
    }

    /// <summary>A bearing in 0 to 360 degrees.</summary>
    public static double Normalise(double bearing)
    {
        double b = bearing % 360;
        return b < 0 ? b + 360 : b;
    }

    /// <summary>
    /// The beam's gain toward a bearing, in dBi: <paramref name="forwardDbi"/> on its axis, less 12·(θ/θ3dB)² dB, floored at the
    /// front-to-back ratio below the forward gain.
    /// </summary>
    public static double GainDbi(double forwardDbi, double beamBearing, double targetBearing, double halfPowerWidthDegrees, double frontToBackDb)
    {
        double theta = OffAxis(beamBearing, targetBearing);
        double width = Math.Max(1, halfPowerWidthDegrees);
        double drop = 12 * (theta / width) * (theta / width);
        return forwardDbi - Math.Min(drop, Math.Max(0, frontToBackDb));
    }

    /// <summary>
    /// The beam's bearing after turning toward <paramref name="target"/> by at most <paramref name="maxStepDegrees"/>, the short way round.
    /// </summary>
    public static double TurnToward(double bearing, double target, double maxStepDegrees)
    {
        double from = Normalise(bearing), to = Normalise(target);
        double delta = to - from;
        if (delta > 180) delta -= 360;
        if (delta < -180) delta += 360;
        double step = Math.Max(0, maxStepDegrees);
        return Math.Abs(delta) <= step ? to : Normalise(from + Math.Sign(delta) * step);
    }
}
