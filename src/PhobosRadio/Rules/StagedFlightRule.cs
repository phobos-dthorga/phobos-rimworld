using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How long a flight in stages has left (Framework 0.759.0; docs/development/strategic-submarine-tubes.md, TB25). A flight is a path of known length
/// flown in stages, each ending at a distance along it and holding one steady acceleration (none, speeding up or slowing down) until it ends, as
/// another mod's missiles fly (InterRim Ballistic Missile's: a boost, a coast and a fall). From where it is and how fast it goes now, the sums
/// of steady acceleration give the time to each stage's end in turn, so a missile defence knows when a warhead with no fixed arrival time will
/// come down. Exact for a flight that keeps to its stages; it answers null where the flight would stop short (a stage that slows it to a halt,
/// or stages that end before the path does). Game-free: the units are the caller's, any length and any time step.
/// </summary>
public static class StagedFlightRule
{
    /// <summary>Time steps left before a flight now <paramref name="travelled"/> along its path at <paramref name="speed"/>, in stage
    /// <paramref name="stage"/>, reaches <paramref name="total"/>; stage i ends at <paramref name="stageEnds"/>[i] with acceleration
    /// <paramref name="accelerations"/>[i]. Null when it never arrives. 0 when it is already there.</summary>
    public static double? StepsLeft(double travelled, double speed, int stage, double[] stageEnds, double[] accelerations, double total)
    {
        if (travelled >= total) return 0.0;
        if (stageEnds == null || accelerations == null) return null;
        double time = 0.0, at = travelled, v = Math.Max(0.0, speed);
        int count = Math.Min(stageEnds.Length, accelerations.Length);
        for (int i = Math.Max(0, stage); i < count; i++)
        {
            double end = Math.Min(stageEnds[i], total);
            double distance = end - at;
            if (distance <= 0.0) continue;
            double a = accelerations[i];
            double? t = TimeToCover(distance, v, a);
            if (t == null) return null;
            time += t.Value;
            v = Math.Max(0.0, v + a * t.Value);
            at = end;
            if (at >= total) return time;
        }
        return at >= total ? time : null;
    }

    /// <summary>Time to cover <paramref name="distance"/> from <paramref name="speed"/> at a steady <paramref name="acceleration"/>; null when it
    /// halts first.</summary>
    public static double? TimeToCover(double distance, double speed, double acceleration)
    {
        if (distance <= 0.0) return 0.0;
        if (acceleration == 0.0) return speed > 0.0 ? distance / speed : null;
        double root = speed * speed + 2.0 * acceleration * distance;
        if (root < 0.0) return null;
        double t = (-speed + Math.Sqrt(root)) / acceleration;
        return t > 0.0 ? t : null;
    }
}
