using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class LoanRuleTests
{
    [Theory]
    [InlineData(1000, 0.25f, 1f, 250)]
    [InlineData(1000, 0.5f, 1f, 500)]
    [InlineData(1000, 0.5f, 2f, 250)]
    [InlineData(0, 0.5f, 1f, 0)]
    [InlineData(1000, 0f, 1f, 0)]
    public void ATownLendsItsTrustShareOfItsOwnSilver(int vault, float share, float mood, int expected) =>
        Assert.Equal(expected, LoanRule.Limit(vault, share, mood));

    [Fact]
    public void ALimitIsNeverMoreThanTheTownHolds() => Assert.Equal(1000, LoanRule.Limit(1000, 1f, 0.25f));

    [Fact]
    public void InterestIsSimpleAndCarriedInFractions()
    {
        float carry = 0f;
        int total = 0;
        // 600 owed at 12% a year: 1.2 silver a day, so 12 over ten days.
        for (int day = 0; day < 10; day++) total += LoanRule.Accrue(600, 0.12f, 1f, ref carry);
        Assert.Equal(12, total);
        Assert.InRange(carry, -0.001f, 0.001f);
    }

    [Fact]
    public void NothingOwedEarnsNothing() => Assert.Equal(0f, LoanRule.DailyInterest(0, 0.12f, 1f));

    [Theory]
    [InlineData(600, 0.12f, 1f, 30, 636)]
    [InlineData(600, 0.12f, 2f, 30, 672)]
    [InlineData(0, 0.12f, 1f, 30, 0)]
    public void TheDueDayTotalIsShownBeforeTaking(int principal, float rate, float mood, int days, int expected) =>
        Assert.Equal(expected, LoanRule.OwedOnDueDay(principal, rate, mood, days));

    [Theory]
    [InlineData(10, -1, 0, true)]
    [InlineData(40, 10, 30, true)]
    [InlineData(39, 10, 30, false)]
    public void TheNextLoanWaitsForTheLastOnesWholeTerm(int now, int last, int term, bool expected) =>
        Assert.Equal(expected, LoanRule.MayBorrowAgain(now, last, term));

    [Theory]
    [InlineData(7, 1f, 1f, 4)]
    [InlineData(7, 0f, 1f, 10)]
    [InlineData(7, 1f, 2f, 2)]
    [InlineData(1, 1f, 4f, 1)]
    public void AHeavyDebtInHardTimesIsAnsweredSooner(int plain, float weight, float mood, int expected) =>
        Assert.Equal(expected, LoanRule.StepAfter(plain, weight, mood));

    [Theory]
    [InlineData(0f, 1f, 5, 15, 5)]
    [InlineData(1f, 1f, 5, 15, 15)]
    [InlineData(0.5f, 1f, 5, 15, 10)]
    [InlineData(0.5f, 4f, 5, 15, 15)]
    public void GoodwillLostGrowsWithTheDebtsWeight(float weight, float mood, int least, int most, int expected) =>
        Assert.Equal(expected, LoanRule.GoodwillLoss(weight, mood, least, most));

    [Theory]
    [InlineData(500, 1000, 0.5f)]
    [InlineData(2000, 1000, 1f)]
    [InlineData(0, 1000, 0f)]
    public void ADebtsWeightIsWhatIsOwedAgainstTheTownsSilver(int owed, int vault, float expected) =>
        Assert.Equal(expected, LoanRule.Weight(owed, vault), 3);
}
