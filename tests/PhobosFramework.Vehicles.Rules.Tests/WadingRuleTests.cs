using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class WadingRuleTests
{
    static bool Draws(double pathCost, double kg) => WadingRule.Reaches(WadingRule.DepthMetres(pathCost), WadingRule.IntakeMetres(kg));

    [Theory]
    [InlineData(1200)]
    [InlineData(1999)]
    public void ALightVehicleDrawsWaterInEitherOfTheGamesRivers(double kg)
    {
        Assert.True(Draws(WadingRule.ShallowPathCost, kg));
        Assert.True(Draws(WadingRule.ChestDeepPathCost, kg));
    }

    [Theory]
    [InlineData(2000)]
    [InlineData(4500)]
    [InlineData(30000)]
    public void AHeavierOneFordsTheGamesRiversUnaided(double kg)
    {
        Assert.False(Draws(WadingRule.ShallowPathCost, kg));
        Assert.False(Draws(WadingRule.ChestDeepPathCost, kg));
    }

    [Fact]
    public void DeeperWaterFromAModReachesTheMiddleWeightsFirst()
    {
        // A path cost of 50: about 1.67 m.
        Assert.Equal(1.2 + 8 * 0.7 / 12, WadingRule.DepthMetres(50), 6);
        Assert.True(Draws(50, 2500));
        Assert.False(Draws(50, 10000));
    }

    [Fact]
    public void DepthRisesWithPathCostFromNothing()
    {
        Assert.Equal(0, WadingRule.DepthMetres(0));
        Assert.Equal(0.25, WadingRule.DepthMetres(15), 6);
        Assert.Equal(WadingRule.ShallowMetres, WadingRule.DepthMetres(WadingRule.ShallowPathCost), 6);
        Assert.Equal(WadingRule.ChestDeepMetres, WadingRule.DepthMetres(WadingRule.ChestDeepPathCost), 6);
    }

    [Fact]
    public void IntakeHeightGrowsWithWeightAboveTheLightClass()
    {
        Assert.Equal(WadingRule.HeavyIntakeMetres, WadingRule.IntakeMetres(2000), 6);
        Assert.Equal(2 * WadingRule.HeavyIntakeMetres, WadingRule.IntakeMetres(16000), 6);
        Assert.Equal(WadingRule.LightIntakeMetres, WadingRule.IntakeMetres(500), 6);
    }
}
