using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>One budget for mail nobody asked for (Radio 0.582.0; docs/development/research-letters-and-payback.md, RW28).</summary>
public class MailBudgetRuleTests
{
    const long Day = 60000;

    static long Every(MailBusy busy) => (long)(MailBudgetRule.Days(busy) * Day);

    /// <summary>How many letters come in so many days when somebody would write every hour.</summary>
    static int Written(MailBusy busy, int days, MailTurn turn = MailTurn.Waits)
    {
        long emptyAt = 0;
        int written = 0;
        for (long now = 0; now < days * Day; now += Day / 24)
        {
            if (!MailBudgetRule.Room(now, emptyAt, Every(busy), turn)) continue;
            emptyAt = MailBudgetRule.After(now, emptyAt, Every(busy));
            written++;
        }
        return written;
    }

    [Theory]
    [InlineData(MailBusy.Quiet, 2.0)]
    [InlineData(MailBusy.Normal, 1.0)]
    [InlineData(MailBusy.Lively, 0.5)]
    public void TheSettingSaysHowManyDaysToALetter(MailBusy busy, double days) => Assert.Equal(days, MailBudgetRule.Days(busy), 6);

    [Theory]
    [InlineData(MailBusy.Quiet, 20)]
    [InlineData(MailBusy.Normal, 40)]
    [InlineData(MailBusy.Lively, 80)]
    public void HoweverManyWouldWriteOnlyTheShareComes(MailBusy busy, int inFortyDays) => Assert.InRange(Written(busy, 40), inFortyDays, inFortyDays + 1);

    [Fact]
    public void TwoComeTogetherAfterAQuietWhileAndTheThirdWaits()
    {
        long now = 10 * Day, empty = 0;
        for (int i = 0; i < MailBudgetRule.Together; i++)
        {
            Assert.True(MailBudgetRule.Room(now, empty, Day, MailTurn.Waits));
            empty = MailBudgetRule.After(now, empty, Day);
        }
        Assert.False(MailBudgetRule.Room(now, empty, Day, MailTurn.Waits));
        Assert.Equal(Day, MailBudgetRule.Wait(now, empty, Day));
        Assert.True(MailBudgetRule.Room(now + Day, empty, Day, MailTurn.Waits));
    }

    [Fact]
    public void NewsOnlyTakesRoomToSpare()
    {
        long now = 10 * Day, empty = MailBudgetRule.After(now, 0, Day);
        Assert.False(MailBudgetRule.Room(now, empty, Day, MailTurn.Spare));
        Assert.True(MailBudgetRule.Room(now, empty, Day, MailTurn.Waits));
        Assert.True(MailBudgetRule.Room(now + Day, empty, Day, MailTurn.Spare));
    }

    [Fact]
    public void WhatHasAClockGoesAndTheRestWaitButNeverLongerThanTheMost()
    {
        long now = 10 * Day, empty = 0;
        for (int i = 0; i < 20; i++)
        {
            Assert.True(MailBudgetRule.Room(now, empty, Day, MailTurn.Goes));
            empty = MailBudgetRule.After(now, empty, Day);
        }
        Assert.Equal(now + MailBudgetRule.MostOwed * Day, empty);
        Assert.Equal((MailBudgetRule.MostOwed - MailBudgetRule.Together + 1) * Day, MailBudgetRule.Wait(now, empty, Day));
    }

    [Fact]
    public void ALivelierSettingTellsAtOnce()
    {
        long now = 10 * Day, empty = now + MailBudgetRule.MostOwed * Every(MailBusy.Quiet);
        Assert.Equal(now + MailBudgetRule.MostOwed * Every(MailBusy.Lively), MailBudgetRule.Kept(now, empty, Every(MailBusy.Lively)));
    }
}
