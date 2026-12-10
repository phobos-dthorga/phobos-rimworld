using System;
using Xunit;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A satellite as a home in orbit sees it (Radio 0.258.0; docs/development/radio-from-orbit.md, OH3).</summary>
public class SkyFromOrbitTests
{
    const double Earth = 6_371_000, Low = 400_000, Geo = 35_786_000, Grazing = 100_000;
    const int Lap = 15_000;

    static double Degrees(double radians) => radians * 180 / Math.PI;

    [Fact]
    public void TwoLowOrbitsSeeEachOtherAThirdOfTheWayRound()
    {
        // acos(6471 / 6771) is 17.1 degrees each side.
        Assert.Equal(34.2, Degrees(SkyTrack.CrosslinkWidestAngle(Earth, Low, Low, Grazing)!.Value), 1);
        // The same line, by the crosslink rule: it just clears at the edge, and not past it.
        double edge = SkyTrack.CrosslinkWidestAngle(Earth, Low, Low, Grazing)!.Value;
        Assert.NotNull(SatelliteOrbitRule.CrosslinkMetres(edge - 1e-4, Earth + Low, Earth + Low, Earth + Grazing));
        Assert.Null(SatelliteOrbitRule.CrosslinkMetres(edge + 1e-3, Earth + Low, Earth + Low, Earth + Grazing));
    }

    [Fact]
    public void AGeostationarySatelliteStaysInViewMostOfTheWayRound()
    {
        // 17.1 + acos(6471 / 42157) = 17.1 + 81.2 degrees.
        Assert.Equal(98.3, Degrees(SkyTrack.CrosslinkWidestAngle(Earth, Low, Geo, Grazing)!.Value), 1);
        Assert.NotNull(SkyTrack.FixedFromOrbit(90 * Math.PI / 180, Earth, Low, Geo, Grazing));
        Assert.Null(SkyTrack.FixedFromOrbit(100 * Math.PI / 180, Earth, Low, Geo, Grazing));
    }

    [Fact]
    public void NothingBelowTheGrazingHeightIsInView() =>
        Assert.Null(SkyTrack.CrosslinkWidestAngle(Earth, Low, 80_000, Grazing));

    [Fact]
    public void DistanceComesFromBothOrbits()
    {
        var track = SkyTrack.FixedFromOrbit(0, Earth, Low, Geo, Grazing)!;
        Assert.True(track.FromOrbit);
        Assert.Equal(Geo - Low, track.SlantAt(0), 0);
        Assert.Equal(Geo - Low, track.ReferenceMetres, 0);
        Assert.Equal(Math.PI / 2, track.ElevationAt(0), 6);
    }

    [Fact]
    public void ALowSatelliteCrossingTheHomesOrbitPassesNoNearerThanTheLeast()
    {
        var home = new Vec3(1, 0, 0);
        var track = SkyTrack.CirclingFromOrbit(home, new Vec3(1, 0, 0), new Vec3(0, 1, 0), Lap, Earth, Low, Low, Grazing)!;
        Assert.NotNull(track);
        Assert.Equal(SkyTrack.NearestCrosslinkMetres, track.SlantAt(track.HighestTick), 0);
        Assert.Equal(SkyTrack.LeastCrosslinkReferenceMetres, track.ReferenceMetres, 0);
        // Up for 34.2 degrees of its 360-degree lap on each side of the closest approach.
        double pass = track.Passes[0].Sets - track.Passes[0].Rises;
        Assert.InRange(pass, 2 * 34.1 / 360 * Lap, 2 * 34.3 / 360 * Lap);
    }

    [Fact]
    public void AGroundPlaceIsWorkedOutAsBefore()
    {
        var track = SkyTrack.Circling(new Vec3(1, 0, 0), new Vec3(1, 0, 0), new Vec3(0, 1, 0), Lap, Earth, Low, 5 * Math.PI / 180)!;
        Assert.False(track.FromOrbit);
        Assert.Equal(Low, track.ReferenceMetres, 0);
        Assert.Equal(Low, track.SlantAt(track.HighestTick), 0);
    }
}
