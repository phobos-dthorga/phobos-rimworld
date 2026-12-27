using System.Collections.Generic;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class TraceRuleTests
{
    static List<TraceStretch> Of(int capacity, params float[] samples)
    {
        var ring = new HistoryRing(capacity);
        foreach (float sample in samples) ring.Push(sample);
        var into = new List<TraceStretch>();
        TraceRule.Stretches(ring, 0f, 10f, into);
        return into;
    }

    [Fact]
    public void AReadingThatStandsStillIsOneStroke()
    {
        TraceStretch only = Assert.Single(Of(5, 4f, 4f, 4f, 4f, 4f));
        Assert.True(only.Level);
        Assert.Equal(new TraceStretch(0f, 0.4f, 1f, 0.4f), only);
    }

    [Fact]
    public void AStepIsThreeStretches()
    {
        List<TraceStretch> line = Of(5, 0f, 0f, 10f, 10f, 10f);
        Assert.Equal(3, line.Count);
        Assert.Equal(0.25f, line[0].ToX);
        Assert.False(line[1].Level);
        Assert.Equal(1f, line[2].ToShare);
        Assert.Equal(1f, line[2].ToX);
    }

    [Fact]
    public void ASlowDriftStillAddsUp()
    {
        var samples = new float[48];
        for (int i = 0; i < samples.Length; i++) samples[i] = i * 0.05f; // half a per cent of the height each
        List<TraceStretch> line = Of(48, samples);
        Assert.InRange(line.Count, 2, 47);
        Assert.InRange(line[^1].ToShare, 0.22f, 0.24f);
    }

    [Fact]
    public void ThePiecesJoin()
    {
        List<TraceStretch> line = Of(8, 1f, 5f, 5f, 2f, 9f, 9f, 9f, 3f);
        for (int i = 1; i < line.Count; i++)
        {
            Assert.Equal(line[i - 1].ToX, line[i].FromX);
            Assert.Equal(line[i - 1].ToShare, line[i].FromShare);
        }
    }

    [Fact]
    public void AYoungRingEndsAtNow()
    {
        List<TraceStretch> line = Of(5, 2f, 2f, 2f);
        Assert.Equal(0.5f, line[0].FromX);
        Assert.Equal(1f, line[^1].ToX);
    }

    [Fact]
    public void ASpanHoldsNoughtAndEverySample()
    {
        static (float Min, float Max) Span(params float[] samples)
        {
            var ring = new HistoryRing(4);
            foreach (float sample in samples) ring.Push(sample);
            return TraceRule.SpanOf(ring);
        }

        Assert.Equal((0f, 1f), Span(0f, 0f));
        (float min, float max) = Span(200f, 858f);
        Assert.Equal(0f, min);
        Assert.InRange(max, 859f, 1000f);
        (min, max) = Span(-20f, 5f);
        Assert.InRange(min, -25f, -20.1f);
        Assert.InRange(max, 5.1f, 6f);
        Assert.True(Span(-20f, -10f).Max >= 0f);
    }

    [Fact]
    public void OneSampleIsNoLine() => Assert.Empty(Of(5, 3f));
}
