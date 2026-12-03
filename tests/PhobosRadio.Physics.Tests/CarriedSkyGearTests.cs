using System;
using System.Linq;
using System.Xml.Linq;
using Xunit;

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
    internal static double Geostationary(double watts, double gain, double noiseFigure, bool circular)
    {
        const double height = 35_786_000;
        double angle = 0;
        while (OrbitRule.ElevationRadians(angle, Earth, height) > 40 * Math.PI / 180) angle += 0.0005;
        return Spare(watts, gain, noiseFigure, circular, OrbitRule.SlantMetres(angle, Earth, height), "PhobosRadio_SatelliteTransponderGeo");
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
}
