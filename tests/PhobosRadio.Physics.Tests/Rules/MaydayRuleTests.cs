using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Radio.Physics.Tests.Rules;

/// <summary>Who answers a Mayday, and for how long it matters (AM3 and AM4 in docs/development/airmanship.md).</summary>
public class MaydayRuleTests
{
    [Fact]
    public void NobodyAnswersWhereNobodyHeard() => Assert.Equal(-1, MaydayRule.Answers(new List<MaydayFriend>()));

    [Fact]
    public void TheNearestToThePlaceAnswers() =>
        Assert.Equal(1, MaydayRule.Answers(new List<MaydayFriend> { new(9, true), new(4, true), new(6, true) }));

    [Fact]
    public void OneWithSomebodyToSendComesBeforeANearerOneWithout() =>
        Assert.Equal(2, MaydayRule.Answers(new List<MaydayFriend> { new(1, false), new(2, false), new(12, true) }));

    [Fact]
    public void WithNobodyToSendTheNearestStillAnswers() =>
        Assert.Equal(1, MaydayRule.Answers(new List<MaydayFriend> { new(8, false), new(3, false) }));

    [Fact]
    public void ACrewLeftToJudgeCallsWhereNoEnemyTownIsNear()
    {
        Assert.True(MaydayRule.CrewCalls(false, double.PositiveInfinity, double.PositiveInfinity));
        Assert.True(MaydayRule.CrewCalls(false, MaydayRule.SalvageTiles + 0.5, double.PositiveInfinity));
    }

    [Fact]
    public void ItKeepsSilentWhereAnEnemyTownIsNearAndNoHelpIsNearer()
    {
        Assert.False(MaydayRule.CrewCalls(false, 6, double.PositiveInfinity));
        Assert.False(MaydayRule.CrewCalls(false, 6, 15));
        Assert.False(MaydayRule.CrewCalls(false, MaydayRule.SalvageTiles, 30));
    }

    [Fact]
    public void ItCallsWhereHelpIsAsNearAsTheEnemy()
    {
        Assert.True(MaydayRule.CrewCalls(false, 6, 6));
        Assert.True(MaydayRule.CrewCalls(false, 6, 2));
    }

    [Fact]
    public void ACrewAboutToCrashAlwaysCalls() => Assert.True(MaydayRule.CrewCalls(true, 1, double.PositiveInfinity));

    [Fact]
    public void ItStopsDrawingAnybodyAfterItsDays()
    {
        const int day = 60000;
        Assert.True(MaydayRule.StillDraws(0, day));
        Assert.True(MaydayRule.StillDraws((int)(MaydayRule.OpenDays * day) - 1, day));
        Assert.False(MaydayRule.StillDraws((int)(MaydayRule.OpenDays * day), day));
    }
}
