using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A build in stages grows ring by ring (docs/development/boats-and-submarines/dock-looks.md, DL1 to DL6).</summary>
public class StageGrowthRuleTests
{
    [Theory]
    [InlineData(46, 15)]
    [InlineData(45, 15)]
    [InlineData(24, 8)]
    [InlineData(4, 1)]
    [InlineData(1, 1)]
    [InlineData(0, 1)]
    public void ALongPictureHasMoreRings(double cells, int rings) => Assert.Equal(rings, StageGrowthRule.Rings(cells));

    [Theory]
    [InlineData(0, 15, 0)]
    [InlineData(0.05, 15, 0)]
    [InlineData(0.0667, 15, 1)]
    [InlineData(0.5, 15, 7)]
    [InlineData(0.99999, 15, 14)]
    [InlineData(1, 15, 15)]
    [InlineData(0.99, 1, 0)]
    [InlineData(1, 1, 1)]
    [InlineData(0.5, 0, 0)]
    [InlineData(-1, 15, 0)]
    [InlineData(double.NaN, 15, 0)]
    public void SoManyStandAtAShare(double share, int of, int standing) => Assert.Equal(standing, StageGrowthRule.Standing(share, of));

    [Fact]
    public void EachRingComesOnceItsShareIsAddedUp()
    {
        float share = 0f;
        var seen = new List<int>();
        for (int i = 0; i < 30000; i++)
        {
            share += 1f / 30000f;
            int standing = StageGrowthRule.Standing(share, 15);
            if (seen.Count == 0 || seen[^1] != standing) seen.Add(standing);
        }
        Assert.Equal(Enumerable.Range(0, 15), seen.Take(15));
    }

    [Fact]
    public void WhatStandsAndWhatIsToComeMakeTheWholePicture()
    {
        for (int ring = 1; ring < 15; ring++)
        {
            (double middle, double length) = StageGrowthRule.Stretch(0, ring, 15);
            (double rest, double restLength) = StageGrowthRule.Stretch(ring, 15, 15);
            Assert.Equal(1, length + restLength, 9);
            Assert.Equal(-0.5, middle - length / 2, 9);
            Assert.Equal(middle + length / 2, rest - restLength / 2, 9);
            Assert.Equal(0.5, rest + restLength / 2, 9);
        }
    }

    [Fact]
    public void PartsComeAlongTheLongSide()
    {
        // Three of a row of piers, and one of an earlier stage among them, written from the far end back.
        List<PlacedPiece> placed = PictureLayoutRule.Place(new[]
        {
            new LayoutPiece("pier", 6, 1, 1, 1), new LayoutPiece("hut", 0, 0, 2, 2), new LayoutPiece("pier", -6, -1, 1, 1), new LayoutPiece("pier", -6, 1, 1, 1),
        });
        List<int> order = StageGrowthRule.Order(placed, i => placed[i].Piece != 1, alongX: true);
        Assert.Equal(new[] { 2, 3, 0 }, order.Select(i => placed[i].Piece));
        Assert.Equal(new[] { 2, 0, 3 }.Length, StageGrowthRule.Order(placed, i => placed[i].Piece != 1, alongX: false).Count);
        Assert.Equal(-1, placed[StageGrowthRule.Order(placed, i => placed[i].Piece != 1, alongX: false)[0]].Z);
    }
}
