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
    /// <summary>Its three figures. A record's own text would write out <see cref="Unit"/> too, and that one's Unit, without end.</summary>
    public override string ToString() => FormattableString.Invariant($"({X}, {Y}, {Z})");
}

/// <summary>
/// The part of a flat picture that is looked at, moved and brought closer by hand (Framework 0.463.0): its middle, in shares of the picture from its left and from its top, and how
/// much of the picture's width and height is seen. It may lie partly or wholly off the picture. Game-free.
/// </summary>
public readonly record struct FlatMapWindow(double X, double Y, double Size)
{
    /// <summary>All of the picture, and nothing else.</summary>
    public static readonly FlatMapWindow Whole = new(0.5, 0.5, 1);

    /// <summary>Where a point of the picture is seen, in shares of the window. Outside 0 to 1 it is not seen.</summary>
    public (double X, double Y) InWindow(double x, double y) => ((x - X) / Size + 0.5, (y - Y) / Size + 0.5);

    /// <summary>The point of the picture seen at a place in the window.</summary>
    public (double X, double Y) Under(double x, double y) => (X + (x - 0.5) * Size, Y + (y - 0.5) * Size);

    /// <summary>What is seen dragged along by so much of the window's width and height: to the right shows more of what is on the left.</summary>
    public FlatMapWindow Dragged(double right, double down) => this with { X = X - right * Size, Y = Y - down * Size };

    /// <summary>The same with another size, where the point seen at a place in the window stays there.</summary>
    public FlatMapWindow Sized(double size, double x, double y)
    {
        (double underX, double underY) = Under(x, y);
        return new FlatMapWindow(underX - (x - 0.5) * size, underY - (y - 0.5) * size, size);
    }
}

/// <summary>How a <see cref="FlatMapRule"/> lays the planet flat (Framework 0.847.0).</summary>
public enum FlatMapLayout
{
    /// <summary>Round a middle: everything at its true direction and distance from it (the azimuthal equidistant projection). A heading from the
    /// middle is a straight line, and a reach a circle; the far side is squeezed to the rim.</summary>
    Round,
    /// <summary>A strip: longitude across and latitude up, in equal steps (the equirectangular projection), as a ground-track map is drawn
    /// (LC18 in docs/development/launch-control.md, the owner's card lc-s5-flat-map). A track reads as a wave across it; near the poles the
    /// land is stretched across.</summary>
    Strip,
}

/// <summary>
/// Part of the planet laid flat (Framework 0.439.0; docs/development/radio-mail.md, "How it looks"): by default everything stands in its true direction and at its true distance
/// from the middle of the picture (the azimuthal equidistant projection), north up there; laid out as a <see cref="FlatMapLayout.Strip"/> (Framework 0.847.0), longitude
/// runs across and latitude up from the middle instead. Figures are in radians: 1 is about 57 degrees of the globe. Game-free.
/// </summary>
public sealed class FlatMapRule
{
    /// <summary>How much of the picture is left free around the outermost place.</summary>
    const double Margin = 1.22;

    readonly Globe3 middle, east, north;
    /// <summary>For a strip: the middle's longitude and latitude, in radians (longitude 0 down the planet's negative Z, east towards its X, as the game has them).</summary>
    readonly double middleLongitude, middleLatitude;

    public Globe3 Middle => middle;
    /// <summary>How it lays the planet flat.</summary>
    public FlatMapLayout Layout { get; }
    /// <summary>Radians from the middle to the picture's right edge, and to its top.</summary>
    public double HalfWidth { get; }
    public double HalfHeight { get; }

    /// <param name="middle">The direction the picture's middle shows.</param>
    /// <param name="halfWidth">Radians from the middle to the right edge.</param>
    /// <param name="aspect">How much wider than high the picture is.</param>
    /// <param name="layout">How it lays the planet flat.</param>
    public FlatMapRule(Globe3 middle, double halfWidth, double aspect, FlatMapLayout layout = FlatMapLayout.Round)
    {
        this.middle = middle.Unit;
        Layout = layout;
        (middleLongitude, middleLatitude) = LongLat(this.middle);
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
    /// The picture that shows every one of some places, with room about them; never closer than <paramref name="least"/> radians across half of it. A wide, low picture of places far
    /// apart has nothing at its sides, past the far side of the globe (Framework 0.463.0; before, it stopped at half the globe, and what lay beyond was cut off).
    /// </summary>
    public static FlatMapRule Holding(IReadOnlyList<Globe3> places, double aspect, double least) => Holding(places, aspect, least, FlatMapLayout.Round);

    /// <summary>
    /// The same, laid out in a given way. <b>A strip always shows the whole planet</b>, the first place's longitude in its middle and the equator across
    /// it: a ground track is read whole or not at all.
    /// </summary>
    public static FlatMapRule Holding(IReadOnlyList<Globe3> places, double aspect, double least, FlatMapLayout layout)
    {
        if (layout == FlatMapLayout.Strip)
        {
            double longitude = places.Count > 0 ? LongLat(places[0].Unit).Longitude : 0;
            return new FlatMapRule(Place(longitude, 0), Math.PI, aspect, FlatMapLayout.Strip);
        }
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
            return new FlatMapRule(middle, Math.Min(Widest(aspect), Math.Max(least, wide)), aspect);
        }
        return new FlatMapRule(middle, least, aspect);
    }

