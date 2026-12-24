using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>What a pipe across the world map carries (Framework 0.894.0; docs/development/world-lines.md, WL13).</summary>
public class PipeLineRuleTests
{
    static List<PipeSpan> Pipe(int tiles, double holds = 0, params int[] pumps) =>
        Enumerable.Range(0, tiles).Select(i => new PipeSpan { A = i, B = i + 1, Holds = holds, Pump = pumps.Contains(i) }).ToList();

    [Fact]
    public void AFartherEndGetsLess()
    {
        Assert.Equal(1000, PipeLineRule.PerDay(1000, 1), 6);
        Assert.True(PipeLineRule.PerDay(1000, 20) < PipeLineRule.PerDay(1000, 10));
        Assert.InRange(PipeLineRule.PerDay(1000, 10), 280, 295);
    }

    [Fact]
    public void APumpOnTheWayBeginsTheCountAnew()
    {
        Assert.Equal(10, PipeLineRule.LongestPush(Enumerable.Repeat(false, 10)));
        Assert.Equal(5, PipeLineRule.LongestPush(Enumerable.Range(0, 10).Select(static i => i == 4)));
        Assert.Equal(0, PipeLineRule.LongestPush(new bool[0]));
    }

    [Fact]
    public void WhatGoesInComesOutOrFillsThePipe()
    {
        List<PipeSpan> pipe = Pipe(4, holds: 5);
        var from = new PipeEnd { Node = 0, Units = 1000 };
        var to = new PipeEnd { Node = 4, Units = 1000 };
        PipeLineRule.Solve(pipe, new[] { from }, new[] { to }, 2400, 1);
        double held = pipe.Sum(static span => span.Held);
        Assert.Equal(20, held, 6);
        Assert.Equal(from.Moved, to.Moved + held, 6);
        Assert.Equal(PipeLineRule.PerDay(2400, 4) / 24, from.Moved, 6);
        // Full, it passes all of it on.
        PipeLineRule.Solve(pipe, new[] { from }, new[] { to }, 2400, 1);
        Assert.Equal(from.Moved, to.Moved, 6);
    }

    [Fact]
    public void ANewPipeIsFilledFromTheSendingEnd()
    {
        List<PipeSpan> pipe = Pipe(3, holds: 40);
        var to = new PipeEnd { Node = 3, Units = 100 };
        PipeLineRule.Solve(pipe, new[] { new PipeEnd { Node = 0, Units = 60 } }, new[] { to }, 100000, 1);
        Assert.Equal(new double[] { 40, 20, 0 }, pipe.Select(static span => span.Held));
        Assert.Equal(0, to.Moved);
    }

    [Fact]
    public void NobodyGetsMoreThanTheyHaveRoomForNorSendsMoreThanTheyHave()
    {
        var from = new PipeEnd { Node = 0, Units = 30 };
        var to = new PipeEnd { Node = 2, Units = 10 };
        PipeLineRule.Solve(Pipe(2), new[] { from }, new[] { to }, 100000, 24);
        Assert.Equal(10, to.Moved, 6);
        Assert.Equal(10, from.Moved, 6);
        to.Units = 500;
        PipeLineRule.Solve(Pipe(2), new[] { from }, new[] { to }, 100000, 24);
        Assert.Equal(30, to.Moved, 6);
    }

    [Fact]
    public void TwoAtOneEndShareThePipe()
    {
        var from = new PipeEnd { Node = 0, Units = 10000 };
        PipeEnd one = new() { Node = 3, Units = 10000 }, other = new() { Node = 3, Units = 10000 };
        PipeLineRule.Solve(Pipe(3), new[] { from }, new[] { one, other }, 2400, 1);
        Assert.Equal(one.Moved, other.Moved, 6);
        Assert.Equal(PipeLineRule.PerDay(2400, 3) / 24, one.Moved + other.Moved, 6);
    }

    [Fact]
    public void ASecondSenderHelpsOnceTheNearestIsEmpty()
    {
        PipeEnd near = new() { Node = 1, Units = 5 }, far = new() { Node = 0, Units = 1000 }, to = new() { Node = 2, Units = 50 };
        PipeLineRule.Solve(Pipe(2), new[] { far, near }, new[] { to }, 100000, 24);
        Assert.Equal(5, near.Moved, 6);
        Assert.Equal(45, far.Moved, 6);
    }

    [Fact]
    public void AHomeThatTakesAndSendsOnDoesNotFillItself()
    {
        PipeEnd first = new() { Node = 0, Units = 100 }, on = new() { Node = 1, Units = 40 };
        PipeEnd between = new() { Node = 1, Units = 100 }, last = new() { Node = 2, Units = 40 };
        PipeLineRule.Solve(Pipe(2), new[] { first, on }, new[] { between, last }, 100000, 24);
        Assert.Equal(40, last.Moved, 6);
        Assert.Equal(40, on.Moved, 6);
        Assert.Equal(100, between.Moved, 6);
        Assert.Equal(100, first.Moved, 6);
    }

    [Fact]
    public void ABrokenPipeBringsNothing()
    {
        List<PipeSpan> pipe = Pipe(4);
        pipe.RemoveAt(2);
        var to = new PipeEnd { Node = 4, Units = 100 };
        PipeLineRule.Solve(pipe, new[] { new PipeEnd { Node = 0, Units = 100 } }, new[] { to }, 1000, 1);
        Assert.False(to.Reached);
        Assert.Equal(0, to.Moved);
    }
}
