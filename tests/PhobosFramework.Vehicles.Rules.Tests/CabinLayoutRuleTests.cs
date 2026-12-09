using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Walk-in cabins (docs/development/vehicle-cabins.md): reading a layout.</summary>
public class CabinLayoutRuleTests
{
    [Fact]
    public void ASeatedCabinReadsNoseFirst()
    {
        CabinPlan plan = CabinLayoutRule.Parse(new[] { "S.S", "S.S", ".E." });
        Assert.True(plan.Valid, string.Join("; ", plan.Problems));
        Assert.Equal(3, plan.Width);
        Assert.Equal(3, plan.Length);
        // The first row is the top of the map; the way out is on the bottom row.
        Assert.Equal(CabinCell.Seat, plan.Cells[0, 2]);
        Assert.Equal(1, plan.WayOutX);
        Assert.Equal(0, plan.WayOutZ);
        Assert.Equal(4, CabinLayoutRule.Count(plan, CabinCell.Seat));
    }

    [Fact]
    public void ALitterIsAHeadOverAFoot()
    {
        CabinPlan plan = CabinLayoutRule.Parse(new[] { "L.L", "l.l", ".E." });
        Assert.True(plan.Valid, string.Join("; ", plan.Problems));
        Assert.Equal(2, CabinLayoutRule.Count(plan, CabinCell.LitterFoot));
    }

    [Fact]
    public void AHalfLitterIsRefused()
    {
        Assert.False(CabinLayoutRule.Parse(new[] { "L..", "...", ".E." }).Valid);
        Assert.False(CabinLayoutRule.Parse(new[] { "...", "l..", ".E." }).Valid);
    }

    [Fact]
    public void ACabinNeedsExactlyOneWayOut()
    {
        Assert.False(CabinLayoutRule.Parse(new[] { "S.S", "..." }).Valid);
        Assert.False(CabinLayoutRule.Parse(new[] { "E.E" }).Valid);
    }

    [Fact]
    public void RowsMustBeEvenAndKnown()
    {
        Assert.False(CabinLayoutRule.Parse(new[] { "S.S", "S.", ".E." }).Valid);
        Assert.False(CabinLayoutRule.Parse(new[] { "S?S", ".E." }).Valid);
        Assert.False(CabinLayoutRule.Parse(new string[0]).Valid);
    }
}

/// <summary>Framework 0.573.1: a cabin's map is its plan with a wall round it, never too narrow for the game's camera.</summary>
public class CabinMapSideTests
{
    [Fact]
    public void TheOspreysThreeWideCabinGetsAWallEachSide()
    {
        Assert.Equal(5, CabinLayoutRule.MapSide(3));
        Assert.Equal(1, CabinLayoutRule.Margin(3));
    }

    [Fact]
    public void ALongCabinGetsAWallAtEachEnd()
    {
        Assert.Equal(15, CabinLayoutRule.MapSide(13));
        Assert.Equal(1, CabinLayoutRule.Margin(13));
    }

    [Fact]
    public void ANarrowPlanIsNeverBelowWhatTheCameraNeeds()
    {
        // The game's camera keeps 2 cells from every edge: a side under 4 leaves it nowhere to rest, so it shakes.
        for (int side = 1; side <= 20; side++) Assert.True(CabinLayoutRule.MapSide(side) >= CabinLayoutRule.CameraMinMapSide);
        Assert.Equal(4, CabinLayoutRule.MapSide(1));
        Assert.Equal(1, CabinLayoutRule.Margin(1));
    }

    [Fact]
    public void ThePlanAlwaysHasAWallOnBothSides()
    {
        for (int side = 1; side <= 20; side++)
        {
            int low = CabinLayoutRule.Margin(side);
            int high = CabinLayoutRule.MapSide(side) - side - low;
            Assert.True(low >= 1 && high >= 1, $"side {side}: {low} and {high}");
        }
    }
}

/// <summary>Framework 0.211.1: seats and cabin share one limit.</summary>
public class CabinRoomRuleTests
{
    [Fact]
    public void AnEmptyOspreyTakesTwentyFourIntoItsCabin() => Assert.Equal(24, CabinRoomRule.CabinRoom(24, 0, 24, 0));

    [Fact]
    public void ThoseSeatedLeaveLessRoomInTheCabin()
    {
        Assert.Equal(14, CabinRoomRule.CabinRoom(24, 10, 24, 0));
        Assert.Equal(4, CabinRoomRule.CabinRoom(24, 10, 24, 10));
        Assert.Equal(0, CabinRoomRule.CabinRoom(24, 24, 24, 0));
    }

    [Fact]
    public void TheCabinHoldsNoMoreThanItsPlaces()
    {
        // The litter kit's cabin: 14 places, whatever the seats.
        Assert.Equal(14, CabinRoomRule.CabinRoom(24, 0, 14, 0));
        Assert.Equal(0, CabinRoomRule.CabinRoom(24, 0, 14, 14));
    }

    [Fact]
    public void WithNoPassengerSeatsTheCabinsPlacesAreTheLimit() => Assert.Equal(6, CabinRoomRule.CabinRoom(0, 0, 8, 2));

    [Fact]
    public void RoomIsNeverBelowNothing() => Assert.Equal(0, CabinRoomRule.CabinRoom(24, 20, 24, 10));

    [Fact]
    public void ASeatIsFreeOnlyWhileSeatedAndCabinTogetherLeaveOne()
    {
        Assert.True(CabinRoomRule.SeatFree(24, 10, 13));
        Assert.False(CabinRoomRule.SeatFree(24, 10, 14));
        Assert.False(CabinRoomRule.SeatFree(24, 0, 24));
    }
}