    /// <summary>Radians from the middle to the right edge where the whole globe is in the picture, laid round a middle.</summary>
    public static double Widest(double aspect) => Math.PI * Math.Max(1, aspect);

    /// <summary>The same for this picture's layout: a strip holds the whole globe at half the planet's circle each way.</summary>
    public double Widest() => Layout == FlatMapLayout.Strip ? Math.PI : Widest(HalfWidth / HalfHeight);

    /// <summary>Whether another picture is this one.</summary>
    public bool Same(FlatMapRule other) =>
        Layout == other.Layout && Math.Abs(HalfWidth - other.HalfWidth) < 1e-9 && Math.Abs(HalfHeight - other.HalfHeight) < 1e-9 && (middle + other.middle * -1.0).Length < 1e-9;

    /// <summary>The window on this picture that shows about what another one does: its middle and its size truly, with what is far from the middle a little off.</summary>
    public FlatMapWindow WindowOn(FlatMapRule other)
    {
        (double x, double y) = At(other.middle);
        return new FlatMapWindow(x, y, other.HalfWidth / HalfWidth);
    }

    /// <summary>The picture of its own that shows about what a window on this one does, or null with the window's middle past the far side of the globe.</summary>
    public FlatMapRule? Through(FlatMapWindow window) =>
        From(window.X, window.Y) is { } at ? new FlatMapRule(at, HalfWidth * window.Size, HalfWidth / HalfHeight, Layout) : null;

    /// <summary>Where a place is, in radians east and north of the middle.</summary>
    (double X, double Y) Flat(Globe3 place)
    {
        Globe3 at = place.Unit;
        if (Layout == FlatMapLayout.Strip)
        {
            (double longitude, double latitude) = LongLat(at);
            return (Wrap(longitude - middleLongitude), latitude - middleLatitude);
        }
        double x = at.Dot(east), y = at.Dot(north), off = Math.Sqrt(x * x + y * y);
        if (off < 1e-9) return (0, 0);
        double angle = Math.Atan2(off, at.Dot(middle));
        return (x / off * angle, y / off * angle);
    }

    /// <summary>The direction so many radians east and north of the middle.</summary>
    Globe3 Back(double x, double y)
    {
        if (Layout == FlatMapLayout.Strip) return Place(middleLongitude + x, middleLatitude + y);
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
        // A strip ends at the poles, and half the planet's circle each way along it.
        if (Layout == FlatMapLayout.Strip)
            return Math.Abs(flatX) > Math.PI || Math.Abs(middleLatitude + flatY) > Math.PI / 2 ? null : Back(flatX, flatY);
        return flatX * flatX + flatY * flatY > Math.PI * Math.PI ? null : Back(flatX, flatY);
    }

    /// <summary>A direction's longitude and latitude, in radians, as the game's planet has them.</summary>
    public static (double Longitude, double Latitude) LongLat(Globe3 place)
    {
        Globe3 at = place.Unit;
        return (Math.Atan2(at.X, -at.Z), Math.Asin(Math.Clamp(at.Y, -1, 1)));
    }

    /// <summary>The direction at a longitude and latitude, in radians.</summary>
    public static Globe3 Place(double longitude, double latitude) =>
        new(Math.Sin(longitude) * Math.Cos(latitude), Math.Sin(latitude), -Math.Cos(longitude) * Math.Cos(latitude));

    /// <summary>An angle brought into -pi to pi.</summary>
    static double Wrap(double angle) => angle - 2 * Math.PI * Math.Floor((angle + Math.PI) / (2 * Math.PI));

    /// <summary>How dark it is at a place, from 0 by day to 1 at night, with dusk between. <paramref name="sun"/>: the direction of the sun.</summary>
    public static double Night(Globe3 place, Globe3 sun)
    {
        const double Dusk = 0.12;
        double up = place.Unit.Dot(sun.Unit);
        double share = Math.Clamp((Dusk - up) / (2 * Dusk), 0, 1);
        return share * share * (3 - 2 * share);
    }
}
