using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>One stretch of a pipe across the world map. What moves through it is written by <see cref="PipeLineRule.Solve"/>.</summary>
public sealed class PipeSpan
{
    public int A;
    public int B;
    /// <summary>Whether a pump on the way stands here: the pressure begins anew after it.</summary>
    public bool Pump;
    /// <summary>What is in it, and what it holds when full. A new pipe is filled before anything comes out at its far end.</summary>
    public double Held;
    public double Holds;
    /// <summary>What was pumped into it in the time worked out.</summary>
    public double Flow;
    internal double Used;
}

/// <summary>A place on a pipe: one that sends has so much in its tank, and one that takes has room for so much.</summary>
public sealed class PipeEnd
{
    public int Node;
    public double Units;
    /// <summary>What it sent or got.</summary>
    public double Moved;
    /// <summary>For one that takes: whether whole pipe joins it to one that sends.</summary>
    public bool Reached;
}

/// <summary>
/// What a pipe across the country carries (Framework 0.894.0; docs/development/world-lines.md, WL13). Game-free.
/// <para>What goes in comes out: a whole pipe loses nothing. Its length decides how fast it flows. By the Hazen-Williams formula the flow goes with the fall of pressure for each metre to the power of 0.54,
/// so one pump pushes less the farther it must push, and a pump on the way begins the count anew. Hills are left out (a simplification). How much a pipe of one tile carries is authored.</para>
/// </summary>
public static class PipeLineRule
{
    const double Exponent = 0.54;
    const double Least = 1e-6;

    /// <summary>What flows in a day through so many tiles with one pump behind them.</summary>
    public static double PerDay(double atOneTile, int tiles) => atOneTile * Math.Pow(Math.Max(1, tiles), -Exponent);

    /// <summary>The most tiles in a row that one pump must push through, from whether each stretch has one.</summary>
    public static int LongestPush(IEnumerable<bool> pumps)
    {
        int longest = 0, run = 0;
        foreach (bool pump in pumps)
        {
            longest = Math.Max(longest, ++run);
            if (pump) run = 0;
        }
        return longest;
    }

    /// <summary>
    /// Moves what the hours allow. Each that takes is served from the nearest that still has something. Those that share a pipe share what it can carry: first an equal part for each, the nearest first,
    /// then whatever is left. The pipe on the way is filled before anything arrives.
    /// </summary>
    public static void Solve(IReadOnlyList<PipeSpan> spans, IReadOnlyList<PipeEnd> senders, IReadOnlyList<PipeEnd> takers, double atOneTilePerDay, double hours)
    {
        var beside = new Dictionary<int, List<PipeSpan>>();
        foreach (PipeSpan span in spans)
        {
            span.Flow = span.Used = 0;
            foreach (int end in new[] { span.A, span.B })
            {
                if (!beside.TryGetValue(end, out List<PipeSpan>? list)) beside[end] = list = new List<PipeSpan>();
                list.Add(span);
            }
        }
        foreach (PipeEnd sender in senders) sender.Moved = 0;
        foreach (PipeEnd taker in takers)
        {
            taker.Moved = 0;
            taker.Reached = Way(taker.Node, beside, senders, _ => true) != null;
        }
        List<PipeEnd> asking = takers.Where(static taker => taker.Reached && taker.Units > Least)
            .OrderBy(taker => Way(taker.Node, beside, senders, _ => true)!.Value.Way.Count).ToList();
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < asking.Count; i++)
                Serve(asking[i], pass == 0 ? asking.Count - i : 1, beside, senders, atOneTilePerDay, hours);
    }

    static void Serve(PipeEnd taker, int among, Dictionary<int, List<PipeSpan>> beside, IReadOnlyList<PipeEnd> senders, double atOneTilePerDay, double hours)
    {
        // At most one go at each that sends: the nearest first, the next once that one is empty.
        for (int round = 0; round < senders.Count; round++)
        {
            double room = taker.Units - taker.Moved;
            if (room <= Least || Way(taker.Node, beside, senders, static sender => sender.Units - sender.Moved > Least) is not { } found) return;
            (PipeEnd from, List<PipeSpan> way) = found;
            double carries = PerDay(atOneTilePerDay, LongestPush(way.Select(static span => span.Pump))) * hours / 24;
            double free = 1 - way.Max(static span => span.Used);
            double most = Math.Min(from.Units - from.Moved, carries * free / among);
            if (most <= Least) return;
            double left = most;
            foreach (PipeSpan span in way)
            {
                double fills = Math.Min(left, Math.Max(0, span.Holds - span.Held));
                span.Held += fills;
                left -= fills;
            }
            double arrives = Math.Min(left, room), pumped = most - left + arrives;
            taker.Moved += arrives;
            from.Moved += pumped;
            foreach (PipeSpan span in way)
            {
                span.Flow += pumped;
                span.Used = Math.Min(1, span.Used + pumped / carries);
            }
            if (from.Units - from.Moved > Least) return;
        }
    }

    /// <summary>The nearest that will do, and the way from it, its own stretch first; null where none is joined.</summary>
    static (PipeEnd From, List<PipeSpan> Way)? Way(int to, Dictionary<int, List<PipeSpan>> beside, IReadOnlyList<PipeEnd> senders, Func<PipeEnd, bool> will)
    {
        var came = new Dictionary<int, PipeSpan>();
        var seen = new HashSet<int> { to };
        var open = new Queue<int>();
        open.Enqueue(to);
        while (open.Count > 0)
        {
            int at = open.Dequeue();
            // Not from the place itself: a home that takes from one side and sends on to the other would only fill itself.
            if (at != to && senders.FirstOrDefault(one => one.Node == at && will(one)) is { } sender)
            {
                var way = new List<PipeSpan>();
                while (at != to)
                {
                    PipeSpan span = came[at];
                    way.Add(span);
                    at = span.A == at ? span.B : span.A;
                }
                return (sender, way);
            }
            if (!beside.TryGetValue(at, out List<PipeSpan>? next)) continue;
            foreach (PipeSpan span in next)
            {
                int other = span.A == at ? span.B : span.A;
                if (!seen.Add(other)) continue;
                came[other] = span;
                open.Enqueue(other);
            }
        }
        return null;
    }
}
