using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Flying back and forth over an area so all of it is seen (docs/development/world/prospecting.md, PR10).</summary>
public class SurveyLaneRuleTests
{
    [Theory]
    [InlineData(3, 2)]
    [InlineData(6, 2)]
    [InlineData(12, 2)]
    [InlineData(20, 2)]
    [InlineData(12, 1)]
    public void Everything_in_the_area_comes_within_sight_of_a_pass(int radius, int look)
    {
        List<SurveyLane> lanes = SurveyLaneRule.Lanes(radius, look);
        for (double x = -radius; x <= radius; x += 0.25)
            for (double y = -radius; y <= radius; y += 0.25)
            {
                if (x * x + y * y > radius * radius) continue;
                double nearest = lanes.Min(lane => Math.Sqrt(Math.Pow(Math.Max(0, Math.Abs(x) - Math.Abs(lane.FromX)), 2) + Math.Pow(y - lane.Y, 2)));
                // Half a tile to spare: a tile is seen when the strip touches it.
                Assert.True(nearest <= look + 0.75, $"{x}, {y}: {nearest}");
            }
    }

    [Fact]
    public void Each_pass_begins_at_the_side_the_last_ended_and_the_near_ones_come_first()
    {
        List<SurveyLane> lanes = SurveyLaneRule.Lanes(12, 2);
        Assert.Equal(5, lanes.Count);
        for (int i = 1; i < lanes.Count; i++)
        {
            Assert.True(lanes[i].Y > lanes[i - 1].Y);
            Assert.Equal(Math.Sign(lanes[i - 1].ToX), Math.Sign(lanes[i].FromX));
        }
    }

    [Fact]
    public void A_wider_look_needs_fewer_passes() => Assert.True(SurveyLaneRule.Lanes(12, 3).Count < SurveyLaneRule.Lanes(12, 1).Count);

    [Theory]
    [InlineData(1000, 3)]
    [InlineData(75, 2)]
    [InlineData(45, 1)]
    [InlineData(20, 0)]
    public void It_flies_as_many_passes_as_it_has_the_fuel_to_come_home_from(double fuel, int passes) =>
        Assert.Equal(passes, SurveyLaneRule.Fits(new double[] { 20, 40, 60 }, new double[] { 20, 30, 40 }, way => way <= fuel));
}
