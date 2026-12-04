using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>What sea a boat was made for, and how it slows her (working boats, WB2).</summary>
public class SeakeepingRuleTests
{
    [Theory]
    [InlineData(4, SeaCategory.C)] // Vanilla Vehicles Expanded's Dinghy, 2 by 4
    [InlineData(5, SeaCategory.B)] // its Trawler, 2 by 5
    [InlineData(7, SeaCategory.B)]
    [InlineData(8, SeaCategory.A)]
    [InlineData(25, SeaCategory.A)] // the large workboat
    public void ALongerHullTakesMore(int cells, SeaCategory category) => Assert.Equal(category, SeakeepingRule.ByLength(cells));

    [Fact]
    public void AFullHoldLowersTheLimit()
    {
        Assert.Equal(4, SeakeepingRule.Laden(4, 0), 9);
        Assert.Equal(3.7, SeakeepingRule.Laden(4, 0.5), 9);
        Assert.Equal(3.4, SeakeepingRule.Laden(4, 1), 9);
        Assert.Equal(3.4, SeakeepingRule.Laden(4, 3), 9);
        Assert.Equal(4, SeakeepingRule.Laden(4, double.NaN), 9);
    }

    [Theory]
    [InlineData(0, SeaFit.Easy, 1)]
    [InlineData(1.9, SeaFit.Easy, 1)]
    [InlineData(2, SeaFit.Lively, 0.85)]
    [InlineData(3, SeaFit.Hard, 0.65)]
    [InlineData(4, SeaFit.Hard, 0.65)]
    [InlineData(5, SeaFit.Over, 0.45)]
    [InlineData(5.1, SeaFit.FarOver, 0.25)]
    public void TheSeaAgainstATrawlersLimit(double waves, SeaFit fit, double speed)
    {
        Assert.Equal(fit, SeakeepingRule.Fit(waves, SeakeepingRule.Limit(SeaCategory.B)));
        Assert.Equal(speed, SeakeepingRule.Speed(fit), 9);
    }

    [Fact]
    public void FlatWaterIsEasyForAnything()
    {
        Assert.Equal(SeaFit.Easy, SeakeepingRule.Fit(0, 0));
        Assert.Equal(SeaFit.FarOver, SeakeepingRule.Fit(0.1, 0));
    }
}
