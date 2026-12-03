using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// A picture laid flat on the screen: where its middle is, and what its right side and its top run along, in cells east and up the screen; and how near the
/// eye it is, to draw the nearer over the farther.
/// </summary>
public readonly record struct SkyPlate(double X, double Y, double RightX, double RightY, double TopX, double TopY, double Near)
{
    /// <summary>Above 0 when its picture lies the right way round on the screen; below, it would be a mirror image.</summary>
    public double Area => RightX * TopY - RightY * TopX;
}

/// <summary>
/// A head that turns and tilts, seen as a solid thing on the map's slant (Radio 0.172.0; docs/development/radio-orbit-gear.md, SG9 and SG11). Game-free.
/// <para>A head is made of discs and rods, whose places are given along its own right, up and ahead, in cells. The map is seen as <see cref="SkyAim"/> has it: a
/// thing one cell high shows <see cref="SkyAim.Slant"/> of a cell up the screen. So a dish shows its face when it looks our way or overhead, and its back when
/// it looks low to the north.</para>
/// </summary>
public readonly struct SkySolid
{
    /// <summary>The least a disc's thin side is of its wide one, so one seen edge-on still shows [authored, for looks].</summary>
    public const double Thinnest = 0.12;

    // The head's own right, up and ahead, as east, north and up. Right is always level.
    readonly double rightE, rightN, upE, upN, upU, aheadE, aheadN, aheadU;

    public SkySolid(double bearingDegrees, double elevationDegrees)
    {
        double b = bearingDegrees * Math.PI / 180.0, e = elevationDegrees * Math.PI / 180.0;
        (rightE, rightN) = (Math.Cos(b), -Math.Sin(b));
        (upE, upN, upU) = (-Math.Sin(b) * Math.Sin(e), -Math.Cos(b) * Math.Sin(e), Math.Cos(e));
        (aheadE, aheadN, aheadU) = (Math.Sin(b) * Math.Cos(e), Math.Cos(b) * Math.Cos(e), Math.Sin(e));
    }

    /// <summary>Where a point of the head shows, in cells east and up the screen from where it turns, and how near the eye it is.</summary>
    public (double X, double Y, double Near) Seen(double right, double up, double ahead)
    {
        double east = rightE * right + upE * up + aheadE * ahead, north = rightN * right + upN * up + aheadN * ahead, high = upU * up + aheadU * ahead;
        return (east, north + SkyAim.Slant * high, high - SkyAim.Slant * north);
    }

    /// <summary>A round plate across the way the head looks, its middle at a place of the head. Seen from behind, its <see cref="SkyPlate.Area"/> is above 0.</summary>
    public SkyPlate Disc(double right, double up, double ahead, double width)
    {
        (double x, double y, double near) = Seen(right, up, ahead);
        double ax = width * rightE, ay = width * rightN, bx = width * upE, by = width * (upN + SkyAim.Slant * upU);
        // How wide and how thin the disc shows: the two stretches of the pair of sides.
        double p = Math.Sqrt((ax + by) * (ax + by) + (ay - bx) * (ay - bx)), q = Math.Sqrt((ax - by) * (ax - by) + (ay + bx) * (ay + bx));
        double wide = (p + q) / 2.0, thin = Math.Abs(p - q) / 2.0, least = Thinnest * wide;
        if (thin < least)
        {
            // Along the wide way (m) the sides stay as they are; across it (n) they are made as long as the least, on the side the disc already shows.
            double along = 0.5 * Math.Atan2(2.0 * (ax * ay + bx * by), ax * ax + bx * bx - ay * ay - by * by), mx = Math.Cos(along), my = Math.Sin(along);
            double nx = -my, ny = mx, ma = ax * mx + ay * my, mb = bx * mx + by * my, na = ax * nx + ay * ny, nb = bx * nx + by * ny;
            double size = (ma * nb - mb * na > 0 ? least : -least) / wide;
            (na, nb) = (-mb * size, ma * size);
            (ax, ay, bx, by) = (ma * mx + na * nx, ma * my + na * ny, mb * mx + nb * nx, mb * my + nb * ny);
        }
        return new SkyPlate(x, y, ax, ay, bx, by, near);
    }

    /// <summary>
    /// A straight part from one place of the head to another, its picture's top at the second, as wide whichever way it points. <paramref name="shortest"/> is the
    /// least share of its own length it is drawn at, for one that would vanish seen end-on.
    /// </summary>
    public SkyPlate Rod(double fromRight, double fromUp, double fromAhead, double toRight, double toUp, double toAhead, double width, double shortest = 0.0)
    {
        var from = Seen(fromRight, fromUp, fromAhead);
        var to = Seen(toRight, toUp, toAhead);
        double dx = to.X - from.X, dy = to.Y - from.Y, length = Math.Sqrt(dx * dx + dy * dy);
        (double ux, double uy) = length > 1e-4 ? (dx / length, dy / length) : (0.0, 1.0);
        double r = toRight - fromRight, u = toUp - fromUp, a = toAhead - fromAhead;
        length = Math.Max(length, shortest * Math.Sqrt(r * r + u * u + a * a));
        return new SkyPlate((from.X + to.X) / 2.0, (from.Y + to.Y) / 2.0, uy * width, -ux * width, ux * length, uy * length, (from.Near + to.Near) / 2.0);
    }
}
