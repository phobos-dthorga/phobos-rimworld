using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class FuelMassRuleTests
{
    [Fact]
    public void AFullDesignTankWeighsItsFigure() => Assert.Equal(400, FuelMassRule.Kg(500, 400, 500), 6);

    [Fact]
    public void ExtraFuelWeighsAsMuchAUnit()
    {
        // A ferry tank's three quarters again: 875 units in a design of 500 that weighs 400 kg full.
        Assert.Equal(700, FuelMassRule.Kg(875, 400, 500), 6);
    }

    [Fact]
    public void UnknownFiguresWeighNothing()
    {
        Assert.Equal(0, FuelMassRule.Kg(100, 0, 500));
        Assert.Equal(0, FuelMassRule.Kg(100, 400, 0));
        Assert.Equal(0, FuelMassRule.Kg(-5, 400, 500));
    }
}
