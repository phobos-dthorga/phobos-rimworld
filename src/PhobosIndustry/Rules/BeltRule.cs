using System;
using System.Collections.Generic;

namespace Phobos.Industry.Rules;

/// <summary>One tile of a belt across the world map: its two ends, how steep the steeper of them is, and what it has carried in the time being worked out.</summary>
public sealed class BeltSpan
{
    public int A;
    public int B;
    /// <summary>0 flat, 1 small hills, 2 large hills, 3 mountains.</summary>
    public int Steep;
    /// <summary>In kilograms.</summary>
    public double Carried;
}

/// <summary>
/// What a conveyor across the world map carries (D'thorga Industry 0.17.0; docs/development/world/open-cut.md, HM384 and HM385). Game-free, with tests. The steepest tile of a belt decides how much gets
/// over all of it: coal slides back on a slope, so a belt over hills runs thinner. No chance anywhere, and nothing is lost on the way.
/// </summary>
public static class BeltRule
{
    /// <summary>The part of a flat belt's load that one over such ground carries; the last figure stands for all that is steeper.</summary>
    public static double Share(int steep, IReadOnlyList<float> shares) => shares.Count == 0 ? 1.0 : Math.Clamp(shares[Math.Clamp(steep, 0, shares.Count - 1)], 0.0, 1.0);

    /// <summary>What a belt over all of these carries in a day.</summary>
    public static double PerDay(double flat, IEnumerable<int> steeps, IReadOnlyList<float> shares)
    {
        double least = 1.0;
        foreach (int steep in steeps) least = Math.Min(least, Share(steep, shares));
        return flat * least;
    }

    /// <summary>The shortest way along these from one node to every other they join: for each node, the spans on the way, the first at <paramref name="from"/>.</summary>
    public static Dictionary<int, List<BeltSpan>> Ways(int from, IReadOnlyList<BeltSpan> spans)
    {
        var ways = new Dictionary<int, List<BeltSpan>> { [from] = new() };
        var next = new Queue<int>();
        next.Enqueue(from);
        while (next.Count > 0)
        {
            int at = next.Dequeue();
            foreach (BeltSpan span in spans)
            {
                if (span.A != at && span.B != at) continue;
                int other = span.A == at ? span.B : span.A;
                if (ways.ContainsKey(other)) continue;
                ways[other] = new List<BeltSpan>(ways[at]) { span };
                next.Enqueue(other);
            }
        }
        return ways;
    }

    /// <summary>What still fits on a way in these hours, beside what its tiles have carried for others already.</summary>
    public static double Free(IReadOnlyList<BeltSpan> way, double flat, IReadOnlyList<float> shares, double hours)
    {
        double free = double.PositiveInfinity;
        foreach (BeltSpan span in way) free = Math.Min(free, flat * Share(span.Steep, shares) * hours / 24.0 - span.Carried);
        return way.Count == 0 ? 0.0 : Math.Max(0.0, free);
    }
}
