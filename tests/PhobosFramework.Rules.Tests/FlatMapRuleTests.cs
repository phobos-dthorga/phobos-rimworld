using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class FlatMapRuleTests
{
    /// <summary>A place by its longitude and latitude, as the game's planet has them: longitude 0 down the negative Z, the north pole up the Y.</summary>
    static Globe3 Place(double longitude, double latitude)
    {
        double lon = longitude * Math.PI / 180, lat = latitude * Math.PI / 180;
        return new Globe3(Math.Sin(lon) * Math.Cos(lat), Math.Sin(lat), -Math.Cos(lon) * Math.Cos(lat));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(140, -37)]
    [InlineData(-75, 62)]
    public void EastIsRightAndNorthIsUp(double longitude, double latitude)
    {
        var map = new FlatMapRule(Place(longitude, latitude), 0.3, 2.0);
        (double x, double y) = map.At(Place(longitude, latitude));
        Assert.Equal(0.5, x, 9);
        Assert.Equal(0.5, y, 9);
        Assert.True(map.At(Place(longitude + 3, latitude)).X > 0.5);
        Assert.True(map.At(Place(longitude, latitude + 3)).Y < 0.5);
    }

    [Fact]
    public void APointOfThePictureIsThePlaceItShows()
    {
        var map = new FlatMapRule(Place(140, -37), 0.9, 2.5);
        foreach ((double x, double y) in new[] { (0.1, 0.2), (0.5, 0.5), (0.93, 0.88), (0.3, 0.99) })
        {
            (double backX, double backY) = map.At(map.From(x, y)!.Value);
            Assert.Equal(x, backX, 9);
            Assert.Equal(y, backY, 9);
        }
    }

    [Fact]
    public void DistanceFromTheMiddleIsTrue()
    {
        // A tenth of a radian of latitude, in a picture half a radian across half of it: a tenth of its width.
        var map = new FlatMapRule(Place(20, 10), 0.5, 1.0);
        (double _, double y) = map.At(Place(20, 10 + 0.1 * 180 / Math.PI));
        Assert.Equal(0.4, y, 6);
    }

    [Fact]
    public void ItHoldsEveryPlaceAndIsNeverCloserThanAsked()
    {
        var places = new List<Globe3> { Place(100, 5), Place(131, 20), Place(112, -33) };
        FlatMapRule map = FlatMapRule.Holding(places, 3.5, 0.05);
        Assert.All(places, place => Assert.True(map.Shows(place, 0.02)));
        Assert.Equal(0.05, FlatMapRule.Holding(new List<Globe3> { Place(100, 5) }, 3.5, 0.05).HalfWidth, 9);
        // Opposite sides of the planet still give a picture.
        FlatMapRule whole = FlatMapRule.Holding(new List<Globe3> { Place(0, 0), Place(180, 0) }, 2.0, 0.05);
        Assert.True(whole.HalfWidth <= Math.PI);
    }

    [Fact]
    public void ThereIsNothingPastTheFarSide() => Assert.Null(new FlatMapRule(Place(0, 0), Math.PI, 1.0).From(0.01, 0.01));

    [Fact]
    public void NoonIsLightAndMidnightDark()
    {
        Globe3 sun = Place(30, 0);
        Assert.Equal(0, FlatMapRule.Night(Place(30, 0), sun), 9);
        Assert.Equal(1, FlatMapRule.Night(Place(210, 0), sun), 9);
        Assert.Equal(0.5, FlatMapRule.Night(Place(120, 0), sun), 6);
    }
}
