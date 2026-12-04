using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>A stretch of wire between two places. Its flow and loss are written by <see cref="PowerFlowRule.Solve"/>.</summary>
public sealed class FlowSpan
{
    public int A;
    public int B;
    public double Ohms;
    /// <summary>Watts going in at its sending end, and those that turn to heat.</summary>
    public double Flow;
    public double Lost;
}

/// <summary>A place that can send power, up to so many watts.</summary>
public sealed class FlowFeeder
{
    public int Node;
    public double Most;
    /// <summary>The lowest are asked first, however far they are (Framework 0.457.0): a place that only makes power, before a home that must burn or save for it.</summary>
    public int Rank;
    /// <summary>What it sends.</summary>
    public double Sent;
}

/// <summary>A place that wants power. Those of a lower rank are served first; those of the same rank go short together.</summary>
public sealed class FlowUser
{
    public int Node;
    public double Wants;
    public int Rank;
    public double Gets;
    /// <summary>Whether any wire joins it to a feeder.</summary>
    public bool Reached;
}

/// <summary>
/// Who gets what on a network of lines (Framework 0.455.0; docs/development/remote-power.md, RP3). Each user is fed from the nearest feeder that has power left, "near" being the least ohms; the
/// rest of what it wants comes from the next nearest. Feeders of a lower rank come before all others. Branches share their wire, so what one user draws makes the others' losses larger. Where two feeders use the same stretch, each feeder's loss on
/// it is worked out for itself (a simplification). Game-free.
/// <para>Cost: one shortest-way search for each feeder, and some twenty walks over its tree for each rank of users that does not get all it wants. A hundred stretches take well under a
/// millisecond.</para>
/// </summary>
public static class PowerFlowRule
{
    const int Halvings = 24;

    sealed class Tree
    {
        public FlowFeeder Feeder = null!;
        public Dictionary<int, double> Ohms = new();
        public Dictionary<int, FlowSpan> Way = new();
        /// <summary>Its places, the farthest first.</summary>
        public List<int> Order = new();
        public Dictionary<int, double> Load = new();
        public bool Full;
    }

    public static void Solve(IReadOnlyList<FlowSpan> spans, IReadOnlyList<FlowFeeder> feeders, IReadOnlyList<FlowUser> users, double volts)
    {
        var beside = new Dictionary<int, List<FlowSpan>>();
        foreach (FlowSpan span in spans)
        {
            span.Flow = span.Lost = 0;
            foreach (int end in new[] { span.A, span.B })
            {
                if (!beside.TryGetValue(end, out List<FlowSpan>? list)) beside[end] = list = new List<FlowSpan>();
                list.Add(span);
            }
        }
        List<Tree> trees = feeders.Select(feeder => Grow(feeder, beside)).ToList();
        foreach (FlowFeeder feeder in feeders) feeder.Sent = 0;
        foreach (FlowUser user in users)
        {
            user.Gets = 0;
            user.Reached = trees.Exists(tree => tree.Ohms.ContainsKey(user.Node));
        }
        foreach (IGrouping<int, FlowUser> rank in users.Where(user => user.Reached && user.Wants > 0).GroupBy(user => user.Rank).OrderBy(group => group.Key))
        {
            // Each round, whoever still wants more asks the nearest feeder it has not asked and that has power left: so as many rounds as feeders settle it.
            var asked = new HashSet<(FlowUser, Tree)>();
            for (int round = 0; round < trees.Count; round++)
            {
                var asking = new Dictionary<Tree, List<FlowUser>>();
                foreach (FlowUser user in rank)
                {
                    if (user.Wants - user.Gets < 0.5) continue;
                    Tree? nearest = null;
                    foreach (Tree tree in trees)
                        if (!tree.Full && !asked.Contains((user, tree)) && tree.Ohms.TryGetValue(user.Node, out double ohms)
                            && (nearest == null || (tree.Feeder.Rank, ohms).CompareTo((nearest.Feeder.Rank, nearest.Ohms[user.Node])) < 0)) nearest = tree;
                    if (nearest == null) continue;
                    if (!asking.TryGetValue(nearest, out List<FlowUser>? list)) asking[nearest] = list = new List<FlowUser>();
                    list.Add(user);
                    asked.Add((user, nearest));
                }
                if (asking.Count == 0) break;
                foreach (KeyValuePair<Tree, List<FlowUser>> ask in asking) Serve(ask.Key, ask.Value, volts);
            }
        }
        foreach (Tree tree in trees) tree.Feeder.Sent = Send(tree, _ => 0, volts, write: true);
    }

