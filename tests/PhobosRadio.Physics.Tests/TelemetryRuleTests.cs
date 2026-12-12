using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>A launch's telemetry (Radio 0.442.0): where the rocket is from its pad, and when it is first heard and lost.</summary>
public class TelemetryRuleTests
{
    [Fact]
    public void ItStartsAtThePadAndClimbs()
    {
        Assert.Equal(TelemetryRule.PadMetres, TelemetryRule.SlantMetres(0), 0);
        Assert.True(TelemetryRule.HeightMetres(120) > 90_000 && TelemetryRule.HeightMetres(120) < 110_000);
        Assert.True(TelemetryRule.SlantMetres(300) > TelemetryRule.SlantMetres(100));
    }

    [Fact]
    public void ItSinksBelowTheHorizonAfterAboutEightAndAHalfMinutes()
    {
        Assert.True(TelemetryRule.ElevationDegrees(60) > 20);
        Assert.True(TelemetryRule.ElevationDegrees(490) > 0);
        Assert.True(TelemetryRule.ElevationDegrees(530) < 0);
    }

    [Fact]
    public void ThatFlightTakesAboutTwoMinutesAtNormalSpeed()
    {
        int ticks = (int)(510 / TelemetryRule.FlightSecondsPerTick);
        Assert.InRange(ticks, 7000, TelemetryRule.MostTicks);
    }

    [Theory]
    [InlineData(false, true, false, TelemetryChange.Heard)]
    [InlineData(false, false, false, TelemetryChange.None)]
    [InlineData(false, true, true, TelemetryChange.None)]
    [InlineData(true, true, false, TelemetryChange.None)]
    [InlineData(true, false, false, TelemetryChange.Lost)]
    [InlineData(true, true, true, TelemetryChange.Lost)]
    public void ItIsHeardOnceAndLostOnce(bool before, bool now, bool over, TelemetryChange expected) =>
        Assert.Equal(expected, TelemetryRule.Step(before, now, over));
}
