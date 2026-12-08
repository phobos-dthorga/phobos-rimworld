using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class ChargeReserveRuleTests
{
    // A vehicle's starting power: the floor is the top of "barely enough to start", 0.2; the band above it is 0.3; ranks 1 to 9.
    const double Floor = 0.2;
    const int Ranks = 9;

    [Fact]
    public void NothingIsOutAboveTheBand()
    {
        Assert.Equal(0, ChargeReserveRule.DepthAt(0.5, Floor, Ranks));
        Assert.Equal(0, ChargeReserveRule.DepthAt(0.9, Floor, Ranks));
    }

    [Fact]
    public void TheFirstRankGoesJustBelowTheTopOfTheBand() =>
        Assert.Equal(1, ChargeReserveRule.DepthAt(0.499, Floor, Ranks));

    [Fact]
    public void EveryRankIsOutBeforeTheFloor()
    {
        Assert.Equal(Ranks, ChargeReserveRule.DepthAt(Floor + 0.001, Floor, Ranks));
        Assert.Equal(Ranks, ChargeReserveRule.DepthAt(0.1, Floor, Ranks));
    }

    [Fact]
    public void RanksGoOutInOrderAsTheReadingFalls()
    {
        int last = 0;
        for (double reading = 0.6; reading > 0; reading -= 0.01)
        {
            int depth = ChargeReserveRule.DepthAt(reading, Floor, Ranks);
            Assert.True(depth >= last);
            last = depth;
        }
        Assert.Equal(Ranks, last);
    }

    [Fact]
    public void NoFloorOrNoRanksPutsNothingOut()
    {
        Assert.Equal(0, ChargeReserveRule.DepthAt(0.0, double.NaN, Ranks));
        Assert.Equal(0, ChargeReserveRule.DepthAt(0.0, Floor, 0));
    }

    [Fact]
    public void WithoutChargingAnOutRankStaysOutWhenTheReadingDrifts() =>
        Assert.Equal(5, ChargeReserveRule.Depth(0.6, Floor, Ranks, previousDepth: 5, charging: false));

    [Fact]
    public void ChargingBringsRanksBackOnlyPastTheMargin()
    {
        // Rank 1 went out below 0.5: at 0.52 it is still out, past 0.55 it is back.
        Assert.Equal(1, ChargeReserveRule.Depth(0.52, Floor, Ranks, previousDepth: 1, charging: true));
        Assert.Equal(0, ChargeReserveRule.Depth(0.56, Floor, Ranks, previousDepth: 1, charging: true));
    }

    [Fact]
    public void ChargingNeverPutsMoreOutThanTheReadingCallsFor() =>
        Assert.Equal(ChargeReserveRule.DepthAt(0.3, Floor, Ranks), ChargeReserveRule.Depth(0.3, Floor, Ranks, previousDepth: 0, charging: true));

    [Fact]
    public void RankZeroIsNeverOut()
    {
        Assert.False(ChargeReserveRule.IsOut(0, Ranks));
        Assert.True(ChargeReserveRule.IsOut(3, 3));
        Assert.False(ChargeReserveRule.IsOut(4, 3));
    }
}
