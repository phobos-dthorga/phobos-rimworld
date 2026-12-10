using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The huge radio telescopes' sums and what stands in the sky (Radio 0.193.0; docs/development/radio-huge-telescopes.md).</summary>
public class TelescopeTests
{
    static readonly int[] Seeds = { 0, 1, -7, 20261204, int.MinValue, int.MaxValue };
    const double Dish = 13, Bowl = 20, Valley = 200, Ordinary = -116, Quiet = double.NegativeInfinity;

    static double SystemK(double home, double shield = 0) => TelescopeRule.SystemK(home, 1400, shield);

    [Fact]
    public void TheRecordsTableOfSumsIsWhatTheRuleSays()
    {
        Assert.Equal(44, TelescopeRule.GainDbi(Dish, SkySurveyRule.LineMHz), 0);
        Assert.Equal(67.6, TelescopeRule.GainDbi(Valley, SkySurveyRule.LineMHz), 1);
        Assert.InRange(TelescopeRule.HomeK(Ordinary, SkySurveyRule.LineMHz), 24, 28);
        Assert.InRange(TelescopeRule.HomeK(-106, SkySurveyRule.LineMHz), 240, 285);
        Assert.Equal(1.14, TelescopeRule.BeamDegrees(Dish, SkySurveyRule.LineMHz), 2);
        Assert.Equal(0.78, TelescopeRule.ShareOfSky(25, 59.5), 2);
        Assert.Equal(0.31, TelescopeRule.ShareOfSky(25, 20), 2);
        Assert.Equal(0.58, TelescopeRule.ShareOfSky(25, 40), 2);
    }

    [Fact]
    public void ARadarSeesFartherWithABiggerTelescope()
    {
        double rock = TelescopeRule.RockM2(3);
        double RadarK(double home, double shield) => TelescopeRule.SystemK(home, TelescopeRule.RadarMHz, shield);
        double dish = TelescopeRule.WarningHours(TelescopeRule.RadarKm(Dish, 20000, RadarK(Ordinary, 0), rock)), bowl = TelescopeRule.WarningHours(TelescopeRule.RadarKm(Bowl, 100000, RadarK(Ordinary, 10), rock)),
            valley = TelescopeRule.WarningHours(TelescopeRule.RadarKm(Valley, 1000000, RadarK(Quiet, 0), rock));
        Assert.InRange(dish, 1.0, 1.5);
        Assert.InRange(bowl, 2.5, 3.5);
        Assert.InRange(valley, 40, 60);
        Assert.Equal(TelescopeRule.RadarSure, TelescopeRule.EchoStands(5000, 5000), 6);
    }

    [Fact]
    public void ABiggerTelescopePlacesASenderCloser()
    {
        Assert.Equal(12, TelescopeRule.PatchTiles(Dish));
        Assert.Equal(10, TelescopeRule.PatchTiles(Bowl));
        Assert.Equal(3, TelescopeRule.PatchTiles(Valley));
        Assert.Equal(2, TelescopeRule.PatchTiles(100000));
    }

    [Fact]
    public void WhatStandsOverheadIsStraightUpAndTheSkyTurnsWestwards()
    {
        foreach (double latitude in new[] { -60.0, 0, 25, 89 })
        {
            Vec3 over = TelescopeRule.Overhead(latitude, 1.1);
            Assert.Equal(90, TelescopeRule.Stands(over, over).Elevation, 3);
            foreach ((double bearing, double high) in new[] { (10.0, 30.0), (95, 60), (200, 5), (359, 80) })
            {
                (double b, double e) = TelescopeRule.Stands(over, TelescopeRule.At(over, bearing, high));
                Assert.Equal(bearing, b, 3);
                Assert.Equal(high, e, 3);
            }
        }
        // Something east of overhead comes to stand overhead later.
        Vec3 now = TelescopeRule.Overhead(0, 1), east = TelescopeRule.At(now, 90, 60), later = TelescopeRule.Overhead(0, 1 + Math.PI / 6);
        Assert.Equal(90, TelescopeRule.Stands(later, east).Elevation, 2);
        // The pole stands as high as the place lies north of the equator.
        Assert.Equal(37, TelescopeRule.Stands(TelescopeRule.Overhead(37, 2), new Vec3(0, 1, 0)).Elevation, 3);
    }

