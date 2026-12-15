using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The power-net ledger's arithmetic (Framework 0.722.0, MS7).</summary>
public class PowerLedgerRuleTests
{
    [Fact]
    public void ASourceIsAskedForWhatTheOthersLeave()
    {
        // 2,000 W drawn; this set gives 1,200 of the net's 1,700, so the other source gives 500 and this one is asked for 1,500.
        Assert.Equal(1500, PowerLedgerRule.NeedFromOthers(new PowerNetSums(1700, 2000, 0, 0, 0), 1200), 6);
        // The others give more than is drawn: nothing is asked of it.
        Assert.Equal(0, PowerLedgerRule.NeedFromOthers(new PowerNetSums(3000, 2000, 0, 0, 0), 500));
        // Alone on the net and switched off: all of the draw.
        Assert.Equal(800, PowerLedgerRule.NeedFromOthers(new PowerNetSums(0, 800, 0, 0, 0), 0), 6);
    }

    [Fact]
    public void ANetWithoutBatteriesUsesWhatItDraws() =>
        Assert.Equal(0.4, PowerLedgerRule.LoadShare(new PowerNetSums(5000, 2000, 0, 0, 0)), 6);

    [Fact]
    public void BatteriesTakingChargeUseEverything() =>
        Assert.Equal(1, PowerLedgerRule.LoadShare(new PowerNetSums(5000, 2000, 300, 600, 1)));

    [Fact]
    public void FullBatteriesTakeNothing() =>
        Assert.Equal(0.4, PowerLedgerRule.LoadShare(new PowerNetSums(5000, 2000, 600, 600, 1)), 6);

    [Fact]
    public void ANetDrawingMoreThanItIsGivenIsFullyLoaded() =>
        Assert.Equal(1, PowerLedgerRule.LoadShare(new PowerNetSums(5000, 7000, 300, 600, 1)));

    [Fact]
    public void ANetWithNoSourceHasNoLoad() => Assert.Equal(0, PowerLedgerRule.LoadShare(new PowerNetSums(0, 2000, 0, 0, 0)));

    [Fact]
    public void TheBatteriesShareIsTheirChargeOverWhatTheyHold()
    {
        Assert.Equal(0.25, new PowerNetSums(0, 0, 150, 600, 2).BatteryShare);
        Assert.Null(new PowerNetSums(1000, 0, 0, 0, 0).BatteryShare);
    }
}
