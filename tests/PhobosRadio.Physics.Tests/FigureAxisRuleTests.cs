using System;
using Phobos.Radio.Physics;
using Xunit;

namespace PhobosRadio.Physics.Tests;

/// <summary>The ends of a paper's axes (Radio 0.586.0): round numbers, just outside what was measured.</summary>
public class FigureAxisRuleTests
{
    [Theory]
    [InlineData(3, 17, false, 0, 20)]
    [InlineData(61, 88, false, 60, 90)]
    [InlineData(0.31, 0.78, false, 0, 0.8)]
    [InlineData(-14, 21, true, -20, 30)]
    [InlineData(4, 9, true, 0, 10)]
    [InlineData(-30, -10, false, -30, 0)]
    [InlineData(-9, -4, true, -10, 0)]
    public void EndsAreRound(double low, double high, bool fromNought, double start, double end)
    {
        (double from, double to) = FigureAxisRule.Ends(low, high, fromNought);
        Assert.Equal(start, from, 6);
        Assert.Equal(end, to, 6);
    }

    [Fact]
    public void WhateverWasMeasuredIsBetweenThemAndTakesUpMostOfTheRoom()
    {
        var random = new Random(3);
        for (int i = 0; i < 2000; i++)
        {
            double scale = Math.Pow(10, random.Next(-3, 6)), a = (random.NextDouble() - 0.3) * scale, b = (random.NextDouble() - 0.3) * scale;
            double low = Math.Min(a, b), high = Math.Max(a, b);
            (double from, double to) = FigureAxisRule.Ends(low, high);
            Assert.InRange(low, from - scale * 1e-6, to);
            Assert.InRange(high, from, to + scale * 1e-6);
            Assert.True(high - low > (to - from) * 0.24, $"{low} to {high} on {from} to {to}");
        }
    }

    [Fact]
    public void OneValueAloneStillHasAnAxis()
    {
        (double from, double to) = FigureAxisRule.Ends(5, 5);
        Assert.True(from < 5 && to > 5);
        (from, to) = FigureAxisRule.Ends(0, 0, fromNought: true);
        Assert.True(from < 0 && to > 0);
    }
}
