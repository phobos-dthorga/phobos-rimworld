using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>
/// A dev-mode timing accumulator for any Phobos mod (docs/development/vehicle-health-design.md, "Performance"): wrap a piece of work
/// in <c>using (PhobosTiming.Measure("label"))</c> and a dev action reads the totals. Costs three bool tests while nothing measures (the
/// scope is an empty struct then), and a dictionary lookup and a few additions while something does; never anything else. Nothing is
/// saved. Labels are short and stable, such as "vehicle rare tick / full".
/// <para><b>What switches it on</b> (Framework 0.898.0): dev mode, or a tool outside the game listening to <see cref="SectionMeter"/>'s counters.
/// That is a performance recording, and also a long memory watch, which listens for as long as it runs. A timing capture switches it on too
/// (<see cref="TimingCaptures"/>, Framework 0.901.0).</para>
/// </summary>
public static class PhobosTiming
{
    sealed class Entry
    {
        public string Label = "";
        /// <summary>These two only ever grow: a tool reads them as counters. What a report shows is what came since the last reset.</summary>
        public long Ticks, Calls;
        public long TicksAtReset, CallsAtReset;
        public long Worst;
        /// <summary>How many things it runs for, as last counted; -1 while nothing counts them.</summary>
        public int Things = -1;

        public long TicksSince => SectionMeterRule.Since(Ticks, TicksAtReset);
        public long CallsSince => SectionMeterRule.Since(Calls, CallsAtReset);
    }

    /// <summary>One section as a tool reads it: its label, its sums since the game started, and how many things it runs for (-1: not counted).</summary>
    internal readonly struct Reading
    {
        public readonly string Label;
        public readonly long Ticks, Calls;
        public readonly int Things;

        public Reading(string label, long ticks, long calls, int things)
        {
            Label = label;
            Ticks = ticks;
            Calls = calls;
            Things = things;
        }
    }

    static readonly Dictionary<string, Entry> entries = new();
    static readonly double millisecondsPerTick = 1000.0 / Stopwatch.Frequency;

    /// <summary>Every entry, for the thread a tool reads from: replaced whole when one is added, never changed in place.</summary>
    static volatile Entry[] shown = Array.Empty<Entry>();

    /// <summary>Whether a tool outside the game is reading the sections now; set by <see cref="SectionMeter"/> alone, on the main thread.</summary>
    internal static bool Listening;

    /// <summary>Starts timing a piece of work; dispose the result to stop. Empty, and free, while nothing measures.</summary>
    public static Scope Measure(string label) => Measuring ? new Scope(label) : default;

    /// <summary>Whether a section is timed now: a tool listens, a capture runs, or dev mode is on. For a caller whose label costs something to make.</summary>
    public static bool Measuring => Listening || TimingCaptures.On || Prefs.DevMode;

