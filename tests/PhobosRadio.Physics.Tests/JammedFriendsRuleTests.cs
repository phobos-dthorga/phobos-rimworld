using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>MA28 of radio-mail-answers.md: friends drowned out by our jamming.</summary>
public class JammedFriendsRuleTests
{
    [Fact]
    public void ABetterTalkerIsLikelierToBeHeard()
    {
        Assert.True(JammedFriendsRule.Chance(15, false) > JammedFriendsRule.Chance(5, false));
        Assert.True(JammedFriendsRule.Chance(5, true) > JammedFriendsRule.Chance(5, false));
    }

    [Fact]
    public void TheChanceStaysWithinItsBounds()
    {
        Assert.Equal(JammedFriendsRule.LeastChance, JammedFriendsRule.Chance(-3, false), 6);
        Assert.Equal(JammedFriendsRule.MostChance, JammedFriendsRule.Chance(20, true), 6);
    }

    [Fact]
    public void TheNearestClearPlaceIsOffered()
    {
        // Places 3 to 6 are under our slice; the town sits at 5.
        Assert.Equal(7, JammedFriendsRule.NearestClear(5, 10, static step => step < 3 || step > 6));
        Assert.Equal(2, JammedFriendsRule.NearestClear(4, 10, static step => step < 3 || step > 6));
    }

    [Fact]
    public void TheLowerIsTakenWhenTwoAreAsNear()
    {
        Assert.Equal(4, JammedFriendsRule.NearestClear(5, 10, static step => step != 5));
    }

    [Fact]
    public void NoneWhenEveryPlaceIsDrowned()
    {
        Assert.Equal(-1, JammedFriendsRule.NearestClear(5, 10, static _ => false));
        Assert.Equal(-1, JammedFriendsRule.NearestClear(0, 1, static _ => true));
    }
}
