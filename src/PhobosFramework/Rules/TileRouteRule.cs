using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// The cheapest way between two places of a net, such as the tiles of a world (Framework 0.455.0). <paramref name="guess"/> must never be more than the true cost still to go. Game-free.
/// </summary>
public static class TileRouteRule
{
    /// <summary>The places from the first to the last, both among them, or null where there is no way or it takes more than <paramref name="mostLooked"/> places to find it.</summary>
    public static List<int>? Find(int from, int to, Func<int, IEnumerable<int>> beside, Func<int, double> costToEnter, Func<int, double> guess, int mostLooked = 20000)
    {
        if (from == to) return new List<int> { from };
        var cost = new Dictionary<int, double> { [from] = 0 };
        var came = new Dictionary<int, int>();
        var done = new HashSet<int>();
        var open = new SortedSet<(double Total, int Place)> { (guess(from), from) };
        while (open.Count > 0 && done.Count < mostLooked)
        {
            (double total, int place) = open.Min;
            open.Remove((total, place));
            if (!done.Add(place)) continue;
            if (place == to)
            {
                var way = new List<int> { to };
                while (came.TryGetValue(way[way.Count - 1], out int before)) way.Add(before);
                way.Reverse();
                return way;
            }
            foreach (int next in beside(place))
            {
                if (done.Contains(next)) continue;
                double step = costToEnter(next);
                if (double.IsInfinity(step) || double.IsNaN(step)) continue;
                double there = cost[place] + Math.Max(0, step);
                if (cost.TryGetValue(next, out double known) && known <= there) continue;
                cost[next] = there;
                came[next] = place;
                open.Add((there + guess(next), next));
            }
        }
        return null;
    }
}
