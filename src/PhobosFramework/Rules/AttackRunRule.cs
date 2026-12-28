using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>Where an aircraft is and the way it points: cells, and degrees clockwise from north.</summary>
public readonly record struct FlightPose(double X, double Z, double Heading)
{
    /// <summary>The pose so many cells straight ahead (behind where negative).</summary>
    public FlightPose Ahead(double cells)
    {
        double rad = Heading * Math.PI / 180;
        return new FlightPose(X + Math.Sin(rad) * cells, Z + Math.Cos(rad) * cells, Heading);
    }
}

/// <summary>The part of the map an aircraft's centre is held inside when nothing takes it over the edge.</summary>
public readonly record struct FlightBounds(double MinX, double MaxX, double MinZ, double MaxZ)
{
    public bool Contains(double x, double z) => x >= MinX && x <= MaxX && z >= MinZ && z <= MaxZ;
}

/// <summary>
/// The way onto a run's line (AR9; docs/development/aircraft-attack-runs.md): a turn, a straight, a turn, all at one radius, ending on the line
/// and pointing along it. Past its end the path goes straight on, so the whole run is one path. A turn is -1 to the left, 1 to the right.
/// </summary>
public readonly record struct RunPath(FlightPose Start, double Radius, int FirstTurn, double First, double Straight, int LastTurn, double Last)
{
    /// <summary>The length of the way onto the line, cells.</summary>
    public double Length => First + Straight + Last;

    /// <summary>The pose so many cells along; past the end, straight on along the line.</summary>
    public FlightPose At(double along)
    {
        if (along <= 0) return Start;
        FlightPose pose = Turned(Start, FirstTurn, Math.Min(along, First));
        if (along <= First) return pose;
        along -= First;
        pose = pose.Ahead(Math.Min(along, Straight));
        if (along <= Straight) return pose;
        along -= Straight;
        pose = Turned(pose, LastTurn, Math.Min(along, Last));
        return along <= Last ? pose : pose.Ahead(along - Last);
    }

    FlightPose Turned(FlightPose from, int way, double cells)
    {
        if (cells <= 0 || way == 0) return from;
        double heading = from.Heading * Math.PI / 180;
        double turned = heading + way * cells / Radius;
        // The circle's centre lies a radius to the side it turns to.
        double cx = from.X + way * Math.Cos(heading) * Radius, cz = from.Z - way * Math.Sin(heading) * Radius;
        return new FlightPose(cx - way * Math.Cos(turned) * Radius, cz + way * Math.Sin(turned) * Radius, FlightPathRule.Normalise(turned * 180 / Math.PI));
    }

    /// <summary>Whether the way onto the line keeps inside these bounds.</summary>
    public bool Inside(FlightBounds bounds)
    {
        for (double s = 0; s < Length; s += 1)
        {
            FlightPose p = At(s);
            if (!bounds.Contains(p.X, p.Z)) return false;
        }
        FlightPose end = At(Length);
        return bounds.Contains(end.X, end.Z);
    }
}

/// <summary>
/// Flying an attack run (AR9 to AR12; Framework's flight over a map): the way onto the line, steering along it, and when a weapon may leave.
/// The preview draws this path and the aircraft flies it, from the same figures. Game-free and tested.
/// </summary>
public static class AttackRunRule
{
    /// <summary>How much wider than her tightest turn she joins, so that small errors can still be steered out (authored).</summary>
    public const double RadiusMargin = 1.2;

    /// <summary>The step the run's direction is tried in, and a press of a rotate key turns it by, degrees (AR2).</summary>
    public const double HeadingStep = 15;

    /// <summary>How far ahead along the path she steers for, as seconds at her speed, and never less than a cell (authored).</summary>
    const double LookSeconds = 0.25;

    public static double JoinRadius(double speed, double turnDegreesPerSecond) => OrbitRule.TightestRadius(speed, turnDegreesPerSecond) * RadiusMargin;

    /// <summary>
    /// The way from where she is onto the line: the shortest that keeps inside the map, or, where every such way is longer by a full circle or
    /// more, or there is none, the shortest of all, over the map's edge (AR9).
    /// </summary>
    public static RunPath Join(FlightPose from, FlightPose onto, double radius, FlightBounds bounds)
    {
        RunPath? best = null, inside = null;
        foreach (RunPath path in Ways(from, onto, radius))
        {
            if (best == null || path.Length < best.Value.Length) best = path;
            if ((inside == null || path.Length < inside.Value.Length) && path.Inside(bounds)) inside = path;
        }
        // Turning the same way twice always has an answer, so there is always a best.
        if (inside != null && inside.Value.Length <= best!.Value.Length + 2 * Math.PI * radius) return inside.Value;
        return best!.Value;
    }

