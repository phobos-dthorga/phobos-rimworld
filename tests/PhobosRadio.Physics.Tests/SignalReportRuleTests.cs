using System.Collections.Generic;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>MA34 of radio-mail-answers.md: a signal report read from a day of link figures.</summary>
public class SignalReportRuleTests
{
    static SignalLook Look(int hour, LinkOutcome outcome, double mhz, double margin, bool theyWorse = true, bool noise = false) =>
        new(hour, outcome, mhz, mhz + " MHz", margin, theyWorse, noise);

    static readonly List<SignalLook> Day = new()
    {
        Look(0, LinkOutcome.Workable, 7, 8), Look(3, LinkOutcome.Marginal, 7, 2), Look(6, LinkOutcome.NoContact, 14, -4), Look(9, LinkOutcome.Workable, 14, 9),
        Look(12, LinkOutcome.Clean, 14, 18), Look(15, LinkOutcome.Workable, 14, 10), Look(18, LinkOutcome.NoContact, 14, -2), Look(21, LinkOutcome.Workable, 7, 7),
    };

    [Fact]
    public void TheBestHourAndWhenItGoes()
    {
        SignalReport report = SignalReportRule.Read(Day, tallestMetres: 20, watts: 1000)!;
        Assert.Equal(12, report.Best.Hour);
        Assert.Equal(18, report.GoneBy);
    }

    [Fact]
    public void ALowerBandAfterDarkWhereTheNightCarriesLower()
    {
        SignalReport report = SignalReportRule.Read(Day, 20, 1000)!;
        Assert.Contains(SignalAdvice.LowerBandAfterDark, report.Advice);
        Assert.Equal("7 MHz", report.NightBand);
    }

    [Fact]
    public void ShortOfPathALowMastFirstThenPower()
    {
        Assert.Contains(SignalAdvice.TallerMast, SignalReportRule.Read(Day, tallestMetres: 6, watts: 100)!.Advice);
        Assert.Contains(SignalAdvice.MorePower, SignalReportRule.Read(Day, tallestMetres: 20, watts: 100)!.Advice);
        Assert.DoesNotContain(SignalAdvice.MorePower, SignalReportRule.Read(Day, tallestMetres: 20, watts: 1000)!.Advice);
    }

    [Fact]
    public void NoiseAtOurEndBeforeMastOrPower_AndNothingWhereItNeverFails()
    {
        var noisy = new List<SignalLook> { Look(12, LinkOutcome.Clean, 14, 18), Look(0, LinkOutcome.Marginal, 14, 1, theyWorse: false, noise: true) };
        Assert.Equal(new[] { SignalAdvice.QuieterHere }, SignalReportRule.Read(noisy, 6, 100)!.Advice);
        var clean = new List<SignalLook> { Look(12, LinkOutcome.Clean, 14, 18), Look(0, LinkOutcome.Clean, 14, 16) };
        Assert.Equal(new[] { SignalAdvice.NothingNeeded }, SignalReportRule.Read(clean, 6, 100)!.Advice);
        Assert.Null(SignalReportRule.Read(new List<SignalLook>(), 6, 100));
    }
}