    [Fact]
    public void TheShareOfADayIsWhatWatchingTheWholeDaySays()
    {
        foreach (double latitude in new[] { -50.0, 0, 25, 70 })
            foreach (double declination in new[] { -60.0, -10, 25, 80 })
                foreach (double reach in new[] { 20.0, 40, 59.5 })
                {
                    Vec3 target = TelescopeRule.Overhead(declination, 0);
                    int seen = Enumerable.Range(0, 2000).Count(i => TelescopeRule.InReach(TelescopeRule.Overhead(latitude, 2 * Math.PI * i / 2000), target, reach));
                    Assert.Equal(seen / 2000.0, TelescopeRule.ShareOfDay(latitude, declination, reach), 2);
                }
    }

    [Fact]
    public void AYearBringsTheSameSkyBackAndASeasonDoesNot()
    {
        double start = TelescopeRule.SkyAngle(0, 40), year = TelescopeRule.SkyAngle(60 * 60000, 40), season = TelescopeRule.SkyAngle(15 * 60000, 40);
        Assert.Equal(0, Math.Sin(start - year), 6);
        Assert.Equal(1, Math.Abs(Math.Sin(start - season)), 6);
    }

    [Fact]
    public void EveryWorldHasFiftyPulsarsEachHeardFromFartherWithABiggerDish()
    {
        foreach (int seed in Seeds)
        {
            var pulsars = PulsarRule.Of(seed, new Galaxy(seed));
            Assert.Equal(PulsarRule.Count, pulsars.Count);
            Assert.Equal(pulsars, PulsarRule.Of(seed, new Galaxy(seed)));
            Assert.Contains(pulsars, pulsar => pulsar.Fast);
            foreach (Pulsar pulsar in pulsars)
            {
                Assert.Equal(1, pulsar.Direction.Length, 6);
                Assert.Matches("^J[0-2][0-9][0-5][0-9][+-][0-8][0-9]$", pulsar.Code);
                double highest = Enumerable.Range(0, 500).Max(i => PulsarRule.Pulse(pulsar, i / 500.0));
                Assert.InRange(highest, 0.9, 1.35);
            }
            int Found(double lit, double system) => pulsars.Count(p => PulsarRule.Stands(p, TelescopeRule.PulsarWeight(lit, system, 6)) >= PulsarRule.Sure);
            int dish = Found(Dish, SystemK(Ordinary)), bowl = Found(Bowl, SystemK(Ordinary, 10)), valley = Found(Valley, SystemK(Quiet));
            Assert.True(dish >= 12 && dish < bowl && bowl < valley, $"{dish} {bowl} {valley}");
        }
    }

    /// <summary>The player guide's promise: nothing in the telescope's window flashes more than twice in any second.</summary>
    [Fact]
    public void ThePulsarsLampNeverFlashesMoreThanTwiceInASecond()
    {
        foreach (Pulsar pulsar in Seeds.SelectMany(seed => PulsarRule.Of(seed, new Galaxy(seed))))
        {
            double seconds = pulsar.PeriodMs / 1000 * PulsarRule.ShownSlower(pulsar);
            const int Steps = 1000;
            double At(int i) => PulsarRule.Pulse(pulsar, i % Steps / (double)Steps);
            var flashes = new List<double>();
            for (int i = 1; i <= Steps * 4; i++)
                if (At(i) > 0.05 && At(i) > At(i - 1) && At(i) >= At(i + 1)) flashes.Add(i / (double)Steps * seconds);
            Assert.NotEmpty(flashes);
            for (int i = 2; i < flashes.Count; i++)
                Assert.True(flashes[i] - flashes[i - 2] >= 0.999, $"shape {pulsar.Shape}, {pulsar.PeriodMs} ms, width {pulsar.Width}: three flashes in {flashes[i] - flashes[i - 2]:0.00} s");
        }
    }

    [Fact]
    public void TheFaintestPulsarInAnHourIsTheRecords()
    {
        // 300 MHz wide, 5% on, eight times over the noise: the record's 1.0 mJy for a quiet dish.
        double jansky = PulsarRule.Sure * TelescopeRule.SefdJy(Dish, SystemK(Quiet)) / Math.Sqrt(2 * PulsarRule.WidthHz * 3600) * Math.Sqrt(0.05);
        Assert.InRange(jansky * 1000, 0.8, 1.2);
    }

    static readonly MoleculeNote[] Hydroxyl = { new(1612.231, 0.22), new(1665.402, 0.55), new(1667.359, 0.95), new(1720.53, 0.2) };

