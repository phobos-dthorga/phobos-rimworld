using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The gantry crane's rails, carriage and pace (docs/development/machines-and-chemistry/heavy-lifts.md, HM230 to HM238).</summary>
public class CraneRuleTests
{
    static HashSet<(int x, int z)> Line(int x, int z, bool alongX, int length) =>
        Enumerable.Range(0, length).Select(i => alongX ? (x + i, z) : (x, z + i)).ToHashSet();

    static CraneTrackFault Find(HashSet<(int x, int z)> rails, out CraneTrack track, params (int x, int z)[] beside) =>
        CraneTrackRule.Find((x, z) => rails.Contains((x, z)), beside, out track);

    [Fact]
    public void APairIsFoundFromEitherRailAndEitherWay()
    {
        foreach (bool alongX in new[] { true, false })
        {
            HashSet<(int, int)> rails = Line(20, 30, alongX, 40);
            rails.UnionWith(alongX ? Line(20, 44, true, 40) : Line(34, 30, false, 40));
            foreach ((int, int) post in new[] { (20, 30), alongX ? (20, 44) : (34, 30), alongX ? (59, 30) : (20, 69) })
            {
                Assert.Equal(CraneTrackFault.None, Find(rails, out CraneTrack track, (5, 5), post));
                Assert.Equal(new CraneTrack(20, 30, alongX, 40), track);
            }
        }
    }

    [Fact]
    public void WhatIsMissingIsNamed()
    {
        Assert.Equal(CraneTrackFault.NoRail, Find(new HashSet<(int, int)>(), out _, (0, 0)));
        HashSet<(int, int)> rails = Line(0, 0, true, 30);
        Assert.Equal(CraneTrackFault.NoPartner, Find(rails, out _, (0, 0)));
        rails.UnionWith(Line(0, 13, true, 30));
        Assert.Equal(CraneTrackFault.NoPartner, Find(rails, out _, (0, 0)));
        rails.UnionWith(Line(0, 14, true, 9));
        Assert.Equal(CraneTrackFault.Short, Find(rails, out _, (0, 0)));
        rails.UnionWith(Line(9, 14, true, 1));
        Assert.Equal(CraneTrackFault.None, Find(rails, out CraneTrack track, (0, 0)));
        Assert.Equal(10, track.Length);
    }

    [Fact]
    public void ACutRailWorksToItsLongestPartAndALongOneNearThePost()
    {
        HashSet<(int, int)> rails = Line(0, 0, true, 50);
        rails.UnionWith(Line(0, 14, true, 50));
        rails.Remove((15, 14));
        Assert.Equal(CraneTrackFault.None, Find(rails, out CraneTrack track, (0, 0)));
        Assert.Equal(new CraneTrack(16, 0, true, 34), track);

        rails = Line(0, 0, true, 100);
        rails.UnionWith(Line(0, 14, true, 100));
        Find(rails, out track, (0, 0));
        Assert.Equal(new CraneTrack(0, 0, true, CraneTrackRule.Longest), track);
        Find(rails, out track, (99, 0));
        Assert.Equal(new CraneTrack(40, 0, true, CraneTrackRule.Longest), track);
    }

    [Fact]
    public void ItReachesWhatLiesBetweenItsRails()
    {
        var track = new CraneTrack(10, 20, false, 50);
        Assert.False(track.Holds(10, 30));
        Assert.True(track.Holds(11, 20));
        Assert.True(track.Holds(23, 69));
        Assert.False(track.Holds(24, 40));
        Assert.False(track.Holds(15, 70));
        // The dry dock's basin and its walls, 13 wide, fit between.
        Assert.True(track.HoldsAll(11, 20, 23, 68));
        Assert.False(track.HoldsAll(10, 20, 22, 68));
        Assert.Equal((10, 5), track.Place(15, 30));
        Assert.Equal((15, 30), track.Cell(10, 5));
    }

