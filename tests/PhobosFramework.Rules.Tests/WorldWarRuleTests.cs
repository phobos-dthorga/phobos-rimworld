using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class WorldWarRuleTests
{
    static readonly WorldWarFigures F = new();

    [Fact]
    public void MembersOfOneBlocAreSetFriendly()
    {
        Assert.Equal(F.withinGoodwill, WorldWarRule.Goal(1, 1, F));
        Assert.Equal(F.withinGoodwill, WorldWarRule.Goal(2, 2, F));
    }

    [Fact]
    public void MembersOfOpposingBlocsAreSetHostile()
    {
        Assert.Equal(F.acrossGoodwill, WorldWarRule.Goal(1, 2, F));
        Assert.Equal(F.acrossGoodwill, WorldWarRule.Goal(2, 1, F));
    }

    [Fact]
    public void AFactionInNeitherBlocKeepsItsRelations()
    {
        Assert.Null(WorldWarRule.Goal(0, 1, F));
        Assert.Null(WorldWarRule.Goal(2, 0, F));
        Assert.Null(WorldWarRule.Goal(0, 0, F));
    }

    [Fact]
    public void AGoalBeyondWhatTheGameHoldsIsClamped() =>
        Assert.Equal(WorldWarRule.GoodwillLeast, WorldWarRule.Goal(1, 2, new WorldWarFigures { acrossGoodwill = -250 }));

    [Fact]
    public void OnlyFactionsInBothBlocsAreOpposed()
    {
        Assert.True(WorldWarRule.Opposed(1, 2));
        Assert.False(WorldWarRule.Opposed(1, 1));
        Assert.False(WorldWarRule.Opposed(0, 2));
    }

    [Fact]
    public void APairHasOneKeyWhicheverComesFirst()
    {
        Assert.Equal(WorldWarRule.PairKey(46, 61), WorldWarRule.PairKey(61, 46));
        Assert.NotEqual(WorldWarRule.PairKey(46, 61), WorldWarRule.PairKey(46, 62));
    }

    [Fact]
    public void ATruceHoldsUntilItsEndAndOneNeverMadeDoesNot()
    {
        Assert.True(WorldWarRule.TruceHolds(100, 200));
        Assert.False(WorldWarRule.TruceHolds(200, 200));
        Assert.False(WorldWarRule.TruceHolds(100, -1));
    }
}
