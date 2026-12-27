using System;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>A thunderstorm's static (docs/development/radio-machine-noise.md, "Thunderstorms on HF").</summary>
public class StormStaticRuleTests
{
    const double Voice = NoiseFloor.ReferenceBandwidthHz;

    [Fact]
    public void TheLowBandsAreFarWorseThanTheHigh()
    {
        Assert.Equal(-65.7, StormStaticRule.Dbm(10, 50, Voice), 6);
        // Overhead, the owner's card of 27 Dec 2026: 160 m, 80 m, 20 m and 10 m.
        Assert.Equal(new[] { -25.0, -35.0, -57.0, -69.0 }, Array.ConvertAll(new[] { 1.84, 3.6, 14.2, 28.5 }, mhz => Math.Round(StormStaticRule.Dbm(mhz, 0, Voice))));
    }

    [Fact]
    public void ItFadesWithDistanceIntoTheUsualSkyAtTheHorizon()
    {
        double before = double.PositiveInfinity;
        for (double km = 10; km < StormStaticRule.HorizonKm; km += 10)
        {
            double now = StormStaticRule.Dbm(3.6, km, Voice);
            Assert.True(now < before);
            before = now;
        }
        // The median sky of the shipped VOACAP table on 80 m is about -87 dBm: the storm goes under it without a step.
        Assert.InRange(before, -96, -87);
        Assert.True(double.IsNegativeInfinity(StormStaticRule.Dbm(3.6, StormStaticRule.HorizonKm, Voice)));
        Assert.True(double.IsNegativeInfinity(StormStaticRule.Dbm(3.6, StormStaticRule.DistanceKm(0, double.PositiveInfinity), Voice)));
    }

    [Fact]
    public void AStormMovesOffInAboutSevenHoursAndANarrowerReceiverHearsLess()
    {
        Assert.Equal(StormStaticRule.OverheadKm, StormStaticRule.DistanceKm(0, 0));
        Assert.Equal(200.0, StormStaticRule.DistanceKm(0, 5), 6);
        Assert.Equal(50.0, StormStaticRule.DistanceKm(30, 1), 6);
        Assert.InRange(StormStaticRule.HorizonKm / StormStaticRule.KmPerHour, 7, 7.5);
        Assert.Equal(-10.0, StormStaticRule.Dbm(7, 40, Voice / 10) - StormStaticRule.Dbm(7, 40, Voice), 6);
    }

    [Fact]
    public void TheLiftIsAPowerSum()
    {
        Assert.Equal(10 * Math.Log10(2), StormStaticRule.LiftDb(-90, -90), 6);
        Assert.Equal(0.0, StormStaticRule.LiftDb(-90, double.NegativeInfinity), 6);
        Assert.Equal(40.0, StormStaticRule.LiftDb(-90, -50), 2);
    }
}