    /// <summary>Every turn-straight-turn way between two poses at this radius (L. E. Dubins, 1957: the shortest path at a bounded turn).</summary>
    public static IEnumerable<RunPath> Ways(FlightPose from, FlightPose onto, double radius)
    {
        double dx = onto.X - from.X, dz = onto.Z - from.Z;
        double d = Math.Sqrt(dx * dx + dz * dz) / radius;
        double line = d < 1e-9 ? 0 : Math.Atan2(dz, dx);
        // Headings as angles anticlockwise from the way between the two points.
        double a = Mod(Math.PI / 2 - from.Heading * Math.PI / 180 - line), b = Mod(Math.PI / 2 - onto.Heading * Math.PI / 180 - line);
        double sa = Math.Sin(a), sb = Math.Sin(b), ca = Math.Cos(a), cb = Math.Cos(b), c = Math.Cos(a - b);

        RunPath Way(int first, double t, double p, int last, double q) =>
            new(from, radius, first, Mod(t) * radius, p * radius, last, Mod(q) * radius);

        double square = 2 + d * d - 2 * c + 2 * d * (sa - sb);
        if (square >= 0)
        {
            double way = Math.Atan2(cb - ca, d + sa - sb);
            yield return Way(-1, way - a, Math.Sqrt(square), -1, b - way);
        }
        square = 2 + d * d - 2 * c + 2 * d * (sb - sa);
        if (square >= 0)
        {
            double way = Math.Atan2(ca - cb, d - sa + sb);
            yield return Way(1, a - way, Math.Sqrt(square), 1, way - b);
        }
        square = d * d - 2 + 2 * c + 2 * d * (sa + sb);
        if (square >= 0)
        {
            double p = Math.Sqrt(square), way = Math.Atan2(-ca - cb, d + sa + sb) - Math.Atan2(-2, p);
            yield return Way(-1, way - a, p, 1, way - b);
        }
        square = d * d - 2 + 2 * c - 2 * d * (sa + sb);
        if (square >= 0)
        {
            double p = Math.Sqrt(square), way = Math.Atan2(ca + cb, d - sa - sb) - Math.Atan2(2, p);
            yield return Way(1, a - way, p, -1, b - way);
        }
    }

    /// <summary>An angle brought into one turn, with a hair short of a whole turn read as none.</summary>
    static double Mod(double angle)
    {
        double m = angle % (2 * Math.PI);
        if (m < 0) m += 2 * Math.PI;
        return m > 2 * Math.PI - 1e-9 ? 0 : m;
    }

    /// <summary>
    /// The direction she can join soonest (AR2), tried every <see cref="HeadingStep"/> degrees: the run starts at this point and she must be
    /// on the line so many cells before it. The first of equals wins.
    /// </summary>
    public static double SoonestHeading(FlightPose from, double startX, double startZ, double leadCells, double radius, FlightBounds bounds)
    {
        double best = 0, least = double.PositiveInfinity;
        for (double heading = 0; heading < 360; heading += HeadingStep)
        {
            double length = Join(from, new FlightPose(startX, startZ, heading).Ahead(-leadCells), radius, bounds).Length;
            if (length >= least - 1e-6) continue;
            (best, least) = (heading, length);
        }
        return best;
    }

    /// <summary>
    /// One step of steering along the path: how far along she is now, looked for a little way on from where she was, and the heading she turns
    /// to within what her turn allows. A push off the line is steered out, not jumped (AR39 builds on this).
    /// </summary>
    public static (double Along, double Heading) Steer(RunPath path, double along, FlightPose now, double speed, double maxTurn)
    {
        double nearest = along, least = double.PositiveInfinity;
        for (double s = along; s <= along + 2; s += 0.05)
        {
            FlightPose p = path.At(s);
            double off = (p.X - now.X) * (p.X - now.X) + (p.Z - now.Z) * (p.Z - now.Z);
            if (off >= least) continue;
            (nearest, least) = (s, off);
        }
        FlightPose aim = path.At(nearest + Math.Max(1, speed * LookSeconds));
        double wanted = FlightPathRule.HeadingTo(aim.X - now.X, aim.Z - now.Z, now.Heading);
        return (nearest, FlightPathRule.TurnToward(now.Heading, wanted, maxTurn));
    }

    /// <summary>Where a point lies from the line's start: cells along it, and cells to its right (left where negative).</summary>
    public static (double Along, double Aside) OnLine(FlightPose line, double x, double z)
    {
        double rad = line.Heading * Math.PI / 180, dx = x - line.X, dz = z - line.Z;
        return (dx * Math.Sin(rad) + dz * Math.Cos(rad), dx * Math.Cos(rad) - dz * Math.Sin(rad));
    }

    /// <summary>Whether a weapon may fire (AR10): within so many degrees of the line's heading and so many cells of it to either side.</summary>
    public static bool MayFire(FlightPose line, FlightPose now, double maxDegreesOff, double maxCellsAside) =>
        Math.Abs(FlightPathRule.Turn(now.Heading, line.Heading)) <= maxDegreesOff && Math.Abs(OnLine(line, now.X, now.Z).Aside) <= maxCellsAside;

