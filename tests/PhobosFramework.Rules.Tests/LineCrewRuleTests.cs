using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class LineCrewRuleTests
{
    static readonly double[] Laying = { 0.4, 0.3, 0.3 };

    [Fact]
    public void WithNoMachinesTheWorkIsAsItWas()
    {
        Assert.Equal(1, LineCrewRule.Together(Array.Empty<double>(), 8), 6);
        Assert.Equal(1, LineCrewRule.SpeedUp(Laying, new double[] { 1, 1, 1 }), 6);
        Assert.Equal(0.4, LineCrewRule.TimeAt(0, Laying, new double[] { 1, 1, 1 }), 6);
    }

    [Fact]
    public void ASecondMachineAddsHalfAsMuchAndNothingPassesTheLimit()
    {
        Assert.Equal(4, LineCrewRule.Together(new double[] { 4 }, 8), 6);
        Assert.Equal(5.5, LineCrewRule.Together(new double[] { 4, 4 }, 8), 6);
        Assert.Equal(5, LineCrewRule.Together(new double[] { 3, 4 }, 8), 6);
        Assert.Equal(8, LineCrewRule.Together(new double[] { 4, 4, 4, 4, 4 }, 8), 6);
    }

    [Fact]
    public void AMachineSlowerThanAPersonIsNoHindrance() => Assert.Equal(3, LineCrewRule.Together(new[] { 0.2, 3 }, 8), 6);

    [Theory]
    [InlineData(4, 1)]
    [InlineData(9.2, 2)]
    [InlineData(40, 4)]
    public void ATruckCarriesAsMuchFasterAsItIsThanWalking(double speed, double factor) => Assert.Equal(factor, LineCrewRule.Carries(speed, 4.6, 4), 6);

    [Fact]
    public void AnAircraftThatCarriesAndRaisesHalvesTheWork()
    {
        double[] factors = { 4, 1, 3 };
        Assert.Equal(2, LineCrewRule.SpeedUp(Laying, factors), 6);
        // Over half the time is spent digging by hand, and the aircraft stands for that long.
        Assert.Equal(0.6, LineCrewRule.TimeAt(1, Laying, factors), 6);
        Assert.Equal(0.4, LineCrewRule.TimeAt(0, Laying, factors) + LineCrewRule.TimeAt(2, Laying, factors), 6);
    }

    [Fact]
    public void AStepTheWorkDoesNotHaveIsNeverSpedUp()
    {
        Assert.Equal(1, LineCrewRule.SpeedUp(new[] { 0.5, 0, 0.5 }, new double[] { 1, 8, 1 }), 6);
        Assert.Equal(0, LineCrewRule.TimeAt(1, new[] { 0.5, 0, 0.5 }, new double[] { 1, 8, 1 }), 6);
    }
}
