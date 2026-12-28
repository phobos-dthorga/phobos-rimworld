using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class MissileWarningRuleTests
{
    const double Small = 0.1;

    static int Ballistic(double km, double radarTiles, double squareMetres = Small) =>
        MissileWarningRule.Ticks(km, BallisticRule.FlightTicks(km), share => BallisticRule.HeightKm(km, share), radarTiles, squareMetres);

    static int Cruise(double km, double radarTiles) =>
        MissileWarningRule.Ticks(km, MissileCruiseRule.FlightTicks(km, 880), static _ => 0.05, radarTiles, Small);

    [Fact]
    public void NoRadarGivesNoWarning() => Assert.Equal(0, Ballistic(1000, 0));

    [Fact]
    public void AWarningIsTheEndOfTheFlight()
    {
        // Eight tiles for 10 square metres is 2.53 tiles, 75.9 km, for 0.1: the last 7.6% of a 1,000 km flight of 388 ticks.
        Assert.InRange(Ballistic(1000, 8), 28, 30);
    }

    [Fact]
    public void AFurtherRadarWarnsSooner() => Assert.True(Ballistic(2000, 40) > Ballistic(2000, 8));

    [Fact]
    public void SomethingLargerIsSeenSooner() => Assert.True(Ballistic(2000, 8, 10) > Ballistic(2000, 8));

    [Fact]
    public void ACruiseMissileIsSeenOnlyOverTheHorizon()
    {
        // 50 m up, against an antenna 12 m up: 43 km, however strong the radar. At 880 km an hour, about 124 ticks.
        Assert.InRange(Cruise(1000, 500), 115, 125);
        Assert.Equal(Cruise(1000, 500), Cruise(1000, 5000));
    }

    [Fact]
    public void FiredFromInsideTheRadarsReachItIsSeenAsItClimbs()
    {
        // From 100 km it must climb over the horizon first, which takes a small part of its flight.
        int flight = BallisticRule.FlightTicks(100);
        Assert.InRange(Ballistic(100, 500, 10), flight * 9 / 10, flight);
    }

    [Fact]
    public void NothingFlownGivesNothing()
    {
        Assert.Equal(0, MissileWarningRule.Ticks(0, 100, static _ => 1, 8, Small));
        Assert.Equal(0, MissileWarningRule.Ticks(100, 0, static _ => 1, 8, Small));
    }
}
