using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Favours owed (Radio 0.159.0): what has no room under the goodwill limit is remembered, and what helping twice earns.</summary>
public class FavourRuleTests
{
    [Theory]
    [InlineData(100, 12, 12)]
    [InlineData(95, 12, 7)]
    [InlineData(88, 12, 0)]
    [InlineData(-20, 12, 0)]
    [InlineData(100, 0, 0)]
    [InlineData(100, -15, 0)]
    public void OnlyWhatHasNoRoomIsRemembered(int goodwill, int gain, int over) => Assert.Equal(over, FavourRule.Over(goodwill, gain));

    [Fact]
    public void AJourneyAtTheLimitEarnsAWholeFavour() =>
        Assert.Equal(1, FavourRule.Owed(FavourRule.Add(0, FavourRule.Over(FavourRule.MostGoodwill, WorldRule.RunnerGoodwill))));

    [Fact]
    public void HoursOnTheRadioAddUpToOne()
    {
        int held = FavourRule.Add(FavourRule.Add(0, 5), 5);
        Assert.Equal(0, FavourRule.Owed(held));
        held = FavourRule.Add(held, 5);
        Assert.Equal(1, FavourRule.Owed(held));
        Assert.Equal(3, FavourRule.Spend(held));
    }

    [Fact]
    public void NoMoreThanTheMostAreOwed() => Assert.Equal(FavourRule.MostOwed, FavourRule.Owed(FavourRule.Add(FavourRule.Add(0, 30), 30)));

    [Theory]
    [InlineData(5, 0)]
    [InlineData(12, 0)]
    [InlineData(40, 28)]
    public void AFavourPaysWhatItIsWorth(int price, int left) => Assert.Equal(left, FavourRule.LeftToPay(price));

    [Theory]
    [InlineData(0, 12)]
    [InlineData(5, 7)]
    [InlineData(20, 0)]
    public void RadioAndJourneyTogetherEarnWhatTheJourneyDoes(int paid, int left) => Assert.Equal(left, FavourRule.StillEarned(paid));
}
