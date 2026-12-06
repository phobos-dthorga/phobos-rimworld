using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// HF through the ionosphere to and from orbit (Radio 0.251.0; docs/development/radio-from-orbit.md, OH4). Game-free. A wave from the
/// ground passes the F2 layer only above its critical frequency foF2, raised by the secant of the angle at which it meets the layer (the
/// secant law, for a thin layer over a round planet [approximation]): straight up foF2 itself; low over the horizon two or three times as
/// much. Below that the wave bends back to the ground, as skywave does.
/// </summary>
public static class IonosphereRule
{
    /// <summary>The height at which a path is taken to meet the F2 layer, in metres [authored: the layer's peak lies about 250 to 400 km up].</summary>
    public const double LayerHeightMetres = 300_000;

    /// <summary>The lowest critical frequency the sky ever has, in MHz [authored: a quiet night at the bottom of the sun's cycle is about 2 MHz]: a band below it never reaches orbit.</summary>
    public const double LeastCriticalMHz = 2.0;

    /// <summary>
    /// The angle from the vertical at which a path leaving the ground at this elevation meets the layer, in radians: the sine rule on the
    /// triangle of the planet's centre, the ground station and the point it pierces, asin(R cos ε / (R + hL)).
    /// </summary>
    public static double IncidenceRadians(double elevationRadians, double planetRadiusMetres, double layerHeightMetres) =>
        Math.Asin(Math.Min(1.0, planetRadiusMetres * Math.Cos(elevationRadians) / (planetRadiusMetres + layerHeightMetres)));

    /// <summary>The lowest frequency that passes the layer on such a path, in MHz: foF2 times the secant of the incidence.</summary>
    public static double CrossingMHz(double criticalMHz, double elevationRadians, double planetRadiusMetres, double layerHeightMetres) =>
        criticalMHz / Math.Max(1e-6, Math.Cos(IncidenceRadians(elevationRadians, planetRadiusMetres, layerHeightMetres)));

    /// <summary>The angle at the planet's centre from the ground station to where its path pierces the layer, in radians: π/2 − ε − incidence.</summary>
    public static double PierceAngleRadians(double elevationRadians, double planetRadiusMetres, double layerHeightMetres) =>
        Math.Max(0.0, Math.PI / 2 - elevationRadians - IncidenceRadians(elevationRadians, planetRadiusMetres, layerHeightMetres));
}
