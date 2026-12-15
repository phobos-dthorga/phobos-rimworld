using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A burner that takes fuel by its energy and burns by its load (Framework 0.722.0, WR17).</summary>
public class FuelEnergyRuleTests
{
    [Fact]
    public void AFlaskOfRocketKeroseneGivesItsEnergyInLitresOfChemfuel() =>
        // 43.2 MJ a kilogram flask against 34.2 MJ a litre of chemfuel: about 1.26 litres' worth.
        Assert.Equal(1.263, FuelEnergyRule.UnitsPerItem(43.2, 34.2), 3);

    [Fact]
    public void TheReferenceFuelGivesOneUnit() => Assert.Equal(1, FuelEnergyRule.UnitsPerItem(34.2, 34.2), 6);

    [Theory]
    [InlineData(0, 34.2)]
    [InlineData(43.2, 0)]
    [InlineData(-1, 34.2)]
    [InlineData(double.NaN, 34.2)]
    public void AnUnknownEnergyGivesNothing(double item, double reference) => Assert.Equal(0, FuelEnergyRule.UnitsPerItem(item, reference));

    [Fact]
    public void ABrokenFigureCannotRunAway() => Assert.Equal(FuelEnergyRule.MaxUnitsPerItem, FuelEnergyRule.UnitsPerItem(1000, 1));

    [Theory]
    [InlineData(0.0, 0.3)]
    [InlineData(1.0, 1.0)]
    [InlineData(0.5, 0.65)]
    [InlineData(2.0, 1.0)]
    [InlineData(-1.0, 0.3)]
    public void ItBurnsItsIdleShareAtNoLoadAndAllOfItAtFull(double load, double share) =>
        Assert.Equal(share, FuelEnergyRule.BurnShare(load, 0.3, true), 6);

    [Fact]
    public void NothingBurnsWhileItGivesNothing() => Assert.Equal(0, FuelEnergyRule.BurnShare(1, 0.3, false));

    [Fact]
    public void ALookBurnsItsShareOfTheDay() =>
        // 20 a day at full load, a quarter-day look at a share of 0.65: 3.25 units.
        Assert.Equal(3.25, FuelEnergyRule.Burned(20, 0.25, 0.65), 6);

    [Fact]
    public void NoTimeBurnsNothing() => Assert.Equal(0, FuelEnergyRule.Burned(20, 0, 1));
}
