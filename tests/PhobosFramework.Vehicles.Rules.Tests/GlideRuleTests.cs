using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>An aircraft between places with every engine stopped (docs/development/airmanship.md, AM1).</summary>
public class GlideRuleTests
{
    [Fact]
    public void TheRecordsC17ReachesAboutFiveTiles()
    {
        // AM1's worked example: 8,534 m over ground at 300 m with a figure of 17 is about 140 km, a little under five tiles.
        Assert.Equal(140, GlideRule.ReachKilometres(8534, 300, 17), 0);
        Assert.InRange(GlideRule.ReachTiles(8534, 300, 17), 4.6, 4.7);
        Assert.True(GlideRule.Reaches(8534, 300, 17, 5));
        Assert.False(GlideRule.Reaches(8534, 300, 17, 5.2));
    }

    [Fact]
    public void HigherGroundIsReachedFromLessFar()
    {
        Assert.True(GlideRule.ReachTiles(6000, 0, 14) > GlideRule.ReachTiles(6000, 2000, 14));
        Assert.Equal(0, GlideRule.ReachTiles(1500, 2000, 14));
        // Water reads as the sea, never as a hole in it.
        Assert.Equal(GlideRule.ReachTiles(6000, 0, 14), GlideRule.ReachTiles(6000, -300, 14));
    }

    [Fact]
    public void TheTileBeneathItIsAlwaysInReach()
    {
        Assert.True(GlideRule.Reaches(0, 0, 14, 0));
        Assert.True(GlideRule.Reaches(100, 3000, 4, GlideRule.WithinTile));
    }

    [Fact]
    public void WhatItFlewIsGoneFromItsReach()
    {
        // Half way along its glide it has half its height left, and reaches just as far as was left of it.
        double reach = GlideRule.ReachTiles(6000, 0, 14);
        double height = GlideRule.HeightAfter(6000, reach / 2, 14);
        Assert.Equal(3000, height, 6);
        Assert.Equal(reach / 2, GlideRule.ReachTiles(height, 0, 14), 6);
        Assert.Equal(0, GlideRule.HeightAfter(6000, reach * 2, 14));
    }

    [Fact]
    public void HolesTakeSomeOfTheGlide()
    {
        Assert.Equal(14, GlideRule.Figure(14, 1), 9);
        Assert.Equal(14 * (1 - ForcedLandingRule.HolesTake), GlideRule.Figure(14, 0), 9);
        Assert.Equal(14, GlideRule.Figure(14, 7), 9);
    }

    [Fact]
    public void GroundHigherThanItWouldBeStandsInItsWay()
    {
        // From 10,000 m at 10 to 1 it is at 7,000, 4,000 and 1,000 m after one, two and three tiles of 30 km.
        Assert.Equal(-1, GlideRule.Blocked(10000, 10, 3, new List<double> { 0, 6900, 3900, 900 }));
        Assert.Equal(2, GlideRule.Blocked(10000, 10, 3, new List<double> { 0, 6900, 4100, 900 }));
        // The ends are judged by whether it reaches them, not here.
        Assert.Equal(-1, GlideRule.Blocked(10000, 10, 3, new List<double> { 12000, 0, 0, 12000 }));
        Assert.Equal(-1, GlideRule.Blocked(4000, 10, 0, new List<double> { 9000 }));
    }

    [Fact]
    public void HomeFirstThenFriendsThenOpenLandAndEnemiesLastOfAll()
    {
        Assert.Equal(new[] { GlidePlace.Home, GlidePlace.Friend, GlidePlace.Open, GlidePlace.Harsh, GlidePlace.Hostile }, Sorted(
            new(GlidePlace.Hostile, 0), new(GlidePlace.Open, 1, 0.8), new(GlidePlace.Home, 4), new(GlidePlace.Harsh, 0.5), new(GlidePlace.Friend, 3)).ConvertAll(s => s.Kind));
    }

    [Fact]
    public void OfOneKindTheSmootherGroundThenTheNearer()
    {
        Assert.Equal(new double[] { 2, 3, 0 }, Sorted(new(GlidePlace.Open, 0, 0.45), new(GlidePlace.Open, 3), new(GlidePlace.Open, 2, 0.03)).ConvertAll(s => s.Tiles));
        Assert.Equal(new double[] { 2, 3 }, Sorted(new(GlidePlace.Friend, 3), new(GlidePlace.Friend, 2)).ConvertAll(s => s.Tiles));
    }

    static List<GlideSpot> Sorted(params GlideSpot[] spots)
    {
        var list = new List<GlideSpot>(spots);
        list.Sort(GlideRule.Compare);
        return list;
    }

    [Fact]
    public void ItGlidesAtItsRealSpeed()
    {
        // 62 m/s is 223 km/h: a tile of 30 km in about eight minutes, 336 ticks of 1.44 s.
        Assert.Equal(223.2, WorldFlightSpeedRule.KmhFor(GlideRule.FlightSpeed(GlideRule.WingMetresPerSecond)), 6);
        Assert.InRange(GlideRule.TicksFor(1, GlideRule.WingMetresPerSecond), 330, 340);
        Assert.Equal(0, GlideRule.TicksFor(1, 0));
    }

    [Fact]
    public void OneThatComesDownWhereItIsIsAtTheGroundThere()
    {
        double figure = GlideRule.FigureTo(5000, 800, 0.4);
        Assert.Equal(800, GlideRule.HeightAfter(5000, 0.4, figure), 3);
        Assert.True(GlideRule.FigureTo(5000, 800, 0) > 0);
    }

    [Fact]
    public void ItComesInOverAMapWithWhatIsLeftOfItsHeight()
    {
        Assert.Equal(1, GlideRule.ComingIn(3000, 200, 300));
        Assert.Equal(0.5, GlideRule.ComingIn(350, 200, 300), 9);
        Assert.Equal(GlideRule.LeastComingIn, GlideRule.ComingIn(200, 200, 300), 9);
    }

    [Fact]
    public void ItsLastDropsAreLeftInTheTank()
    {
        Assert.Equal(0.3, GlideRule.LastDrops(0.1), 6);
        // With nothing burning, only what is always left in a tank counts.
        Assert.Equal(GlideRule.UnusableFuel, GlideRule.LastDrops(0), 6);
        Assert.Equal(GlideRule.UnusableFuel, GlideRule.LastDrops(-1), 6);
    }

    [Fact]
    public void WithNowhereToLandItIsAsLongComingDownAsAGlideIs()
    {
        // 3,000 m at 10:1 is one tile of glide; the middle of the tile beneath lies a quarter of one away.
        double pace = GlideRule.Pace(3000, 0, 10, 0.25, 60, 30);
        Assert.Equal(15, pace, 6);
        Assert.Equal(GlideRule.TicksFor(1, 60, 30), GlideRule.TicksFor(0.25, pace, 30), 3);
        // Never faster than it glides, and never a division by nothing.
        Assert.Equal(60, GlideRule.Pace(3000, 0, 10, 5, 60, 30), 6);
        Assert.Equal(60, GlideRule.Pace(100, 200, 10, 0.2, 60, 30), 6);
    }
}
