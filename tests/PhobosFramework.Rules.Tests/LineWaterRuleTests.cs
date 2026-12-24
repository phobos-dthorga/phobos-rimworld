using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Where a line may go as far as water is concerned (docs/development/world-lines.md, WL16).</summary>
public class LineWaterRuleTests
{
    [Fact]
    public void A_line_over_land_keeps_out_of_water()
    {
        Assert.True(LineWaterRule.Passes(LineWater.Never, water: false));
        Assert.False(LineWaterRule.Passes(LineWater.Never, water: true));
        Assert.False(LineWaterRule.Ends(LineWater.Never, water: true, besideWater: true));
    }

    [Fact]
    public void An_undersea_cable_comes_ashore_and_goes_no_farther()
    {
        Assert.True(LineWaterRule.Passes(LineWater.Only, water: true));
        // It ends on the beach, and never runs along it.
        Assert.False(LineWaterRule.Passes(LineWater.Only, water: false));
        Assert.True(LineWaterRule.Ends(LineWater.Only, water: false, besideWater: true));
        Assert.False(LineWaterRule.Ends(LineWater.Only, water: false, besideWater: false));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void One_for_both_goes_anywhere(bool water)
    {
        Assert.True(LineWaterRule.Passes(LineWater.Also, water));
        Assert.True(LineWaterRule.Ends(LineWater.Also, water, besideWater: false));
    }

    [Fact]
    public void The_landing_is_work_for_a_boat_and_the_rest_ashore_for_a_crew_on_land()
    {
        Assert.True(LineWaterRule.AtSea(false, true));
        Assert.False(LineWaterRule.AtSea(false, false));
        Assert.True(LineWaterRule.Reaches(atSea: true, crewGoesToSea: true, crewGoesOverLand: false));
        Assert.False(LineWaterRule.Reaches(atSea: true, crewGoesToSea: false, crewGoesOverLand: true));
        Assert.False(LineWaterRule.Reaches(atSea: false, crewGoesToSea: true, crewGoesOverLand: false));
    }
}
