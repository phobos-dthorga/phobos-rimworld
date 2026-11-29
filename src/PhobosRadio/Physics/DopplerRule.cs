using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// A satellite's Doppler shift and what it costs a receiver that does not follow it (Radio 0.105.0; docs/development/radio-orbit-and-satellites.md,
/// slice 3; the owner's answer of 30 Nov 2026: "Later, as a tracking upgrade"). Game-free.
/// <para>The shift is f · v · cos(elevation) / c: largest as the satellite rises and sets, nothing straight overhead [approximation: the
/// radial speed taken as the orbital speed times the cosine of the elevation]. Real figures: about ±3.4 kHz on 2 m and ±10 kHz on 70 cm.</para>
/// <para>The loss [authored] is 20 log10(1 + shift / half the channel), capped: a signal pushed off the middle of its channel is heard worse,
/// and pushed past its edge barely at all. A station that tracks the shift (the upgrade) loses nothing.</para>
/// </summary>
public static class DopplerRule
{
    public const double LightMetresPerSecond = 299_792_458.0;

    /// <summary>The shift at the ground station, in hertz.</summary>
    public static double ShiftHz(double frequencyMHz, double orbitalSpeedMetresPerSecond, double elevationRadians) =>
        frequencyMHz * 1e6 * orbitalSpeedMetresPerSecond * Math.Cos(Math.Max(0.0, elevationRadians)) / LightMetresPerSecond;

    /// <summary>What an untracked shift costs, in dB, never more than <paramref name="capDb"/>.</summary>
    public static double LossDb(double shiftHz, double channelBandwidthHz, double capDb)
    {
        if (channelBandwidthHz <= 0) return capDb;
        return Math.Min(capDb, 20.0 * Math.Log10(1.0 + Math.Abs(shiftHz) / (channelBandwidthHz / 2.0)));
    }
}
