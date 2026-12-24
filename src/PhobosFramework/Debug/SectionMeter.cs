using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Debug;

/// <summary>
/// What each timed section of our mods costs, for tools outside the game (Framework 0.898.0, slice ms-s6). An ordinary performance recording
/// samples stacks, and every building machine runs the same code, so it could never say what one kind of machine costs; <see cref="PhobosTiming"/>
/// could, but only with dev mode on and two clicks. Now a recording switches the sections on by listening, and carries a cost line for each kind.
///
/// <list type="bullet">
/// <item><c>rimworld.section.ms</c>: milliseconds in each section, tagged <c>section</c>, inclusive of what runs inside it; with a line for
/// what the timing itself cost (<see cref="SectionMeterRule.Own"/>);</item>
/// <item><c>rimworld.section.calls</c>: how many times each ran;</item>
/// <item><c>rimworld.section.things</c>: how many things each runs for (machines of a kind, vehicles at a detail tier), where something counts them.</item>
/// </list>
///
/// <para>Cost: <b>while no tool listens</b>, one bool test a section beside the dev mode one, and a look at whether anyone listens every 60 frames.
/// <b>While one listens</b> (a recording, or a memory watch for as long as it runs), each section costs two timestamps, a dictionary lookup and a
/// few additions, measured as listening begins by timing empty ones and reported as a line of its own; and the things are counted every
/// <see cref="CountEvery"/> looks. Nothing is saved.</para>
/// </summary>
public static class SectionMeter
{
    public const string MsName = "rimworld.section.ms", CallsName = "rimworld.section.calls", ThingsName = "rimworld.section.things";
    /// <summary>The things are counted once in this many looks (a look is 60 frames), and as listening begins.</summary>
    const int CountEvery = 10;

    static ObservableCounter<double>? milliseconds;
    static int sinceCount;
    static double costOfOne;

    internal static void AddTo(Meter meter)
    {
        milliseconds = meter.CreateObservableCounter(MsName, ReadMs, "ms", "Milliseconds in each timed section of D'thorga's mods, what runs inside it included");
        meter.CreateObservableCounter(CallsName, ReadCalls, "{call}", "How many times each timed section ran");
        meter.CreateObservableGauge(ThingsName, ReadThings, "{thing}", "How many things each timed section runs for");
    }

    /// <summary>Every 60 frames: the sections are timed while a tool listens, and not when none does.</summary>
    internal static void Look()
    {
        if (milliseconds is not { Enabled: true })
        {
            PhobosTiming.Listening = false;
            return;
        }
        if (!PhobosTiming.Listening)
        {
            costOfOne = PhobosTiming.CostOfOne();
            sinceCount = CountEvery;
            PhobosTiming.Listening = true;
        }
        if (++sinceCount < CountEvery) return;
        sinceCount = 0;
        PhobosTiming.CountThings();
    }

    static KeyValuePair<string, object?> Tag(string label) => new("section", label);

    static IEnumerable<Measurement<double>> ReadMs()
    {
        long calls = 0, rest = 0;
        int lines = 0;
        foreach (PhobosTiming.Reading one in PhobosTiming.Readings())
        {
            calls += one.Calls;
            if (++lines > SectionMeterRule.MostSections) rest += one.Ticks;
            else yield return new Measurement<double>(GameMeterRule.Milliseconds(one.Ticks, Stopwatch.Frequency), Tag(one.Label));
        }
        if (lines > SectionMeterRule.MostSections)
        {
            yield return new Measurement<double>(GameMeterRule.Milliseconds(rest, Stopwatch.Frequency), Tag(SectionMeterRule.TheRest));
        }
        yield return new Measurement<double>(SectionMeterRule.OwnMs(calls, costOfOne, Stopwatch.Frequency), Tag(SectionMeterRule.Own));
    }

    static IEnumerable<Measurement<long>> ReadCalls()
    {
        long calls = 0, rest = 0;
        int lines = 0;
        foreach (PhobosTiming.Reading one in PhobosTiming.Readings())
        {
            calls += one.Calls;
            if (++lines > SectionMeterRule.MostSections) rest += one.Calls;
            else yield return new Measurement<long>(one.Calls, Tag(one.Label));
        }
        if (lines > SectionMeterRule.MostSections) yield return new Measurement<long>(rest, Tag(SectionMeterRule.TheRest));
        yield return new Measurement<long>(calls, Tag(SectionMeterRule.Own));
    }

    static IEnumerable<Measurement<int>> ReadThings()
    {
        int lines = 0;
        foreach (PhobosTiming.Reading one in PhobosTiming.Readings())
        {
            if (++lines > SectionMeterRule.MostSections) yield break;
            if (one.Things >= 0) yield return new Measurement<int>(one.Things, Tag(one.Label));
        }
    }
}
