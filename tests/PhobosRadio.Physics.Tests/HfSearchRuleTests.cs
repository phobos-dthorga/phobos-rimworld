using System;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The planet-wide HF search (docs/development/radio-hf-planet.md): the bound holds, and the best-first search misses nothing.</summary>
public class HfSearchRuleTests
{
    static readonly HfSide Ours = new(50, 7, -165), Theirs = new(47, 3, -160);

    [Fact]
    public void TheBoundIsTheWorseDirectionWithEveryHelpFromTheGround()
    {
        double need = HfSearchRule.NeedDb(2400, 10);
        Assert.Equal(43.8, need, 1);
        // Out: 50 + 3 + 160; back: 47 + 7 + 165; the worse is out, less the path and the need, plus both grounds.
        Assert.Equal(50 + 3 + 160 - 130 - need + 2 * HfSearchRule.MostElevationDb, HfSearchRule.BoundDb(Ours, Theirs, 130, need), 6);
        // Nothing an antenna's ground adds ever exceeds the bound's allowance.
        for (double angle = 1; angle <= 90; angle++)
            for (double height = 2; height <= 40; height += 2)
                Assert.True(Skywave.ElevationDb(true, height, 14.2, angle) <= HfSearchRule.MostElevationDb + 1e-9);
    }

    [Fact]
    public void TheBestOfTwoSidesIsNeverWorseThanEither()
    {
        HfSide best = Ours.BestWith(Theirs);
        Assert.Equal(new HfSide(50, 7, -165), best);
        Assert.Equal(best, Theirs.BestWith(Ours));
    }

    [Fact]
    public void MorseAndDigitalNeedLessThanSpeech()
    {
        double speech = HfSearchRule.NeedDb(2400, 10), morse = HfSearchRule.NeedDb(500, 3), digital = HfSearchRule.NeedDb(2500, -21);
        Assert.InRange(speech - morse, 13.5, 14.5);
        Assert.InRange(speech - digital, 30, 32);
    }

    [Fact]
    public void TheSearchFindsWhatWeighingEveryPlaceWouldForFewerOfThem()
    {
        var random = new Random(7);
        for (int round = 0; round < 200; round++)
        {
            int count = random.Next(1, 400);
            var bounds = new double[count];
            var margins = new double?[count];
            for (int i = 0; i < count; i++)
            {
                bounds[i] = random.NextDouble() < 0.2 ? double.NegativeInfinity : random.NextDouble() * 80 - 40;
                // The true margin is at most the bound, and some places have no link at all.
                margins[i] = double.IsNegativeInfinity(bounds[i]) || random.NextDouble() < 0.1 ? null : bounds[i] - random.NextDouble() * 12;
            }
            const double least = 6;
            double? expected = null;
            foreach (double? margin in margins) if (margin >= least && (expected == null || margin > expected)) expected = margin;
            int best = HfSearchRule.Best(bounds, least, i => margins[i], out double found, out int weighed);
            Assert.Equal(expected == null, best < 0);
            if (expected is { } want)
            {
                Assert.Equal(want, found);
                Assert.Equal(want, margins[best]);
            }
            Assert.True(weighed <= count);
        }
    }

    [Fact]
    public void AWalkTakenAPlaceAtATimeEndsWhereTheSearchAtOnceDoes()
    {
        // Radio 0.580.0: a faction's reach is weighed a few towns a tick. The walk names them from the highest bound down and stops as
        // soon as no bound left can beat what was found, whenever its caller comes back to it.
        double[] bounds = { 10, 30, double.NegativeInfinity, 25, 8, 5 };
        double?[] margins = { 9, 12, null, null, 7.5, 4 };
        var walk = new HfSearchRule.Walk(bounds, 6);
        Assert.True(walk.Next(out int first));
        Assert.Equal(1, first);
        walk.Found(first, margins[first]);
        Assert.Equal((1, 12.0, 1), (walk.Best, walk.Margin, walk.Weighed));
        // The place with no link is weighed and changes nothing.
        Assert.True(walk.Next(out int second));
        Assert.Equal(3, second);
        walk.Found(second, margins[second]);
        Assert.Equal((1, 12.0, 2), (walk.Best, walk.Margin, walk.Weighed));
        // A bound of 10 cannot beat the 12 found: the walk is over, and stays over.
        Assert.False(walk.Next(out _));
        Assert.False(walk.Next(out _));
        Assert.Equal(1, HfSearchRule.Best(bounds, 6, i => margins[i], out double margin, out int weighed));
        Assert.Equal((walk.Margin, walk.Weighed), (margin, weighed));
    }

    [Fact]
    public void NothingReachableWeighsNothing()
    {
        Assert.Equal(-1, HfSearchRule.Best(new[] { 5.9, -20, double.NegativeInfinity }, 6, _ => throw new InvalidOperationException(), out _, out int weighed));
        Assert.Equal(0, weighed);
        Assert.Equal(-1, HfSearchRule.Best(ReadOnlySpan<double>.Empty, 6, _ => null, out _, out _));
    }
}