    static Tree Grow(FlowFeeder feeder, Dictionary<int, List<FlowSpan>> beside)
    {
        var tree = new Tree { Feeder = feeder, Full = feeder.Most <= 0 };
        var open = new SortedSet<(double Ohms, int Node)> { (0, feeder.Node) };
        tree.Ohms[feeder.Node] = 0;
        var done = new HashSet<int>();
        while (open.Count > 0)
        {
            (double ohms, int node) = open.Min;
            open.Remove((ohms, node));
            if (!done.Add(node)) continue;
            tree.Order.Add(node);
            if (!beside.TryGetValue(node, out List<FlowSpan>? next)) continue;
            foreach (FlowSpan span in next)
            {
                int other = span.A == node ? span.B : span.A;
                double there = ohms + span.Ohms;
                if (done.Contains(other) || tree.Ohms.TryGetValue(other, out double known) && known <= there) continue;
                tree.Ohms[other] = there;
                tree.Way[other] = span;
                open.Add((there, other));
            }
        }
        tree.Order.Reverse();
        return tree;
    }

    /// <summary>Gives these users what they still want from one feeder, as far as the wire carries it to each, or the same share of that where the feeder has no more.</summary>
    static void Serve(Tree tree, List<FlowUser> users, double volts)
    {
        var more = new Dictionary<int, double>();
        double Asks(FlowUser user) => Math.Min(user.Wants - user.Gets, PowerLineRule.Carries(tree.Ohms[user.Node], volts));
        foreach (FlowUser user in users) more[user.Node] = (more.TryGetValue(user.Node, out double had) ? had : 0) + Asks(user);
        double share = 1;
        if (!(Send(tree, node => more.TryGetValue(node, out double extra) ? extra : 0, volts, write: false) <= tree.Feeder.Most))
        {
            double low = 0, high = 1;
            for (int i = 0; i < Halvings; i++)
            {
                double middle = (low + high) / 2;
                if (Send(tree, node => more.TryGetValue(node, out double extra) ? extra * middle : 0, volts, write: false) <= tree.Feeder.Most) low = middle;
                else high = middle;
            }
            share = low;
            tree.Full = true;
        }
        foreach (FlowUser user in users)
        {
            double given = Asks(user) * share;
            user.Gets += given;
            tree.Load[user.Node] = (tree.Load.TryGetValue(user.Node, out double had) ? had : 0) + given;
        }
    }

    /// <summary>What the feeder must send for its users to get what they have been given and <paramref name="extra"/> besides: added up from the far ends inwards.</summary>
    static double Send(Tree tree, Func<int, double> extra, double volts, bool write)
    {
        var through = new Dictionary<int, double>();
        foreach (int node in tree.Order)
        {
            double wanted = (through.TryGetValue(node, out double beyond) ? beyond : 0) + (tree.Load.TryGetValue(node, out double load) ? load : 0) + extra(node);
            if (!tree.Way.TryGetValue(node, out FlowSpan? span)) return wanted;
            if (wanted <= 0) continue;
            double sent = PowerLineRule.MustSend(wanted, span.Ohms, volts);
            if (write)
            {
                span.Flow += sent;
                span.Lost += sent - wanted;
            }
            int inward = span.A == node ? span.B : span.A;
            through[inward] = (through.TryGetValue(inward, out double had) ? had : 0) + sent;
        }
        return 0;
    }
}
