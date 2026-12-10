using System;
using System.Linq;
using System.Xml.Linq;
using Xunit;
using Phobos.Framework.Space;

namespace Phobos.Radio.Physics.Tests;

/// <summary>
/// What a traveller points at the sky (Radio 0.169.0; docs/development/radio-orbit-gear.md, SG6 to SG8), from the shipped Defs: which of the three holds the
/// geostationary satellite. Six decibels to spare is the least that counts as in touch. The sky's quiet is left out, as in the record's table.
/// </summary>
public class CarriedSkyGearTests
{
    const double Earth = 6_371_000, InTouch = 6;

    /// <summary>Decibels to spare by FM voice on 70 cm, the worse way of the two.</summary>
    static double Spare(double watts, double gain, double noiseFigure, bool circular, double metres, string transponder)
    {
        XElement voice = ShippedDefs.Def(ShippedDefs.Load("Common", "Defs", "Radio", "Modes.xml"), "PhobosRadio_VoiceFM");
        XElement satellite = ShippedDefs.Def(ShippedDefs.Load("Common", "Defs", "Satellites.xml"), transponder);
        double bandwidth = ShippedDefs.Figure(voice, "bandwidthHz"), needed = ShippedDefs.Figure(voice, "requiredSnrDb");
        double path = gain + ShippedDefs.Figure(satellite, "antennaGainDbi") - Propagation.FreeSpacePathLossDb(metres, 440) - (circular ? 0 : SkyAntennaRule.PolarisationLossDb);
        double Margin(double from, double hearing) =>
            Decibels.FromWatts(from) + path - NoiseFloor.TotalDbm(bandwidth, hearing, double.NegativeInfinity) - needed;
        return Math.Min(Margin(watts, ShippedDefs.Figure(satellite, "noiseFigureDb")), Margin(ShippedDefs.Figure(satellite, "transmitPowerWatts"), noiseFigure));
    }

    /// <summary>The geostationary satellite 40 degrees up.</summary>
    internal static double Geostationary(double watts, double gain, double noiseFigure, bool circular, string transponder = "PhobosRadio_SatelliteTransponderGeo")
    {
        const double height = 35_786_000;
        double angle = 0;
        while (SpaceSightRule.ElevationRadians(angle, Earth, height) > 40 * Math.PI / 180) angle += 0.0005;
        return Spare(watts, gain, noiseFigure, circular, SpaceSightRule.SlantMetres(angle, Earth, height), transponder);
    }

    static XElement Dome => ShippedDefs.Def(ShippedDefs.Load("Mods", "VehicleFramework", "RoadSky", "Defs", "SatelliteDome.xml"), "PhobosFitting_SatelliteDome");

    [Fact]
    public void TheManpackHoldsTheGeostationarySatelliteAndOnlyWithItsAntennaSetUp()
    {
        XElement manpack = ShippedDefs.Def(ShippedDefs.Load("RoadSky", "Defs", "SatelliteManpack.xml"), "PhobosRadio_SatelliteManpack");
        double watts = ShippedDefs.Figure(manpack, "transmitPowerWatts"), hears = ShippedDefs.Figure(manpack, "noiseFigureDb");
        Assert.Equal("true", manpack.Descendants("skyAtRest").Single().Value);
        Assert.InRange(Geostationary(watts, ShippedDefs.Figure(manpack, "skyGainDbi"), hears, true), 9, 11);
        Assert.True(Geostationary(watts, ShippedDefs.Figure(manpack, "antennaGainDbi"), hears, false) < InTouch);
    }

    [Fact]
    public void TheDomeHoldsItBesideTheDualBandRadioWhoseWhipDoesNot()
    {
        // The dual-band radio's own power and hearing.
        XElement radio = ShippedDefs.Load("Mods", "VehicleFramework", "Common", "Defs", "CrossBand.xml");
        double watts = ShippedDefs.Figure(radio, "transmitPowerWatts"), hears = ShippedDefs.Figure(radio, "noiseFigureDb");
        Assert.InRange(Geostationary(watts, ShippedDefs.Figure(Dome, "gainDbi"), ShippedDefs.Figure(Dome, "noiseFigureDb"), true), 7, 9);
        Assert.True(Geostationary(watts, ShippedDefs.Figure(radio, "antennaGainDbi"), hears, false) < InTouch);
    }

