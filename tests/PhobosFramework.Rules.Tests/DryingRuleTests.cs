using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class DryingRuleTests
{
    [Fact]
    public void AMildRoomIsTheReferencePace() => Assert.Equal(1.0, DryingRule.Pace(20, wetted: false), 6);

    // The water vapour air holds at 0, 10, 20 and 30 °C is about 0.61, 1.23, 2.34 and 4.24 kPa (textbook tables).
    [Theory]
    [InlineData(0, 0.611)]
    [InlineData(10, 1.228)]
    [InlineData(20, 2.338)]
    [InlineData(30, 4.243)]
    public void TheVapourPressureMatchesTheTables(double celsius, double kPa) => Assert.Equal(kPa, DryingRule.VapourPressure(celsius), 2);

    [Fact]
    public void WarmAirDriesFasterAndColdSlower()
    {
        Assert.InRange(DryingRule.Pace(30, false), 1.7, 1.9);
        Assert.InRange(DryingRule.Pace(10, false), 0.5, 0.55);
        Assert.InRange(DryingRule.Pace(-10, false), 0.08, 0.13);
    }

    [Fact]
    public void AVeryHotRoomIsHeldUnderTheMostPace() => Assert.Equal(DryingRule.MostPace, DryingRule.Pace(80, false));

    [Fact]
    public void RainDriesNothing() => Assert.Equal(0.0, DryingRule.Pace(30, wetted: true));

    [Fact]
    public void ADayInAMildRoomDriesSheetsGivenADay()
    {
        float done = 0f;
        for (int look = 0; look < 240; look++) done = DryingRule.Advance(done, 0.1, 24, 1.0);
        Assert.Equal(1f, done, 3);
    }

    [Fact]
    public void DryingNeverGoesPastDryOrBack()
    {
        Assert.Equal(1f, DryingRule.Advance(0.9f, 100, 24, 2));
        Assert.Equal(0.5f, DryingRule.Advance(0.5f, 1, 24, 0));
    }

    [Fact]
    public void WetSheetsJoiningHalfDryOnesAreWeighedByCount() => Assert.Equal(0.25f, DryingRule.Mix(0.5f, 10, 0f, 10), 4);

    [Fact]
    public void NothingDriesWhereThePaceIsNothing() => Assert.True(double.IsPositiveInfinity(DryingRule.HoursLeft(0.2f, 24, 0)));

    [Fact]
    public void HoursLeftFollowThePace() => Assert.Equal(6.0, DryingRule.HoursLeft(0.5f, 24, 2), 6);
}
