using System;
using Phobos.Framework.Space;

namespace Phobos.Radio.Physics;

/// <summary>A point seen from the side, in metres: across, and up from the ground at the view's middle.</summary>
public readonly record struct SidePoint(double X, double Y);

/// <summary>
/// A hop with an end above the planet, seen from the side (Radio 0.151.1). Game-free. The view is cut through both ends and the planet's
/// centre, true to scale both ways, the first end to the left of the second. Upright in it is straight up from the end on the ground; between
/// two ends in space, straight up from the ground midway.
/// </summary>
public sealed class SkySideView
{
    public readonly double AngleRadians, PlanetRadiusMetres, HeightAMetres, HeightBMetres;
    /// <summary>Whether each end is in space; at least one is.</summary>
    public readonly bool AUp, BUp;
    public readonly SidePoint A, B;
    /// <summary>The ground straight beneath each end.</summary>
    public readonly SidePoint BeneathA, BeneathB;

    /// <param name="angleRadians">The angle between the two ends at the planet's centre.</param>
    /// <param name="planetRadiusMetres">The planet's radius.</param>
    /// <param name="heightAMetres">The first end's height above the ground; 0 for an end on it, which makes it the view's upright.</param>
    /// <param name="heightBMetres">The second end's height, the same way.</param>
    public SkySideView(double angleRadians, double planetRadiusMetres, double heightAMetres, double heightBMetres)
    {
        AngleRadians = Math.Abs(angleRadians);
        PlanetRadiusMetres = planetRadiusMetres;
        HeightAMetres = heightAMetres;
        HeightBMetres = heightBMetres;
        AUp = heightAMetres > 0;
        BUp = heightBMetres > 0;
        double a = !AUp ? 0.0 : !BUp ? -AngleRadians : -AngleRadians / 2.0;
        double b = a + AngleRadians;
        A = At(a, heightAMetres);
        B = At(b, heightBMetres);
        BeneathA = At(a, 0);
        BeneathB = At(b, 0);
    }

    SidePoint At(double fromUpright, double heightMetres)
    {
        double fromCentre = PlanetRadiusMetres + heightMetres;
        return new SidePoint(fromCentre * Math.Sin(fromUpright), fromCentre * Math.Cos(fromUpright) - PlanetRadiusMetres);
    }

    public bool BothUp => AUp && BUp;

    /// <summary>The straight line between the two ends, in metres, whether or not a radio gets through.</summary>
    public double StraightMetres => Math.Sqrt((B.X - A.X) * (B.X - A.X) + (B.Y - A.Y) * (B.Y - A.Y));

    /// <summary>How high the end in space stands above the other's horizon, in radians, below nought past it; not a number between two in space.</summary>
    public double ElevationRadians => BothUp ? double.NaN : SpaceSightRule.ElevationRadians(AngleRadians, PlanetRadiusMetres, AUp ? HeightAMetres : HeightBMetres);

    /// <summary>How near the ground the straight line between the two ends comes, in metres; below nought where the planet is in the way.</summary>
    public double LowestMetres
    {
        get
        {
            double dx = B.X - A.X, dy = B.Y - A.Y, square = dx * dx + dy * dy;
            double ay = A.Y + PlanetRadiusMetres;
            double t = square <= 0 ? 0.0 : Math.Clamp(-(A.X * dx + ay * dy) / square, 0.0, 1.0);
            double x = A.X + dx * t, y = ay + dy * t;
            return Math.Sqrt(x * x + y * y) - PlanetRadiusMetres;
        }
    }

    /// <summary>The ground's height in the view at a place across it, or null beside the planet altogether.</summary>
    public double? GroundAt(double x) =>
        Math.Abs(x) > PlanetRadiusMetres ? null : Math.Sqrt(PlanetRadiusMetres * PlanetRadiusMetres - x * x) - PlanetRadiusMetres;

    /// <summary>
    /// The view fitted into a picture of this size, one scale both ways, its middle in the picture's: both ends and the ground beneath them. With
    /// an end higher than the planet's radius, the planet down to its centre as well, so that it reads as a globe and not a speck.
    /// </summary>
    public SideFrame Fit(double width, double height)
    {
        double left = Math.Min(Math.Min(A.X, B.X), Math.Min(BeneathA.X, BeneathB.X)), right = Math.Max(Math.Max(A.X, B.X), Math.Max(BeneathA.X, BeneathB.X));
        double low = Math.Min(Math.Min(A.Y, B.Y), Math.Min(BeneathA.Y, BeneathB.Y)), high = Math.Max(0.0, Math.Max(A.Y, B.Y));
        if (Math.Max(HeightAMetres, HeightBMetres) > PlanetRadiusMetres) low = Math.Min(low, -PlanetRadiusMetres);
        double scale = Math.Min(width / Math.Max(1.0, right - left), height / Math.Max(1.0, high - low));
        return new SideFrame(scale, width / 2.0 - (left + right) / 2.0 * scale, height / 2.0 + (low + high) / 2.0 * scale);
    }
}

/// <summary>Where a side view's points fall in a picture: pixels a metre, and where the view's origin lies, down from the top.</summary>
public readonly record struct SideFrame(double Scale, double OriginX, double OriginY)
{
    public double X(double metres) => OriginX + metres * Scale;
    public double Y(double metres) => OriginY - metres * Scale;
    /// <summary>The place across the view a pixel stands for.</summary>
    public double Across(double pixel) => (pixel - OriginX) / Scale;
}
