using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class NetReadingRuleTests
{
    static readonly TrafficNet Orders = new(3, 3, "Command"), Trade = new(3, 7, "Trade");
    const int Slot = NetReadingRule.SlotTicks;

    static NetReading What(int recent, int earlier, double recentHours, double earlierHours) => NetReadingRule.Read(new NetCounts(recent, earlier, recentHours, earlierHours)).What;

    [Fact]
    public void TheTailsAreTheBinomialOnes()
    {
        // Ten throws of a coin: 1, 10, 45 and 386 of 1024.
        Assert.Equal(1 / 1024.0, NetReadingRule.AtLeast(10, 10, 0.5), 9);
        Assert.Equal(56 / 1024.0, NetReadingRule.AtLeast(10, 8, 0.5), 9);
        Assert.Equal(11 / 1024.0, NetReadingRule.AtMost(10, 1, 0.5), 9);
        Assert.Equal(1.0, NetReadingRule.AtLeast(10, 0, 0.5));
        Assert.Equal(1.0, NetReadingRule.AtMost(10, 10, 0.5));
        Assert.Equal(0.0, NetReadingRule.AtLeast(10, 11, 0.5));
        // Hundreds of calls neither overflow nor vanish.
        Assert.InRange(NetReadingRule.AtLeast(2000, 1000, 0.5), 0.5, 0.52);
    }

    [Fact]
    public void WithTooFewHoursOrTooFewCallsNothingIsSaid()
    {
        Assert.Equal(NetReading.TooEarly, What(9, 0, 20, 6));
        Assert.Equal(NetReading.TooEarly, What(9, 9, 0, 200));
        // One call every two days: a day without says nothing.
        Assert.Equal(NetReading.TooEarly, What(0, 7, 24, 336));
    }

    [Fact]
    public void ANetIsReadAgainstItsOwnUsual()
    {
        Assert.Equal(NetReading.Usual, What(6, 84, 24, 336));
        Assert.Equal(NetReading.Busy, What(12, 84, 24, 336));
        Assert.Equal(NetReading.Quiet, What(3, 84, 24, 336));
        Assert.Equal(NetReading.Silent, What(0, 84, 24, 336));
        Assert.Equal(NetReading.New, What(3, 0, 24, 336));
        // Two calls of a net never heard are not a net yet.
        Assert.Equal(NetReading.TooEarly, What(2, 0, 24, 336));
    }

    [Fact]
    public void FewerHoursListenedMakeFewerCallsDue()
    {
        // Three calls in six hours, where a whole day usually has six: as busy as twice the usual.
        NetRead read = NetReadingRule.Read(new NetCounts(3, 84, 6, 336));
        Assert.Equal(1.5, read.Due, 6);
        Assert.Equal(NetReading.Busy, read.What);
        // And it is far from sure.
        Assert.True(read.Chance > 0.15);
    }

    [Fact]
    public void ALineNeedsMoreSuretyThanOrdersDo()
    {
        var read = new NetRead(NetReading.Busy, 0.1, 4);
        Assert.Equal(NetTelling.Nothing, NetReadingRule.Tell(read, NetReading.Usual, carriesOrders: false, 0.02, 0.15));
        Assert.Equal(NetTelling.AtOnce, NetReadingRule.Tell(read, NetReading.Usual, carriesOrders: true, 0.02, 0.15));
        Assert.Equal(NetTelling.Nothing, NetReadingRule.Tell(read with { Chance = 0.2 }, NetReading.Usual, carriesOrders: true, 0.02, 0.15));
        Assert.Equal(NetTelling.Line, NetReadingRule.Tell(read with { Chance = 0.01 }, NetReading.Usual, carriesOrders: false, 0.02, 0.15));
        // Orders gone only quieter are a line like any other.
        Assert.Equal(NetTelling.Line, NetReadingRule.Tell(new NetRead(NetReading.Quiet, 0.01, 9), NetReading.Usual, carriesOrders: true, 0.02, 0.15));
        Assert.Equal(NetTelling.Nothing, NetReadingRule.Tell(new NetRead(NetReading.Quiet, 0.1, 9), NetReading.Usual, carriesOrders: true, 0.02, 0.15));
    }

    [Fact]
    public void AChangeIsToldOnceUntilTheNetIsUsualAgain()
    {
        var busy = new NetRead(NetReading.Busy, 0.001, 4);
        Assert.Equal(NetTelling.Nothing, NetReadingRule.Tell(busy, NetReading.Busy, true, 0.02, 0.15));
        Assert.Equal(NetTelling.Nothing, NetReadingRule.Tell(busy, NetReading.New, true, 0.02, 0.15));
        Assert.Equal(NetTelling.Settled, NetReadingRule.Tell(new NetRead(NetReading.Usual, 1, 4), NetReading.Busy, true, 0.02, 0.15));
        Assert.Equal(NetTelling.Nothing, NetReadingRule.Tell(new NetRead(NetReading.Usual, 1, 4), NetReading.Usual, true, 0.02, 0.15));
        // Too little listened to say anything leaves what was told as it was.
        Assert.Equal(NetTelling.Nothing, NetReadingRule.Tell(new NetRead(NetReading.TooEarly, 1, 0), NetReading.Busy, true, 0.02, 0.15));
        // Once so little is due that nothing can be called usual, a side that was busy has settled; one that fell silent has not until it is heard.
        Assert.Equal(NetTelling.Settled, NetReadingRule.Tell(new NetRead(NetReading.TooEarly, 1, 1.2), NetReading.Busy, true, 0.02, 0.15));
        Assert.Equal(NetTelling.Nothing, NetReadingRule.Tell(new NetRead(NetReading.TooEarly, 1, 1.2), NetReading.Silent, true, 0.02, 0.15));
        Assert.Equal(NetTelling.AtOnce, NetReadingRule.Tell(new NetRead(NetReading.Silent, 0.001, 9), NetReading.Busy, true, 0.02, 0.15));
    }

    [Fact]
    public void AWatchCountsOnlyForWhatItCouldHear()
    {
        var on40 = new List<string> { "HF40" };
        Assert.True(NetReadingRule.Covers("HF40", on40, Orders));
        Assert.False(NetReadingRule.Covers("HF80", on40, Orders));
        Assert.False(NetReadingRule.Covers(NetReadingRule.Near, on40, Orders));
        Assert.True(NetReadingRule.Covers(NetReadingRule.BandAndWord("HF40", "Command"), on40, Orders));
        Assert.False(NetReadingRule.Covers(NetReadingRule.BandAndWord("HF40", "Command"), on40, Trade));
        Assert.True(NetReadingRule.Covers(NetReadingRule.OneNet(Trade), on40, Trade));
        Assert.False(NetReadingRule.Covers(NetReadingRule.OneNet(Trade), on40, Orders));
    }

    [Fact]
    public void HoursAreCountedOnceHoweverManyWaysSomebodyListened()
    {
        int now = 20 * Slot + 100;
        var listened = new List<(int, string, int)>
        {
            (20, "HF40", 100), (19, "HF40", Slot), (19, "HF80", Slot), (17, "HF40", 2500),
            // Before the last day, and one far too old to be kept.
            (16, "HF40", 5000), (10, "HF80", 2500), (-50, "HF40", Slot),
        };
        (double recent, double earlier) = NetReadingRule.Hours(listened, new[] { "HF40", "HF80" }, Orders, now);
        Assert.Equal((100 + Slot + 2500) / 2500.0, recent, 9);
        Assert.Equal(3.0, earlier, 9);
    }

    [Fact]
    public void ScanningGoesRoundEveryBandForAsLong()
    {
        int[] at = Enumerable.Range(0, 12).Select(i => NetReadingRule.ScanAt(53 + i * 250, 5, 250, 53)).ToArray();
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 0, 1, 2, 3, 4, 0, 1 }, at);
        Assert.Equal(4, NetReadingRule.ScanAt(52, 5, 250, 302));
        Assert.Equal(-1, NetReadingRule.ScanAt(1000, 0, 250, 53));
    }

    [Theory]
    [InlineData(3, 18, 6, true)]
    [InlineData(12, 18, 6, false)]
    [InlineData(6, 6, 18, true)]
    [InlineData(18, 6, 18, false)]
    [InlineData(5, 0, 0, true)]
    public void AWatchHasItsHours(double hour, int from, int to, bool within) => Assert.Equal(within, NetReadingRule.InHours(hour, from, to));

    [Fact]
    public void AQuietSideReadsOutFewNumbers()
    {
        Assert.Equal(4, NetReadingRule.NumberLists(0, 0, 4, 4, 8, 24));
        Assert.Equal(16, NetReadingRule.NumberLists(1, 1, 4, 4, 8, 24));
        Assert.Equal(24, NetReadingRule.NumberLists(3, 2, 4, 4, 8, 24));
    }

    [Theory]
    [InlineData(1000, 1000, true)]
    [InlineData(1000, 601000, true)]
    [InlineData(1000, 601001, false)]
    [InlineData(2000, 1000, false)]
    public void ANetIsNewForAWhileAfterItsFirstCall(int first, int now, bool isNew) => Assert.Equal(isNew, NetReadingRule.StillNew(first, now, 600000));

    [Fact]
    public void PartsOfADayRunOnThroughZero()
    {
        Assert.Equal(0, NetReadingRule.SlotOf(0));
        Assert.Equal(0, NetReadingRule.SlotOf(Slot - 1));
        Assert.Equal(-1, NetReadingRule.SlotOf(-1));
        Assert.Equal(4, NetReadingRule.SlotOf(4 * Slot));
        Assert.Equal(1, NetReadingRule.RecentFrom(4 * Slot));
    }
}
