using System;

namespace Phobos.Radio.Physics;

/// <summary>What one side of an HF link brings on a band at its very best, over all its antennas: what it sends (power, gain, less the cable) in dBm,
/// what it adds on receive in dB, and its quietest receiver's floor in dBm in one hertz.</summary>
public readonly record struct HfSide(double SendDbm, double HearDb, double FloorDbmPerHz)
{
    /// <summary>The better of two in every figure: never worse than either.</summary>
    public HfSide BestWith(HfSide other) =>
        new(Math.Max(SendDbm, other.SendDbm), Math.Max(HearDb, other.HearDb), Math.Min(FloorDbmPerHz, other.FloorDbmPerHz));
}

/// <summary>
/// The search for the best far place on HF (Radio 0.137.0; docs/development/radio-hf-planet.md): most of a planet's towns are nowhere near
/// the best, and a cheap figure says so before any antenna is weighed. A place's <see cref="BoundDb"/> is the most any antenna could have to
/// spare there; the places are weighed in full from the highest bound down, until a bound is no better than what was found. So the answer is
/// the one weighing every antenna at every place would give, for a few places' work. Game-free.
/// </summary>
public static class HfSearchRule
{
    /// <summary>The most the ground under an antenna adds toward any angle: a flat wire's two rays in step (<see cref="Skywave.ElevationDb"/>).</summary>
    public const double MostElevationDb = 6.0206;

    /// <summary>
    /// The most a link on one band could have to spare: the worse of the two directions, as a link is two-way, with both antennas' ground
    /// adding all it can. <paramref name="lossDb"/> is the path's between isotropic antennas, <paramref name="needDb"/> what the easiest mode
    /// to copy needs over the noise in one hertz (<see cref="NeedDb"/>).
    /// </summary>
    public static double BoundDb(in HfSide ours, in HfSide theirs, double lossDb, double needDb)
    {
        double path = 2 * MostElevationDb - lossDb - needDb;
        double there = ours.SendDbm + theirs.HearDb - theirs.FloorDbmPerHz + path;
        double back = theirs.SendDbm + ours.HearDb - ours.FloorDbmPerHz + path;
        return Math.Min(there, back);
    }

    /// <summary>What a mode needs over the noise in one hertz, in dB: its signal to noise in its own bandwidth, and that bandwidth's noise.</summary>
    public static double NeedDb(double bandwidthHz, double requiredSnrDb) => requiredSnrDb + 10 * Math.Log10(Math.Max(1, bandwidthHz));

    /// <summary>
    /// The place with the most to spare, or -1 with none: <paramref name="weigh"/> is asked from the highest bound down and stops as soon as
    /// no bound left can beat the best found or reach <paramref name="least"/>. <paramref name="weigh"/> gives null where there is no link.
    /// </summary>
    public static int Best(ReadOnlySpan<double> bounds, double least, Func<int, double?> weigh, out double margin, out int weighed)
    {
        var walk = new Walk(bounds, least);
        while (walk.Next(out int place)) walk.Found(place, weigh(place));
        margin = walk.Margin;
        weighed = walk.Weighed;
        return walk.Best;
    }

    /// <summary>
    /// The same search, a place at a time (Radio 0.580.0), for a caller that spreads the weighing over several ticks: <see cref="Next"/> names the
    /// place to weigh, from the highest bound down, and <see cref="Found"/> takes what weighing it gave. <see cref="Best"/> above is this, run
    /// to its end at once, so the two can never give different answers.
    /// </summary>
    public sealed class Walk
    {
        readonly int[] order;
        readonly double[] keys;
        readonly double least;
        int next;

        /// <summary>The most to spare found so far; negative infinity with none.</summary>
        public double Margin { get; private set; } = double.NegativeInfinity;

        /// <summary>The place with the most to spare so far, or -1 with none.</summary>
        public int Best { get; private set; } = -1;

        /// <summary>How many places were weighed in full.</summary>
        public int Weighed { get; private set; }

        public Walk(ReadOnlySpan<double> bounds, double least)
        {
            this.least = least;
            order = new int[bounds.Length];
            keys = new double[bounds.Length];
            for (int i = 0; i < bounds.Length; i++)
            {
                order[i] = i;
                keys[i] = -bounds[i];
            }
            Array.Sort(keys, order);
        }

        /// <summary>The next place to weigh; false once no bound left can beat the best found or reach the least asked for.</summary>
        public bool Next(out int place)
        {
            place = -1;
            if (next >= order.Length) return false;
            double bound = -keys[next];
            if (double.IsNaN(bound) || double.IsNegativeInfinity(bound) || bound < least || bound <= Margin)
            {
                next = order.Length;
                return false;
            }
            place = order[next++];
            Weighed++;
            return true;
        }

        /// <summary>What weighing a place gave: null where there is no link.</summary>
        public void Found(int place, double? margin)
        {
            if (margin is not { } found || found < least || found <= Margin) return;
            Margin = found;
            Best = place;
        }
    }
}
