using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class ReleaseRuleTests
{
    [Fact]
    public void ABombFallsByItsHeightAndIsThrownByHerSpeed()
    {
        Assert.Equal(3.498, ReleaseRule.FallSeconds(60), 3);
        Assert.Equal(16.8 * ReleaseRule.FallSeconds(30), ReleaseRule.ThrowCells(16.8, 30), 9);
        Assert.Equal(0, ReleaseRule.FallSeconds(0));
        // Four times the height is twice the fall.
        Assert.Equal(2, ReleaseRule.FallSeconds(80) / ReleaseRule.FallSeconds(20), 9);
    }

    [Theory]
    [InlineData(ReleaseSalvo.One, 12, 1)]
    [InlineData(ReleaseSalvo.Pair, 12, 2)]
    [InlineData(ReleaseSalvo.Half, 12, 6)]
    [InlineData(ReleaseSalvo.Half, 14, 8)]
    [InlineData(ReleaseSalvo.Half, 1, 1)]
    [InlineData(ReleaseSalvo.All, 12, 12)]
    [InlineData(ReleaseSalvo.All, 40, 24)]
    [InlineData(ReleaseSalvo.Pair, 1, 1)]
    [InlineData(ReleaseSalvo.All, 0, 0)]
    public void ASalvoIsOfWhatIsReallyAboard(ReleaseSalvo salvo, int aboard, int expected) =>
        Assert.Equal(expected, ReleaseRule.Count(salvo, aboard, 24));

    [Theory]
    [InlineData(100, 0, 42)]     // Outside the circle.
    [InlineData(10, 0, 48)]      // Inside it: the near side of the circle.
    [InlineData(0, 58, 0)]       // On it.
    [InlineData(0, 0, 58)]       // Its middle.
    public void APlaceComesAsNearAsTheCirclesNearestPoint(double x, double z, double expected) =>
        Assert.Equal(expected, ReleaseRule.NearestFromCircle(0, 0, 58, x, z), 9);

    [Fact]
    public void FromTheCircleOneMayGoInAnyDirection()
    {
        var here = new FlightPose(0, 0, 90);
        Assert.True(ReleaseRule.InsideReach(here, -80, 0, 80, 180));
        Assert.False(ReleaseRule.InsideReach(here, -80.1, 0, 80, 180));
        Assert.False(ReleaseRule.InsideReach(here, -80, 0, 120, 45));
    }

    [Fact]
    public void TwoWingsEmptyEvenlyAndAnEmptyStationGivesNothing()
    {
        var wings = new List<int> { 4, 4 };
        var order = new List<int>();
        for (int next = ReleaseRule.Fullest(wings); next >= 0; next = ReleaseRule.Fullest(wings))
        {
            order.Add(next);
            wings[next]--;
        }
        Assert.Equal(new[] { 0, 1, 0, 1, 0, 1, 0, 1 }, order);
        Assert.Equal(1, ReleaseRule.Fullest(new[] { 0, 2 }));
        Assert.Equal(-1, ReleaseRule.Fullest(new int[0]));
    }

    [Fact]
    public void AStickIsCentredOnThePointAndAnOddLastOneFallsOnTheCentreLine()
    {
        List<ReleaseDrop> drops = ReleaseRule.Stick(new double[] { -3, 3, -2, 2, -1 }, 2, 6, 40, keepLanes: false);
        Assert.Equal(new double[] { -6, -6, 0, 0, 6 }, drops.Select(d => d.Along));
        Assert.Equal(new double[] { -3, 3, -2, 2, 0 }, drops.Select(d => d.Aside));
        Assert.All(drops, d => Assert.Equal(d.Along - 40, d.Leaves, 9));
        Assert.Equal(new[] { 0, 0, 1, 1, 2 }, drops.Select(d => d.Group));
    }

    [Fact]
    public void AHoldFullOfBombsLeavesOneAfterAnother()
    {
        // Twenty-eight on one rack, for a kind that lets go of pairs (RB31): no two come down in one place, and the row is as dense as in pairs.
        var lanes = new double[28];
        int groups = ReleaseRule.Groups(lanes, 2);
        Assert.Equal(28, groups);
        double gap = ReleaseRule.Gap(0, groups, ReleaseRule.UsualGap(28, groups, 2, 6), 3, 14);
        Assert.Equal(3, gap, 9);
        List<ReleaseDrop> drops = ReleaseRule.Stick(lanes, 2, gap, 40, keepLanes: false);
        Assert.Equal(28, drops.Select(d => d.Along).Distinct().Count());
        Assert.Equal((-40.5, 40.5), (drops[0].Along, drops[27].Along));
        Assert.All(drops, d => Assert.Equal(0, d.Aside));
    }

    [Fact]
    public void APairFromBothSidesStillLeavesTogether()
    {
        double[] lanes = { -3, 3, -3, 3 };
        Assert.Equal(2, ReleaseRule.Groups(lanes, 2));
        Assert.Equal(6, ReleaseRule.UsualGap(4, 2, 2, 6));
        Assert.Equal(new[] { 0, 0, 1, 1 }, ReleaseRule.Stick(lanes, 2, 6, 40, keepLanes: false).Select(d => d.Group));
    }

    [Fact]
    public void WhatIsLeftOnOneSideLeavesSingly()
    {
        // Three under the left wing and one under the right.
        List<ReleaseDrop> drops = ReleaseRule.Stick(new double[] { -3, 3, -3, -3 }, 2, 6, 40, keepLanes: false);
        Assert.Equal(new[] { 0, 0, 1, 2 }, drops.Select(d => d.Group));
        Assert.Equal(new double[] { -3, 3, 0, 0 }, drops.Select(d => d.Aside));
        Assert.Equal(4, drops.Select(d => (d.Along, d.Aside)).Distinct().Count());
    }

    [Fact]
    public void ARocketKeepsItsPodsLaneEvenAlone() =>
        Assert.Equal(1.5, ReleaseRule.Stick(new[] { -1.5, 1.5, 1.5 }, 2, 4, 45, keepLanes: true)[2].Aside);

    [Fact]
    public void OneBombFallsOnThePoint()
    {
        ReleaseDrop only = Assert.Single(ReleaseRule.Stick(new[] { 3.0 }, 1, 6, 40, keepLanes: false));
        Assert.Equal((0, 0, -40), (only.Along, only.Aside, only.Leaves));
    }

    [Theory]
    [InlineData(0, 4, 5)]       // not dragged: the kind's own
    [InlineData(12, 4, 8)]      // dragged: the stick reaches as far either way
    [InlineData(1, 4, 2)]       // never closer than the kind allows
    [InlineData(200, 4, 12)]    // nor wider
    [InlineData(12, 1, 0)]      // one release has no gap
    public void TheDragSetsTheGap(double reach, int groups, double expected) => Assert.Equal(expected, ReleaseRule.Gap(reach, groups, 5, 2, 12), 9);

    [Fact]
    public void ASalvoComesFromEveryPodAlike()
    {
        List<(int Station, double Lane)> order = ReleaseRule.InTurn(new[] { (1, -2.0, 7), (2, 2.0, 2) }, 6);
        Assert.Equal(new[] { 1, 2, 1, 2, 1, 1 }, order.Select(o => o.Station));
        Assert.Equal(3, ReleaseRule.InTurn(new[] { (1, 0.0, 3) }, 9).Count);
        Assert.Empty(ReleaseRule.InTurn(Array.Empty<(int, double, int)>(), 4));
    }

    [Fact]
    public void WetAndSnowShortenAStripAndDryGroundDoesNot()
    {
        Assert.Equal(1, ReleaseRule.StripShare(0, 0, 0, 0));
        double soaked = ReleaseRule.StripShare(1, 0, 0, 0), storm = ReleaseRule.StripShare(1, 1, 0, 0), snowed = ReleaseRule.StripShare(1, 0, 1, 1);
        Assert.True(soaked < 1 && storm < soaked && snowed < soaked);
        Assert.True(snowed > 0);
    }

    [Fact]
    public void AStripNarrowsAtBothEndsAndRunsForward()
    {
        Assert.Equal(1, ReleaseRule.StripWidthShare(0.5));
        Assert.True(ReleaseRule.StripWidthShare(0.02) < 0.6);
        Assert.Equal(ReleaseRule.StripWidthShare(0.1), ReleaseRule.StripWidthShare(0.9), 9);
        Assert.False(ReleaseRule.InStrip(-3, 0, 2, 18, 5));
        Assert.True(ReleaseRule.InStrip(-1, 0, 2, 18, 5));
        Assert.True(ReleaseRule.InStrip(8, 2.4, 2, 18, 5));
        Assert.False(ReleaseRule.InStrip(8, 2.6, 2, 18, 5));
        Assert.False(ReleaseRule.InStrip(16.5, 0, 2, 18, 5));
        Assert.False(ReleaseRule.InStrip(0, 0, 2, 0, 5));
    }

    [Fact]
    public void BombletsFillAnOvalAndLieInTheSamePlacesEveryTime()
    {
        (double Along, double Aside)[] places = ReleaseRule.Bomblets(40, 12, 6).ToArray();
        Assert.Equal(40, places.Length);
        Assert.All(places, p => Assert.InRange(p.Along * p.Along / 144 + p.Aside * p.Aside / 36, 0, 1));
        Assert.Contains(places, p => p.Along > 8);
        Assert.Contains(places, p => p.Along < -8);
        Assert.Equal(places, ReleaseRule.Bomblets(40, 12, 6));
    }

    [Fact]
    public void TheShareThatFailsIsSetNotRolled()
    {
        Assert.Equal(4, Enumerable.Range(0, 40).Count(i => ReleaseRule.Fails(i, 0.1)));
        Assert.Equal(0, Enumerable.Range(0, 40).Count(i => ReleaseRule.Fails(i, 0)));
        Assert.Equal(40, Enumerable.Range(0, 40).Count(i => ReleaseRule.Fails(i, 1)));
    }

    [Fact]
    public void AGuidedBombNeedsItsReachAndItsTargetAhead()
    {
        var pose = new FlightPose(50, 50, 0);
        Assert.True(ReleaseRule.InsideReach(pose, 50, 100, 60, 45));
        Assert.False(ReleaseRule.InsideReach(pose, 50, 120, 60, 45));
        Assert.False(ReleaseRule.InsideReach(pose, 90, 55, 60, 45));
        Assert.False(ReleaseRule.InsideReach(pose, 50, 20, 60, 45));
    }

    [Fact]
    public void WhatFliesBlindLongerLandsFurtherOff()
    {
        Assert.Equal(0, ReleaseRule.DriftCells(0, 4));
        Assert.Equal(8, ReleaseRule.DriftCells(2, 4));
    }

    [Fact]
    public void A_wall_hides_ground_by_the_slope_a_bomb_comes_down_at()
    {
        // From 30 m at 16.8 cells a second it falls 2.47 s and comes down at 24.3 m/s, 16.2 cells a second: near 44 degrees.
        double shade = ReleaseRule.ShadeCells(wallHeightCells: 2, cellsPerSecond: 16.8, heightMetres: 30, metresPerCell: 1.5);
        Assert.InRange(shade, 2.0, 2.2);
        // The lower she flies the flatter it comes in, and the more ground a wall hides.
        Assert.True(ReleaseRule.ShadeCells(2, 16.8, 15, 1.5) > shade);
        // One let go hovering drops straight down, and a wall hides nothing.
        Assert.Equal(0, ReleaseRule.ShadeCells(2, 0, 30, 1.5), 6);
    }

    [Fact]
    public void A_wall_never_hides_more_than_the_whole_throw() =>
        Assert.Equal(ReleaseRule.ThrowCells(20, 1), ReleaseRule.ShadeCells(100, 20, 1, 1.5), 6);

    [Fact]
    public void A_falling_thing_starts_level_and_falls_ever_faster()
    {
        Assert.Equal(1, ReleaseRule.HeightShare(0), 6);
        Assert.Equal(0.75, ReleaseRule.HeightShare(0.5), 6);
        Assert.Equal(0, ReleaseRule.HeightShare(1), 6);
        Assert.Equal(0, ReleaseRule.HeightShare(3), 6);
    }
}
