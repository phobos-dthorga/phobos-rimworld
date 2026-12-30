using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A building's picture as a layout of parts (HM82 to HM85): where each part goes, which lies over which, and what of the sheet it shows.</summary>
public class PictureLayoutRuleTests
{
    static LayoutPiece Shell(int count = 1) => new("shell", -4, 0, 2, 2, Count: count, StepX: 2);

    [Fact]
    public void ARowRepeatsOnePartAStepAtATime()
    {
        List<PlacedPiece> placed = PictureLayoutRule.Place(new[] { Shell(5) });
        Assert.Equal(new[] { -4.0, -2, 0, 2, 4 }, placed.Select(p => p.X));
        Assert.All(placed, p => Assert.Equal((0, 0.0, 2.0, 2.0), (p.Piece, p.Z, p.Width, p.Height)));
        Assert.Equal(new LayoutBox(-5, -1, 5, 1), PictureLayoutRule.Box(placed));
    }

    [Fact]
    public void ARowMayRunNorthOrAslant()
    {
        List<PlacedPiece> placed = PictureLayoutRule.Place(new[] { new LayoutPiece("cell", 0, 1, 1, 1, Count: 3, StepX: 0.5, StepZ: -1) });
        Assert.Equal(new[] { (0.0, 1.0), (0.5, 0.0), (1.0, -1.0) }, placed.Select(p => (p.X, p.Z)));
    }

    [Fact]
    public void HigherOrdersComeLaterAndEqualOnesAsWritten()
    {
        var pieces = new[] { new LayoutPiece("hood", 0, 0, 1, 1, Order: 2), new LayoutPiece("a", 0, 0, 1, 1), new LayoutPiece("b", 0, 0, 1, 1), new LayoutPiece("under", 0, 0, 1, 1, Order: -1) };
        List<PlacedPiece> placed = PictureLayoutRule.Place(pieces);
        Assert.Equal(new[] { 3, 1, 2, 0 }, placed.Select(p => p.Piece));
        Assert.Equal(new[] { 0, 1, 2, 3 }, placed.Select(p => p.Level));
    }

    [Fact]
    public void PartsThatOnlyTouchShareALevel()
    {
        List<PlacedPiece> placed = PictureLayoutRule.Place(new[] { Shell(5), new LayoutPiece("tyre", 0, 0, 1, 3, Order: 1) });
        Assert.All(placed.Take(5), p => Assert.Equal(0, p.Level));
        Assert.Equal(1, placed[5].Level);
        Assert.Equal(2, PictureLayoutRule.Levels(placed));
    }

    [Fact]
    public void ARowWhosePartsOverlapClimbsAlongIt()
    {
        List<PlacedPiece> placed = PictureLayoutRule.Place(new[] { new LayoutPiece("scale", 0, 0, 2, 1, Count: 4, StepX: 1) });
        Assert.Equal(new[] { 0, 1, 2, 3 }, placed.Select(p => p.Level));
    }

    [Fact]
    public void ATurnedPartTakesTheBoxItCovers()
    {
        LayoutBox box = PictureLayoutRule.Place(new[] { new LayoutPiece("pipe", 1, 2, 4, 1, 90) })[0].Box;
        Assert.Equal(0.5, box.Left, 9);
        Assert.Equal(1.5, box.Right, 9);
        Assert.Equal(0, box.Low, 9);
        Assert.Equal(4, box.High, 9);
    }

    [Theory]
    // A part at the north end, facing north, east, south and west: clockwise, as the game turns a building.
    [InlineData(0, 1, 4)]
    [InlineData(1, 4, -1)]
    [InlineData(2, -1, -4)]
    [InlineData(3, -4, 1)]
    public void ALayoutTurnsWithItsBuilding(int quarters, double x, double z)
    {
        PlacedPiece piece = PictureLayoutRule.Place(new[] { new LayoutPiece("hood", 1, 4, 2, 1, 10) }, quarters)[0];
        Assert.Equal((x, z), (piece.X, piece.Z));
        Assert.Equal(10 - 90 * quarters, piece.AngleDegrees);
        Assert.Equal((2.0, 1.0), (piece.Width, piece.Height));
    }

