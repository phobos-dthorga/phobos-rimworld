using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The power-net ledger's arithmetic (Framework 0.722.0, MS7).</summary>
public class PowerLedgerRuleTests
{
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
