using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class InterceptRuleTests
{
    const int Day = 60000;

    static InterceptLogSize Log(int lastHeard, int calls = 1, bool unread = false) => new(lastHeard, calls, unread);

    [Fact]
    public void ANetIsNamedAfterFiveCallsOrOneRead()
    {
        Assert.False(InterceptRule.Named(4, 0, 5));
        Assert.True(InterceptRule.Named(5, 0, 5));
        Assert.True(InterceptRule.Named(1, 1, 5));
    }

    [Theory]
    [InlineData(true, 0, true)]
    [InlineData(false, 0, false)]
    // Code words and up are heard and stay sealed, whoever listens.
    [InlineData(true, 1, false)]
    [InlineData(true, 4, false)]
    public void OnlyACallInClearIsUnderstoodAndOnlyBySomebody(bool listened, int protection, bool read) =>
        Assert.Equal(read, InterceptRule.ReadAtOnce(listened, protection));

    [Fact]
    public void AFullLogTakesAnHourAndAHalfToRead()
    {
        Assert.Equal(0.25, InterceptRule.ReadHours(0, 0.25, 2.0), 6);
        Assert.Equal(0.25 + 40 * 2.0 / 60.0, InterceptRule.ReadHours(40, 0.25, 2.0), 6);
    }

    [Fact]
    public void AMinuteOfSpeechTakesAboutAMegabit()
    {
        Assert.Equal(InterceptRule.NotesBits, InterceptRule.Bits(0.0));
        Assert.InRange(InterceptRule.Bits(60.0), 900_000, 1_100_000);
        Assert.Equal(InterceptRule.NotesBits, InterceptRule.Bits(-5.0));
    }

    [Fact]
    public void TheEarWithTheMostToSpareFilesIt()
    {
        Assert.Equal(-1, InterceptRule.Best(new List<double>()));
        Assert.Equal(-1, InterceptRule.Best(new[] { double.NegativeInfinity, double.NaN }));
        Assert.Equal(2, InterceptRule.Best(new[] { 3.0, double.NegativeInfinity, 9.0, 9.0 }));
    }

    [Fact]
    public void OldLogsGoAndTheRestStay()
    {
        int now = 100 * Day;
        Assert.Equal(new[] { 0 }, InterceptRule.Forgotten(new[] { Log(39 * Day), Log(41 * Day), Log(99 * Day) }, now, 60 * Day, 100, 1500));
    }

    [Fact]
    public void WithTooManyTheOldestReadOnesGoBeforeWhatStillWaits()
    {
        int now = 100 * Day;
        // The oldest still waits to be read, so the two oldest that are done with go.
        var logs = new[] { Log(90 * Day, unread: true), Log(91 * Day), Log(92 * Day), Log(93 * Day), Log(99 * Day) };
        Assert.Equal(new[] { 1, 2 }, InterceptRule.Forgotten(logs, now, 60 * Day, 3, 1500));
    }

    [Fact]
    public void TooManyCallsCountAsTooManyLogs()
    {
        int now = 100 * Day;
        var logs = new[] { Log(90 * Day, 40), Log(91 * Day, 40), Log(92 * Day, 40) };
        Assert.Equal(new[] { 0 }, InterceptRule.Forgotten(logs, now, 60 * Day, 100, 80));
    }

    [Fact]
    public void TheNewestIsNeverLetGo()
    {
        int now = 100 * Day;
        // Read at once, so it would be the first to go by its reading alone.
        var logs = new[] { Log(90 * Day, 40, true), Log(99 * Day, 40) };
        List<int> gone = InterceptRule.Forgotten(logs, now, 60 * Day, 1, 10);
        Assert.DoesNotContain(1, gone);
        Assert.Equal(new[] { 0 }, gone);
    }

    [Theory]
    [InlineData(12, 4, false)]
    [InlineData(12, 5, true)]
    [InlineData(6, 2, false)]
    [InlineData(6, 3, true)]
    // With nobody left there is nobody to call.
    [InlineData(6, 6, false)]
    [InlineData(0, 0, false)]
    public void ARaidGoesBadlyOnceMoreThanAThirdIsLost(int came, int lost, bool badly) => Assert.Equal(badly, InterceptRule.GoesBadly(came, lost, 0.34));
}
