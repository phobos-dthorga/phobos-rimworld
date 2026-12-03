using System;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>A dish and an array seen as solid things (Radio 0.172.0; docs/development/radio-orbit-gear.md, SG9 and SG11), and what the shipped ones hear.</summary>
public class SkySolidTests
{
    static (double Wide, double Thin) Sides(SkyPlate p)
    {
        double s = Math.Sqrt(Math.Pow(p.RightX + p.TopY, 2) + Math.Pow(p.RightY - p.TopX, 2)), t = Math.Sqrt(Math.Pow(p.RightX - p.TopY, 2) + Math.Pow(p.RightY + p.TopX, 2));
        return ((s + t) / 2, Math.Abs(s - t) / 2);
    }

    [Fact]
    public void ADishLookingStraightUpIsAWholeCircleShowingItsFace()
    {
        foreach (double bearing in new double[] { 0, 77, 180, 301 })
        {
            SkyPlate dish = new SkySolid(bearing, 90).Disc(0, 0, 0, 3);
            (double wide, double thin) = Sides(dish);
            Assert.Equal(3, wide, 6);
            Assert.Equal(3, thin, 6);
            Assert.True(dish.Area < 0);
        }
    }

    [Theory]
    [InlineData(180, 10, true)]
    [InlineData(180, 80, true)]
    [InlineData(90, 30, true)]
    [InlineData(0, 45, true)]
    [InlineData(0, 10, false)]
    [InlineData(20, 5, false)]
    public void ItShowsItsBackOnlyWhenItLooksLowToTheNorth(double bearing, double elevation, bool face) =>
        Assert.Equal(face, new SkySolid(bearing, elevation).Disc(0, 0, 0, 3).Area < 0);

    /// <summary>It never vanishes and never swells, and from one degree to the next its picture moves a little, the turn from face to back apart.</summary>
    [Fact]
    public void ItNeverVanishesAndMovesSmoothly()
    {
        for (int bearing = 0; bearing < 360; bearing += 5)
        {
            SkyPlate last = new SkySolid(bearing, 0).Disc(0, 0, 0, 3);
            for (int elevation = 0; elevation <= 90; elevation++)
            {
                SkyPlate now = new SkySolid(bearing, elevation).Disc(0, 0, 0, 3);
                (double wide, double thin) = Sides(now);
                Assert.InRange(wide, 2.99, 3 * 1.15);
                Assert.True(thin >= wide * (SkySolid.Thinnest - 0.001), $"{bearing}, {elevation}: {thin} of {wide}");
                if (now.Area > 0 == last.Area > 0)
                    Assert.InRange(Math.Abs(now.RightX - last.RightX) + Math.Abs(now.RightY - last.RightY) + Math.Abs(now.TopX - last.TopX) + Math.Abs(now.TopY - last.TopY), 0, 0.5);
                last = now;
            }
        }
    }

    [Fact]
    public void WhatStandsAheadOfADishIsNearerThanItWhenItsFaceShows()
    {
        var south = new SkySolid(180, 30);
        Assert.True(south.Seen(0, 0, 1).Near > south.Seen(0, 0, 0).Near);
        var north = new SkySolid(0, 5);
        Assert.True(north.Seen(0, 0, 1).Near < north.Seen(0, 0, 0).Near);
    }

    [Fact]
    public void ARodIsDrawnBetweenItsEndsAsWideWhicheverWayItPoints()
    {
        SkyPlate level = new SkySolid(90, 0).Rod(0, 0, -2, 0, 0, 2, 0.5);
        Assert.Equal((4.0, 0.0), (Math.Round(level.TopX, 6), Math.Round(level.TopY, 6)));
        Assert.Equal(0.5, Math.Sqrt(level.RightX * level.RightX + level.RightY * level.RightY), 6);
        Assert.True(level.Area > 0);
        // Looked at along its length it keeps the share of it that was asked for.
        double endOn = Math.Atan(1 / SkyAim.Slant) * 180 / Math.PI;
        SkyPlate end = new SkySolid(180, endOn).Rod(0, 0, -2, 0, 0, 2, 0.5, 0.3);
        Assert.Equal(1.2, Math.Sqrt(end.TopX * end.TopX + end.TopY * end.TopY), 3);
    }

    // ---- The shipped ones.

    static XElement Shipped(string name) => ShippedDefs.Def(ShippedDefs.Load("SkyGear", "Defs", "SkyGear.xml"), name);

    static double SkyGain(XElement def, string band)
    {
        foreach (XElement li in def.Descendants("skyGainByBand").Elements("li"))
            if (li.Element("band")!.Value == band) return double.Parse(li.Element("gainDbi")!.Value, CultureInfo.InvariantCulture);
        return ShippedDefs.Figure(def, "skyGainDbi");
    }

    /// <summary>A dish 3 m across gathers 55% of what falls on it: 20 dBi on 70 cm and 10.6 on 2 m.</summary>
    [Theory]
    [InlineData("PhobosRadio_UHF", 440)]
    [InlineData("PhobosRadio_VHF", 146)]
    public void TheDishsGainIsItsSizes(string band, double mhz)
    {
        double across = Math.PI * 3 / EmeRule.WavelengthMetres(mhz);
        Assert.InRange(SkyGain(Shipped("PhobosRadio_SatelliteDish"), band) - 10 * Math.Log10(0.55 * across * across), -0.3, 0.3);
    }

    /// <summary>What its description says: with an antenna preamplifier, a desk's own 25 W through 20 m of ordinary coax (2.8 dB on 70 cm) is clean, 15 dB to
    /// spare, through the geostationary satellite. The heavy tracking beam is not.</summary>
    [Fact]
    public void TheDishIsCleanToTheGeostationarySatelliteOnADesksOwnPower()
    {
        double watts = 25 * Math.Pow(10, -0.28), hears = SkyAntennaRule.NoiseFigureDb(6, 2.8, SkyAntennaRule.GroundKelvin, 20, 1);
        double Spare(string antenna) => CarriedSkyGearTests.Geostationary(watts, SkyGain(Shipped(antenna), "PhobosRadio_UHF"), hears, true);
        Assert.InRange(Spare("PhobosRadio_SatelliteDish"), 15, 19);
        Assert.InRange(Spare("PhobosRadio_TrackingBeamHeavy"), 6, 15);
    }

    /// <summary>What each is for: the dish is the best there is on 70 cm, and the array on 2 m, its only band.</summary>
    [Fact]
    public void EachIsTheBestOnItsOwnBand()
    {
        XElement dish = Shipped("PhobosRadio_SatelliteDish"), array = Shipped("PhobosRadio_BounceArray");
        double beam = ShippedDefs.Figure(Shipped("PhobosRadio_TrackingBeamHeavy"), "skyGainDbi");
        Assert.True(SkyGain(dish, "PhobosRadio_UHF") > beam && beam > SkyGain(dish, "PhobosRadio_VHF"));
        Assert.True(SkyGain(array, "PhobosRadio_VHF") > beam);
        Assert.Equal(new[] { "PhobosRadio_VHF" }, array.Descendants("bands").Single().Elements("li").Select(li => li.Value));
    }
}
