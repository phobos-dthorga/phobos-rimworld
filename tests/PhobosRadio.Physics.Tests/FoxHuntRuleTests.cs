using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class FoxHuntRuleTests
{
    [Theory]
    [InlineData(0, 5)]
    [InlineData(5, 5)]
    [InlineData(6, 4)]
    [InlineData(12, 3)]
    [InlineData(20, 2)]
    public void TheBetterHeadNeedsFewerBearings(int skill, int stops) => Assert.Equal(stops, FoxHuntRule.Stops(skill));

    [Fact]
    public void EachStopIsNearerAndItsBearingCrossesTheLast()
    {
        const int stops = 4;
        double last = 50, bearing = double.NaN;
        for (int i = 0; i < stops; i++)
        {
            (double x, double z) = FoxHuntRule.Stop(10, 10, 40, 50, i, stops);
            double left = Math.Sqrt((40 - x) * (40 - x) + (50 - z) * (50 - z)), now = BearingRule.Bearing(x, z, 40, 50);
            Assert.True(left < last);
            if (i > 0) Assert.InRange(BearingRule.CrossingAngle(bearing, now), 15, 90);
            (last, bearing) = (left, now);
        }
    }
}
