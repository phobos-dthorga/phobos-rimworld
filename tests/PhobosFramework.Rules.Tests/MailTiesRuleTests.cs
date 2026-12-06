using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class MailTieRuleTests
{
    static readonly float[] Stages = { 4f, 10f, 20f, 35f };

    [Theory]
    [InlineData(0f, 0)]
    [InlineData(3.9f, 0)]
    [InlineData(4f, 1)]
    [InlineData(12f, 2)]
    [InlineData(20f, 3)]
    [InlineData(99f, 4)]
    public void PointsStandAtAStage(float points, int stage) => Assert.Equal(stage, MailTieRule.Stage(points, Stages));

    [Fact]
    public void ADropIsOneStage()
    {
        Assert.Equal(1, MailTieRule.Stage(MailTieRule.Dropped(12f, Stages), Stages));
        Assert.Equal(3, MailTieRule.Stage(MailTieRule.Dropped(40f, Stages), Stages));
        Assert.Equal(0f, MailTieRule.Dropped(3f, Stages));
    }

    [Fact]
    public void SilenceFadesAStageEachSixtyDays()
    {
        Assert.Equal(25f, MailTieRule.Faded(25f, 59, Stages));
        Assert.Equal(2, MailTieRule.Stage(MailTieRule.Faded(25f, 60, Stages), Stages));
        Assert.Equal(1, MailTieRule.Stage(MailTieRule.Faded(25f, 125, Stages), Stages));
        Assert.Equal(0f, MailTieRule.Faded(25f, 10000, Stages));
    }

    [Fact]
    public void AKnownTownAnswersSooner()
    {
        Assert.Equal(1f, MailTieRule.AnswerShare(0));
        Assert.True(MailTieRule.AnswerShare(1) < 1f);
    }
}

public class MailPromiseRuleTests
{
    [Fact]
    public void HopeLastsWhileOpenAndNoLongerThanItsMost()
    {
        Assert.Equal(3f, MailPromiseRule.HopeDays(dueInDays: 3f, mostDays: 10f));
        Assert.Equal(10f, MailPromiseRule.HopeDays(dueInDays: 25f, mostDays: 10f));
        Assert.Equal(0f, MailPromiseRule.HopeDays(dueInDays: -1f, mostDays: 10f));
    }

    [Theory]
    [InlineData(false, false, true, MailPromiseState.Open)]
    [InlineData(true, false, true, MailPromiseState.Kept)]
    [InlineData(true, true, true, MailPromiseState.Kept)]
    [InlineData(false, true, true, MailPromiseState.Broken)]
    [InlineData(false, true, false, MailPromiseState.LetGo)]
    public void APromiseEnds(bool kept, bool overdue, bool mayBreak, MailPromiseState state) => Assert.Equal(state, MailPromiseRule.Now(kept, overdue, mayBreak));
}
