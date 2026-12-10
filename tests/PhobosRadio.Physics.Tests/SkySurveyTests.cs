using System;
using System.Linq;
using System.Xml.Linq;
using Xunit;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The galaxy a world has and the map made of it (Radio 0.185.0; docs/development/radio-hydrogen-line.md, HL1, HL7 and HL16 to HL19).</summary>
public class SkySurveyTests
{
    static readonly int[] Seeds = { 0, 1, -7, 20261204, int.MinValue, int.MaxValue };

    static double[] Line(Galaxy galaxy, Vec3 direction)
    {
        var kelvin = new double[Galaxy.Channels];
        galaxy.Line(direction, kelvin, new double[Galaxy.Channels]);
        return kelvin;
    }

    static double Strength(Galaxy galaxy, Vec3 direction) => Galaxy.Sum(Line(galaxy, direction)).StrengthKKms;

    [Fact]
    public void AWorldsGalaxyIsAlwaysTheSameAndEachWorldHasItsOwn()
    {
        Vec3 somewhere = new Galaxy(42).OnPlane(1.2);
        Assert.Equal(Line(new Galaxy(42), somewhere), Line(new Galaxy(42), somewhere));
        Assert.NotEqual(Line(new Galaxy(42), somewhere), Line(new Galaxy(43), somewhere));
        // Pinned: another answer here means every world already begun would find a different sky.
        var pinned = new Galaxy(42);
        Assert.Equal(PinnedOurKpc, pinned.OurKpc, 3);
        Assert.Equal(PinnedCloudSpeed, pinned.Clouds[0].SpeedKms, 2);
    }

    const double PinnedOurKpc = 9.057, PinnedCloudSpeed = -213.969;

    [Fact]
    public void EveryGalaxyIsAFairOne()
    {
        foreach (int seed in Seeds)
        {
            var galaxy = new Galaxy(seed);
            Assert.InRange(galaxy.Arms, 2, 5);
            Assert.InRange(galaxy.TurnMillionYears, 140, 360);
            Assert.Equal(9, galaxy.Clouds.Count);
            // Flat far out: the finding that most of it cannot be seen.
            Assert.Equal(galaxy.SpeedAt(galaxy.OurKpc), galaxy.SpeedAt(2 * galaxy.OurKpc), 0);
            Assert.Equal(galaxy.OurSpeedKms, galaxy.SpeedAt(galaxy.OurKpc), 6);
            // Each cloud stands alone, off the plane.
            foreach (GalaxyCloud cloud in galaxy.Clouds) Assert.True(Math.Abs(galaxy.Place(cloud.Direction).Latitude) > 15 * Math.PI / 180);
        }
    }

    [Fact]
    public void TheBandIsFarBrighterThanTheSkyAwayFromItAndNothingIsHotterThanTheGas()
    {
        foreach (int seed in Seeds)
        {
            var galaxy = new Galaxy(seed);
            double plane = Enumerable.Range(0, 24).Average(i => Strength(galaxy, galaxy.OnPlane(i * Math.PI / 12)));
            Vec3 pole = galaxy.OnPlane(0).Cross(galaxy.OnPlane(Math.PI / 2));
            double off = (Strength(galaxy, pole) + Strength(galaxy, pole * -1)) / 2;
            Assert.True(plane > 8 * off, $"seed {seed}: {plane} on the plane, {off} off it");
            for (int i = 0; i < 24; i++) Assert.All(Line(galaxy, galaxy.OnPlane(i * Math.PI / 12)), kelvin => Assert.InRange(kelvin, 0, Galaxy.SpinK + 2));
        }
    }

    [Fact]
    public void TheGasOnOneSideOfTheMiddleComesAndOnTheOtherGoes()
    {
        // As in the Milky Way: inside our own circle, gas in the first quarter from the middle goes away and in the last comes nearer.
        foreach (int seed in Seeds)
        {
            var galaxy = new Galaxy(seed);
            Assert.True(Galaxy.Sum(Line(galaxy, galaxy.OnPlane(0.6))).SpeedKms > 0);
            Assert.True(Galaxy.Sum(Line(galaxy, galaxy.OnPlane(-0.6))).SpeedKms < 0);
        }
    }

    [Fact]
    public void AFrequencyTellsASpeed()
    {
        Assert.Equal(SkySurveyRule.LineMHz, SkySurveyRule.HeardMHz(0), 6);
        // Gas coming at 100 km/s is heard about 0.474 MHz higher.
        Assert.Equal(0.474, SkySurveyRule.HeardMHz(-100) - SkySurveyRule.LineMHz, 3);
        Assert.Equal(0, Galaxy.SpeedOf(Galaxy.Channels / 2) + Galaxy.SpeedOf(Galaxy.Channels / 2 - 1), 9);
    }

