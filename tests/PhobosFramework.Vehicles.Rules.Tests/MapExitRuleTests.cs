using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class MapExitRuleTests
{
    [Fact]
    public void DistanceIsCountedToEachSidesLastRow()
    {
        // The owner's tractor of 15 Dec 2026: (41, 6) on a 325 by 325 map.
        Assert.Equal(318, MapExitRule.DistanceToSide(0, 41, 6, 325, 325));
        Assert.Equal(283, MapExitRule.DistanceToSide(1, 41, 6, 325, 325));
        Assert.Equal(6, MapExitRule.DistanceToSide(2, 41, 6, 325, 325));
        Assert.Equal(41, MapExitRule.DistanceToSide(3, 41, 6, 325, 325));
    }

    [Fact]
    public void AVehicleWithinItsLengthOfThePaddedLineIsAtTheSide()
    {
        // A 3 by 6 tractor: Vehicle Framework pads it 4 cells in, so it may leave from up to 10 cells away.
        Assert.True(MapExitRule.AtSide(6, padding: 4, length: 6));
        Assert.True(MapExitRule.AtSide(10, padding: 4, length: 6));
        Assert.False(MapExitRule.AtSide(11, padding: 4, length: 6));
        Assert.False(MapExitRule.AtSide(-1, padding: 4, length: 6));
        // A length of nothing still allows one cell beyond the line.
        Assert.True(MapExitRule.AtSide(5, padding: 4, length: 0));
    }

    [Fact]
    public void TheNearestSideComesFirst()
    {
        Assert.Equal(new[] { 2, 3, 1, 0 }, MapExitRule.SidesNearestFirst(41, 6, 325, 325));
        Assert.Equal(new[] { 0, 1, 2, 3 }, MapExitRule.SidesNearestFirst(162, 162, 325, 325));
    }

    [Fact]
    public void PlacesAlongASideStartNearestAndAlternate()
    {
        Assert.Equal(new[] { 41, 45, 37, 49, 33 }, MapExitRule.AlongSide(41, 4, 320, 4, 5));
        // Near an end, it carries on the other way alone.
        Assert.Equal(new[] { 5, 9, 13, 17 }, MapExitRule.AlongSide(5, 4, 320, 4, 4));
        Assert.Equal(new[] { 4, 8, 12 }, MapExitRule.AlongSide(0, 4, 320, 4, 3));
        Assert.Equal(new[] { 320, 316 }, MapExitRule.AlongSide(400, 4, 320, 4, 2));
    }

    [Fact]
    public void ASideShorterThanTheStepGivesOnePlaceAndNoneTwice()
    {
        Assert.Equal(new[] { 6 }, MapExitRule.AlongSide(6, 4, 8, 10, 12));
        Assert.Empty(MapExitRule.AlongSide(6, 9, 8, 4, 12));
        Assert.Empty(MapExitRule.AlongSide(6, 4, 8, 4, 0));
    }
}
