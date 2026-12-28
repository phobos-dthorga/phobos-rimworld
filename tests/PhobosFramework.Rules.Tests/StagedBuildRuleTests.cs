using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class StagedBuildRuleTests
{
    // A person-day is half a day's work at construction speed 1: 1.7 x 60,000 x 0.5.
    [Fact]
    public void APersonDayIsHalfADaysFrameWork() => Assert.Equal(51000f, StagedBuildRule.WorkPerPersonDay);

    [Theory]
    [InlineData(BuildPace.Half, 0.5f)]
    [InlineData(BuildPace.Normal, 1f)]
    [InlineData(BuildPace.Double, 2f)]
    public void ThePaceSettingScalesTheWork(BuildPace pace, float scale) => Assert.Equal(scale, StagedBuildRule.Scale(pace));

    [Fact]
    public void AStagesWorkIsItsPersonDaysByThePace()
    {
        Assert.Equal(10 * 51000f, StagedBuildRule.StageWork(10f, 1f));
        Assert.Equal(5 * 51000f, StagedBuildRule.StageWork(10f, 0.5f));
        Assert.Equal(1f, StagedBuildRule.StageWork(0f, 1f));
    }

    // Her first four stages, at the authored figures (YD5): 140 person-days on the frame; twelve hands at speed 1 with half their days at it
    // take 140 / 12, about 12 days.
    [Fact]
    public void HerFrameStagesTakeTwelveHandsAboutTwelveDays()
    {
        float work = 0f;
        foreach (float days in new[] { 10f, 50f, 40f, 40f }) work += StagedBuildRule.StageWork(days, 1f);
        float perDayOfTwelve = 12 * StagedBuildRule.WorkPerTickAtSpeedOne * StagedBuildRule.TicksPerDay * StagedBuildRule.WorkingShareOfDay;
        Assert.InRange(work / perDayOfTwelve, 11.6f, 11.7f);
    }

    [Fact]
    public void WorkAdvancesAShareAndStopsAtWhole()
    {
        Assert.Equal(0.25f, StagedBuildRule.Advance(0f, 25f, 100f));
        Assert.Equal(1f, StagedBuildRule.Advance(0.9f, 50f, 100f));
        Assert.True(StagedBuildRule.Finished(StagedBuildRule.Advance(0.9f, 50f, 100f)));
        Assert.False(StagedBuildRule.Finished(0.99f));
    }

    [Fact]
    public void OnlyWhatIsShortIsMissing()
    {
        var cost = new List<(string, int)> { ("Steel", 100), ("ComponentIndustrial", 10) };
        var brought = new Dictionary<string, int> { ["Steel"] = 100, ["ComponentIndustrial"] = 4 };
        Assert.Equal(new List<(string, int)> { ("ComponentIndustrial", 6) }, StagedBuildRule.Missing(cost, brought));
        brought["ComponentIndustrial"] = 10;
        Assert.Empty(StagedBuildRule.Missing(cost, brought));
    }

    // YD10: a hit takes work back off the stage under way, in proportion, and never below its start.
    [Fact]
    public void AHitTakesWorkBackOffTheStageUnderWay()
    {
        Assert.Equal(0.4f, StagedBuildRule.Hit(0.5f, 100f, 1000), 3);
        Assert.Equal(0f, StagedBuildRule.Hit(0.05f, 100f, 1000));
        Assert.Equal(0f, StagedBuildRule.Hit(0f, 100f, 1000));
        Assert.Equal(0.5f, StagedBuildRule.Hit(0.5f, 0f, 1000));
    }

    [Fact]
    public void TheFramesHitPointsAreItsFinishedStagesAndTheShareUnderWay()
    {
        Assert.Equal(1500, StagedBuildRule.HitPoints(1000, 1000, 0.5f));
        Assert.Equal(1000, StagedBuildRule.HitPoints(1000, 1000, 0f));
        Assert.Equal(1, StagedBuildRule.HitPoints(0, 1000, 0f));
    }

    [Fact]
    public void TakingItDownGivesBackTheUnusedAndTheGamesShareOfTheRest()
    {
        Assert.Equal(40 + 50, StagedBuildRule.GivenBack(40, 100, 0.5f));
        Assert.Equal(40, StagedBuildRule.GivenBack(40, 100, 0f));
    }

    // YD7: one for each four cells of her length, up to 12; no fewer than a large thing takes, unless its Def says fewer.
    [Theory]
    [InlineData(45, 4, 12, 12)]
    [InlineData(49, 4, 12, 12)]
    [InlineData(8, 4, 12, 4)]
    [InlineData(30, 4, 12, 8)]
    [InlineData(45, 4, 2, 2)]
    [InlineData(7, 2, 4, 4)]
    [InlineData(45, 4, 0, 1)]
    [InlineData(45, 0, 12, 4)]
    public void HandsGoByLength(int length, int perHand, int most, int expected) =>
        Assert.Equal(expected, ManyHandsRule.ByLength(length, perHand, most));
}
