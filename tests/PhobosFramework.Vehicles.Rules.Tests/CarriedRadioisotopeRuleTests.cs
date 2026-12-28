using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>A radioisotope generator that works where it is carried (Framework 0.707.0; docs/development/rtg-carried.md, RC1 to RC8).</summary>
public class CarriedRadioisotopeRuleTests
{
    static readonly CarriedGenerator Small = new(150, 10.5, true);
    static readonly CarriedGenerator Medium = new(300, 21, true);
    static readonly CarriedGenerator Large = new(600, 42, false);
    static readonly CarriedGenerator Cracked = new(0, 0, true);

    [Fact]
    public void NothingCarriedGivesNothing()
    {
        Assert.False(CarriedRadioisotopeRule.Split(new List<CarriedGenerator>(), 1).Any);
        Assert.Equal(CarriedSupply.None, CarriedRadioisotopeRule.Split(null!, 1));
    }

    [Fact]
    public void WithoutACradleEverythingIsLoose()
    {
        CarriedSupply supply = CarriedRadioisotopeRule.Split(new[] { Small, Medium }, 0);
        Assert.Equal(0, supply.Cradled);
        Assert.Equal(2, supply.Loose);
        Assert.Equal(450, supply.LooseWatts, 6);
        Assert.Equal(31.5, supply.LooseHeat, 6);
        Assert.Equal(450, supply.Watts, 6);
    }

    [Fact]
    public void TheCradleTakesTheStrongestThatFits()
    {
        CarriedSupply supply = CarriedRadioisotopeRule.Split(new[] { Small, Large, Medium }, 1);
        Assert.Equal(1, supply.Cradled);
        Assert.Equal(300, supply.CradleWatts, 6);     // the 300 W, not the larger 600 W, which is too big for a cradle
        Assert.Equal(21, supply.CradleHeat, 6);
        Assert.Equal(2, supply.Loose);
        Assert.Equal(750, supply.LooseWatts, 6);
    }

    [Fact]
    public void ACrackedOneTakesNoCradleAndCountsNowhere()
    {
        CarriedSupply supply = CarriedRadioisotopeRule.Split(new[] { Cracked, Small }, 1);
        Assert.Equal(1, supply.Cradled);
        Assert.Equal(150, supply.CradleWatts, 6);
        Assert.Equal(0, supply.Loose);
        Assert.False(CarriedRadioisotopeRule.Split(new[] { Cracked }, 1).Any);
    }

    [Fact]
    public void TwoCradlesTakeTwo()
    {
        CarriedSupply supply = CarriedRadioisotopeRule.Split(new[] { Small, Small, Medium }, 2);
        Assert.Equal(2, supply.Cradled);
        Assert.Equal(450, supply.CradleWatts, 6);
        Assert.Equal(1, supply.Loose);
    }

    [Theory]
    [InlineData(-20, 0, -20)]
    [InlineData(-20, 10.5, -9.5)]     // a 150 W one keeps the cargo about 10 degrees above the air
    [InlineData(30, 21, 51)]          // and it does in a hot biome too
    public void LooseHeatWarmsTheCargo(double air, double heat, double cargo) =>
        Assert.Equal(cargo, CarriedRadioisotopeRule.CargoCelsius(air, heat), 6);

    [Theory]
    [InlineData(-30, 0, -30)]
    [InlineData(-30, 10.5, -14.25)]   // a 150 W one: about 16 degrees warmer
    [InlineData(-30, 21, 1.5)]
    [InlineData(10, 21, 20)]          // the flap closes at 20
    [InlineData(35, 21, 35)]          // and it never cools them
    public void TheCradleWarmsTheBatteriesUpToItsFlap(double air, double heat, double battery) =>
        Assert.Equal(battery, CarriedRadioisotopeRule.BatteryCelsius(air, heat), 6);

    [Fact]
    public void ALooseOneGivesASmallDoseAndNothingWithout()
    {
        Assert.Equal(0.0002, CarriedRadioisotopeRule.LooseDose(150, 1), 9);
        Assert.Equal(0.0002 * 24 * 15 * 2, CarriedRadioisotopeRule.LooseDose(300, 24 * 15), 9);   // a quadrum beside a 300 W one
        Assert.Equal(0, CarriedRadioisotopeRule.LooseDose(0, 10));
        Assert.Equal(0, CarriedRadioisotopeRule.LooseDose(150, 0));
    }

    [Theory]
    [InlineData(-20, 21, -9.5)]     // a 300 W one: about ten degrees warmer
    [InlineData(-30, 84, -15)]      // a 1,200 W one: no more than fifteen
    [InlineData(15, 21, 20)]        // never above twenty
    [InlineData(25, 21, 25)]        // never cools
    [InlineData(-20, 0, -20)]       // nothing carried
    public void CarriedGeneratorsWarmANightCamp(double air, double heat, double camp) =>
        Assert.Equal(camp, CarriedRadioisotopeRule.CampCelsius(air, heat), 6);
}
