using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class TownPaperRuleTests
{
    static readonly string[] Gravest = { "burst", "struck", "attacklost", "war", "hard", "boom", "small" };

    static PaperPage Page(int room, string[] leads, string[] leavesOut, params (string Topic, int Day)[] facts) =>
        TownPaperRule.Page(facts.Select((each, i) => new PaperWeighed(i, each.Topic, each.Day)), Gravest, leads, leavesOut, room);

    [Fact]
    public void ATownPrintsEveryFiveDaysAndNotAllOnOneDay()
    {
        for (int seed = 0; seed < 40; seed++)
        {
            int first = TownPaperRule.Number(seed, 0);
            Assert.True(first >= 40);
            // Five days on it is always the next issue, and never two.
            for (int day = 0; day < 30; day++)
            {
                Assert.Equal(TownPaperRule.Number(seed, day) + 1, TownPaperRule.Number(seed, day + GazetteRule.IssueDays));
                Assert.InRange(TownPaperRule.Number(seed, day + 1) - TownPaperRule.Number(seed, day), 0, 1);
            }
        }
        Assert.True(Enumerable.Range(0, 5).Select(static seed => Enumerable.Range(0, 5).First(day => TownPaperRule.Number(seed, day + 1) > TownPaperRule.Number(seed, day))).Distinct().Count() > 1);
        // A seed below nought is a number like any other.
        Assert.True(TownPaperRule.Number(-5, 0) >= 40);
    }

    [Fact]
    public void ThePlainPageGoesByGravityThenTheNewest()
    {
        PaperPage page = Page(9, new string[0], new string[0], ("boom", 5), ("war", 3), ("war", 8), ("struck", 1), ("unheard of", 9));
        Assert.Equal(new[] { 3, 2, 1, 0, 4 }, page.Printed);
        Assert.Empty(page.LeftOut);
    }

    [Fact]
    public void ASlantLeadsWithItsOwnAndLeavesOutWithoutChangingAFact()
    {
        PaperPage page = Page(9, new[] { "boom" }, new[] { "attacklost", "hard" }, ("hard", 5), ("struck", 5), ("attacklost", 5), ("boom", 5));
        Assert.Equal(new[] { 3, 1 }, page.Printed);
        // What it left out is told apart, the gravest first.
        Assert.Equal(new[] { 2, 0 }, page.LeftOut);
    }

    [Fact]
    public void WhatHasNoRoomIsNotCalledLeftOut()
    {
        PaperPage page = Page(1, new string[0], new[] { "hard" }, ("war", 5), ("boom", 5), ("hard", 5));
        Assert.Equal(new[] { 0 }, page.Printed);
        Assert.Equal(new[] { 2 }, page.LeftOut);
    }

    [Fact]
    public void NoTopicFillsThePage()
    {
        PaperPage page = Page(9, new string[0], new string[0], ("war", 1), ("war", 2), ("war", 3), ("boom", 1));
        Assert.Equal(new[] { 2, 1, 3 }, page.Printed);
    }

    [Theory]
    [InlineData(PaperOpinion.None, 0, null, 0)]
    [InlineData(PaperOpinion.Better, -100, null, 1)]
    [InlineData(PaperOpinion.Better, 0, 6, 1)]
    [InlineData(PaperOpinion.Better, 0, 7, 0)]
    [InlineData(PaperOpinion.Worse, 0, null, -1)]
    [InlineData(PaperOpinion.Worse, 0, 7, 0)]
    [InlineData(PaperOpinion.Worse, -70, null, 0)]
    [InlineData(PaperOpinion.Worse, -69, null, -1)]
    public void OnePointAQuadrumAndNeverToWar(PaperOpinion opinion, int goodwill, int? last, int expected) =>
        Assert.Equal(expected, TownPaperRule.Goodwill(opinion, goodwill, 7, last));

    [Fact]
    public void GoodAndBadTogetherLeaveItAsItWas()
    {
        Assert.Equal(PaperOpinion.None, TownPaperRule.Together(new[] { PaperOpinion.Better, PaperOpinion.Worse, PaperOpinion.None }));
        Assert.Equal(PaperOpinion.Better, TownPaperRule.Together(new[] { PaperOpinion.Better, PaperOpinion.Better, PaperOpinion.Worse }));
        Assert.Equal(PaperOpinion.Worse, TownPaperRule.Together(new[] { PaperOpinion.Worse }));
        Assert.Equal(PaperOpinion.None, TownPaperRule.Together(new PaperOpinion[0]));
    }

    [Fact]
    public void TheOldestGoFirst()
    {
        // Oldest first: town 1 four times, town 2 twice.
        var towns = new List<int> { 1, 1, 2, 1, 1, 2 };
        Assert.Equal(new[] { 0 }, TownPaperRule.Dropped(towns, 3, 60).OrderBy(static i => i));
        Assert.Equal(new[] { 0, 1, 2, 3 }, TownPaperRule.Dropped(towns, 3, 2).OrderBy(static i => i));
        Assert.Empty(TownPaperRule.Dropped(new List<int>(), 3, 60));
    }

    [Fact]
    public void AStoryReadsBackAsItWasWritten()
    {
        var story = new PaperStory("struck", 12, true, "t44", PaperOpinion.Worse, "It fell; then | it was quiet.");
        Assert.Equal(story with { Words = "It fell, then / it was quiet." }, PaperStory.FromField(story.ToField()));
        Assert.Null(PaperStory.FromField(""));
        Assert.Null(PaperStory.FromField(null));
        Assert.Null(PaperStory.FromField("a;b"));
    }
}
