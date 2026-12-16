using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class AircraftDestinationRuleTests
{
    // The C-17's case (10 Dec 2026): its own rule closes every tile, the world's ground is open.
    static DestinationAdd ClosedByItsOwnRule(DestinationKind kind, bool attackable = true, bool tooSoon = false, bool hasMap = false) =>
        AircraftDestinationRule.Add(settingOn: true, kind, hasMap, aircraftGroundOpen: false, worldGroundOpen: true, attackable, tooSoon);

    [Fact]
    public void AnAttackableTownIsOfferedTheAttack()
    {
        Assert.Equal(DestinationAdd.AttackTown, ClosedByItsOwnRule(DestinationKind.Town));
    }

    [Fact]
    public void AnOpenTileIsOfferedALanding()
    {
        Assert.Equal(DestinationAdd.LandHere, ClosedByItsOwnRule(DestinationKind.OpenTile));
    }

    [Fact]
    public void AMarkWithNoMapOfItsOwnIsLandedOnAsItsTile()
    {
        // The owner's report of 14 Dec 2026: the C-17 had nothing it could do at a relay mast.
        Assert.Equal(DestinationAdd.LandHere, ClosedByItsOwnRule(DestinationKind.MarkOnTile));
        Assert.Equal(DestinationRefusal.OpenGround, AircraftDestinationRule.Refusal(DestinationKind.MarkOnTile, true, false));
    }

    [Fact]
    public void APlaceWithNoWayInIsLandedBesideByEveryAircraft()
    {
        // The owner's report of 16 Dec 2026: the C-17 had nothing it could do at Medieval 2's travelling merchant's guild. Vehicle
        // Framework offers nothing there whatever the aircraft's own ground rule, so an aircraft whose ground is open gets it too.
        Assert.Equal(DestinationAdd.LandBeside, ClosedByItsOwnRule(DestinationKind.PlaceNoWayIn));
        Assert.Equal(DestinationAdd.LandBeside, AircraftDestinationRule.Add(true, DestinationKind.PlaceNoWayIn, false, true, true, false, false));
        // Landing beside enters no map, so a place left lately still takes it.
        Assert.Equal(DestinationAdd.LandBeside, ClosedByItsOwnRule(DestinationKind.PlaceNoWayIn, tooSoon: true));
        // Not with its map open, over water or mountains, or with the setting off.
        Assert.Equal(DestinationAdd.None, ClosedByItsOwnRule(DestinationKind.PlaceNoWayIn, hasMap: true));
        Assert.Equal(DestinationAdd.None, AircraftDestinationRule.Add(true, DestinationKind.PlaceNoWayIn, false, true, false, false, false));
        Assert.Equal(DestinationAdd.None, AircraftDestinationRule.Add(false, DestinationKind.PlaceNoWayIn, false, true, true, false, false));
        Assert.Equal(DestinationRefusal.NothingAtPlace, AircraftDestinationRule.Refusal(DestinationKind.PlaceNoWayIn, true, false));
    }

    [Fact]
    public void ATownThatCannotBeAttackedOrWasLeftLatelyGetsNothing()
    {
        Assert.Equal(DestinationAdd.None, ClosedByItsOwnRule(DestinationKind.Town, attackable: false));
        Assert.Equal(DestinationAdd.None, ClosedByItsOwnRule(DestinationKind.Town, tooSoon: true));
    }

    [Fact]
    public void OtherPlacesAndOpenMapsAreLeftToVehicleFramework()
    {
        Assert.Equal(DestinationAdd.None, ClosedByItsOwnRule(DestinationKind.OtherPlace));
        Assert.Equal(DestinationAdd.None, ClosedByItsOwnRule(DestinationKind.Town, hasMap: true));
    }

    [Fact]
    public void NothingIsAddedWhereVehicleFrameworkAlreadyOffersItOrTheWorldIsClosed()
    {
        // The aircraft's own rule lets it on: Vehicle Framework offered both itself.
        Assert.Equal(DestinationAdd.None, AircraftDestinationRule.Add(true, DestinationKind.Town, false, true, true, true, false));
        // Mountains, water or orbit: closed to everyone.
        Assert.Equal(DestinationAdd.None, AircraftDestinationRule.Add(true, DestinationKind.OpenTile, false, false, false, true, false));
    }

    [Fact]
    public void TheSettingOffLeavesTheAuthorsRule()
    {
        Assert.Equal(DestinationAdd.None, AircraftDestinationRule.Add(false, DestinationKind.Town, false, false, true, true, false));
        Assert.Equal(DestinationAdd.None, AircraftDestinationRule.Add(false, DestinationKind.OpenTile, false, false, true, true, false));
    }

    [Fact]
    public void ARefusalNamesTheGroundFirstThenTheWaitThenThePlace()
    {
        Assert.Equal(DestinationRefusal.Ground, AircraftDestinationRule.Refusal(DestinationKind.Town, worldGroundOpen: false, tooSoon: true));
        Assert.Equal(DestinationRefusal.TooSoon, AircraftDestinationRule.Refusal(DestinationKind.Town, worldGroundOpen: true, tooSoon: true));
        Assert.Equal(DestinationRefusal.OpenGround, AircraftDestinationRule.Refusal(DestinationKind.OpenTile, true, false));
        Assert.Equal(DestinationRefusal.NothingAtPlace, AircraftDestinationRule.Refusal(DestinationKind.Town, true, false));
        Assert.Equal(DestinationRefusal.NothingAtPlace, AircraftDestinationRule.Refusal(DestinationKind.OtherPlace, true, false));
    }
}