    /// <summary>What the levels are for: wherever two pieces lie over each other, the later is the higher, at every point both cover, however tall either is.</summary>
    [Fact]
    public void ALaterPieceIsHigherWhereverItCoversAnother()
    {
        var random = new Random(15);
        for (int round = 0; round < 60; round++)
        {
            var pieces = Enumerable.Range(0, 14).Select(i => new LayoutPiece("p" + i, random.NextDouble() * 12 - 6, random.NextDouble() * 12 - 6,
                0.5 + random.NextDouble() * 8, 0.5 + random.NextDouble() * 8, random.Next(4) * 30, random.Next(-3, 4), random.Next(1, 4), 1.1, 0.4)).ToArray();
            List<PlacedPiece> placed = PictureLayoutRule.Place(pieces);
            LayoutBox whole = PictureLayoutRule.Box(placed);
            int levels = PictureLayoutRule.Levels(placed);
            for (int upper = 0; upper < placed.Count; upper++)
            {
                for (int lower = 0; lower < upper; lower++)
                {
                    if (!placed[lower].Box.Overlaps(placed[upper].Box)) continue;
                    double low = Math.Max(placed[lower].Box.Low, placed[upper].Box.Low), high = Math.Min(placed[lower].Box.High, placed[upper].Box.High);
                    foreach (double z in new[] { low, (low + high) / 2, high })
                        Assert.True(PictureLayoutRule.Height(whole, levels, placed[upper].Level, z) - PictureLayoutRule.Height(whole, levels, placed[lower].Level, z) > 1e-5);
                }
            }
        }
    }

    /// <summary>The whole layout keeps under what our mods lay over a building's picture, and lies as one picture would against its neighbours.</summary>
    [Fact]
    public void TheWholeLiesOnOneSlopeAndUnderWhatIsLaidOverABuilding()
    {
        var whole = new LayoutBox(-15, -2, 15, 6);
        Assert.Equal(0, PictureLayoutRule.Height(whole, 1, 0, -2));
        Assert.Equal(PictureLayoutRule.Slope / 2, PictureLayoutRule.Height(whole, 1, 0, 2), 12);
        foreach (int levels in new[] { 2, 7, 8, 30, PictureLayoutRule.MostLevels })
        {
            double top = PictureLayoutRule.Height(whole, levels, levels - 1, 6), step = PictureLayoutRule.Height(whole, levels, 1, -2);
            Assert.InRange(top, 0, PictureLayoutRule.Top + 1e-12);
            Assert.True(step > 2.5e-5, levels + " levels leave a step of " + step);
        }
        Assert.True(PictureLayoutRule.Top < 0.012);
    }

    [Fact]
    public void ALayoutWithNothingInItIsNothing()
    {
        List<PlacedPiece> none = PictureLayoutRule.Place(Array.Empty<LayoutPiece>());
        Assert.Empty(none);
        Assert.Equal(0, PictureLayoutRule.Levels(none));
        Assert.Equal(0, PictureLayoutRule.Height(PictureLayoutRule.Box(none), 0, 0, 3));
    }

    [Fact]
    public void ARegionIsReadFromTheUpperLeftAndGivenFromTheLowerLeft()
    {
        Assert.Equal(new SheetShare(0, 0.5, 0.25, 1), PictureLayoutRule.Region(0, 0, 256, 256, 1024, 512));
        Assert.Equal(new SheetShare(0.5, 0, 1, 0.25), PictureLayoutRule.Region(512, 384, 512, 128, 1024, 512));
    }

    [Theory]
    [InlineData(0, 0, 1024, 512, true)]
    [InlineData(1, 0, 1024, 512, false)]
    [InlineData(0, 400, 10, 113, false)]
    [InlineData(-1, 0, 10, 10, false)]
    [InlineData(5, 5, 0, 10, false)]
    public void ARegionMustLieOnItsSheet(double x, double y, double w, double h, bool on) => Assert.Equal(on, PictureLayoutRule.OnSheet(x, y, w, h, 1024, 512));

    [Fact]
    public void ALayoutKeepsWithinTheSizeItsBuildingIsDrawnAt()
    {
        Assert.True(PictureLayoutRule.Within(new LayoutBox(-6, -2, 6, 3), 12, 4));
        Assert.False(PictureLayoutRule.Within(new LayoutBox(-6, -2, 6, 3.1), 12, 4));
        Assert.False(PictureLayoutRule.Within(new LayoutBox(-7.5, -2, 6, 2), 12, 4));
    }
}
