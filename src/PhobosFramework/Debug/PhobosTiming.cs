using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>
/// A dev-mode timing accumulator for any Phobos mod (docs/development/vehicle-health-design.md, "Performance"): wrap a piece of work
/// in <c>using (PhobosTiming.Measure("label"))</c> and a dev action reads the totals. Costs one bool test when dev mode is off (the
/// scope is an empty struct then), and a dictionary lookup and a few additions when it is on; never anything else. Nothing is
/// saved. Labels are short and stable, such as "vehicle rare tick / full".
/// </summary>
public static class PhobosTiming
{
    sealed class Entry
    {
        public long Ticks;
        public long Worst;
        public int Calls;
    }

    static readonly Dictionary<string, Entry> entries = new();
    static readonly double millisecondsPerTick = 1000.0 / Stopwatch.Frequency;

    /// <summary>Starts timing a piece of work; dispose the result to stop. Empty, and free, outside dev mode.</summary>
    public static Scope Measure(string label) => Prefs.DevMode ? new Scope(label, Stopwatch.GetTimestamp()) : default;

    // The game tick the counts began at (Framework 0.841.0, slice ms-s6): the first timed work after a reset, -1 before any.
    static int startTick = -1;
    static readonly List<Action<Dictionary<string, int>>> counters = new();

    /// <summary>
    /// Adds a counter the timing block asks at report time: it fills in how many things a label ran for ("machine look / chipper" = 2), so the
    /// block reads as the cost of one as well (Framework 0.841.0). A mod adds its own once, at start-up.
    /// </summary>
    public static void AddCounter(Action<Dictionary<string, int>> counter) => counters.Add(counter);

    static void Add(string label, long elapsed)
    {
        if (startTick < 0) startTick = GameNow.Ticks();
        if (!entries.TryGetValue(label, out Entry? entry))
        {
            entry = new Entry();
            entries[label] = entry;
        }
        entry.Ticks += elapsed;
        entry.Calls++;
        if (elapsed > entry.Worst) entry.Worst = elapsed;
    }

    public static void Reset()
    {
        entries.Clear();
        startTick = -1;
    }

    /// <summary>
    /// The whole timing block for the log, in the shape phobos-modkit's <c>timing read</c> reads (Framework 0.841.0): a first line with the game
    /// ticks it covers, a line a label, then what each counter counted. <paramref name="extra"/> is a mod's own line after them, or null.
    /// </summary>
    public static string Block(string? extra = null)
    {
        int now = GameNow.Ticks();
        var text = new StringBuilder();
        text.Append("Timing");
        if (startTick >= 0 && now > startTick) text.Append(" over ").Append(now - startTick).Append(" ticks");
        text.Append(" (dev mode on while the work ran):\n").Append(Report());
        var counted = new Dictionary<string, int>();
        foreach (Action<Dictionary<string, int>> counter in counters)
        {
            try
            {
                counter(counted);
            }
            catch (Exception error)
            {
                text.Append("\nA counter failed: ").Append(error.GetType().Name).Append(": ").Append(error.Message);
            }
        }
        var pairs = new List<string>();
        foreach (KeyValuePair<string, int> pair in counted)
        {
            if (entries.ContainsKey(pair.Key)) pairs.Add(pair.Key + " = " + pair.Value);
        }
        pairs.Sort(StringComparer.Ordinal);
        if (pairs.Count > 0) text.Append("\nCounted: ").Append(string.Join("; ", pairs));
        if (!extra.NullOrEmpty()) text.Append('\n').Append(extra);
        return text.ToString();
    }

    /// <summary>Total milliseconds across the labels counted.</summary>
    public static double TotalMs(Func<string, bool> counted)
    {
        long ticks = 0;
        foreach (KeyValuePair<string, Entry> pair in entries)
        {
            if (counted(pair.Key)) ticks += pair.Value.Ticks;
        }
        return ticks * millisecondsPerTick;
    }

    /// <summary>The longest single call among the labels counted, in milliseconds.</summary>
    public static double WorstMs(Func<string, bool> counted)
    {
        long worst = 0;
        foreach (KeyValuePair<string, Entry> pair in entries)
        {
            if (counted(pair.Key) && pair.Value.Worst > worst) worst = pair.Value.Worst;
        }
        return worst * millisecondsPerTick;
    }

    /// <summary>One line per label: total milliseconds, calls, the average and the worst call in microseconds.</summary>
    public static string Report()
    {
        if (entries.Count == 0) return "nothing timed yet (dev mode must be on while the work runs)";
        var text = new StringBuilder();
        foreach (KeyValuePair<string, Entry> pair in entries)
        {
            Entry e = pair.Value;
            double total = e.Ticks * millisecondsPerTick;
            double average = e.Calls > 0 ? total * 1000.0 / e.Calls : 0;
            if (text.Length > 0) text.Append('\n');
            text.Append(pair.Key).Append(": ").Append(total.ToString("0.000", CultureInfo.InvariantCulture)).Append(" ms over ").Append(e.Calls).Append(" calls, average ")
                .Append(average.ToString("0.0", CultureInfo.InvariantCulture)).Append(" us, worst ").Append((e.Worst * millisecondsPerTick * 1000.0).ToString("0.0", CultureInfo.InvariantCulture)).Append(" us");
        }
        return text.ToString();
    }

    /// <summary>A running measurement. A default scope (dev mode off) does nothing.</summary>
    public readonly struct Scope : IDisposable
    {
        readonly string? label;
        readonly long start;

        public Scope(string label, long start)
        {
            this.label = label;
            this.start = start;
        }

        public void Dispose()
        {
            if (label != null) Add(label, Stopwatch.GetTimestamp() - start);
        }
    }
}
