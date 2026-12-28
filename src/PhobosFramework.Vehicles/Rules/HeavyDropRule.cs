using System;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// The fall of a bomb of tonnes from an aircraft's ramp (RB14 to RB18; docs/development/ramp-bombs.md): how long it takes on the map, how far the wind
/// carries it, where the crew let it go for that, and how far off it lands when the wind has changed since they read it. It is drawn out by a parachute
/// that takes her speed off it, so it has no forward throw, as our other parachute loads have none. Nothing is rolled: it misses by the wind alone.
/// Game-free and tested.
/// </summary>
public static class HeavyDropRule
{
    /// <summary>One knot in metres a second (a nautical mile is 1,852 m).</summary>
    public const double MetresPerSecondPerKnot = 1852.0 / 3600;

    /// <summary>The fall on the map: the real one at the share of real time every parachute load of ours takes.</summary>
    public static double MapSeconds(double realSeconds) => Math.Max(0, realSeconds) * ParachuteRule.MapDescentTimeShare;

    /// <summary>How far a steady wind carries it over the whole fall, cells: the real drift, at the share of it a map shows for a parachute load.</summary>
    /// <param name="windTaken">The share of the wind's speed so heavy a thing takes on as it falls (authored).</param>
    public static double DriftCells(double knots, double realSeconds, double windTaken, double metresPerCell) => metresPerCell <= 0 ? 0
        : Math.Max(0, knots) * MetresPerSecondPerKnot * Math.Max(0, realSeconds) * Math.Clamp(windTaken, 0, 1) * ParachuteRule.MapDriftShare / metresPerCell;

    /// <summary>A way over the ground (east, north) as seen from a line: along it, and to its right.</summary>
    public static (double Along, double Aside) FromLine(double east, double north, double heading) =>
        AttackRunRule.OnLine(new FlightPose(0, 0, heading), east, north);

    /// <summary>Where on the line she is as it leaves, so that it leaves its place aboard that far upwind of the mark.</summary>
    public static double Leaves(double driftAlong, double placeAlong) => -driftAlong - placeAlong;

    /// <summary>How far to the side of the line through the mark she flies, for the same reason.</summary>
    public static double FliesAside(double driftAside) => -driftAside;

    /// <summary>
    /// Where it is headed after falling a while in another wind than the crew read: moved by the difference between the two drifts, for its share of the
    /// fall. In the wind they read it stays on the mark.
    /// </summary>
    public static (double X, double Z) Blown(double x, double z, double nowEast, double nowNorth, double readEast, double readNorth, double seconds, double fallSeconds)
    {
        double share = fallSeconds <= 0 ? 0 : Math.Clamp(seconds / fallSeconds, 0, 1);
        return (x + (nowEast - readEast) * share, z + (nowNorth - readNorth) * share);
    }

    /// <summary>One that steers itself, moved back toward its mark by at most so far.</summary>
    public static (double X, double Z) Steered(double x, double z, double markX, double markZ, double most)
    {
        double dx = markX - x, dz = markZ - z, off = Math.Sqrt(dx * dx + dz * dz);
        return off <= most || off <= 0 ? (markX, markZ) : (x + dx / off * most, z + dz / off * most);
    }

    /// <summary>
    /// The furthest a turning wind can take it from its mark, cells: the wind turning all one way, at the most it turns in a step, from the reading until it
    /// bursts, and all of the fall spent in the wind of the end. A wind that also grows stronger can take it a little further.
    /// </summary>
    public static double MostStray(double driftCells, double seconds, double stepDegrees, double stepSeconds)
    {
        if (driftCells <= 0 || seconds <= 0 || stepSeconds <= 0) return 0;
        double turn = Math.Min(180, stepDegrees * Math.Ceiling(seconds / stepSeconds));
        return 2 * driftCells * Math.Sin(turn / 2 * Math.PI / 180);
    }
}
