using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>MA45 of radio-mail-answers.md: a board game by letter.</summary>
public class GameByMailRuleTests
{
    [Fact]
    public void EqualsAreEvenAndSkillHelpsWithinBounds()
    {
        Assert.Equal(0.5, GameByMailRule.Odds(8, 8), 9);
        Assert.Equal(0.65, GameByMailRule.Odds(10, 5), 9);
        Assert.Equal(GameByMailRule.Most, GameByMailRule.Odds(20, 0), 9);
        Assert.Equal(GameByMailRule.Least, GameByMailRule.Odds(0, 20), 9);
    }

    [Fact]
    public void AGoodMoveGoesTheMoversWay_AndTheStandingIsBounded()
    {
        Assert.Equal(1, GameByMailRule.Step(0, byFirst: true, 8, 8, roll: 0.1));
        Assert.Equal(-1, GameByMailRule.Step(0, byFirst: false, 8, 8, roll: 0.1));
        Assert.Equal(-1, GameByMailRule.Step(0, byFirst: true, 8, 8, roll: 0.9));
        Assert.Equal(GameByMailRule.Widest, GameByMailRule.Step(GameByMailRule.Widest, byFirst: true, 8, 8, roll: 0.1));
    }

    [Fact]
    public void TheGameEndsAfterItsMovesAndWhoeverIsAheadWins()
    {
        Assert.False(GameByMailRule.Over(GameByMailRule.Moves - 1));
        Assert.True(GameByMailRule.Over(GameByMailRule.Moves));
        Assert.Equal(1, GameByMailRule.Outcome(2));
        Assert.Equal(-1, GameByMailRule.Outcome(-3));
        Assert.Equal(0, GameByMailRule.Outcome(0));
    }
}
