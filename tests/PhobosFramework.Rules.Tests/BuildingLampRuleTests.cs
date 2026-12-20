using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class BuildingLampRuleTests
{
    [Theory]
    [InlineData(27, 0)]    // the tallest radio antenna's tower: none
    [InlineData(29.9, 0)]
    [InlineData(30, 1)]    // the long-range radar's mast, and a radar's lattice tower: one at the top
    [InlineData(45, 1)]
    [InlineData(60, 2)]    // the long-range radar's tall tower: the top and part way up
    [InlineData(100, 3)]
    public void MastsCarryLevelsByHeight(double metres, int levels) =>
        Assert.Equal(levels, BuildingLampRule.ObstructionLevels(metres));

    [Fact]
    public void NoHeightNoLights()
    {
        Assert.Equal(0, BuildingLampRule.ObstructionLevels(double.NaN));
        Assert.Equal(0, BuildingLampRule.ObstructionLevels(-5));
        Assert.Equal(0, BuildingLampRule.ObstructionLevels(60, 30, 0));
    }

    [Fact]
    public void TheTopLevelComesFirstAndTheRestStandBelowIt()
    {
        Assert.Equal(1, BuildingLampRule.LevelShare(0, 1));
        Assert.Equal(1, BuildingLampRule.LevelShare(0, 2));
        Assert.Equal(0.5, BuildingLampRule.LevelShare(1, 2), 6);
        Assert.True(BuildingLampRule.LevelShare(2, 3) > 0);
    }

    [Theory]
    [InlineData(1.0, 1.0, false)] // a clear day
    [InlineData(0.2, 1.0, true)]  // night
    [InlineData(1.0, 0.5, true)]  // fog by day
    [InlineData(0.6, 0.8, false)] // dusk not yet dark, light rain
    public void LitAtNightAndInFog(double sky, double sight, bool lit) =>
        Assert.Equal(lit, BuildingLampRule.ObstructionLit(sky, sight, 0.5, 0.75));

    [Fact]
    public void BeaconsFlashInTurn()
    {
        Assert.Equal(0, BuildingLampRule.BeaconPhase(0, 1));
        Assert.Equal(0, BuildingLampRule.BeaconPhase(0, 2));
        Assert.Equal(0.5, BuildingLampRule.BeaconPhase(1, 2), 6);
    }
}
