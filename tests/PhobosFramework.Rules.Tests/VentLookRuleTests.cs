using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class VentLookRuleTests
{
    [Theory]
    [InlineData(90, 288, VentLook.Fog)]       // liquid oxygen's boil-off into a mild day: fog
    [InlineData(280, 288, VentLook.Fog)]      // a cold holder on a mild day, just past the margin
    [InlineData(290, 288, VentLook.Jet)]      // at the air's heat: only the jet
    [InlineData(286, 288, VentLook.Jet)]
    [InlineData(400, 288, VentLook.Shimmer)]  // a hot holder: shimmer
    [InlineData(293, 288, VentLook.Shimmer)]
    public void GasIsSeenByItsHeatAgainstTheAir(double gasKelvin, double airKelvin, VentLook expected) =>
        Assert.Equal(expected, VentLookRule.Look(gasKelvin, airKelvin));

    [Fact]
    public void NoGasMakesNoPuffs()
    {
        Assert.Equal(0, VentLookRule.Puffs(0));
        Assert.Equal(0, VentLookRule.Puffs(-3));
        Assert.Equal(0, VentLookRule.Puffs(double.NaN));
    }

    [Fact]
    public void MoreGasMakesMorePuffsWithinTheBounds()
    {
        int few = VentLookRule.Puffs(0.1), some = VentLookRule.Puffs(100), lots = VentLookRule.Puffs(1e9);
        Assert.Equal(VentLookRule.FewestPuffs, few);
        Assert.True(some > few);
        Assert.Equal(VentLookRule.MostPuffs, lots);
    }

    [Fact]
    public void AWispShowsMostInWetAir()
    {
        Assert.Equal(0.25, VentLookRule.Wisp(0), 6);
        Assert.Equal(1, VentLookRule.Wisp(1), 6);
        Assert.Equal(1, VentLookRule.Wisp(4), 6);
    }
}
