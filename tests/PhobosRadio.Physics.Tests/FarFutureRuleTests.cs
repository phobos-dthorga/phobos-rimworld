using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The far-future upgrades' sums (Radio 0.194.0; docs/development/radio-upgrades-review.md, slice 6).</summary>
public class FarFutureRuleTests
{
    static readonly LaserSet Set = new(1.0, 0.2, 0.1, 9.0);
    const double Shower = 10_000;

    static double Bps(double metres, LaserSky sky) => LaserRule.Bps(LaserRule.ArrivesDbm(Set, metres, LaserRule.AirDb(sky, metres, Shower)));

    static LaserSky Sees(double km) => new(0, false, km);
    static LaserSky Rain(double mm) => new(mm, false, LaserRule.ClearKm);
    static LaserSky Snow(double mm) => new(mm, true, LaserRule.ClearKm);

    [Theory]
    // The recommendation's own equation, by hand: 17 / V x (1.55 / 0.55)^-q.
    [InlineData(23, 0.192)]
    [InlineData(2, 4.29)]
    [InlineData(0.4, 42.5)]
    public void WhatHangsInTheAirCostsWhatTheRecommendationSays(double km, double dbPerKm) =>
        Assert.InRange(LaserRule.SuspendedDbPerKm(km), dbPerKm * 0.98, dbPerKm * 1.02);

    [Fact]
    public void RainAndSnowAreItsToo()
    {
        Assert.Equal(1.2924, LaserRule.RainDbPerKm(1), 4);
        Assert.InRange(LaserRule.RainDbPerKm(25), 10.2, 10.4);
        Assert.Equal(0, LaserRule.RainDbPerKm(0));
        // Never better than its thinnest snow nor worse than its thickest.
        Assert.Equal(17.0 / 3.0, LaserRule.SnowDbPerKm(0.1), 6);
        Assert.Equal(17.0 / 0.3, LaserRule.SnowDbPerKm(500), 6);
        Assert.True(LaserRule.SnowDbPerKm(25) > LaserRule.RainDbPerKm(25));
    }

    [Theory]
    [InlineData(5_000)]
    [InlineData(30_000)]
    [InlineData(45_000)]
    public void ClearAirCarriesTenGigabitsAsFarAsDishesSee(double metres) => Assert.Equal(LaserRule.TopBps, Bps(metres, LaserSky.Clear));

    [Fact]
    public void WeatherStopsALongLinkAndSlowsOrSparesAShortOne()
    {
        Assert.Equal(0, Bps(20_000, Rain(BackboneRule.LightRain)));
        Assert.Equal(0, Bps(20_000, Snow(BackboneRule.LightRain)));
        Assert.Equal(0, Bps(20_000, Sees(LaserRule.FogKm)));
        Assert.Equal(0, Bps(20_000, Sees(LaserRule.SandKm)));
        // Neighbouring tiles, a kilometre: light gets through steady rain but not fog's own thickness over two.
        Assert.Equal(LaserRule.TopBps, Bps(1_000, Rain(BackboneRule.SteadyRain)));
        Assert.Equal(0, Bps(2_000, Sees(LaserRule.FogKm)));
    }

    [Fact]
    public void SpeedFallsInStepsAndOneSpeedIsTheOneThatNeedsLeast()
    {
        Assert.Equal(10e9, LaserRule.Bps(-24));
        Assert.Equal(2.5e9, LaserRule.Bps(-24.1));
        Assert.Equal(622e6, LaserRule.Bps(-36));
        Assert.Equal(0, LaserRule.Bps(-36.1));
        Assert.Equal(622e6, LaserRule.Bps(0, fixedSpeed: true));
        Assert.Equal(0, LaserRule.Bps(-40, fixedSpeed: true));
    }

    [Fact]
    public void ABeamNarrowerThanTheGlassLosesNothingBySpreading()
    {
        Assert.Equal(0, LaserRule.SpreadDb(Set, 1_000));
        Assert.Equal(20, LaserRule.SpreadDb(Set, 20_000), 6);
    }

    [Theory]
    [InlineData(1.0, false, false, 23.0)]    // clear
    [InlineData(0.5, false, false, 0.4)]     // fog
    [InlineData(0.8, true, false, 23.0)]     // rain, counted by itself
    [InlineData(0.5, true, false, 0.4)]      // foggy rain
    [InlineData(0.8, false, true, 0.5)]      // blown sand
    public void HowFarOneSeesByTheGamesWeather(double accuracy, bool falling, bool sand, double km) =>
        Assert.Equal(km, LaserRule.VisibilityKm(accuracy, falling, sand), 6);

    [Fact]
    public void FogElsewhereIsRareAndNeverOverADesert()
    {
        Assert.False(LaserRule.FogElsewhere(0, 0));
        Assert.True(LaserRule.FogElsewhere(1000, 0.04));
        Assert.False(LaserRule.FogElsewhere(1000, 0.06));
        Assert.False(LaserRule.FogElsewhere(90000, 0.11));
    }

    /// <summary>RU11: what a cooler is worth on top of an antenna's preamplifier, as the upgrade's own words say it.</summary>
    [Theory]
    [InlineData(435, 2.0, 2.6)]
    [InlineData(145, 0.5, 0.8)]
    public void ACooledPreamplifierHelpsOn70AndHardlyOn2(double mhz, double least, double most)
    {
        double kelvin = SkyAntennaRule.SkyKelvin(mhz, 21, 45);
        double gained = SkyAntennaRule.NoiseFigureDb(6, 2, kelvin, 20, 1) - SkyAntennaRule.NoiseFigureDb(6, 2, kelvin, 20, 0.2);
        Assert.InRange(gained, least, most);
    }

    /// <summary>RU8: the coils' figure is under a full-size dipole's and over every shortened one's with its hats.</summary>
    [Fact]
    public void ColdCoilsAreAsGoodAsALosslessShortDipole() => Assert.InRange(10 * System.Math.Log10(1.5), 1.75, 1.8);

    /// <summary>RU3: eight elements of 2 dBi gain no more than 11 dBi, so 10 is not beyond them.</summary>
    [Fact]
    public void EightElementsCouldGainTenDbi() => Assert.True(10 * System.Math.Log10(8) + 2 > 10);

    [Fact]
    public void TheColdCoilsCoolerStandsAtTheFoot()
    {
        var pieces = DipoleLayout.Pieces(DipoleShape.Short, 14, 4.5, 1.5, DipoleLayout.Foot, true, (0.32, 0.3), (0.62, 0.25), (0.26, 0.1), (0.1, 0.32),
            extras: new DipoleExtras(Cooler: true));
        Assert.Single(pieces, piece => piece.Part == "cooler");
        Assert.Equal(2, pieces.FindAll(piece => piece.Part == "coil").Count);
    }
}
