using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// The points of a line drawn on a flat map of the planet (Framework 0.844.0; LC41 in docs/development/launch-control.md), as directions from the
/// planet's middle: the same arc or ring the globe shows. Game-free.
/// </summary>
public static class GlobePathRule
{
    /// <summary>The longest a piece may be once laid flat, in radians (authored): a longer one runs across the edge of the map, where the far side
    /// of the globe is torn open, and is not a line anybody could follow.</summary>
    public const double LongestFlat = 1.0;

    /// <summary>The shortest way over the ground between two places, in pieces of so many degrees at most, both ends included.</summary>
    public static List<Globe3> Arc(Globe3 from, Globe3 to, double degreesPerPiece)
    {
        Globe3 a = from.Unit, b = to.Unit;
        double angle = Math.Atan2(a.Cross(b).Length, a.Dot(b));
        int pieces = Math.Max(1, (int)Math.Ceiling(angle * 180 / Math.PI / degreesPerPiece - 1e-9));
        // Square to the first place, on the way to the second; for places right opposite each other any way is as short.
        Globe3 across = b + a * -a.Dot(b);
        across = across.Length > 1e-9 ? across.Unit : Square(a);
        var points = new List<Globe3>(pieces + 1) { a };
        for (int i = 1; i < pieces; i++)
        {
            double at = angle * i / pieces;
            points.Add(a * Math.Cos(at) + across * Math.Sin(at));
        }
        points.Add(b);
        return points;
    }

    /// <summary>A ring so many degrees of the globe from a place, in pieces of so many degrees of its circle; the last point is the first.</summary>
    public static List<Globe3> Ring(Globe3 centre, double degrees, double degreesPerPiece)
    {
        Globe3 up = centre.Unit, east = Square(up), north = up.Cross(east);
        double off = Math.Clamp(degrees, 0, 90) * Math.PI / 180;
        int pieces = Math.Max(3, (int)Math.Ceiling(360 / degreesPerPiece - 1e-9));
        var points = new List<Globe3>(pieces + 1);
        for (int i = 0; i <= pieces; i++)
        {
            double at = 2 * Math.PI * (i % pieces) / pieces;
            points.Add(up * Math.Cos(off) + (east * Math.Cos(at) + north * Math.Sin(at)) * Math.Sin(off));
        }
        return points;
    }

    /// <summary>Whether a piece of a line may be drawn on a flat map: not across the edge where the far side is torn open.</summary>
    public static bool Whole(FlatMapRule map, Globe3 from, Globe3 to)
    {
        (double ax, double ay) = map.At(from);
        (double bx, double by) = map.At(to);
        double x = (bx - ax) * 2 * map.HalfWidth, y = (by - ay) * 2 * map.HalfHeight;
        return x * x + y * y <= LongestFlat * LongestFlat;
    }

    static Globe3 Square(Globe3 to) => to.Cross(Math.Abs(to.Y) < 0.9 ? new Globe3(0, 1, 0) : new Globe3(1, 0, 0)).Unit;
}
