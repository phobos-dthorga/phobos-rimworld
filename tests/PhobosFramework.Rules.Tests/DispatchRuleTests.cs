using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class DispatchRuleTests
{
    [Fact]
    public void AValueBuysTheNearestWholeNumber()
    {
        Assert.Equal(33, DispatchRule.CountFor(800, 24));
        Assert.Equal(44, DispatchRule.CountFor(800, 18));
    }

    [Fact]
    public void AThingDearerThanTheValueStillComesOnce() => Assert.Equal(1, DispatchRule.CountFor(100, 900));

    [Fact]
    public void AWorthlessThingDoesNotComeWithoutEnd() => Assert.Equal(8000, DispatchRule.CountFor(800, 0));

    [Theory]
    [InlineData(100, 5)] // under the least
    [InlineData(500, 10)]
    [InlineData(9000, 40)] // over the most
    public void ThePriceGoesByWhatItIsWorth(double silver, int goodwill) => Assert.Equal(goodwill, DispatchRule.Goodwill(silver, 50, 5, 40, 1));

    [Theory]
    [InlineData(10, 25, 0.4f)]
    [InlineData(10, 10, 1f)]
    [InlineData(10, 0, 0f)]
    public void AVisitorsPartOfThePriceIsAShareOfIt(int part, int whole, float share) => Assert.Equal(share, DispatchRule.Share(part, whole));

    [Fact]
    public void AnAllyAsksLess() => Assert.Equal(30, DispatchRule.Goodwill(9000, 50, 5, 40, 0.75));

    [Fact]
    public void HalfAPriceComesBackRoundedUp()
    {
        Assert.Equal(5, DispatchRule.Back(9, 0.5));
        Assert.Equal(9, DispatchRule.Back(9, 1));
        Assert.Equal(0, DispatchRule.Back(0, 0.5));
    }

    [Theory]
    [InlineData(0.0, 0.0, 10, 1, 4)] // half of the first
    [InlineData(0.0, 0.9, 0, 1, 4)] // the first not heard at all
    [InlineData(0.5, 0.0, 20, 0, 4)] // a single one cannot be halved
    [InlineData(1.0, 0.0, 20, 1, 2)] // the last, at the end of the roll
    public void OneThingOnAListIsMisheard(double which, double how, int first, int second, int third) =>
        Assert.Equal(new[] { first, second, third }, DispatchRule.Misheard(new[] { 20, 1, 4 }, which, how));

    [Fact]
    public void TheOnlyThingAskedForIsNeverLost()
    {
        Assert.Equal(new[] { 1 }, DispatchRule.Misheard(new[] { 1 }, 0.3, 0.9));
        Assert.Equal(new[] { 37 }, DispatchRule.Misheard(new[] { 75 }, 0.3, 0.9));
        Assert.Empty(DispatchRule.Misheard(new int[0], 0.3, 0.9));
    }

    [Fact]
    public void AskingNeverMakesAnEnemy()
    {
        Assert.True(DispatchRule.WouldMakeAnEnemy(-60, 15));
        Assert.False(DispatchRule.WouldMakeAnEnemy(-60, 14));
    }

    [Fact]
    public void TheJourneyGoesByTheDistanceWithinItsLimits()
    {
        Assert.Equal(5000, DispatchRule.JourneyTicks(3, 100, 5000, 30000));
        Assert.Equal(6500, DispatchRule.JourneyTicks(40, 100, 5000, 30000));
        Assert.Equal(30000, DispatchRule.JourneyTicks(400, 100, 5000, 30000));
        Assert.Equal(30000, DispatchRule.JourneyTicks(double.PositiveInfinity, 100, 5000, 30000));
    }

    [Fact]
    public void TheyWaitTwoDaysAndNoLonger()
    {
        Assert.False(DispatchRule.GivesUp(-1, 10_000_000));
        Assert.False(DispatchRule.GivesUp(1000, 1000 + DispatchRule.PatienceTicks - 1));
        Assert.True(DispatchRule.GivesUp(1000, 1000 + DispatchRule.PatienceTicks));
    }
}
