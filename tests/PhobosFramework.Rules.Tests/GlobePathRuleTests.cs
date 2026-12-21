using System;
using System.Collections.Generic;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The points of a line drawn on a flat map (Framework 0.844.0; LC41 in docs/development/launch-control.md).</summary>
public class GlobePathRuleTests
{
    static readonly Globe3 A = new Globe3(1, 0.2, 0).Unit, B = new Globe3(0.1, 0.9, 0.7).Unit;

    static double Degrees(Globe3 a, Globe3 b) => Math.Atan2(a.Cross(b).Length, a.Dot(b)) * 180 / Math.PI;

    [Fact]
    public void AnArcRunsFromOneEndToTheOtherInEvenPieces()
    {
        List<Globe3> points = GlobePathRule.Arc(A, B, 1.5);
        Assert.Equal(A.Unit, points[0]);
        Assert.Equal(B.Unit, points[^1]);
        double whole = Degrees(A, B), piece = whole / (points.Count - 1);
        Assert.InRange(piece, 0.0, 1.5 + 1e-9);
        for (int i = 1; i < points.Count; i++)
        {
            Assert.Equal(1.0, points[i].Length, 9);
            Assert.Equal(piece, Degrees(points[i - 1], points[i]), 6);
            Assert.Equal(piece * i, Degrees(A, points[i]), 6); // the shortest way
        }
    }

    [Fact]
    public void AnArcToTheSamePlaceOrRightOppositeStillHasBothEnds()
    {
        Assert.Equal(2, GlobePathRule.Arc(A, A, 1.5).Count);
        List<Globe3> opposite = GlobePathRule.Arc(A, A * -1.0, 1.5);
        Assert.Equal(121, opposite.Count);
        Assert.All(opposite, point => Assert.Equal(1.0, point.Length, 9));
    }

    [Fact]
    public void ADirectionWritesItselfAsThreeFigures() => Assert.Equal("(1, 0.5, -2)", new Globe3(1, 0.5, -2).ToString());

    [Fact]
    public void ARingIsClosedAndAsFarFromItsMiddleAllTheWayRound()
    {
        List<Globe3> ring = GlobePathRule.Ring(B, 20, 5);
        Assert.Equal(73, ring.Count);
        Assert.Equal(ring[0], ring[^1]);
        Assert.All(ring, point => Assert.Equal(20.0, Degrees(B, point), 6));
    }

    [Fact]
    public void APieceAcrossTheTornEdgeOfTheFarSideIsNotDrawn()
    {
        var map = new FlatMapRule(A, Math.PI, 1.0);
        Globe3 side = A.Cross(new Globe3(0, 1, 0)).Unit;
        Globe3 left = (A * -1.0 + side * 0.01).Unit, right = (A * -1.0 + side * -0.01).Unit;
        Assert.False(GlobePathRule.Whole(map, left, right));
        Assert.True(GlobePathRule.Whole(map, A, (A + side * 0.02).Unit));
    }
}
