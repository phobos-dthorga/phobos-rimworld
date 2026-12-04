using System;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>When a home hears a ship coming (Radio 0.182.0; docs/development/radio-orbit-gear.md, SG14): the rule, the shipped set's figures, and her card's picture.</summary>
public class PassingShipRuleTests
{
    const double Overhead = 400_000, Speed = 10_000;

    static double Hours(double spareDb) => PassingShipRule.HoursAhead(spareDb, Overhead, Speed, 1, 6);

    [Fact]
    public void TwentyDecibelsToSpareAreHeardFromTenTimesAsFar()
    {
        Assert.Equal(4_000_000, PassingShipRule.HeardFromMetres(20, Overhead), 3);
        Assert.Equal(Overhead, PassingShipRule.HeardFromMetres(0, Overhead), 3);
        Assert.Equal(0, PassingShipRule.HeardFromMetres(-1, Overhead));
        Assert.Equal(0, PassingShipRule.HeardFromMetres(double.NaN, Overhead));
    }

    [Fact]
    public void NothingIsSaidTooLateAndNothingTooEarly()
    {
        Assert.Equal(0, Hours(-5));
        Assert.Equal(0, Hours(double.NegativeInfinity));
        Assert.Equal(0, Hours(30));
        Assert.Equal(6, Hours(80));
        for (double spare = 0; spare < 79; spare++) Assert.True(Hours(spare) <= Hours(spare + 1));
    }

    [Fact]
    public void HowFarOutItIsGoesWithTheHours()
    {
        Assert.Equal(Overhead, PassingShipRule.MetresOut(0, Overhead, Speed));
        double hours = Hours(50);
        Assert.InRange(hours, 1, 6);
        Assert.Equal(PassingShipRule.HeardFromMetres(50, Overhead), PassingShipRule.MetresOut(hours, Overhead, Speed), 0);
    }

    // ---- The shipped ones.

    /// <summary>What a desk hears of the shipped ship on 2 m, in dB to spare: its receiver at the end of 20 m of ordinary coax, which loses 1.6 dB there.</summary>
    static double Heard(double gain, bool circular, bool looksUp, double preampDb)
    {
        XElement ship = ShippedDefs.Def(ShippedDefs.Load("Common", "Defs", "Radio", "Ships.xml"), "PhobosRadio_ShipSet");
        XElement voice = ShippedDefs.Def(ShippedDefs.Load("Common", "Defs", "Radio", "Modes.xml"), "PhobosRadio_VoiceFM");
        double kelvin = looksUp ? SkyAntennaRule.SkyKelvin(146, 21, 45) : SkyAntennaRule.GroundKelvin;
        double figure = SkyAntennaRule.NoiseFigureDb(6, 1.6, kelvin, preampDb, 1);
        double arrives = Decibels.FromWatts(ShippedDefs.Figure(ship, "transmitPowerWatts")) + ShippedDefs.Figure(ship, "antennaGainDbi") + gain
            - Propagation.FreeSpacePathLossDb(Overhead, 146) - (circular ? 0 : SkyAntennaRule.PolarisationLossDb);
        return arrives - NoiseFloor.TotalDbm(ShippedDefs.Figure(voice, "bandwidthHz"), figure, double.NegativeInfinity) - ShippedDefs.Figure(voice, "requiredSnrDb");
    }

    static double SkyGain(string name) => ShippedDefs.Figure(ShippedDefs.Def(ShippedDefs.Load("SkyGear", "Defs", "SkyGear.xml"), name), "skyGainDbi");

    /// <summary>What the player guide says: a mast that looks along the ground hears a ship only once it is there, and each better antenna for the sky hears it sooner.</summary>
    [Fact]
    public void AnAntennaForTheSkyIsWhatHearsAShipComing()
    {
        double mast = Hours(Heard(SkyAntennaRule.UprightGainDbi(6, 90), false, false, 0));
        double sky = Hours(Heard(SkyGain("PhobosRadio_SkyAntenna"), true, true, 0));
        double beam = Hours(Heard(SkyGain("PhobosRadio_TrackingBeam"), true, true, 0));
        double heavy = Hours(Heard(SkyGain("PhobosRadio_TrackingBeamHeavy"), true, true, 0));
        Assert.Equal(0, mast);
        Assert.InRange(sky, 1, 3);
        Assert.InRange(beam, 3, 6);
        Assert.Equal(6, heavy);
    }

    // ---- Her card.

    [Fact]
    public void AShipsCardIsAlwaysTheSamePictureAndNoOtherShips()
    {
        float[] one = QslShipArt.Paint(7, 256, 176), again = QslShipArt.Paint(7, 256, 176), other = QslShipArt.Paint(8, 256, 176);
        Assert.Equal(256 * 176 * 3, one.Length);
        Assert.Equal(one, again);
        Assert.NotEqual(one, other);
        for (int seed = -20; seed < 60; seed++) Assert.All(QslShipArt.Paint(seed, 64, 44), c => Assert.InRange(c, 0f, 1f));
    }

    [Fact]
    public void EveryHullIsFullSomewhereAndEndsInANose()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            float[] hull = QslShipArt.Hull(seed, 120);
            Assert.All(hull, high => Assert.InRange(high, 0.01f, 1f));
            Assert.True(hull.Max() > 0.6f, seed.ToString());
            Assert.True(hull[^1] < 0.3f);
        }
    }
}
