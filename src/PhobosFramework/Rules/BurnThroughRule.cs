using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How close a jammed radar still sees: its burn-through range (Framework 0.386.0; docs/development/radar-and-air-defence.md, row RD5; the
/// owner's card 5 of 28 Nov 2026, "burn-through by the sum replaces the flat jam radius", and card of 29 Nov 2026, "worked out from its
/// radius"). Game-free, shared by the vehicles' radar aim and the Radio Framework's radar stations.
/// <para>The physics (NAWCWD TP 8347, section 4-8): the echo a radar hears falls as the fourth power of the target's range, S ∝ Pt G² σ / R⁴;
/// a jammer's noise falls only as the square of its own distance, J ∝ Pj Gj G / dj² (taken in the radar's main lobe, a simplification). The
/// radar sees the target where S beats J: R⁴ ∝ (Pt G σ / Pj Gj) dj², so the burn-through range grows as the square root of the jammer's
/// distance and as the fourth root of the radar's power and antenna gain.</para>
/// <para>Each jammer is still described by its radius, as authored: it is the distance at which a reference radar's burn-through range
/// equals that radius. So <c>R = radius × factor × √(dj / radius)</c>, with the factor the fourth root of this radar's power-gain product
/// over the reference radar's. A reference radar at a field's edge sees as far as the field is wide; at its centre, almost nothing; a big
/// radar resists better than a small one.</para>
/// </summary>
public static class BurnThroughRule
{
    /// <summary>
    /// The range out to which a radar still sees through a jammer, in the field's own units: the field's radius, scaled by the square root of
    /// how far the jammer is in radii, and by <paramref name="powerGainFactor"/>. Infinite for a field with no radius (it jams nothing).
    /// </summary>
    public static double Range(double jammerDistance, double fieldRadius, double powerGainFactor = 1.0)
    {
        if (fieldRadius <= 0) return double.PositiveInfinity;
        return fieldRadius * Math.Max(0.0, powerGainFactor) * Math.Sqrt(Math.Max(0.0, jammerDistance) / fieldRadius);
    }

    /// <summary>
    /// How much better a radar resists jamming than the reference radar: the fourth root of its peak power times its antenna gain, over the
    /// reference's.
    /// </summary>
    public static double PowerGainFactor(double peakWatts, double gainDbi, double referencePeakWatts, double referenceGainDbi)
    {
        if (peakWatts <= 0 || referencePeakWatts <= 0) return 1.0;
        double ratio = peakWatts / referencePeakWatts * Math.Pow(10.0, (gainDbi - referenceGainDbi) / 10.0);
        return Math.Pow(ratio, 0.25);
    }

    /// <summary>
    /// How close a radar must be for a warning receiver inside a jamming field to still hear it, in the field's own units (slice 26 of the 6
    /// Dec 2026 round; FDP6 in docs/development/vehicle-fittings-depth.md). The radar's pulse reaches the receiver once, falling as the square
    /// of the radar's distance, against the jammer's noise, falling as the square of the jammer's: so the receiver hears a radar out to
    /// <paramref name="oneWayFactor"/> times the jammer's distance, linear where the radar's own echo goes as the square root. The factor says
    /// how much stronger a radar's pulse is at the receiver than the jammer's noise across its band, as a distance ratio [authored by the
    /// caller]. Infinite for a field with no radius; nothing at the field's centre.
    /// </summary>
    public static double HeardRange(double jammerDistance, double fieldRadius, double oneWayFactor)
    {
        if (fieldRadius <= 0) return double.PositiveInfinity;
        return Math.Max(0.0, jammerDistance) * Math.Max(0.0, oneWayFactor);
    }

    /// <summary>Whether a warning receiver hears a radar this far off through the jammer (<see cref="HeardRange"/>).</summary>
    public static bool HeardThrough(double radarDistance, double jammerDistance, double fieldRadius, double oneWayFactor) =>
        radarDistance <= HeardRange(jammerDistance, fieldRadius, oneWayFactor);

    /// <summary>Whether a radar sees a target at this range through the jammer: inside its burn-through range.</summary>
    public static bool SeesThrough(double targetRange, double jammerDistance, double fieldRadius, double powerGainFactor = 1.0) =>
        targetRange <= Range(jammerDistance, fieldRadius, powerGainFactor);
}
