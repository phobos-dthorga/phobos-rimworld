using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class FrostCalendarRuleTests
{
    static readonly EconomyFigures F = new();
    const float Hard = -12f, Mild = 10f;

    /// <summary>A whole season-year of days from midwinter, frost on the days listed, from game day <paramref name="from"/>; midsummer on day 30 of the year.</summary>
    static long Year(FrostCalendar c, long from, params int[] frosts)
    {
        for (int at = 0; at < FrostCalendarRule.DaysAYear; at++)
            FrostCalendarRule.Day(c, from + at, FrostCalendarRule.DayOfYear(at, 30), 30, System.Array.IndexOf(frosts, at) >= 0 ? Hard : Mild, F);
        return from + FrostCalendarRule.DaysAYear;
    }

    [Fact]
    public void DaysCountFromThePlacesOwnMidwinter()
    {
        Assert.Equal(30, FrostCalendarRule.FromMidwinter(30, 30));
        Assert.Equal(0, FrostCalendarRule.FromMidwinter(0, 30));
        // A southern place, warmest in Decembary (day 52): its midwinter falls on day 22, in Jugust.
        Assert.Equal(0, FrostCalendarRule.FromMidwinter(22, 52));
        for (int day = 0; day < 60; day++) Assert.Equal(day, FrostCalendarRule.DayOfYear(FrostCalendarRule.FromMidwinter(day, 52), 52));
    }

    [Fact]
    public void AKillingFrostIsTheEconomysOwn()
    {
        var c = new FrostCalendar();
        // -3 C by day is a night of -10: the line where the ordinary crop begins to die, and no further.
        FrostCalendarRule.Day(c, 1, 0, 30, -3f, F);
        Assert.Equal(-1, c.spring);
        FrostCalendarRule.Day(c, 2, 1, 30, -3.5f, F);
        Assert.Equal(FrostCalendarRule.FromMidwinter(1, 30), c.spring);
    }

    [Fact]
    public void TheFirstWholeYearIsTakenAsUsualAndLaterOnesMoveItByTheLearningShare()
    {
        var c = new FrostCalendar();
        long day = Year(c, 0, 3, 10, 45, 50);
        FrostCalendarRule.Day(c, day, FrostCalendarRule.DayOfYear(0, 30), 30, Mild, F);
        Assert.Equal(1, c.years);
        Assert.Equal((10f, 45f), (c.usualSpring, c.usualAutumn));
        Assert.Equal((10, 45), (c.lastSpring, c.lastAutumn));
        Assert.Equal(FrostSeason.Seasons, FrostCalendarRule.Season(c));
        Assert.Equal(34, FrostCalendarRule.SeasonDays(c));
        // A later spring by 8 days moves the usual by a quarter of it.
        c = new FrostCalendar();
        day = Year(c, 0, 10, 45);
        day = Year(c, day, 18, 41);
        FrostCalendarRule.Day(c, day, FrostCalendarRule.DayOfYear(0, 30), 30, Mild, F);
        Assert.Equal(2, c.years);
        Assert.Equal(12f, c.usualSpring, 3);
        Assert.Equal(44f, c.usualAutumn, 3);
    }

    [Fact]
    public void AYearBegunLateIsNotLearned()
    {
        var c = new FrostCalendar();
        // The colony arrives in late spring: what it did not see of the spring is not taken for a frost-free one.
        for (int at = 20; at < 60; at++) FrostCalendarRule.Day(c, at, FrostCalendarRule.DayOfYear(at, 30), 30, at == 50 ? Hard : Mild, F);
        FrostCalendarRule.Day(c, 60, FrostCalendarRule.DayOfYear(0, 30), 30, Mild, F);
        Assert.Equal(0, c.years);
        Assert.Equal(FrostSeason.Unknown, FrostCalendarRule.Season(c));
    }

    [Fact]
    public void AYearMissedWholeIsNotLearned()
    {
        var c = new FrostCalendar();
        long day = Year(c, 0, 10, 45);
        // Away for a year and more: the next day measured closes the first year, then begins anew without learning a year it did not see.
        FrostCalendarRule.Day(c, day + 100, FrostCalendarRule.DayOfYear(40, 30), 30, Mild, F);
        Assert.Equal(0, c.years);
        Assert.Equal(40, c.startedAt);
    }

    [Fact]
    public void FrostFreeAndFrostAllYearAreToldApart()
    {
        var warm = new FrostCalendar();
        long day = Year(warm, 0);
        FrostCalendarRule.Day(warm, day, FrostCalendarRule.DayOfYear(0, 30), 30, Mild, F);
        Assert.Equal(FrostSeason.FrostFree, FrostCalendarRule.Season(warm));

        var cold = new FrostCalendar();
        int[] every = new int[60];
        for (int i = 0; i < 60; i++) every[i] = i;
        day = Year(cold, 0, every);
        FrostCalendarRule.Day(cold, day, FrostCalendarRule.DayOfYear(0, 30), 30, Hard, F);
        Assert.Equal(FrostSeason.AllYear, FrostCalendarRule.Season(cold));
    }

    [Fact]
    public void SafeToSowOnlyOnceTheUsualLastFrostHasPassedAndTonightIsClear()
    {
        var c = new FrostCalendar();
        long day = Year(c, 0, 10, 45);
        FrostCalendarRule.Day(c, day, FrostCalendarRule.DayOfYear(0, 30), 30, Mild, F);
        Assert.False(FrostCalendarRule.SafeToSow(c, 8, 5f, F));
        Assert.True(FrostCalendarRule.SafeToSow(c, 12, 5f, F));
        Assert.False(FrostCalendarRule.SafeToSow(c, 12, -11f, F));
        Assert.False(FrostCalendarRule.SafeToSow(c, 12, float.NaN, F));
        // A late frost this year holds it back until a day after it.
        c.spring = 14;
        Assert.False(FrostCalendarRule.SafeToSow(c, 13, 5f, F));
        Assert.True(FrostCalendarRule.SafeToSow(c, 15, 5f, F));
        Assert.False(FrostCalendarRule.SafeToSow(c, 35, 5f, F));
    }

    [Fact]
    public void TheAlmanacKeepsTheLastWholeYearAsGameDatesAndReadsItBack()
    {
        var c = new FrostCalendar();
        long day = Year(c, 0, 10, 45);
        FrostCalendarRule.Day(c, day, FrostCalendarRule.DayOfYear(0, 30), 30, Mild, F);
        AlmanacFrost kept = FrostCalendarRule.Kept("Amber Eyrie", c, 30);
        // Midsummer on day 30: midwinter on day 0, so the days from midwinter are the game's own.
        Assert.Equal(new AlmanacFrost("Amber Eyrie", FrostSeason.Seasons, 10, 45, 10, 45, 34, 1), kept);
        var y = new AlmanacYear { year = 5502 };
        y.frosts.Add(kept);
        AlmanacYear back = AlmanacYear.Parse(y.ToLine())!;
        Assert.Equal(kept, Assert.Single(back.frosts));
        // A year written before the calendar has none.
        Assert.Empty(AlmanacYear.Parse(y.ToLine().Substring(0, y.ToLine().LastIndexOf('|')))!.frosts);
    }

    [Fact]
    public void ACalendarReadsBackFromItsLine()
    {
        var c = new FrostCalendar { years = 3, usualSpring = 11.25f, usualAutumn = 44.5f, spring = 9, autumn = -1, lastSpring = 12, lastAutumn = 43, startedAt = 0, lastAt = 20, lastDay = 1234 };
        FrostCalendar back = FrostCalendar.Parse(c.ToLine());
        Assert.Equal(c.ToLine(), back.ToLine());
        Assert.Equal(0, FrostCalendar.Parse("garbage").years);
    }
}
