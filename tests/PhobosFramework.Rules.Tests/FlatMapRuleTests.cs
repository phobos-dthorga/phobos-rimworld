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
        Assert.True(whole.HalfWidth <= FlatMapRule.Widest(2.0));
    }

    [Fact]
    public void AWideLowPictureHoldsPlacesFarApartFromNorthToSouth()
    {
        // The mail's map is more than five times as wide as it is high. Stopped at half the globe, these two were cut off it.
        var places = new List<Globe3> { Place(10, 50), Place(20, -45) };
        FlatMapRule map = FlatMapRule.Holding(places, 5.44, 0.05);
        Assert.True(map.HalfWidth > Math.PI);
        Assert.All(places, place => Assert.True(map.Shows(place, 0.03)));
        // Asked again for the same places it is the same picture, so nothing is painted afresh.
        Assert.True(map.Same(FlatMapRule.Holding(places, 5.44, 0.05)));
        Assert.False(map.Same(FlatMapRule.Holding(new List<Globe3> { Place(10, 50), Place(20, -40) }, 5.44, 0.05)));
    }

    [Fact]
    public void AWindowIsDraggedWithTheMouseAndComesCloserAboutIt()
    {
        (double atX, double atY) = FlatMapWindow.Whole.InWindow(0.3, 0.8);
        Assert.Equal(0.3, atX, 9);
        Assert.Equal(0.8, atY, 9);
        FlatMapWindow near = FlatMapWindow.Whole.Sized(0.25, 0.7, 0.2);
        (double underX, double underY) = near.Under(0.7, 0.2);
        Assert.Equal(0.7, underX, 9);
        Assert.Equal(0.2, underY, 9);
        // Dragged right by a tenth, a point is seen a tenth further right, however close the window is.
        (double x, double y) = near.Dragged(0.1, -0.05).InWindow(underX, underY);
        Assert.Equal(0.8, x, 9);
        Assert.Equal(0.15, y, 9);
    }

    [Fact]
    public void APictureMadeThroughAWindowShowsWhatTheWindowDid()
    {
        var map = new FlatMapRule(Place(140, -37), 0.6, 5.0);
        FlatMapWindow window = FlatMapWindow.Whole.Sized(0.5, 0.8, 0.5).Dragged(0.1, 0.2);
        FlatMapRule own = map.Through(window)!;
        Assert.Equal(0.3, own.HalfWidth, 9);
        // The same place is in the middle of both.
        (double x, double y) = map.At(own.Middle);
        (double seenX, double seenY) = window.InWindow(x, y);
        Assert.Equal(0.5, seenX, 9);
        Assert.Equal(0.5, seenY, 9);
        FlatMapWindow back = map.WindowOn(own);
        Assert.Equal(window.X, back.X, 9);
        Assert.Equal(window.Y, back.Y, 9);
        Assert.Equal(window.Size, back.Size, 9);
        // Past the far side of the globe there is nothing to look at.
        Assert.Null(new FlatMapRule(Place(0, 0), Math.PI, 1.0).Through(new FlatMapWindow(1.6, 0.5, 1)));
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

    // ---- The strip (Framework 0.847.0; the owner's card lc-s5-flat-map) ----

    static FlatMapRule Strip(double longitude) => FlatMapRule.Holding(new[] { Place(longitude, 40) }, 2.0, 0.1, FlatMapLayout.Strip);

    [Fact]
    public void AStripHoldsTheWholePlanetWithTheFirstPlacesLongitudeInItsMiddle()
    {
        FlatMapRule map = Strip(140);
        Assert.Equal(FlatMapLayout.Strip, map.Layout);
        Assert.Equal(Math.PI, map.HalfWidth, 9);
        Assert.Equal(Math.PI / 2, map.HalfHeight, 9);
        // The place's longitude down the middle, the equator across it.
        Assert.Equal(0.5, map.At(Place(140, 0)).X, 9);
        Assert.Equal(0.5, map.At(Place(140, 0)).Y, 9);
        Assert.Equal(0.5, map.At(Place(140, 40)).X, 9);
    }

    [Theory]
    [InlineData(0, 0, 0.5, 0.5)]
    [InlineData(90, 0, 0.75, 0.5)]
    [InlineData(-90, 45, 0.25, 0.25)]
    [InlineData(0, -89.9999, 0.5, 1.0)]
    public void LongitudeRunsAcrossAndLatitudeUpInEqualSteps(double longitude, double latitude, double x, double y)
    {
        (double atX, double atY) = Strip(0).At(Place(longitude, latitude));
        Assert.Equal(x, atX, 4);
        Assert.Equal(y, atY, 4);
    }

    [Fact]
    public void AStripWrapsRoundItsFarSide()
    {
        FlatMapRule map = Strip(170);
        // -175 is 15 degrees east of 170, across the line where longitude turns over: just right of the middle, not off the left.
        Assert.Equal(0.5 + 15.0 / 360, map.At(Place(-175, 0)).X, 6);
        Assert.True(map.At(Place(160, 0)).X < 0.5);
    }

    [Theory]
    [InlineData(0.1, 0.3)]
    [InlineData(0.5, 0.5)]
    [InlineData(0.9, 0.85)]
    public void AStripsPointsComeBackToWhereTheyWere(double x, double y)
    {
        FlatMapRule map = Strip(-60);
        Globe3 at = map.From(x, y)!.Value;
        (double backX, double backY) = map.At(at);
        Assert.Equal(x, backX, 6);
        Assert.Equal(y, backY, 6);
    }

    [Fact]
    public void AStripEndsAtThePolesAndHalfwayRound()
    {
        // Wider than twice as high, a strip cuts the poles off and shows its middle; as high as it is wide, nothing above the poles.
        var wide = new FlatMapRule(Place(0, 0), Math.PI, 3.0, FlatMapLayout.Strip);
        Assert.NotNull(wide.From(0.5, 0.5));
        var tall = new FlatMapRule(Place(0, 0), Math.PI, 1.0, FlatMapLayout.Strip);
        Assert.Null(tall.From(0.5, 0.01));
        Assert.Null(new FlatMapRule(Place(0, 0), Math.PI, 2.0, FlatMapLayout.Strip).Through(new FlatMapWindow(1.6, 0.5, 1)));
    }

    [Fact]
    public void AStripMovedByHandStaysAStrip()
    {
        FlatMapRule map = Strip(0);
        FlatMapRule moved = map.Through(new FlatMapWindow(0.75, 0.5, 0.5))!;
        Assert.Equal(FlatMapLayout.Strip, moved.Layout);
        Assert.Equal(Math.PI / 2, moved.HalfWidth, 9);
        Assert.Equal(0.5, moved.At(Place(90, 0)).X, 6);
        Assert.False(map.Same(new FlatMapRule(map.Middle, map.HalfWidth, 2.0)));
        Assert.Equal(Math.PI, map.Widest(), 9);
    }

    [Fact]
    public void ALineOverTheStripsEdgeIsCut()
    {
        FlatMapRule map = Strip(0);
        Assert.False(GlobePathRule.Whole(map, Place(178, 0), Place(-178, 0)));
        Assert.True(GlobePathRule.Whole(map, Place(10, 0), Place(14, 0)));
    }
}
