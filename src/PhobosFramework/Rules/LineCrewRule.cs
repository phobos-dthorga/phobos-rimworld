using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// How much sooner a crew with machines does one stretch of a line across the world map (Framework 0.849.0; docs/development/world-lines.md, WL6). Game-free.
/// <para>The work has three steps: carrying what it takes along the way, digging, and raising or laying it in place. A machine makes one or more of them faster and leaves the rest as they
/// were, so a crew with only a truck still digs by hand, and no machine makes the whole of it as fast as its own step.</para>
/// </summary>
public static class LineCrewRule
{
    /// <summary>What several machines at one step make of it: the best in full, and half of what each further one adds, never above <paramref name="most"/>. 1 with none.</summary>
    public static double Together(IEnumerable<double> factors, double most)
    {
        double best = 1, all = 0;
        foreach (double factor in factors)
        {
            double one = Math.Max(1, factor);
            all += one - 1;
            best = Math.Max(best, one);
        }
        return Math.Min(Math.Max(1, most), best + (all - (best - 1)) / 2);
    }

    /// <summary>What a vehicle that drives makes of the carrying: how much faster it is than somebody on foot. 1 for one no faster.</summary>
    public static double Carries(double speed, double walking, double most) => walking <= 0 ? 1 : Math.Min(Math.Max(1, most), Math.Max(1, speed / walking));

    /// <summary>How many times as fast the whole goes, from each step's share of the work by hand and how much faster it is now.</summary>
    public static double SpeedUp(double[] shares, double[] factors)
    {
        (double byHand, double now) = Hours(shares, factors);
        return now <= 0 ? 1 : byHand / now;
    }

    /// <summary>The part of the crew's time one step takes now, 0 to 1: how long a machine at that step really runs.</summary>
    public static double TimeAt(int step, double[] shares, double[] factors)
    {
        (_, double now) = Hours(shares, factors);
        return now <= 0 ? 0 : Math.Max(0, shares[step]) / Math.Max(1, factors[step]) / now;
    }

    static (double ByHand, double Now) Hours(double[] shares, double[] factors)
    {
        double byHand = 0, now = 0;
        for (int i = 0; i < shares.Length; i++)
        {
            byHand += Math.Max(0, shares[i]);
            now += Math.Max(0, shares[i]) / Math.Max(1, factors[i]);
        }
        return (byHand, now);
    }
}
