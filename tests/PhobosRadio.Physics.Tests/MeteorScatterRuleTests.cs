using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Meteor scatter (Radio 0.455.0, MS1): its reach, its hours and showers, and how long a contact takes.</summary>
public class MeteorScatterRuleTests
{
    const double Planet = 6_371_000.0;

    [Fact]
    public void ItReachesFromFourHundredToAboutTwoThousandTwoHundredKilometres()
    {
        Assert.InRange(MeteorScatterRule.FarthestMetres(Planet), 2_200_000, 2_300_000);
        Assert.Null(MeteorScatterRule.Path(300_000, Planet));
        Assert.Null(MeteorScatterRule.Path(2_400_000, Planet));
        Assert.NotNull(MeteorScatterRule.Path(1_500_000, Planet));
    }

    [Fact]
    public void TheTrailIsLowOnTheHorizonFarOutAndHigherNearer()
    {
        MeteorPath far = MeteorScatterRule.Path(2_000_000, Planet)!.Value, near = MeteorScatterRule.Path(600_000, Planet)!.Value;
        Assert.True(far.ElevationRadians >= 0 && far.ElevationRadians < near.ElevationRadians);
        Assert.True(far.SlantMetres > near.SlantMetres);
        Assert.InRange(near.SlantMetres, 300_000, 320_000);
    }

    [Fact]
    public void DawnHasFourTimesTheMeteorsOfDusk()
    {
        Assert.Equal(10.0, MeteorScatterRule.HourRate(6), 6);
        Assert.Equal(2.5, MeteorScatterRule.HourRate(18), 6);
        Assert.Equal(6.25, MeteorScatterRule.HourRate(0), 6);
    }

    [Fact]
    public void AShowerPeaksTenfoldAndHalvesADayOff()
    {
        Assert.Equal(10.0, MeteorScatterRule.ShowerFactor(20, 20, 60), 6);
        Assert.Equal(5.5, MeteorScatterRule.ShowerFactor(21, 20, 60), 6);
        Assert.Equal(5.5, MeteorScatterRule.ShowerFactor(59, 0, 60), 6);
        Assert.True(MeteorScatterRule.ShowerFactor(30, 20, 60) < 1.001);
    }

    [Fact]
    public void AWorldsShowersFallOneInEachThirdOfTheYearTheSameEachTime()
    {
        int[] days = MeteorScatterRule.ShowerDays(12345, 60);
        Assert.Equal(3, days.Length);
        Assert.InRange(days[0], 0, 19);
        Assert.InRange(days[1], 20, 39);
        Assert.InRange(days[2], 40, 59);
        Assert.Equal(days, MeteorScatterRule.ShowerDays(12345, 60));
    }

    [Fact]
    public void PowerToSpareRaisesTheRateAsItsSquareRoot()
    {
        Assert.Equal(10.0, MeteorScatterRule.PingsPerHour(10, 0), 6);
        Assert.Equal(100.0, MeteorScatterRule.PingsPerHour(10, 20), 6);
        Assert.Equal(1.0, MeteorScatterRule.PingsPerHour(10, -20), 6);
    }

    [Fact]
    public void AContactTakesItsPingsAtTheRate()
    {
        Assert.Equal(24.0, MeteorScatterRule.MinutesForContact(10), 6);
        Assert.True(MeteorScatterRule.Open(24));
        Assert.False(MeteorScatterRule.Open(MeteorScatterRule.MinutesForContact(2)));
        Assert.Equal(15.0, MeteorScatterRule.WorkMinutes(3));
        Assert.Equal(60.0, MeteorScatterRule.WorkMinutes(200));
    }

    [Fact]
    public void AHigherBandSeesASmallerTrail()
    {
        Assert.Equal(10_000.0, MeteorScatterRule.TrailSquareMetresAt(144), 6);
        Assert.True(MeteorScatterRule.TrailSquareMetresAt(432) < 3_500);
    }
}
