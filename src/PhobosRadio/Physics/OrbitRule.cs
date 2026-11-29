using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// A ground radar looking at something in orbit (Radio 0.96.0; docs/development/radar-and-air-defence.md, row RD33). Game-free. The radar
/// stands on a planet of radius R; the object circles at height h above it; the two are an angle apart at the planet's centre.
/// </summary>
public static class OrbitRule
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

    /// <summary>Whether the radar sees the object: above its horizon, and no farther than the radar sum's range for the object's size.</summary>
    public static bool Sees(double angleRadians, double planetRadiusMetres, double heightMetres, double rangeMetres) =>
        Math.Abs(angleRadians) <= HorizonAngleRadians(planetRadiusMetres, heightMetres)
        && SlantMetres(angleRadians, planetRadiusMetres, heightMetres) <= rangeMetres;
}
