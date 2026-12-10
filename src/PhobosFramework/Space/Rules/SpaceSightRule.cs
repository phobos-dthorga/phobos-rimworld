using System;

namespace Phobos.Framework.Space;

/// <summary>
/// A ground radar looking at something in orbit (Radio 0.96.0; docs/development/radar-and-air-defence.md, row RD33). Game-free. The radar
/// stands on a planet of radius R; the object circles at height h above it; the two are an angle apart at the planet's centre.
/// <para>In D'thorga Framework's satellite kit since 0.593.0 (SK3 in docs/development/satellite-kit.md). It was the Radio's OrbitRule, renamed so the Framework never holds two (its own OrbitRule is an aircraft circling).</para>
/// </summary>
public static class SpaceSightRule
{
    /// <summary>The straight-line distance from the radar to the object, in metres: the law of cosines on R, R + h and the angle between.</summary>
    public static double SlantMetres(double angleRadians, double planetRadiusMetres, double heightMetres)
    {
        double far = planetRadiusMetres + heightMetres;
        return Math.Sqrt(Math.Max(0.0, planetRadiusMetres * planetRadiusMetres + far * far - 2.0 * planetRadiusMetres * far * Math.Cos(angleRadians)));
    }

    /// <summary>The widest angle at which the object is still above the radar's horizon: acos(R / (R + h)).</summary>
    public static double HorizonAngleRadians(double planetRadiusMetres, double heightMetres) =>
        heightMetres <= 0 ? 0.0 : Math.Acos(planetRadiusMetres / (planetRadiusMetres + heightMetres));

    /// <summary>
    /// How high the object stands above the ground station's horizon, in radians (Radio 0.100.0; docs/development/radio-orbit-and-satellites.md):
    /// atan2(cos γ − R / (R + h), sin γ) for the angle γ between them at the planet's centre. A quarter turn straight overhead, nought on the
    /// horizon, below nought past it.
    /// </summary>
    public static double ElevationRadians(double angleRadians, double planetRadiusMetres, double heightMetres) =>
        Math.Atan2(Math.Cos(angleRadians) - planetRadiusMetres / (planetRadiusMetres + heightMetres), Math.Sin(Math.Abs(angleRadians)));

    /// <summary>Whether a radio link between a ground station and the object is open: the object at least the minimum elevation up.</summary>
    public static bool Reaches(double angleRadians, double planetRadiusMetres, double heightMetres, double minElevationRadians) =>
        heightMetres > 0 && ElevationRadians(angleRadians, planetRadiusMetres, heightMetres) >= minElevationRadians;

    /// <summary>
    /// The widest angle at the planet's centre at which the object still stands the minimum elevation up: its footprint's radius (Radio 0.249.0;
    /// docs/development/radio-from-orbit.md, OH1). acos(R cos ε / (R + h)) − ε, the same edge as <see cref="Reaches"/>; nought with nothing in orbit.
    /// </summary>
    public static double FootprintAngleRadians(double planetRadiusMetres, double heightMetres, double minElevationRadians) =>
        heightMetres <= 0 ? 0.0 : Math.Max(0.0, Math.Acos(planetRadiusMetres * Math.Cos(minElevationRadians) / (planetRadiusMetres + heightMetres)) - minElevationRadians);

    /// <summary>Whether the radar sees the object: above its horizon, and no farther than the radar sum's range for the object's size.</summary>
    public static bool Sees(double angleRadians, double planetRadiusMetres, double heightMetres, double rangeMetres) =>
        Math.Abs(angleRadians) <= HorizonAngleRadians(planetRadiusMetres, heightMetres)
        && SlantMetres(angleRadians, planetRadiusMetres, heightMetres) <= rangeMetres;
}
