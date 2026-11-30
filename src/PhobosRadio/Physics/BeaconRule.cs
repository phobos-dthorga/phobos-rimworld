using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>
/// The beacon chain's rules (Radio 0.112.0; docs/development/radio-hf-upgrades.md, "Beacons round the world", the owner's cards of 30 Nov
/// 2026). Real basis, read 30 Nov 2026 at ncdxf.org/beacon: the NCDXF/IARU International Beacon Project's beacons send their callsign and
/// then four one-second dashes at 100 W, 10 W, 1 W and 100 mW, on 14.100, 18.110, 21.150, 24.930 and 28.200 MHz, each band once every
/// three minutes; its schedule lists 18 beacons. So the weakest dash a listener still hears says how good the path is. Game-free, so it is
/// tested.
/// </summary>
public static class BeaconRule
{
    /// <summary>The dashes' powers, strongest first, in watts (ncdxf.org).</summary>
    public static readonly double[] StepsWatts = { 100, 10, 1, 0.1 };

    /// <summary>
    /// The weakest step heard, in watts, or null when not even the strongest is: each step is its power's ratio below the strongest in dB, and
    /// a step is heard while the margin left at it is at least <paramref name="neededDb"/>. <paramref name="marginAtStrongestDb"/> is the
    /// link's margin with the beacon sending at the first step.
    /// </summary>
    public static double? WeakestHeardWatts(double marginAtStrongestDb, double neededDb, IReadOnlyList<double>? steps = null)
    {
        steps ??= StepsWatts;
        if (steps.Count == 0 || double.IsNaN(marginAtStrongestDb)) return null;
        double? heard = null;
        foreach (double watts in steps)
        {
            double margin = marginAtStrongestDb - 10 * Math.Log10(steps[0] / watts);
            if (margin < neededDb) break;
            heard = watts;
        }
        return heard;
    }

    /// <summary>
    /// A chain spread round the planet (farthest-point sampling): from the places already <paramref name="chosen"/> (or, with none,
    /// <paramref name="first"/>), each next one the place farthest from every one chosen, until <paramref name="count"/> are or none is left.
    /// Points are on the sphere as unit vectors; the distance compared is straight-line, which orders as the great circle does. Returns the
    /// chosen indices in order, the given ones first.
    /// </summary>
    public static List<int> Spread(IReadOnlyList<(double x, double y, double z)> points, IReadOnlyList<int> chosen, int count, int first)
    {
        var result = new List<int>();
        var taken = new bool[points.Count];
        foreach (int i in chosen)
            if (i >= 0 && i < points.Count && !taken[i]) { taken[i] = true; result.Add(i); }
        if (result.Count == 0 && first >= 0 && first < points.Count && count > 0) { taken[first] = true; result.Add(first); }
        if (result.Count == 0) return result;
        // Each point's distance to the nearest chosen, kept as the chain grows.
        var nearest = new double[points.Count];
        for (int i = 0; i < points.Count; i++)
        {
            nearest[i] = double.PositiveInfinity;
            foreach (int c in result) nearest[i] = Math.Min(nearest[i], Squared(points[i], points[c]));
        }
        while (result.Count < count)
        {
            int best = -1;
            for (int i = 0; i < points.Count; i++)
                if (!taken[i] && (best < 0 || nearest[i] > nearest[best])) best = i;
            if (best < 0) break;
            taken[best] = true;
            result.Add(best);
            for (int i = 0; i < points.Count; i++) nearest[i] = Math.Min(nearest[i], Squared(points[i], points[best]));
        }
        return result;
    }

    static double Squared((double x, double y, double z) a, (double x, double y, double z) b) =>
        (a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y) + (a.z - b.z) * (a.z - b.z);
}
