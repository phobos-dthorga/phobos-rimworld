using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A direction from the planet's middle, or any three figures.</summary>
public readonly record struct Globe3(double X, double Y, double Z)
{
    public static Globe3 operator +(Globe3 a, Globe3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Globe3 operator *(Globe3 a, double by) => new(a.X * by, a.Y * by, a.Z * by);
    public double Dot(Globe3 b) => X * b.X + Y * b.Y + Z * b.Z;
    public Globe3 Cross(Globe3 b) => new(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);
    public double Length => Math.Sqrt(Dot(this));
    /// <summary>The same direction, one long.</summary>
    public Globe3 Unit => Length is var long_ && long_ > 1e-12 ? this * (1.0 / long_) : new Globe3(0, 0, 1);
}

/// <summary>
/// Part of the planet laid flat (Framework 0.439.0; docs/development/radio-mail.md, "How it looks"): everything stands in its true direction and at its true distance from the
/// middle of the picture (the azimuthal equidistant projection), north up there. Figures are in radians: 1 is about 57 degrees of the globe. Game-free.
/// </summary>
public sealed class FlatMapRule
{
    /// <summary>How much of the picture is left free around the outermost place.</summary>
    const double Margin = 1.22;

    readonly Globe3 middle, east, north;

    public Globe3 Middle => middle;
    /// <summary>Radians from the middle to the picture's right edge, and to its top.</summary>
    public double HalfWidth { get; }
    public double HalfHeight { get; }

    /// <param name="middle">The direction the picture's middle shows.</param>
    /// <param name="halfWidth">Radians from the middle to the right edge.</param>
    /// <param name="aspect">How much wider than high the picture is.</param>
    public FlatMapRule(Globe3 middle, double halfWidth, double aspect)
    {
        this.middle = middle.Unit;
        // The game's planet has its north pole up its Y. At a pole itself any direction will do for east.
        Globe3 across = new Globe3(0, 1, 0).Cross(this.middle);
        // Looked at from outside with north up, east is to the right.
        east = across.Length < 1e-6 ? new Globe3(1, 0, 0) : (across * -1.0).Unit;
        north = east.Cross(this.middle).Unit;
        if (north.Y < 0) north *= -1.0;
        HalfWidth = halfWidth;
        HalfHeight = halfWidth / Math.Max(0.01, aspect);
    }

    /// <summary>
    /// The picture that shows every one of some places, with room about them; never closer than <paramref name="least"/> radians across half of it.
    /// </summary>
    public static FlatMapRule Holding(IReadOnlyList<Globe3> places, double aspect, double least)
    {
        var sum = new Globe3(0, 0, 0);
        foreach (Globe3 place in places) sum += place.Unit;
        // Places all round the globe have no middle: the first of them is as good as any.
        Globe3 middle = sum.Length > 1e-6 ? sum.Unit : places.Count > 0 ? places[0].Unit : new Globe3(0, 0, 1);
        // Twice: the middle of what they span, once laid flat, is a better one than their average.
        for (int turn = 0; turn < 2; turn++)
        {
            var flat = new FlatMapRule(middle, 1.0, 1.0);
            double left = 0, right = 0, low = 0, high = 0;
            bool any = false;
            foreach (Globe3 place in places)
            {
                (double x, double y) = flat.Flat(place);
                left = any ? Math.Min(left, x) : x;
                right = any ? Math.Max(right, x) : x;
                low = any ? Math.Min(low, y) : y;
                high = any ? Math.Max(high, y) : y;
                any = true;
            }
            if (turn == 0)
            {
                middle = flat.Back((left + right) / 2, (low + high) / 2);
                continue;
            }
            double wide = Math.Max(Math.Max(Math.Abs(left), Math.Abs(right)), Math.Max(Math.Abs(low), Math.Abs(high)) * aspect) * Margin;
            return new FlatMapRule(middle, Math.Min(Math.PI, Math.Max(least, wide)), aspect);
        }
        return new FlatMapRule(middle, least, aspect);
    }

    /// <summary>Where a place is, in radians east and north of the middle.</summary>
    (double X, double Y) Flat(Globe3 place)
    {
        Globe3 at = place.Unit;
        double x = at.Dot(east), y = at.Dot(north), off = Math.Sqrt(x * x + y * y);
        if (off < 1e-9) return (0, 0);
        double angle = Math.Atan2(off, at.Dot(middle));
        return (x / off * angle, y / off * angle);
    }

    /// <summary>The direction so many radians east and north of the middle.</summary>
    Globe3 Back(double x, double y)
    {
        double angle = Math.Sqrt(x * x + y * y);
        if (angle < 1e-9) return middle;
        double sin = Math.Sin(angle) / angle;
        return middle * Math.Cos(angle) + east * (x * sin) + north * (y * sin);
    }

    /// <summary>Where a place is in the picture: 0 to 1 from its left, and from its top. Outside that, it is not in the picture.</summary>
    public (double X, double Y) At(Globe3 place)
    {
        (double x, double y) = Flat(place);
        return (0.5 + x / HalfWidth / 2, 0.5 - y / HalfHeight / 2);
    }

    /// <summary>Whether a place is in the picture, and not within so much of its edge.</summary>
    public bool Shows(Globe3 place, double edge = 0)
    {
        (double x, double y) = At(place);
        return x >= edge && x <= 1 - edge && y >= edge && y <= 1 - edge;
    }

    /// <summary>What a point of the picture shows, or null past the far side of the globe.</summary>
    public Globe3? From(double x, double y)
    {
        double flatX = (x - 0.5) * 2 * HalfWidth, flatY = (0.5 - y) * 2 * HalfHeight;
        return flatX * flatX + flatY * flatY > Math.PI * Math.PI ? null : Back(flatX, flatY);
    }

    /// <summary>How dark it is at a place, from 0 by day to 1 at night, with dusk between. <paramref name="sun"/>: the direction of the sun.</summary>
    public static double Night(Globe3 place, Globe3 sun)
    {
        const double Dusk = 0.12;
        double up = place.Unit.Dot(sun.Unit);
        double share = Math.Clamp((Dusk - up) / (2 * Dusk), 0, 1);
        return share * share * (3 - 2 * share);
    }
}
