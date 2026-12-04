using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class MailReportRuleTests
{
    [Fact]
    public void TroubleGoesAtOnceHoweverSeldomAPlaceWrites()
    {
        foreach (MailOften often in System.Enum.GetValues<MailOften>())
            Assert.True(MailReportRule.Due(often, 1, 1, trouble: true, fresh: true));
    }

    [Fact]
    public void TheSameTroubleIsSaidAgainOnlyAfterDays()
    {
        Assert.False(MailReportRule.Due(MailOften.OnlyTrouble, 1, 1, trouble: true, fresh: false));
        Assert.False(MailReportRule.Due(MailOften.OnlyTrouble, MailReportRule.SayAgainDays - 1, MailReportRule.SayAgainDays - 1, trouble: true, fresh: false));
        Assert.True(MailReportRule.Due(MailOften.OnlyTrouble, MailReportRule.SayAgainDays, MailReportRule.SayAgainDays, trouble: true, fresh: false));
    }

    [Fact]
    public void WithNothingWrongItGoesAsOftenAsChosen()
    {
        Assert.False(MailReportRule.Due(MailOften.OnlyTrouble, null, null, false, false));
        Assert.True(MailReportRule.Due(MailOften.Daily, 1, null, false, false));
        Assert.False(MailReportRule.Due(MailOften.Weekly, 6, null, false, false));
        Assert.True(MailReportRule.Due(MailOften.Weekly, 7, null, false, false));
        // The first of all goes at once.
        Assert.True(MailReportRule.Due(MailOften.Weekly, null, null, false, false));
    }

    [Fact]
    public void NeverTwiceInOneDay()
    {
        foreach (MailOften often in System.Enum.GetValues<MailOften>())
            Assert.False(MailReportRule.Due(often, 0, null, trouble: true, fresh: true));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(0, 59000, 1)]
    [InlineData(0, 30000, 0)]
    [InlineData(0, 61000, 1)]
    [InlineData(60000, 0, 0)]
    public void DaysAreCountedByTheClock(long from, long to, int days) => Assert.Equal(days, MailReportRule.DaysBetween(from, to, 60000));
}