    [Fact]
    public void TheSecondRailIsShownWhereItBelongs()
    {
        HashSet<(int x, int z)> rails = Line(0, 0, true, 3);
        Assert.Equal(new HashSet<(int, int)> { (0, 14), (1, 14), (2, 14), (0, -14), (1, -14), (2, -14) }, CraneTrackRule.Wanting(rails));
        // Once one side is begun, only that side is shown.
        rails.Add((0, 14));
        Assert.Equal(new HashSet<(int, int)> { (1, 14), (2, 14) }, CraneTrackRule.Wanting(rails));
        rails.UnionWith(Line(0, 14, true, 3));
        Assert.Empty(CraneTrackRule.Wanting(rails));
        // One cell alone runs no way yet.
        Assert.Empty(CraneTrackRule.Wanting(new HashSet<(int x, int z)> { (4, 4) }));
        Assert.Equal(4, CraneTrackRule.Wanting(Line(7, 7, false, 2)).Count);
    }

    [Fact]
    public void ACarriageIsWhereItsTwoTicksSay()
    {
        CarriageMove move = CarriageMove.Resting(3).Go(13, 1000, 40);
        Assert.Equal(1400, move.Arrives);
        Assert.Equal(3, move.At(900));
        Assert.Equal(8, move.At(1200), 6);
        Assert.Equal(13, move.At(5000));
        Assert.True(move.Moving(1399));
        Assert.False(move.Moving(1400));
        CarriageMove stopped = move.Stop(1200);
        Assert.Equal(8, stopped.At(999999), 6);
        Assert.False(stopped.Moving(1200));
        // Faster half way: it goes on from where it is.
        CarriageMove faster = move.Go(13, 1200, 20);
        Assert.Equal(8, faster.At(1200), 6);
        Assert.Equal(1300, faster.Arrives);
        Assert.Equal(CarriageMove.Resting(3), CarriageMove.Resting(3).Go(3, 50, 40));
    }

    [Fact]
    public void StoppedOnItsWayItStillHasTheRestToGo()
    {
        CarriageMove stopped = CarriageMove.Resting(0).Go(10, 1000, 45).Stop(1225);
        Assert.False(stopped.Moving(2000));
        Assert.Equal(5, stopped.At(2000), 6);
        CarriageMove on = stopped.Go(10, 2000, 45);
        Assert.Equal(5, on.At(2000), 6);
        Assert.Equal(2225, on.Arrives);
        Assert.Equal(10, on.At(2225), 6);
    }

    [Fact]
    public void APersonAtTheLeversDoublesItsPace()
    {
        Assert.Equal(1, CraneRule.Pace(false, 20, 1), 6);
        Assert.Equal(2, CraneRule.Pace(true, 0, 1), 6);
        Assert.Equal(3, CraneRule.Pace(true, 20, 1), 6);
        Assert.Equal(1, CraneRule.Pace(true, 0, 0.5), 6);
        Assert.Equal(0, CraneRule.Pace(true, 10, 0), 6);
    }

    [Fact]
    public void TheWindStopsItAndAStormPinsIt()
    {
        CraneWind Next(CraneWind was, double knots) => CraneRule.Wind(was, knots, 21, 27);
        Assert.Equal(CraneWind.Fine, Next(CraneWind.Fine, 20.9));
        Assert.Equal(CraneWind.Stopped, Next(CraneWind.Fine, 21));
        Assert.Equal(CraneWind.Stopped, Next(CraneWind.Stopped, 18));
        Assert.Equal(CraneWind.Fine, Next(CraneWind.Stopped, 17.8));
        Assert.Equal(CraneWind.Storm, Next(CraneWind.Fine, 27));
        Assert.Equal(CraneWind.Storm, Next(CraneWind.Storm, 23));
        Assert.Equal(CraneWind.Stopped, Next(CraneWind.Storm, 22));
    }
}