    /// <summary>Every section timed so far, and every kind counted now, whether it has run yet or not.</summary>
    internal static IEnumerable<string> Labels()
    {
        var known = new List<string>(entries.Keys);
        known.AddRange(Counted(null).Keys);
        return known;
    }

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
        AddTo(EntryOf(label), elapsed);
    }

    /// <summary>Written on the main thread alone; a tool's own thread only reads the sums.</summary>
    static void AddTo(Entry entry, long elapsed)
    {
        Volatile.Write(ref entry.Ticks, entry.Ticks + elapsed);
        Volatile.Write(ref entry.Calls, entry.Calls + 1);
        if (elapsed > entry.Worst) entry.Worst = elapsed;
    }

    static Entry EntryOf(string label)
    {
        if (entries.TryGetValue(label, out Entry? entry)) return entry;
        entry = new Entry { Label = label };
        entries[label] = entry;
        Entry[] before = shown;
        var after = new Entry[before.Length + 1];
        Array.Copy(before, after, before.Length);
        after[before.Length] = entry;
        shown = after;
        return entry;
    }

    /// <summary>Starts the counts again from now. The sums a tool reads go on growing, so a reset during a recording changes nothing in it.</summary>
    public static void Reset()
    {
        foreach (Entry entry in shown)
        {
            entry.TicksAtReset = entry.Ticks;
            entry.CallsAtReset = entry.Calls;
            entry.Worst = 0;
        }
        startTick = -1;
    }

    /// <summary>
    /// Counts the things each section runs for, and gives a section that has not run yet its line at nothing: a tool sees only how a counter
    /// moves, so a machine looked at once in 250 ticks would otherwise lose its first look of a recording.
    /// </summary>
    internal static void CountThings()
    {
        Dictionary<string, int> counted = Counted(null);
        foreach (KeyValuePair<string, int> pair in counted) EntryOf(pair.Key);
        foreach (Entry entry in shown)
        {
            // A kind counted before and gone now stands at none; one nothing counts stays "not counted".
            if (counted.TryGetValue(entry.Label, out int things)) Volatile.Write(ref entry.Things, things);
            else if (entry.Things > 0) Volatile.Write(ref entry.Things, 0);
        }
    }

    /// <summary>Every section as it stands, for a tool's own thread.</summary>
    internal static IEnumerable<Reading> Readings()
    {
        foreach (Entry entry in shown)
        {
            yield return new Reading(entry.Label, Volatile.Read(ref entry.Ticks), Volatile.Read(ref entry.Calls), Volatile.Read(ref entry.Things));
        }
    }

    /// <summary>What one timed section costs, in clock ticks: empty ones timed as a real one is, into an entry nobody reads.</summary>
    internal static double CostOfOne()
    {
        const string label = "calibration";
        var scratch = new Dictionary<string, Entry> { [label] = new Entry() };
        long started = 0;
        for (int run = -SectionMeterRule.WarmUpRuns; run < SectionMeterRule.CalibrationRuns; run++)
        {
            if (run == 0) started = Stopwatch.GetTimestamp();
            long from = Stopwatch.GetTimestamp();
            long elapsed = Stopwatch.GetTimestamp() - from;
            if (scratch.TryGetValue(label, out Entry? entry)) AddTo(entry, elapsed);
        }
        return SectionMeterRule.CostOfOne(Stopwatch.GetTimestamp() - started, SectionMeterRule.CalibrationRuns);
    }

    /// <summary>What every counter counts now. One that fails stops nothing, and is named in <paramref name="text"/> where one is given.</summary>
    internal static Dictionary<string, int> Counted(StringBuilder? text)
    {
        var counted = new Dictionary<string, int>();
        foreach (Action<Dictionary<string, int>> counter in counters)
        {
            try
            {
                counter(counted);
            }
            catch (Exception error)
            {
                text?.Append("\nA counter failed: ").Append(error.GetType().Name).Append(": ").Append(error.Message);
            }
        }
        return counted;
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
        var pairs = new List<string>();
        foreach (KeyValuePair<string, int> pair in Counted(text))
        {
            if (entries.TryGetValue(pair.Key, out Entry? timed) && timed.CallsSince > 0) pairs.Add(pair.Key + " = " + pair.Value);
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
            if (counted(pair.Key)) ticks += pair.Value.TicksSince;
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
        var text = new StringBuilder();
        foreach (KeyValuePair<string, Entry> pair in entries)
        {
            Entry e = pair.Value;
            long calls = e.CallsSince;
            if (calls == 0) continue;
            double total = e.TicksSince * millisecondsPerTick;
            double average = total * 1000.0 / calls;
            if (text.Length > 0) text.Append('\n');
            text.Append(pair.Key).Append(": ").Append(total.ToString("0.000", CultureInfo.InvariantCulture)).Append(" ms over ").Append(calls).Append(" calls, average ")
                .Append(average.ToString("0.0", CultureInfo.InvariantCulture)).Append(" us, worst ").Append((e.Worst * millisecondsPerTick * 1000.0).ToString("0.0", CultureInfo.InvariantCulture)).Append(" us");
        }
        return text.Length == 0 ? "nothing timed yet (dev mode must be on while the work runs)" : text.ToString();
    }

    /// <summary>A running measurement. A default scope (nothing measuring) does nothing.</summary>
    public readonly struct Scope : IDisposable
    {
        readonly string? label;
        readonly long start;
        /// <summary>The same section in a timing capture; empty while none records.</summary>
        readonly Phobos.Scope.Recording.TimingScope captured;

        internal Scope(string label)
        {
            this.label = label;
            captured = TimingCaptures.Open(label);
            start = Stopwatch.GetTimestamp();
        }

        public void Dispose()
        {
            if (label == null) return;
            Add(label, Stopwatch.GetTimestamp() - start);
            captured.Dispose();
        }
    }
}
