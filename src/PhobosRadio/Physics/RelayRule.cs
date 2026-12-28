using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>
/// A radio relay chain, game-free (Radio 0.22.0; the relay design of radio-autonomy, docs/development/radio-advice-and-relays.md, built
/// ahead by road-work-three): every hop is its own link, decided by the one link budget, and <b>a chain is as good as its worst hop</b>.
/// The best chain from a start to any target, through relays, in at most a set number of hops, is the one whose worst hop has the most
/// to spare. Nodes are numbers; the caller says which are targets, which may pass a call on, and what each hop has to spare (null where
/// there is no link). Small by design: a handful of nodes and three hops, so a plain search by hop count is enough.
/// </summary>
public static class RelayRule
{
    /// <summary>The best chain found: whether any reaches a target, its worst hop's margin, and the nodes from the start to the target.</summary>
    public readonly record struct Chain(bool Found, double WorstMarginDb, IReadOnlyList<int> Path)
    {
        /// <summary>How many relays the call passes through: the nodes between the start and the target.</summary>
        public int Relays => Found ? Math.Max(0, Path.Count - 2) : 0;
    }

    public static readonly Chain None = new(false, double.NegativeInfinity, Array.Empty<int>());

    /// <summary>
    /// The chain from <paramref name="start"/> to any target in at most <paramref name="maxHops"/> hops whose worst hop has the most to spare.
    /// A target is never passed through; a node that cannot relay is never passed through. Each hop is asked at most once.
    /// </summary>
    public static Chain Best(int nodes, int start, Func<int, bool> isTarget, Func<int, bool> canRelay, Func<int, int, double?> hop, int maxHops)
    {
        if (nodes <= 0 || start < 0 || start >= nodes || maxHops <= 0) return None;
        return Search(nodes, start, isTarget, canRelay, Once(nodes, hop), maxHops);
    }

    /// <summary>The most pairs a table of hops is given room for at its making: past it the table grows as it fills, as before.</summary>
    const int MostPairsAtOnce = 4096;

    /// <summary>
    /// A hop that is asked once and then remembered, either way round. The table has room for every pair from the start (Radio 0.580.0):
    /// it grew a step at a time before, and that growing was most of what a search cost beside its hops.
    /// </summary>
    static Func<int, int, double?> Once(int nodes, Func<int, int, double?> hop)
    {
        var asked = new Dictionary<(int, int), double?>((int)Math.Min((long)nodes * (nodes - 1) / 2, MostPairsAtOnce));
        return (a, b) =>
        {
            var key = a < b ? (a, b) : (b, a);
            if (!asked.TryGetValue(key, out var margin)) asked[key] = margin = hop(a, b);
            return margin;
        };
    }

    /// <summary>The search itself. <paramref name="Hop"/> must remember its answers (<see cref="Once"/>): it is asked for a pair many times.</summary>
    static Chain Search(int nodes, int start, Func<int, bool> isTarget, Func<int, bool> canRelay, Func<int, int, double?> Hop, int maxHops)
    {
        if (nodes <= 0 || start < 0 || start >= nodes || maxHops <= 0) return None;
        // One layer a hop count: worst[k][n] is the best worst-hop margin reaching n in exactly k hops, came[k][n] the node before it, so a
        // chain read back from layer k is always k hops, never more.
        var worst = new double[maxHops + 1][];
        var came = new int[maxHops + 1][];
        for (var k = 0; k <= maxHops; k++)
        {
            worst[k] = new double[nodes];
            came[k] = new int[nodes];
            for (var i = 0; i < nodes; i++)
            {
                worst[k][i] = double.NegativeInfinity;
                came[k][i] = -1;
            }
        }
        worst[0][start] = double.PositiveInfinity;
        for (var k = 1; k <= maxHops; k++)
        {
            for (var from = 0; from < nodes; from++)
            {
                if (double.IsNegativeInfinity(worst[k - 1][from])) continue;
                if (from != start && (isTarget(from) || !canRelay(from))) continue;
                for (var to = 0; to < nodes; to++)
                {
                    if (to == from || to == start) continue;
                    if (Hop(from, to) is not { } margin) continue;
                    var chain = Math.Min(worst[k - 1][from], margin);
                    if (chain <= worst[k][to]) continue;
                    worst[k][to] = chain;
                    came[k][to] = from;
                }
            }
        }
        int bestNode = -1, bestHops = -1;
        for (var k = 1; k <= maxHops; k++)
        {
            for (var i = 0; i < nodes; i++)
            {
                if (i == start || !isTarget(i) || double.IsNegativeInfinity(worst[k][i])) continue;
                // The most to spare wins; between equals, the fewer hops.
                if (bestNode < 0 || worst[k][i] > worst[bestHops][bestNode]) (bestNode, bestHops) = (i, k);
            }
        }
        if (bestNode < 0) return None;
        var path = new List<int>();
        for (int n = bestNode, k = bestHops; k >= 0 && n >= 0; n = came[k][n], k--) path.Insert(0, n);
        return new Chain(true, worst[bestHops][bestNode], path);
    }

    /// <summary>
    /// The best chain with the relays' classes breaking ties (Radio 0.125.0; the owner's answer of 1 Dec 2026 on the Decisions page, "Class
    /// breaks ties"): the best chain over every relay first; then, class by class from the lowest (fixed kit before vehicles), the best
    /// chain through relays of that class or lower, used if its worst hop is within <paramref name="tieDb"/> of the best's. So a fixed mast
    /// is preferred where it costs little, and a call is never made much worse for it. Each hop is still asked at most once, across the
    /// passes: the extra passes cost a search over margins already known, not another link sum.
    /// </summary>
    public static Chain BestByClass(int nodes, int start, Func<int, bool> isTarget, Func<int, bool> canRelay, Func<int, int, double?> hop, int maxHops,
        Func<int, int> classOf, double tieDb)
    {
        // One table for every pass (Radio 0.580.0: each pass kept a second of its own on top of this one).
        Func<int, int, double?> Hop = Once(Math.Max(nodes, 0), hop);
        Chain best = Search(nodes, start, isTarget, canRelay, Hop, maxHops);
        if (!best.Found || best.Relays == 0) return best;
        var used = 0;
        for (var i = 1; i < best.Path.Count - 1; i++) used = Math.Max(used, classOf(best.Path[i]));
        var lower = new SortedSet<int>();
        for (var i = 0; i < nodes; i++)
        {
            if (i == start || isTarget(i) || !canRelay(i)) continue;
            var c = classOf(i);
            if (c < used) lower.Add(c);
        }
        foreach (var c in lower)
        {
            var chain = Search(nodes, start, isTarget, i => canRelay(i) && classOf(i) <= c, Hop, maxHops);
            if (chain.Found && chain.WorstMarginDb >= best.WorstMarginDb - tieDb) return chain;
        }
        return best;
    }
}
