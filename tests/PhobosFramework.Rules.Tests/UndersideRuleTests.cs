using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class UndersideRuleTests
{
    [Fact]
    public void AParkedVehicleLaysItsPieces() =>
        Assert.True(UndersideRule.Lays(spawned: true, players: true, moving: false));

    // The owner's answer of 12 Dec 2026 (R5): the engine starting where it stands no longer matters; only moving takes them up.
    [Fact]
    public void AMovingVehicleLaysNothing() =>
        Assert.False(UndersideRule.Lays(spawned: true, players: true, moving: true));

    // 29 Dec 2026: a Hind flying over the map laid its conduits in the air, and its battery metered the patch it had left there.
    [Fact]
    public void AnAircraftInTheAirLaysNothing() =>
        Assert.False(UndersideRule.Lays(spawned: true, players: true, moving: false, airborne: true));

    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, true)]
    public void APieceLeftBehindIsTakenUp(bool sameMap, bool beneath, bool takenUp)
    {
        Assert.Equal(takenUp, UndersideRule.TakesUpLeftBehind(laidByUs: true, sameMap, beneath));
        Assert.False(UndersideRule.TakesUpLeftBehind(laidByUs: false, sameMap, beneath));
    }

    [Fact]
    public void AnotherFactionsVehicleLaysNothing() =>
        Assert.False(UndersideRule.Lays(spawned: true, players: false, moving: false));

    [Fact]
    public void AVehicleOffTheMapLaysNothing() =>
        Assert.False(UndersideRule.Lays(spawned: false, players: true, moving: false));

    [Fact]
    public void AnOldHiddenPieceOnAFreeCellIsAdoptedOnce()
    {
        Assert.True(UndersideRule.Adopts(adoptedBefore: false, oldHiddenKind: true, cellAlreadyHeld: false));
        Assert.False(UndersideRule.Adopts(adoptedBefore: true, oldHiddenKind: true, cellAlreadyHeld: false));
    }

    [Fact]
    public void ThePlayersOrdinaryPipeIsNeverAdopted() =>
        Assert.False(UndersideRule.Adopts(adoptedBefore: false, oldHiddenKind: false, cellAlreadyHeld: false));

    [Fact]
    public void ACellAlreadyHeldIsNotAdoptedTwice() =>
        Assert.False(UndersideRule.Adopts(adoptedBefore: false, oldHiddenKind: true, cellAlreadyHeld: true));

    [Fact]
    public void AFixedTopUpTakesWater() =>
        Assert.True(UndersideRule.ServiceTakesWater(10f, null, null));

    [Fact]
    public void ALocomotivesWaterStopTakesWaterThroughItsParameter()
    {
        Assert.True(UndersideRule.ServiceTakesWater(0f, "feedWaterLitres", "feedWaterLitresScaled"));
        Assert.True(UndersideRule.ServiceTakesWater(0f, null, "feedWaterLitresScaled"));
    }

    [Fact]
    public void AServiceWithNoWaterTakesNone() =>
        Assert.False(UndersideRule.ServiceTakesWater(0f, null, ""));

    // ---- The shared underside rules (Framework 0.776.0, the owner's card pu-one-rule) ----

    [Fact]
    public void NoPlayerPieceGoesUnderAHostThatOwnsTheNetwork()
    {
        Assert.False(UndersideRule.PlayerMayLayUnder(hostOwnsNetworkThere: true));
        Assert.True(UndersideRule.PlayerMayLayUnder(hostOwnsNetworkThere: false));
    }

    [Fact]
    public void OnePieceOfANetworkACell()
    {
        Assert.Equal(PieceMeeting.Lays, UndersideRule.Meets(sameNetworkHere: false, mayReplace: false));
        Assert.Equal(PieceMeeting.Replaces, UndersideRule.Meets(sameNetworkHere: true, mayReplace: true));
        Assert.Equal(PieceMeeting.Refused, UndersideRule.Meets(sameNetworkHere: true, mayReplace: false));
    }

    [Fact]
    public void AValveLeftOnAPipesCellKeepsCounting()
    {
        Assert.True(UndersideRule.ValveCounts(countedIsValve: true, comingIsValve: false));
        Assert.False(UndersideRule.ValveCounts(countedIsValve: false, comingIsValve: true));
        Assert.False(UndersideRule.ValveCounts(countedIsValve: false, comingIsValve: false));
    }

    [Fact]
    public void PiecesWeLayRefundNothing()
    {
        Assert.False(UndersideRule.RefundsWhenTakenApart(laidByUs: true));
        Assert.True(UndersideRule.RefundsWhenTakenApart(laidByUs: false));
    }

    [Fact]
    public void WeNeverLayWhereAPieceIsOrWasTakenUpOrCannotStand()
    {
        Assert.True(UndersideRule.WeLay(pieceAlreadyHere: false, playerTookOneUpHere: false, canStandHere: true));
        Assert.False(UndersideRule.WeLay(pieceAlreadyHere: true, playerTookOneUpHere: false, canStandHere: true));
        Assert.False(UndersideRule.WeLay(pieceAlreadyHere: false, playerTookOneUpHere: true, canStandHere: true));
        Assert.False(UndersideRule.WeLay(pieceAlreadyHere: false, playerTookOneUpHere: false, canStandHere: false));
    }

    // Rule 6: a building's own footprint carries its goods from side to side, but for a heated line; a vehicle is a tank on a hose.
    [Fact]
    public void ARunPassesThroughABuildingButNoHeatedLineAndNoVehicle()
    {
        Assert.True(UndersideRule.PassesThrough(UndersideHost.Building, lineKeepsHeat: false));
        Assert.False(UndersideRule.PassesThrough(UndersideHost.Building, lineKeepsHeat: true));
        Assert.False(UndersideRule.PassesThrough(UndersideHost.Vehicle, lineKeepsHeat: false));
    }

    // A loose piece left under a building counts for nothing; a vehicle keeps the player's pipe as part of the run.
    [Fact]
    public void APieceUnderABuildingThatOwnsTheNetworkJoinsNothing()
    {
        Assert.False(UndersideRule.PieceBeneathJoins(UndersideHost.Building, hostOwnsNetwork: true));
        Assert.True(UndersideRule.PieceBeneathJoins(UndersideHost.Building, hostOwnsNetwork: false));
    }

    [Fact]
    public void APieceUnderAVehicleStillJoins()
    {
        Assert.True(UndersideRule.PieceBeneathJoins(UndersideHost.Vehicle, hostOwnsNetwork: true));
        Assert.True(UndersideRule.PieceBeneathJoins(UndersideHost.Vehicle, hostOwnsNetwork: false));
    }

    [Fact]
    public void ABuildingClearsItsGroundAndAVehicleNever()
    {
        Assert.True(UndersideRule.TakesUpPlayersPiece(UndersideHost.Building, hostOwnsNetwork: true));
        Assert.False(UndersideRule.TakesUpPlayersPiece(UndersideHost.Building, hostOwnsNetwork: false));
        Assert.False(UndersideRule.TakesUpPlayersPiece(UndersideHost.Vehicle, hostOwnsNetwork: true));
    }

    // The owner's card pu-vehicles-our-pipes: "Yes, for vehicles with a tank that can hold the good".
    [Fact]
    public void OnlyAParkedVehicleWhoseTankTakesTheGoodMeetsOurPipe()
    {
        Assert.True(UndersideRule.VehicleMeetsPipe(parked: true, tankTakesGood: true));
        Assert.False(UndersideRule.VehicleMeetsPipe(parked: true, tankTakesGood: false));
        Assert.False(UndersideRule.VehicleMeetsPipe(parked: false, tankTakesGood: true));
    }

    // The owner's card pu-old-pipes: "Take them up once, at the next load: Only for buildings though, not for vehicles of any kind".
    [Fact]
    public void OldPipesAreTakenUpOnceAndOnlyUnderBuildings()
    {
        Assert.True(UndersideRule.TakesUpOldPiece(UndersideHost.Building, hostOwnsNetwork: true, alreadyDone: false));
        Assert.False(UndersideRule.TakesUpOldPiece(UndersideHost.Building, hostOwnsNetwork: true, alreadyDone: true));
        Assert.False(UndersideRule.TakesUpOldPiece(UndersideHost.Vehicle, hostOwnsNetwork: true, alreadyDone: false));
        Assert.False(UndersideRule.TakesUpOldPiece(UndersideHost.Building, hostOwnsNetwork: false, alreadyDone: false));
    }

    // Slice 4: at the owner's load of 18 Dec 2026 a pipe printed while the map was drawn built its network, and its colour change asked for a redraw too early.
    [Fact]
    public void ANetworkWorkedOutWhileDrawingRedrawsAtTheNextFrame()
    {
        Assert.True(UndersideRule.RedrawsNow(whileDrawing: false));
        Assert.False(UndersideRule.RedrawsNow(whileDrawing: true));
    }

    [Fact]
    public void LeftOverRedrawsWaitUntilDrawingIsOver()
    {
        Assert.True(UndersideRule.RedrawsLeftOver(waiting: 3, whileDrawing: false));
        Assert.False(UndersideRule.RedrawsLeftOver(waiting: 3, whileDrawing: true));
        Assert.False(UndersideRule.RedrawsLeftOver(waiting: 0, whileDrawing: false));
    }
}