    [Fact]
    public void HalfTheNoiseIsAQuarterOfTheTime()
    {
        // The record's own example: 150 K, 10 kHz, a minute.
        Assert.Equal(0.194, SkySurveyRule.NoiseK(150, 10_000, 60), 3);
        Assert.Equal(SkySurveyRule.NoiseK(150, 10_000, 60), SkySurveyRule.NoiseK(75, 10_000, 15), 9);
        // Weights add, and say the same as the equation itself.
        double one = SkySurveyRule.Weight(60, 6, 0.4);
        Assert.Equal(SkySurveyRule.NoiseOf(one) / 2, SkySurveyRule.NoiseOf(4 * one), 9);
        Assert.Equal(SkySurveyRule.NoiseK(60, SkySurveyRule.ChannelHz, 6 * 3600 * 0.4 / SkySurveyRule.Columns), SkySurveyRule.NoiseOf(one), 9);
        Assert.Equal(one, SkySurveyRule.Weight(120, 24, 0.4), 12);
        Assert.Equal(0, SkySurveyRule.Weight(0, 6, 0.4));
        Assert.Equal(double.PositiveInfinity, SkySurveyRule.NoiseOf(0));
    }

    [Fact]
    public void APlaceOnTheMapAndItsDirectionAreOneAndTheSame()
    {
        for (int row = 0; row < SkySurveyRule.Rows; row += 7)
            for (int column = 0; column < SkySurveyRule.Columns; column += 13)
            {
                (double c, double r) = SkySurveyRule.Spot(SkySurveyRule.Direction(column, row));
                Assert.Equal(column, c, 6);
                Assert.Equal(row, r, 6);
                Assert.Equal(row, SkySurveyRule.RowOf(SkySurveyRule.Direction(column, row)));
            }
        Assert.Equal(88.5, SkySurveyRule.HeightDegrees(0), 6);
        Assert.Equal(-88.5, SkySurveyRule.HeightDegrees(SkySurveyRule.Rows - 1), 6);
        Assert.Equal(0, SkySurveyRule.RowOf(new Vec3(0, 1, 0)));
        Assert.Equal(SkySurveyRule.Rows - 1, SkySurveyRule.RowOf(new Vec3(0, -1, 0)));
    }

    [Fact]
    public void TheMapGrowsFromTheMiddleAndEveryStripIsSeenBeforeAnyTwice()
    {
        var weights = new double[SkySurveyRule.Rows];
        var order = new System.Collections.Generic.List<int>();
        int next;
        while ((next = SkySurveyRule.Next(weights, 4)) >= 0)
        {
            order.Add(next);
            weights[next] += 1;
            Assert.True(order.Count <= 240);
        }
        Assert.Equal(240, order.Count);
        Assert.All(weights, weight => Assert.Equal(4, weight));
        Assert.InRange(order[0], 29, 30);
        Assert.InRange(order[1], 28, 31);
        for (int look = 0; look < 4; look++) Assert.Equal(SkySurveyRule.Rows, order.Skip(look * SkySurveyRule.Rows).Take(SkySurveyRule.Rows).Distinct().Count());
        // A strip better known than the rest waits for them.
        weights = Enumerable.Repeat(1.0, SkySurveyRule.Rows).ToArray();
        weights[12] = 0;
        Assert.Equal(12, SkySurveyRule.Next(weights, 4));
    }

    [Fact]
    public void TheGrainIsStillAndEvenAboutNothing()
    {
        double sum = 0, squares = 0;
        int count = 0;
        for (int column = 0; column < SkySurveyRule.Columns; column++)
            for (int row = 0; row < SkySurveyRule.Rows; row++)
            {
                double grain = SkySurveyRule.Grain(column, row, 5);
                Assert.Equal(grain, SkySurveyRule.Grain(column, row, 5));
                (sum, squares, count) = (sum + grain, squares + grain * grain, count + 1);
            }
        Assert.InRange(sum / count, -0.05, 0.05);
        Assert.InRange(Math.Sqrt(squares / count), 0.9, 1.1);
    }

    [Fact]
    public void ThePlaneIsKnownByTheStripsItCrosses()
    {
        var galaxy = new Galaxy(5);
        var weights = new double[SkySurveyRule.Rows];
        Assert.Equal(0, SkySurveyRule.PlaneKnown(galaxy, weights));
        // Leaning as it does, the band crosses the strips nearest the middle and never the poles.
        double last = 0;
        for (int row; last < 1 && (row = SkySurveyRule.Next(weights, 1)) >= 0; last = SkySurveyRule.PlaneKnown(galaxy, weights)) weights[row] = 1;
        Assert.Equal(1, last);
        Assert.Equal(0, weights[0]);
        Assert.Equal(0, weights[SkySurveyRule.Rows - 1]);
    }

