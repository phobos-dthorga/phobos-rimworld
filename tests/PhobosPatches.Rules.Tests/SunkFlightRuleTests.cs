using Phobos.VehicleFrameworkPatches.Rules;
using Xunit;

namespace Phobos.Patches.Rules.Tests;

public class SunkFlightRuleTests
{
    const double Radius = 100.0;

    [Fact]
    public void APlaceOnTheGroundIsNotSunk() => Assert.False(SunkFlightRule.Sunk(Radius * Radius, Radius * Radius));

    [Fact]
    public void APlaceALittleUnderTheCurveBetweenTwoTilesIsNotSunk() => Assert.False(SunkFlightRule.Sunk(99.9 * 99.9, Radius * Radius));

    [Fact]
    public void APlaceAboveTheGroundIsNotSunk() => Assert.False(SunkFlightRule.Sunk(120.0 * 120.0, Radius * Radius));

    [Fact]
    public void ThePlanetsMiddleIsSunk() => Assert.True(SunkFlightRule.Sunk(0.0, Radius * Radius));

    /// <summary>The owner's Osprey, 23 Dec 2026: saved at (4.898, 11.318, 20.311), about 23.8 from the middle of a planet of radius 100.</summary>
    [Fact]
    public void TheOwnersOspreyIsSunk() =>
        Assert.True(SunkFlightRule.Sunk(4.898 * 4.898 + 11.318 * 11.318 + 20.311 * 20.311, Radius * Radius));

    [Fact]
    public void ASmallSinkIsCaughtToo() => Assert.True(SunkFlightRule.Sunk(90.0 * 90.0, Radius * Radius));

    [Fact]
    public void NothingIsSunkWithNoRadiusToJudgeBy() => Assert.False(SunkFlightRule.Sunk(0.0, 0.0));

    [Fact]
    public void LiftPutsASunkPointBackOnTheGround() => Assert.Equal(Radius, 23.76 * SunkFlightRule.Lift(23.76, Radius), 6);

    [Fact]
    public void LiftGivesNothingWhereTheDirectionIsLost() => Assert.Equal(0.0, SunkFlightRule.Lift(0.0, Radius));
}
