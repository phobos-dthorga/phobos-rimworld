using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class DecayHeatRuleTests
{
    const double Year = 24.0 * 365.0;

    [Fact]
    public void AfterAYearAtPowerTheCoreStillMakesAboutOnePercentAnHourOn()
    {
        // Way–Wigner after a year's running: about 3.7 % at ten seconds, 1.0 % at an hour, 0.44 % at a day, 0.24 % at a week.
        Assert.InRange(DecayHeatRule.ShareAfterHours(0.0, Year), 0.036, 0.038);
        Assert.InRange(DecayHeatRule.ShareAfterHours(1.0, Year), 0.0098, 0.0104);
        Assert.InRange(DecayHeatRule.ShareAfterHours(24.0, Year), 0.0042, 0.0046);
        Assert.InRange(DecayHeatRule.ShareAfterHours(24.0 * 7, Year), 0.0022, 0.0025);
    }

    [Fact]
    public void ACoreThatRanBrieflyHasLessToGiveOff()
    {
        Assert.True(DecayHeatRule.ShareAfterHours(24.0, 2.0) < DecayHeatRule.ShareAfterHours(24.0, Year));
        Assert.Equal(0.0, DecayHeatRule.ShareAfterHours(24.0, 0.0));
    }

    [Fact]
    public void TheHeatOnlyFalls()
    {
        double before = double.MaxValue;
        foreach (double hours in new[] { 0.0, 0.1, 1, 6, 24, 240, 2400 })
        {
            double now = DecayHeatRule.ShareAfterHours(hours, Year);
            Assert.True(now < before);
            before = now;
        }
    }

    [Fact]
    public void WattsScaleWithThePowerItRanAt()
    {
        Assert.Equal(2 * DecayHeatRule.Watts(1000, 5, Year), DecayHeatRule.Watts(2000, 5, Year), 9);
        Assert.Equal(0.0, DecayHeatRule.Watts(-5, 5, Year));
    }

    [Fact]
    public void HowLongUntilTheHeatFallsBelowAShare()
    {
        double hours = DecayHeatRule.HoursUntilBelow(0.005, Year);
        Assert.InRange(hours, 12.0, 24.0);
        Assert.InRange(DecayHeatRule.ShareAfterHours(hours, Year), 0.0049, 0.0051);
        Assert.Equal(0.0, DecayHeatRule.HoursUntilBelow(0.5, Year));
        Assert.Equal(double.PositiveInfinity, DecayHeatRule.HoursUntilBelow(0.0, Year));
    }

    [Fact]
    public void NonsenseGivesNothing()
    {
        Assert.Equal(0.0, DecayHeatRule.Share(double.NaN, 1000));
        Assert.Equal(0.0, DecayHeatRule.Share(-1, 1000));
        Assert.Equal(0.0, DecayHeatRule.Share(100, double.PositiveInfinity));
    }
}