    [Fact]
    public void EveryMoleculeIsSomewhereAndOneMoreMovesNone()
    {
        foreach (int seed in Seeds)
        {
            Assert.Equal(SkyChemistryRule.Clouds, SkyChemistryRule.Of(seed, new Galaxy(seed)).Count);
            foreach (string name in new[] { "A", "PhobosRadio_Molecule_Water", "Another" })
            {
                int[] hold = Enumerable.Range(0, SkyChemistryRule.Clouds).Where(cloud => SkyChemistryRule.Holds(seed, cloud, name, 0.001)).ToArray();
                Assert.NotEmpty(hold);
                Assert.Equal(SkyChemistryRule.Clouds, Enumerable.Range(0, SkyChemistryRule.Clouds).Count(cloud => SkyChemistryRule.Holds(seed, cloud, name, 1)));
            }
        }
    }

    [Fact]
    public void AMoleculeStandsHigherWithTimeAndNeedsAReceiverThatReachesIt()
    {
        double Stands(double top, double hours) => SkyChemistryRule.Stands(Hydroxyl, 1, top, hours, mhz => TelescopeRule.SystemK(Ordinary, mhz, 0));
        Assert.True(Stands(5000, 6) > SkyChemistryRule.Sure);
        Assert.Equal(2, Stands(5000, 8) / Stands(5000, 2), 6);
        Assert.Equal(0, Stands(1500, 6));
        Assert.Equal(20, SkyChemistryRule.WarmthK(SkyChemistryRule.AmmoniaRatio(20)), 6);
    }

    [Fact]
    public void TheValleyAloneSeesTheArmsOfEveryGalaxy()
    {
        double sharp = TelescopeRule.BeamDegrees(Valley, SkySurveyRule.LineMHz), bowl = TelescopeRule.BeamDegrees(Bowl, SkySurveyRule.LineMHz);
        foreach (int seed in Seeds)
            foreach (FarGalaxy galaxy in FarGalaxyRule.Of(seed, new Galaxy(seed)))
            {
                Assert.True(FarGalaxyRule.ArmsSeen(galaxy, sharp));
                Assert.False(FarGalaxyRule.ArmsSeen(galaxy, bowl));
                Assert.True(FarGalaxyRule.StarsOnlyAt(galaxy, 1) < FarGalaxyRule.SpinAt(galaxy, 1) * 0.6);
            }
    }

    [Fact]
    public void AGalaxysGasIsKeptWhenItIsBlurredAndComesAndGoesOnOppositeSides()
    {
        FarGalaxy galaxy = FarGalaxyRule.Of(42, new Galaxy(42))[0];
        const int Side = 48;
        float[] cube = FarGalaxyRule.Cube(42, galaxy, Side), seen = FarGalaxyRule.Seen(cube, Side, 8);
        Assert.InRange(seen.Sum() / cube.Sum(), 0.8, 1.001);
        (double X, double Y) Middle(int speed)
        {
            double all = 0, x = 0, y = 0;
            for (int i = 0; i < Side * Side; i++)
            {
                double here = cube[speed * Side * Side + i];
                all += here;
                x += here * (i % Side - Side / 2.0);
                y += here * (i / Side - Side / 2.0);
            }
            return (x / all, y / all);
        }
        (double ax, double ay) = Middle(9);
        (double bx, double by) = Middle(FarGalaxyRule.Speeds - 10);
        Assert.True(ax * bx + ay * by < 0);
    }

    [Fact]
    public void ARocksEchoIsAnOutlineOfItAndTurnsWithIt()
    {
        RockPoint[] rock = SkyRockRule.Shape(77, 4000);
        var one = new float[64 * 64];
        var two = new float[64 * 64];
        SkyRockRule.Echo(rock, 0.3, 64, one);
        SkyRockRule.Echo(rock, 1.4, 64, two);
        Assert.Equal(1f, one.Max());
        Assert.NotEqual(one, two);
        foreach (RockPoint p in rock) Assert.InRange(p.X * p.X + p.Y * p.Y + p.Z * p.Z, 0.02, 3.2);
    }

    [Fact]
    public void EveryWorldsMessageIsItsOwnPictureAndReadsAtOneWidthOnly()
    {
        var all = new HashSet<string>();
        foreach (int seed in Seeds.Concat(Enumerable.Range(100, 40)))
        {
            OddMessage message = OddMessageRule.Of(seed);
            Assert.True(OddMessageRule.Prime(message.Width) && OddMessageRule.Prime(message.Height));
            Assert.Equal(message.Width * message.Height, message.Pulses.Length);
            Assert.Equal(message.Pulses, OddMessageRule.Of(seed).Pulses);
            all.Add(string.Concat(message.Pulses.Select(on => on ? '#' : '.')));
            int lit = message.Pulses.Count(on => on);
            Assert.InRange(lit / (double)message.Pulses.Length, 0.12, 0.5);
        }
        Assert.True(all.Count >= 44);
    }
}
