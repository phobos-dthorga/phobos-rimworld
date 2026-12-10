using System;
using Phobos.Radio.Physics;
using Xunit;
using Phobos.Framework.Space;

namespace Phobos.Radio.Physics.Tests;

public class SkySideViewTests
{
    private const double Earth = 6_371_000;
    private const double Low = 400_000;
    private const double Geostationary = 35_786_000;
    private static double Rad(double degrees) => degrees * Math.PI / 180;

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(12)]
    [InlineData(30)]
    public void TheLineDrawnHasTheLinksOwnDistanceAndElevation(double degrees)
    {
        var view = new SkySideView(Rad(degrees), Earth, 0, Low);
        Assert.Equal(SpaceSightRule.SlantMetres(Rad(degrees), Earth, Low), view.StraightMetres, 0);
        // The slope of the line in the picture is the elevation the link is judged by.
        Assert.Equal(view.ElevationRadians, Math.Atan2(view.B.Y - view.A.Y, view.B.X - view.A.X), 6);
    }

    [Fact]
    public void ASatelliteAThousandKilometresOffIsDrawnWellAboveTheGround()
    {
        // The owner's hop of 3 Dec 2026, drawn flat before: 1,083.9 km to a satellite 400 km up.
        double angle = Math.Acos((Earth * Earth + (Earth + Low) * (Earth + Low) - 1_083_900.0 * 1_083_900.0) / (2 * Earth * (Earth + Low)));
        var view = new SkySideView(angle, Earth, 0, Low);
        Assert.InRange(view.ElevationRadians * 180 / Math.PI, 15, 19);
        SideFrame frame = view.Fit(600, 120);
        Assert.True(frame.Y(view.A.Y) - frame.Y(view.B.Y) > 60);
    }

    [Fact]
    public void TheFirstEndStaysOnTheLeftWhicheverIsInSpace()
    {
        var up = new SkySideView(Rad(10), Earth, 0, Low);
        var down = new SkySideView(Rad(10), Earth, Low, 0);
        Assert.Equal(new SidePoint(0, 0), up.A);
        Assert.Equal(new SidePoint(0, 0), down.B);
        Assert.Equal(-up.B.X, down.A.X, 3);
        Assert.Equal(up.B.Y, down.A.Y, 3);
        Assert.Equal(up.ElevationRadians, down.ElevationRadians, 9);
    }

    [Fact]
    public void BetweenTwoSatellitesThePlanetBulgesUpMidway()
    {
        var view = new SkySideView(Rad(20), Earth, Low, Low);
        Assert.True(view.BothUp);
        Assert.Equal(-view.A.X, view.B.X, 3);
        Assert.Equal(view.A.Y, view.B.Y, 3);
        Assert.True(double.IsNaN(view.ElevationRadians));
        // 6,771 km x cos 10 degrees, less 6,371 km, is 297 km: the line dips nearer the ground than either end.
        Assert.InRange(view.LowestMetres, 296_000, 298_000);
        Assert.NotNull(SatelliteOrbitRule.CrosslinkMetres(Rad(20), Earth + Low, Earth + Low, Earth + 100_000));
        Assert.True(new SkySideView(Rad(60), Earth, Low, Low).LowestMetres < 0);
    }

    [Theory]
    [InlineData(0, 0, Low)]
    [InlineData(15, 0, Low)]
    [InlineData(15, Low, 0)]
    [InlineData(25, Low, Low)]
    [InlineData(60, 0, Geostationary)]
    [InlineData(40, Low, Geostationary)]
    public void BothEndsAndTheGroundBeneathThemFitThePicture(double degrees, double heightA, double heightB)
    {
        var view = new SkySideView(Rad(degrees), Earth, heightA, heightB);
        SideFrame frame = view.Fit(600, 120);
        foreach (SidePoint point in new[] { view.A, view.B, view.BeneathA, view.BeneathB })
        {
            Assert.InRange(frame.X(point.X), -0.01, 600.01);
            Assert.InRange(frame.Y(point.Y), -0.01, 120.01);
        }
        Assert.Equal(view.B.X, frame.Across(frame.X(view.B.X)), 3);
    }

    [Fact]
    public void TheGroundFallsAwayAndEndsAtThePlanetsEdge()
    {
        var view = new SkySideView(0, Earth, 0, Low);
        Assert.Equal(0.0, view.GroundAt(0)!.Value, 6);
        Assert.InRange(view.GroundAt(1_000_000)!.Value, -80_000, -78_000);   // the distance squared over twice the radius, near enough
        Assert.Null(view.GroundAt(Earth + 1));
    }
}