    // ---- The telescope as it ships ----

    static XElement Telescope => ShippedDefs.Def(ShippedDefs.Load("Common", "Defs", "Satellites.xml"), "PhobosRadio_SatelliteTelescope");

    static double ShippedWeight => SkySurveyRule.Weight(ShippedDefs.Figure(Telescope, "systemNoiseK"), ShippedDefs.Figure(Telescope, "hoursPerStrip"), ShippedDefs.Figure(Telescope, "shareSeen"));

    [Fact]
    public void ItsFirstLookFindsMostCloudsAndItsLastLooksMore()
    {
        foreach (int seed in Seeds)
        {
            var galaxy = new Galaxy(seed);
            int first = galaxy.Clouds.Count(cloud => SkySurveyRule.Shows(cloud, ShippedWeight)), last = galaxy.Clouds.Count(cloud => SkySurveyRule.Shows(cloud, ShippedWeight * ShippedDefs.Figure(Telescope, "mostLooks")));
            Assert.InRange(first, 5, 7);
            Assert.InRange(last, first + 1, 9);
        }
    }

    [Fact]
    public void ItsBeamIsAsWideAsTheMapIsFine()
    {
        // 70 wavelengths over a dish of five metres: about three degrees, and a strip of the map is three.
        Assert.InRange(SkySurveyRule.BeamDegrees(ShippedDefs.Figure(Telescope, "dishMetres")), 2.5, 3.5);
    }

    [Fact]
    public void AStripIsTheNumbersItSaysAndTheMemoryHoldsDaysOfThem()
    {
        // 180 places, 1,024 channels, two bytes each.
        double kilobytes = ShippedDefs.Figure(Telescope, "kilobytesPerStrip");
        Assert.Equal(SkySurveyRule.Columns * 1024 * 2 / 1000.0, kilobytes, 0);
        double strips = Math.Floor(ShippedDefs.Figure(Telescope, "memoryMegabytes") * 1000 / kilobytes);
        Assert.InRange(strips * ShippedDefs.Figure(Telescope, "hoursPerStrip") / 24, 10, 12);
    }

    [Fact]
    public void TheSiloTakesItAndItPassesNoCallsOn()
    {
        XElement defs = ShippedDefs.Load("Common", "Defs", "Satellites.xml");
        Assert.Contains("PhobosRadio_SatelliteTelescope", ShippedDefs.Def(defs, "PhobosRadio_LaunchSilo").Descendants("fuelFilter").Descendants("li").Select(li => li.Value));
        Assert.Equal("false", Telescope.Descendants("relaysCalls").Single().Value);
        Assert.Empty(Telescope.Descendants("transponder"));
    }

    // ---- Its colours ----

    [Fact]
    public void TheMapsColoursRunFromBlueToGoldAndBySpeedFromBlueToRed()
    {
        Assert.Equal(0, SkyMapArt.Brightness(0));
        Assert.Equal(0, SkyMapArt.Brightness(-50));
        Assert.Equal(1, SkyMapArt.Brightness(1e9));
        Assert.True(SkyMapArt.Brightness(5000) > SkyMapArt.Brightness(500));
        (float r, _, float b) = SkyMapArt.Glow(0.15);
        Assert.True(b > r);
        (r, _, b) = SkyMapArt.Glow(0.9);
        Assert.True(r > b);
        (r, _, b) = SkyMapArt.Shift(-80, 1);
        Assert.True(b > r);
        (r, _, b) = SkyMapArt.Shift(80, 1);
        Assert.True(r > b);
        foreach (double bright in new[] { -1.0, 0, 0.3, 1, 2 })
        {
            (r, float g, b) = SkyMapArt.Glow(bright);
            Assert.All(new[] { r, g, b }, part => Assert.InRange(part, 0f, 1f));
        }
    }

    [Fact]
    public void OurOwnPlaceIsInsideThePictureFromAbove()
    {
        foreach (int seed in Seeds)
        {
            (double across, double up) = SkyMapArt.Us(new Galaxy(seed));
            Assert.Equal(0, across);
            Assert.InRange(up, -0.95, -0.2);
        }
    }

    // ---- How long a telescope can wait for a home (Radio 0.256.0) ----

    [Fact]
    public void ATelescopeListensAsLongAsItsMemoryHoldsWholeStrips()
    {
        // The telescope satellite's own figures: 16 MB, 369 kB a strip, 6 hours a strip: 43 strips, about eleven days.
        double hours = SkySurveyRule.HoursItHolds(16 * 8e6, 369 * 8000.0, 6);
        Assert.Equal(43 * 6, hours, 9);
        Assert.Equal(0, SkySurveyRule.HoursItHolds(1000, 2000, 6));
        Assert.Equal(0, SkySurveyRule.HoursItHolds(0, 2000, 6));
    }
}