    [Fact]
    public void AHandPointedBeamHelpsAHandheldToLowSatellitesAndFallsShortOfTheGeostationaryOne()
    {
        XElement beam = ShippedDefs.Def(ShippedDefs.Load("SkyGear", "Defs", "HandSkyGear.xml"), "PhobosRadio_HandBeam");
        Assert.Empty(beam.Descendants("circular"));
        XElement handheld = ShippedDefs.Load("Common", "Defs", "ThingDefs", "Handhelds.xml");
        double watts = ShippedDefs.Figure(handheld, "transmitPowerWatts"), hears = ShippedDefs.Figure(handheld, "noiseFigureDb"), gain = ShippedDefs.Figure(beam, "gainDbi");
        Assert.True(Geostationary(watts, gain, hears, false) < InTouch);
        Assert.Equal(gain, Geostationary(watts, gain, hears, false) - Geostationary(watts, 0, hears, false), 6);
    }

    // ---- The big-dish satellite (Radio 0.183.0, SG12 and SG13) ----

    const string BigDish = "PhobosRadio_SatelliteTransponderBigDish";

    [Fact]
    public void AnOrdinaryHandheldReachesTheBigDishSatelliteAndNotTheFirstOne()
    {
        XElement handheld = ShippedDefs.Def(ShippedDefs.Load("Common", "Defs", "ThingDefs", "Handhelds.xml"), "PhobosRadio_HandheldUHF");
        XElement beam = ShippedDefs.Def(ShippedDefs.Load("SkyGear", "Defs", "HandSkyGear.xml"), "PhobosRadio_HandBeam");
        double watts = ShippedDefs.Figure(handheld, "transmitPowerWatts"), hears = ShippedDefs.Figure(handheld, "noiseFigureDb"), gain = ShippedDefs.Figure(handheld, "antennaGainDbi");
        Assert.InRange(Geostationary(watts, gain, hears, false, BigDish), InTouch, 8);
        Assert.InRange(Geostationary(watts, ShippedDefs.Figure(beam, "gainDbi"), hears, false, BigDish), 15, 18);
        Assert.True(Geostationary(watts, gain, hears, false) < 0);
    }

    [Fact]
    public void TheFlatAntennaHoldsTheBigDishSatelliteAndFallsShortOfTheFirstOne()
    {
        XElement flat = ShippedDefs.Def(ShippedDefs.Load("Mods", "VehicleFramework", "RoadSky", "Defs", "FlatAntenna.xml"), "PhobosFitting_SatelliteFlat");
        XElement radio = ShippedDefs.Load("Mods", "VehicleFramework", "Common", "Defs", "CrossBand.xml");
        double gain = ShippedDefs.Figure(flat, "gainDbi"), edge = ShippedDefs.Figure(flat, "edgeLossDb"), watts = ShippedDefs.Figure(radio, "transmitPowerWatts");
        double hears = ShippedDefs.Figure(flat, "noiseFigureDb");
        // A real one for vehicles on the move: 3 dBi straight up, -0.5 at 45 degrees and -3.5 at 20 (the record's S6).
        var pattern = new SkyPattern(SkyShape.Flat, gain, edge);
        Assert.Equal(3, pattern.GainAt(90), 6);
        Assert.InRange(pattern.GainAt(45), -1.1, 0.1);
        Assert.InRange(pattern.GainAt(20), -4.1, -2.9);
        double at40 = pattern.GainAt(40);
        Assert.InRange(Geostationary(watts, at40, hears, true, BigDish), 12, 18);
        Assert.True(Geostationary(watts, at40, hears, true) < InTouch);
    }

    [Fact]
    public void AStuckDishLeavesAnOrdinaryGeostationarySatellite()
    {
        XElement defs = ShippedDefs.Load("Common", "Defs", "Satellites.xml");
        XElement Payload(string name) => ShippedDefs.Def(defs, name).Descendants("modExtensions").Single().Element("li")!;
        XElement first = Payload("PhobosRadio_SatelliteGeo"), big = Payload("PhobosRadio_SatelliteBigDish"), dish = big.Element("dish")!;
        foreach (string same in new[] { "transponder", "mailRadio", "channels" }) Assert.Equal(first.Element(same)!.Value, dish.Element(same)!.Value);
        // The same orbit: since Radio 0.388.0 named by its kind (SK6 in docs/development/satellite-kit.md); since 0.390.0 each item has its own
        // kind, and both kinds take the geostationary orbit's figures from one parent.
        string OrbitOf(XElement payload) => ShippedDefs.Def(defs, payload.Element("kind")!.Value).Attribute("ParentName")!.Value;
        Assert.Equal("PhobosRadio_SpaceKindGeoBase", OrbitOf(first));
        Assert.Equal(OrbitOf(first), OrbitOf(big));
        Assert.Equal("0.1", dish.Element("stuckChance")!.Value);
        Assert.EndsWith("~15", dish.Element("opensDays")!.Value);
        // The silo takes it.
        Assert.Contains(ShippedDefs.Def(defs, "PhobosRadio_LaunchSilo").Descendants("thingDefs").Elements("li"), li => li.Value == "PhobosRadio_SatelliteBigDish");
    }
}
