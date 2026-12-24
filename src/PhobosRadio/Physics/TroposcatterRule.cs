using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>Where two beams past each other's horizon cross: how sharply the wave has to turn there, and where.</summary>
/// <param name="AngleMrad">The scatter angle, in milliradians.</param>
/// <param name="FromAMetres">How far from the first end the crossing is, along the ground.</param>
/// <param name="OverLineMetres">How high it is over the straight line between the two dishes (which passes through the planet).</param>
/// <param name="HeightMetres">How high it is over the plain under it.</param>
public readonly record struct ScatterGeometry(double AngleMrad, double FromAMetres, double OverLineMetres, double HeightMetres);

/// <summary>
/// Tropospheric scatter (Radio 0.187.0; docs/development/radio-upgrades-review.md, RU13): two dishes past each other's horizon point just over it, and a trace of
/// the beam is turned down to the other by the uneven air where they cross. The loss is ITU-R P.617-6's (09/2025), section 4.1, read in full. Its two maps of
/// the air are left out: the sea-level refractivity is the usual 315, and the lapse rate the 39.25 N-units a kilometre that four-thirds of the Earth's radius
/// stands for. Steady [simplification]: the real loss swings 5 to 10 dB through a summer's day and 10 to 15 through the year. Game-free.
/// </summary>
public static class TroposcatterRule
{
    const double SeaLevelRefractivity = 315.0, LapsePerKm = 39.25, ScaleHeightKm = 7.35;

    /// <summary>How high an end's horizon is, in milliradians over level (below 0 from a height over smooth ground): the planet's own edge, or the highest ground
    /// on the way. The ground is each tile's between the ends, evenly spaced; <paramref name="fromFarEnd"/> reads it from the other end.</summary>
    public static double HorizonMrad(IReadOnlyList<double> groundMetres, double totalMetres, double heightMetres, bool fromFarEnd = false)
    {
        double radius = TerrainRule.EffectiveEarthRadiusMetres, highest = -Math.Sqrt(2.0 * Math.Max(0.0, heightMetres) / radius);
        int count = groundMetres.Count;
        for (int i = 0; i < count; i++)
        {
            double ground = groundMetres[fromFarEnd ? count - 1 - i : i];
            if (ground <= 0) continue;
            double away = totalMetres * (i + 1) / (count + 1);
            highest = Math.Max(highest, (ground - heightMetres) / away - away / (2.0 * radius));
        }
        return highest * 1000.0;
    }

    /// <summary>Where the two beams cross, each pointing at its own horizon; null where the ends see each other, so there is nothing to turn round.</summary>
    public static ScatterGeometry? Crossing(double metres, double heightAMetres, double heightBMetres, double horizonAMrad, double horizonBMrad)
    {
        if (metres <= 0) return null;
        double half = metres / (2.0 * TerrainRule.EffectiveEarthRadiusMetres), tilt = (heightBMetres - heightAMetres) / metres;
        // Each beam's angle over the straight line between the two.
        double a = horizonAMrad / 1000.0 + half - tilt, b = horizonBMrad / 1000.0 + half + tilt;
        if (a <= 0 || b <= 0) return null;
        double fromA = metres * b / (a + b), over = fromA * a;
        return new ScatterGeometry((a + b) * 1000.0, fromA, over, over + TerrainRule.LineHeightMetres(heightAMetres, heightBMetres, fromA, metres - fromA));
    }

    /// <summary>
    /// What the way round costs between the two dishes, their gains not counted, in dB: P.617-6's equations 3 to 6, for the loss not exceeded for
    /// <paramref name="percent"/> of the time. The two gains are there for what a narrow beam misses of the scattering air.
    /// </summary>
    public static double LossDb(double megahertz, double metres, in ScatterGeometry path, double siteMetres, double gainADbi, double gainBDbi, double percent)
    {
        double angle = path.AngleMrad, km = metres / 1000.0;
        double coupling = 0.07 * Math.Exp(0.055 * (gainADbi + gainBDbi));
        double air = 0.18 * SeaLevelRefractivity * Math.Exp(-siteMetres / 1000.0 / ScaleHeightKm) - 0.23 * LapsePerKm;
        return air + 22.0 * Math.Log10(megahertz) + 17.5 * Math.Log10(angle * angle + 7.0 * angle + 4.0) + 17.0 * Math.Log10(km) + coupling
            - VariationDb(percent, path.HeightMetres);
    }

    /// <summary>
    /// What is left of a place's spare electricity after the sets put on it before, in watts (Radio 0.552.0): each is fed in turn, and one there is not enough for
    /// draws nothing, so it never starves the next.
    /// </summary>
    public static double WattsLeft(double spareWatts, IEnumerable<double> setsBefore)
    {
        double left = Math.Max(0.0, spareWatts);
        foreach (double asks in setsBefore)
            if (asks <= left) left -= asks;
        return left;
    }

    /// <summary>How much better than usual (below 0, worse) it is for so much of the time, in dB: equation 6.</summary>
    public static double VariationDb(double percent, double crossingMetres)
    {
        double swing = 0.035 * SeaLevelRefractivity * Math.Exp(-Math.Max(0.0, crossingMetres) / 1000.0 / ScaleHeightKm);
        return percent < 50.0 ? swing * Math.Pow(-Math.Log10(Math.Max(0.001, percent) / 50.0), 0.67)
            : -swing * Math.Pow(-Math.Log10((100.0 - Math.Min(99.999, percent)) / 50.0), 0.67);
    }
}
