using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class LedgerRuleTests
{
    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(2, 1, true)]
    [InlineData(1, 2, false)]
    [InlineData(0, 0, false)]
    public void OnlyACloseEnoughTieMayJoin(int stage, int least, bool expected) =>
        Assert.Equal(expected, LedgerRule.CloseEnough(stage, least));

    [Theory]
    [InlineData(1000, 0.02f, 5)]
    [InlineData(199, 0.02f, 0)]
    [InlineData(0, 0.02f, 0)]
    [InlineData(1000, 0f, 0)]
    public void TheDividendIsAQuarterOfTheYearlyRateRoundedDown(int balance, float rate, int expected) =>
        Assert.Equal(expected, LedgerRule.Dividend(balance, rate));

    [Theory]
    [InlineData(100, 30, 0.5f, 5, 15)]
    [InlineData(100, 3, 0.5f, 5, 5)]
    [InlineData(0, 30, 0.5f, 5, 0)]
    public void TheFeeGoesByDistanceWithALeast(int amount, int tiles, float perTile, int least, int expected) =>
        Assert.Equal(expected, LedgerRule.Fee(amount, tiles, perTile, least));

    [Theory]
    [InlineData(200, 50, 140, 10, true)]
    [InlineData(200, 50, 141, 10, false)]
    [InlineData(200, 50, 0, 10, false)]
    public void APaymentLeavesTheShare(int balance, int share, int amount, int fee, bool expected) =>
        Assert.Equal(expected, LedgerRule.CanPay(balance, share, amount, fee));

    [Theory]
    [InlineData(200, 50, 150)]
    [InlineData(30, 50, 0)]
    public void OnlyWhatIsAboveTheShareIsFree(int balance, int share, int expected) =>
        Assert.Equal(expected, LedgerRule.Free(balance, share));

    [Theory]
    [InlineData(1001, false, 0.5f, 0.75f, 500)]
    [InlineData(1001, true, 0.5f, 0.75f, 750)]
    [InlineData(0, true, 0.5f, 0.75f, 0)]
    [InlineData(100, false, 2f, 0.75f, 100)]
    public void AFallenTownsAccountIsHonouredInPart(int balance, bool trusted, float share, float trustedShare, int expected) =>
        Assert.Equal(expected, LedgerRule.Honoured(balance, trusted, share, trustedShare));

    [Theory]
    [InlineData(500, 400, true)]
    [InlineData(400, 400, false)]
    [InlineData(300, 400, false)]
    public void ABalanceIsBehindWhenItChangedAfterTheStatement(int change, int statement, bool expected) =>
        Assert.Equal(expected, LedgerRule.Behind(change, statement));

    [Theory]
    [InlineData(30, 0, 2)]
    [InlineData(14, 0, 0)]
    [InlineData(0, 30, 0)]
    public void QuartersDueAreWholeAndNeverNegative(int now, int last, int expected) =>
        Assert.Equal(expected, LedgerRule.QuartersDue(now, last));
}
