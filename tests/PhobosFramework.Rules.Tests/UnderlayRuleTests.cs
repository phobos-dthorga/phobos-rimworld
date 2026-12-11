using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class UnderlayRuleTests
{
    [Fact]
    public void AParkedVehicleLaysItsPieces() =>
        Assert.True(UnderlayRule.Lays(spawned: true, players: true, moving: false));

    // The owner's answer of 12 Dec 2026 (R5): the engine starting where it stands no longer matters; only moving takes them up.
    [Fact]
    public void AMovingVehicleLaysNothing() =>
        Assert.False(UnderlayRule.Lays(spawned: true, players: true, moving: true));

    [Fact]
    public void AnotherFactionsVehicleLaysNothing() =>
        Assert.False(UnderlayRule.Lays(spawned: true, players: false, moving: false));

    [Fact]
    public void AVehicleOffTheMapLaysNothing() =>
        Assert.False(UnderlayRule.Lays(spawned: false, players: true, moving: false));

    [Fact]
    public void AnOldHiddenPieceOnAFreeCellIsAdoptedOnce()
    {
        Assert.True(UnderlayRule.Adopts(adoptedBefore: false, oldHiddenKind: true, cellAlreadyHeld: false));
        Assert.False(UnderlayRule.Adopts(adoptedBefore: true, oldHiddenKind: true, cellAlreadyHeld: false));
    }

    [Fact]
    public void ThePlayersOrdinaryPipeIsNeverAdopted() =>
        Assert.False(UnderlayRule.Adopts(adoptedBefore: false, oldHiddenKind: false, cellAlreadyHeld: false));

    [Fact]
    public void ACellAlreadyHeldIsNotAdoptedTwice() =>
        Assert.False(UnderlayRule.Adopts(adoptedBefore: false, oldHiddenKind: true, cellAlreadyHeld: true));

    [Fact]
    public void AFixedTopUpTakesWater() =>
        Assert.True(UnderlayRule.ServiceTakesWater(10f, null, null));

    [Fact]
    public void ALocomotivesWaterStopTakesWaterThroughItsParameter()
    {
        Assert.True(UnderlayRule.ServiceTakesWater(0f, "feedWaterLitres", "feedWaterLitresScaled"));
        Assert.True(UnderlayRule.ServiceTakesWater(0f, null, "feedWaterLitresScaled"));
    }

    [Fact]
    public void AServiceWithNoWaterTakesNone() =>
        Assert.False(UnderlayRule.ServiceTakesWater(0f, null, ""));
}