    /// <summary>
    /// Whether a gun that turns is held for its run now (AR42): from her last turn, when nothing but the line is left to fly, until the last
    /// round is due. Before and after it is the crew's own.
    /// </summary>
    public static bool GunHeld(RunPath path, double along, double lastRoundAlong) => along >= path.First + path.Straight && along < lastRoundAlong;

    /// <summary>Whether a gun that turns points ahead of her closely enough to fire down the line.</summary>
    public static bool GunAhead(double gunHeading, double heading, double maxDegreesOff) =>
        Math.Abs(FlightPathRule.Turn(gunHeading, heading)) <= maxDegreesOff;

    /// <summary>Whether the next aircraft on one run may start its way in (AR8): the one ahead is off the line, and a gap gone, before this one
    /// reaches it.</summary>
    public static bool MayFollow(double aheadClearsInSeconds, double onLineInSeconds, double gapSeconds) => onLineInSeconds >= aheadClearsInSeconds + gapSeconds;

    /// <summary>The fuel a stretch of flight burns: its cells at a speed, at so much a second.</summary>
    public static double Fuel(double cells, double speed, double perSecond) => speed <= 0 ? 0 : Math.Max(0, cells) / speed * Math.Max(0, perSecond);
}

/// <summary>What one gun pass fires: its rounds, the line they are spread over, cells, and how far to each side of it they land in the dark with no
/// night sight (0 with one, and by day).</summary>
public readonly record struct GunLinePlan(int Rounds, double Length, double Wide = 0)
{
    /// <summary>How far along the line a round lands: evenly spread (AR19).</summary>
    public double RoundAt(int round) => Rounds <= 0 ? 0 : (round + 0.5) * Length / Rounds;

    /// <summary>How far to the right of the line a round lands (left where negative): on it, but for the dark (AR48).</summary>
    public double RoundAside(int round) => DarkAimRule.RoundAside(round, Wide);

    /// <summary>How many rounds are due once her guns' aim point is this far along the line.</summary>
    public int Due(double aimAlong) => Length <= 0 ? 0 : Math.Clamp((int)Math.Floor(aimAlong * Rounds / Length + 0.5), 0, Rounds);
}

/// <summary>
/// The gun line (AR19; docs/development/aircraft-attack-runs.md): guns that point ahead of her and down, walked along a line at her speed.
/// The preview and the firing both read these. Game-free and tested.
/// </summary>
public static class GunLineRule
{
    /// <summary>
    /// A pass's rounds and length: as many rounds as a pass may use and the gun holds, laid so many to a cell, never closer together than the
    /// gun fires at her speed, and never longer than the kind allows (the rounds beyond that stay aboard).
    /// </summary>
    public static GunLinePlan Plan(int aboard, int roundsAPass, double roundsPerCell, double roundsPerSecond, double speed, double longest)
    {
        // A line shorter than a cell is no line: nothing is fired.
        if (speed <= 0 || roundsPerCell <= 0 || roundsPerSecond <= 0 || longest < 1) return default;
        double perCell = Math.Min(roundsPerCell, roundsPerSecond / speed);
        int rounds = Math.Min(Math.Min(aboard, roundsAPass), (int)Math.Floor(longest * perCell + 1e-6));
        return rounds <= 0 ? default : new GunLinePlan(rounds, Math.Clamp(rounds / perCell, 1, longest));
    }

    /// <summary>How steeply her guns point down, degrees: her height over how far ahead they aim.</summary>
    public static double DiveDegrees(double heightCells, double aimAheadCells) => Math.Atan2(heightCells, aimAheadCells) * 180 / Math.PI;

    /// <summary>How far behind a wall the ground is out of her guns' reach, cells: the wall's height over the slope the shells come down.</summary>
    public static double ShadeCells(double wallHeightCells, double heightCells, double aimAheadCells) =>
        heightCells <= 0 ? aimAheadCells : Math.Min(aimAheadCells, wallHeightCells * aimAheadCells / heightCells);

    /// <summary>
    /// Where a shell meets a wall before the ground, as cells short of where it was aimed; 0 when nothing stands in its way. Asked from the far
    /// end of the shade inwards, as the shell flies. <paramref name="wallAt"/> says whether a wall stands so many cells short.
    /// </summary>
    public static double StoppedShort(double shadeCells, Func<double, bool> wallAt)
    {
        for (double back = shadeCells; back >= 0.5; back -= 0.25)
        {
            if (wallAt(back)) return back;
        }
        return 0;
    }

    /// <summary>
    /// The angle to fire at to land a shell so far away on the ground from this height, radians, below level where negative: the straight line
    /// down, less what the shell drops on the way.
    /// </summary>
    public static double ShotAngle(double distance, double height, double speed, double gravity)
    {
        double angle = -Math.Atan2(height, distance);
        for (int i = 0; i < 6; i++)
        {
            double seconds = distance / (speed * Math.Cos(angle));
            angle = -Math.Atan2(height - gravity * seconds * seconds / 2, distance);
        }
        return angle;
    }
}
