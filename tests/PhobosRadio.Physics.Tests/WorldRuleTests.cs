using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Life on the air, slice 4 (Radio 0.80.0): broadcast hours and their lift, a friend's weekly turn, and news told once.</summary>
public class WorldRuleTests
{
    [Theory]
    [InlineData(16, false)]
    [InlineData(17, true)]
    [InlineData(21, true)]
    [InlineData(22, false)]
    public void BroadcastsAreAnEveningThing(int hour, bool on) => Assert.Equal(on, WorldRule.BroadcastHours(hour));

    [Theory]
    [InlineData(0, 0.6)]
    [InlineData(10, 1.2)]
    [InlineData(20, 1.8)]
    [InlineData(25, 1.8)]
    [InlineData(-3, 0.6)]
    public void ABetterVoiceLiftsListenersMore(int skill, double factor) => Assert.Equal(factor, WorldRule.ListenFactor(skill), 4);

    [Fact]
    public void EachFriendshipHasOneTurnAWeek()
    {
        int turns = 0;
        for (long hour = 1000; hour < 1000 + WorldRule.HoursPerWeek; hour++)
            if (WorldRule.WeeklyTurn(hour, 4242)) turns++;
        Assert.Equal(1, turns);
    }

    [Fact]
    public void AWeeklyTurnCopesWithANegativeNumber() => Assert.True(WorldRule.WeeklyTurn(5, -5));

    [Theory]
    [InlineData(-1, 0, true)]
    [InlineData(0, 119999, false)]
    [InlineData(0, 120000, true)]
    public void NewsIsToldOnceInTwoDays(int told, int now, bool may) => Assert.Equal(may, WorldRule.MayTell(told, now));

    // Word of mouth, the rest of group G (Radio 0.81.0).

    [Theory]
    [InlineData(3f, 3750)]
    [InlineData(1f, 2500)]
    [InlineData(0f, 2500)]
    public void WordOnFootHoldsARaidHalfAsLongAsTheRadioAtLeastAnHour(float radioHours, int ticks) =>
        Assert.Equal(ticks, WorldRule.WordOfMouthHoldTicks(radioHours, 2500));

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public void WordOfMouthStandsInOnlyWhereTheRadioCannot(bool keepsRadio, bool inReach, bool byWord) =>
        Assert.Equal(byWord, WorldRule.ByWordOfMouth(keepsRadio, inReach));

    [Theory]
    [InlineData(20, 20, true)]
    [InlineData(19, 40, false)]
    [InlineData(40, 19, false)]
    public void PenFriendsThinkWellOfEachOther(int colonist, int visitor, bool friends) => Assert.Equal(friends, WorldRule.PenFriends(colonist, visitor));

    [Theory]
    [InlineData(0, 599999, true)]
    [InlineData(0, 600000, false)]
    public void ARunnersRequestStandsTenDays(int accepted, int now, bool stands) => Assert.Equal(stands, WorldRule.RunnerStands(accepted, now));
}
