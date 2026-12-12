using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The one machine log (Framework 0.625.0, docs/development/machine-systems.md, MS10) and the integrator's reused buffers (U2).</summary>
public class MachineLogTests
{
    readonly struct Mark : IMachineLogLine<Mark>
    {
        public int Tick { get; }
        public readonly string What;
        public Mark(int tick, string what) => (Tick, What) = (tick, what);
        public bool Same(Mark other) => What == other.What;
    }

    [Fact]
    public void The_same_event_within_the_gap_is_one_line()
    {
        var log = new MachineLog<Mark>(10, sameGapTicks: 100);
        Assert.True(log.Record(new Mark(0, "flat"), 0));
        Assert.False(log.Record(new Mark(50, "flat"), 50));
        Assert.True(log.Record(new Mark(60, "boiling"), 60));
        Assert.True(log.Record(new Mark(150, "flat"), 150));
        Assert.Equal(3, log.Count);
    }

    [Fact]
    public void Old_lines_go_first_then_those_beyond_the_count()
    {
        var log = new MachineLog<Mark>(3, maxAgeTicks: 1000);
        for (int i = 0; i < 5; i++) log.Record(new Mark(i * 100, "m" + i), i * 100);
        Assert.Equal(new[] { "m2", "m3", "m4" }, Names(log));
        log.Record(new Mark(2000, "late"), 2000);
        Assert.Equal(new[] { "late" }, Names(log));
    }

    [Fact]
    public void A_load_keeps_the_newest_it_has_room_for()
    {
        var log = new MachineLog<Mark>(2);
        log.Load(new[] { new Mark(1, "a"), new Mark(2, "b"), new Mark(3, "c") });
        Assert.Equal(new[] { "b", "c" }, Names(log));
    }

    [Fact]
    public void The_integrator_reads_only_the_samples_in_use_and_gives_the_same_answer_with_a_kept_buffer()
    {
        var flows = new List<FlowSample>
        {
            new() { Quantity = 0, Kind = FlowKind.Toward, Rate = 2, Target = 20 },
            new() { Quantity = 0, Kind = FlowKind.Into, Rate = 1000 },
        };
        double[] plain = { 90 }, kept = { 90 };
        double[] min = { -100 }, max = { 200 };
        SystemIntegrator.Advance(plain, min, max, flows.GetRange(0, 1), 1);
        SystemIntegrator.Advance(kept, min, max, flows, 1, 1, SystemIntegrator.DefaultStepHours, new double[4]);
        Assert.Equal(plain[0], kept[0], 9);
    }

    static List<string> Names(MachineLog<Mark> log)
    {
        var names = new List<string>();
        foreach (Mark mark in log.Lines) names.Add(mark.What);
        return names;
    }
}
