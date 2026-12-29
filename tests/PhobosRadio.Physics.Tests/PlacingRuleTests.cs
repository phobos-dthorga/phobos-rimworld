using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class PlacingRuleTests
{
    static readonly IReadOnlyList<RoughPlace> NoPass = Array.Empty<RoughPlace>();
    /// <summary>About one world tile, in radians, and the widest a place may be off and still be one.</summary>
    const double Tile = 0.01, Widest = 10 * Tile;

    static Globe3 At(double longitude, double latitude) => FlatMapRule.Place(longitude * Math.PI / 180, latitude * Math.PI / 180);

    static BearingFrom Hears(int ear, Globe3 from, Globe3 sender, double error, double off = 0) => new(ear, from, PlacingRule.Bearing(from, sender) + off, error);

    [Fact]
    public void ABearingReadsAsACompassDoes()
    {
        Globe3 here = At(20, 10);
        Assert.InRange(PlacingRule.Bearing(here, At(20, 30)), 0, 0.001);
        Assert.InRange(PlacingRule.Bearing(At(20, 0), At(40, 0)), 89.99, 90.01);
        Assert.InRange(PlacingRule.Bearing(here, At(20, -30)), 179.99, 180.01);
        Assert.InRange(PlacingRule.Bearing(At(20, 0), At(0, 0)), 269.99, 270.01);
        // Along it for as far as they are apart is where it points.
        Globe3 there = At(-35, 48);
        Assert.InRange(PlacingRule.Apart(PlacingRule.Along(here, PlacingRule.Bearing(here, there), PlacingRule.Apart(here, there)), there), 0, 1e-6);
    }

    [Fact]
    public void OneBearingPlacesNothing() => Assert.Null(PlacingRule.Place(new[] { Hears(1, At(0, 0), At(10, 10), 3) }, NoPass, 20, Widest));

    [Fact]
    public void TwoFromOnePlaceAreStillOne() =>
        Assert.Null(PlacingRule.Place(new[] { Hears(1, At(0, 0), At(10, 10), 3, 2), Hears(1, At(0, 0), At(10, 10), 3, -2) }, NoPass, 20, Widest));

    [Fact]
    public void TwoTrueBearingsPlaceItWhereItIs()
    {
        Globe3 sender = At(12, 9);
        Placing placed = PlacingRule.Place(new[] { Hears(1, At(0, 0), sender, 2), Hears(2, At(20, 0), sender, 2) }, NoPass, 20, Widest)!.Value;
        Assert.InRange(PlacingRule.Apart(placed.At, sender), 0, 1e-6);
        Assert.Equal(2, placed.Ears);
        Assert.InRange(placed.Within, 0.004, 0.02);
    }

    [Fact]
    public void AcrossHalfTheWorldItStillHolds()
    {
        // Where a flat plane would be far out: the great circles meet at the sender.
        Globe3 sender = At(100, 55);
        Placing placed = PlacingRule.Place(new[] { Hears(1, At(0, 0), sender, 1), Hears(2, At(60, -30), sender, 1) }, NoPass, 20, 0.3)!.Value;
        Assert.InRange(PlacingRule.Apart(placed.At, sender), 0, 1e-6);
    }

    [Fact]
    public void AShallowCrossingSaysNothing() =>
        Assert.Null(PlacingRule.Place(new[] { Hears(1, At(0, 0), At(30, 1), 3), Hears(2, At(3, 0), At(30, 1), 3) }, NoPass, 20, 1));

    [Fact]
    public void LinesThatMeetBehindAnEarPlaceNothing()
    {
        var apart = new[] { new BearingFrom(1, At(0, 0), 315, 3), new BearingFrom(2, At(10, 0), 45, 3) };
        Assert.Null(PlacingRule.Place(apart, NoPass, 20, 0.5));
    }

    [Fact]
    public void AThirdEarFarFromTheOthersClosesIn()
    {
        Globe3 sender = At(12, 9);
        BearingFrom[] two = { Hears(1, At(0, 0), sender, 4, 3), Hears(2, At(20, 0), sender, 4, -3) };
        Placing wide = PlacingRule.Place(two, NoPass, 20, 1)!.Value, close = PlacingRule.Place(two.Append(Hears(3, At(12, 16), sender, 4, 1)), NoPass, 20, 1)!.Value;
        Assert.True(close.Within < wide.Within);
        Assert.True(PlacingRule.Apart(close.At, sender) < PlacingRule.Apart(wide.At, sender));
        Assert.Equal(3, close.Ears);
    }

    [Fact]
    public void ListeningLongerNarrowsABearingToAThirdAtMost()
    {
        Globe3 sender = At(12, 9);
        BearingFrom Of(int count) => PlacingRule.Gathered(Enumerable.Range(0, count).Select(i => Hears(1, At(0, 0), sender, 3, i % 2 == 0 ? 2 : -2))).Single();
        Assert.Equal(3, Of(1).Error, 6);
        Assert.Equal(1.5, Of(4).Error, 6);
        Assert.Equal(1, Of(9).Error, 6);
        Assert.Equal(1, Of(400).Error, 6);
        // And its mean is the true one, across north too.
        Assert.InRange(Math.Abs(Of(4).Degrees - PlacingRule.Bearing(At(0, 0), sender)), 0, 0.001);
        BearingFrom north = PlacingRule.Gathered(new[] { new BearingFrom(1, At(0, 0), 359, 3), new BearingFrom(1, At(0, 0), 3, 3) }).Single();
        Assert.InRange(north.Degrees, 0.99, 1.01);
    }

    [Fact]
    public void APassAlonePlacesItRoughlyAndABearingClosesIn()
    {
        Globe3 sender = At(12, 9);
        var pass = new[] { new RoughPlace(PlacingRule.Along(sender, 70, 1.5 * Tile), 2 * Tile) };
        Placing alone = PlacingRule.Place(Array.Empty<BearingFrom>(), pass, 20, Widest)!.Value;
        Assert.Equal(2 * Tile, alone.Within, 6);
        Assert.Equal(0, alone.Ears);
        // One bearing narrows it across its line, and the other way it is as before: the figure says the worst of the two.
        Placing one = PlacingRule.Place(new[] { Hears(1, At(10, 9), sender, 2) }, pass, 20, Widest)!.Value;
        Assert.Equal(2 * Tile, one.Within, 4);
        Placing two = PlacingRule.Place(new[] { Hears(1, At(10, 9), sender, 2), Hears(2, At(12, 6), sender, 2) }, pass, 20, Widest)!.Value;
        Assert.True(two.Within < 0.2 * Tile);
        Assert.True(PlacingRule.Apart(two.At, sender) < 0.2 * Tile);
        // More passes count as more.
        Assert.True(PlacingRule.Place(Array.Empty<BearingFrom>(), new[] { pass[0], pass[0], pass[0], pass[0] }, 20, Widest)!.Value.Within < 1.01 * Tile);
    }

    [Fact]
    public void APlaceTooWideIsNoPlace()
    {
        Globe3 sender = At(60, 30);
        BearingFrom[] far = { Hears(1, At(0, 0), sender, 6), Hears(2, At(20, -20), sender, 6) };
        Assert.Null(PlacingRule.Place(far, NoPass, 20, Tile));
        Assert.NotNull(PlacingRule.Place(far, NoPass, 20, 1));
    }

    [Fact]
    public void TheTrueSenderIsNearlyAlwaysWithinTwiceTheFigure()
    {
        // A bearing is off by anything up to its error either way, so the figure should hold for most, and twice it for nearly all.
        var random = new Random(611);
        int inside = 0, twice = 0, placed = 0;
        for (int i = 0; i < 500; i++)
        {
            Globe3 sender = At(12, 9);
            BearingFrom[] bears = { Hears(1, At(0, 0), sender, 4, 8 * random.NextDouble() - 4), Hears(2, At(20, 0), sender, 4, 8 * random.NextDouble() - 4) };
            if (PlacingRule.Place(bears, NoPass, 20, 1) is not { } at) continue;
            placed++;
            double off = PlacingRule.Apart(at.At, sender);
            if (off <= at.Within) inside++;
            if (off <= 2 * at.Within) twice++;
        }
        Assert.Equal(500, placed);
        Assert.True(inside > 400);
        Assert.True(twice > 490);
    }
}
