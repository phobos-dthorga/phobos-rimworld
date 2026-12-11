using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Boarding a coaster at sea from a window, living region LR44 (docs/development/living-region.md, section H).</summary>
public class BoardingRuleTests
{
    [Fact]
    public void FarOutnumberedSheGivesUp()
    {
        Assert.Equal(8, BoardingRule.Needed(4));
        Assert.True(BoardingRule.GivesUp(8, 4));
        Assert.False(BoardingRule.GivesUp(7, 4));
    }

    [Fact]
    public void AnEmptyOrTinyCrewStillNeedsSomebody()
    {
        Assert.Equal(2, BoardingRule.Needed(0));
        Assert.Equal(2, BoardingRule.Needed(1));
        Assert.False(BoardingRule.GivesUp(0, 0));
    }

    [Fact]
    public void TheSamePeopleAlwaysEndTheSameWay()
    {
        for (int i = 0; i < 5; i++) Assert.True(BoardingRule.GivesUp(6, 3));
    }
}
