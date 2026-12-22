using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class GazetteRuleTests
{
    static GazetteStory Story(GazetteKind kind, int day, string subject, int lives = 0, double silver = 0, bool heard = true) =>
        new(kind, day, subject, "k" + subject, heard, lives, silver, 0);

    [Fact]
    public void TheFrontPageIsTheLargestStoryLivesFirst()
    {
        var facts = new[]
        {
            Story(GazetteKind.Robbed, 11, "Tarn", silver: -900),
            Story(GazetteKind.Death, 12, "Anna", lives: 1),
            Story(GazetteKind.Trade, 10, "Holt", silver: 1500),
        };
        GazetteIssue issue = GazetteRule.Write(3, 10, 15, facts, 10, "Ed");
        Assert.Equal(GazetteKind.Death, issue.Front!.Kind);
        Assert.Equal(new[] { "Anna", "Holt", "Tarn" }, issue.stories.Select(static s => s.Subject));
    }

    [Fact]
    public void ARaidIsNewsBeforeAnySumOfSilverButNotBeforeALife()
    {
        var facts = new[]
        {
            Story(GazetteKind.Trade, 10, "Holt", silver: 5000),
            Story(GazetteKind.Raid, 11, "Pirates"),
            Story(GazetteKind.Birth, 12, "Baby", lives: 1),
        };
        Assert.Equal(new[] { "Baby", "Pirates", "Holt" }, GazetteRule.Write(1, 10, 15, facts, 10, "Ed").stories.Select(static s => s.Subject));
    }

    [Fact]
    public void TiesGoByKindThenDayThenName()
    {
        var facts = new[]
        {
            Story(GazetteKind.Trade, 11, "Holt", silver: 100),
            Story(GazetteKind.Robbed, 12, "Tarn", silver: -100),
            Story(GazetteKind.Robbed, 11, "Ford", silver: 100),
            Story(GazetteKind.Robbed, 11, "Bree", silver: 100),
        };
        GazetteIssue issue = GazetteRule.Write(1, 10, 15, facts, 20, "Ed");
        Assert.Equal(new[] { "Bree", "Ford", "Tarn", "Holt" }, issue.stories.Select(static s => s.Subject));
        // The same facts in another order give the same page: no dice.
        GazetteIssue again = GazetteRule.Write(1, 10, 15, facts.Reverse(), 20, "Ed");
        Assert.Equal(issue.ToLine(), again.ToLine());
    }

    [Fact]
    public void SkillDecidesHowManyStoriesFit()
    {
        Assert.Equal(3, GazetteRule.StoriesFit(0));
        Assert.Equal(8, GazetteRule.StoriesFit(10));
        Assert.Equal(13, GazetteRule.StoriesFit(20));
        var facts = Enumerable.Range(0, 20).Select(i => Story(GazetteKind.Trade, 10, "T" + i, silver: i)).ToList();
        Assert.Equal(3, GazetteRule.Write(1, 10, 15, facts, 0, "Ed").stories.Count);
        Assert.Equal(13, GazetteRule.Write(1, 10, 15, facts, 20, "Ed").stories.Count);
    }

    [Fact]
    public void OnlyThePeriodsFactsAreTold()
    {
        var facts = new[] { Story(GazetteKind.Trade, 9, "Before"), Story(GazetteKind.Trade, 10, "First"), Story(GazetteKind.Trade, 15, "After") };
        Assert.Equal(new[] { "First" }, GazetteRule.Write(1, 10, 15, facts, 10, "Ed").stories.Select(static s => s.Subject));
        Assert.Null(GazetteRule.Write(2, 20, 25, facts, 10, "Ed").Front);
    }

    [Fact]
    public void ACopyIsOldAfterTwoNewerIssues()
    {
        Assert.False(GazetteRule.IsOld(5, 5));
        Assert.False(GazetteRule.IsOld(5, 6));
        Assert.True(GazetteRule.IsOld(5, 7));
    }

    [Fact]
    public void TheRackHoldsTheNewestFiveIssues()
    {
        Assert.True(GazetteRule.InRack(10, 10));
        Assert.True(GazetteRule.InRack(6, 10));
        Assert.False(GazetteRule.InRack(5, 10));
    }

    [Fact]
    public void AReaderEnjoysNewsOnce()
    {
        Assert.Equal(GazetteRule.JoyFresh, GazetteRule.Joy(readIt: false, old: false));
        Assert.Equal(GazetteRule.JoyReadOrOld, GazetteRule.Joy(readIt: true, old: false));
        Assert.Equal(GazetteRule.JoyReadOrOld, GazetteRule.Joy(readIt: false, old: true));
    }

    [Fact]
    public void ADeedIsPrideAndARaidIsNot()
    {
        Assert.True(GazetteRule.Proud(GazetteKind.Deed));
        Assert.True(GazetteRule.Proud(GazetteKind.Wedding));
        Assert.False(GazetteRule.Proud(GazetteKind.Raid));
        Assert.False(GazetteRule.Proud(GazetteKind.Death));
    }

    [Fact]
    public void CarbonsStopAtWhatATypewriterMakesLegible()
    {
        Assert.Equal(1, GazetteRule.Copies(0));
        Assert.Equal(3, GazetteRule.Copies(2));
        Assert.Equal(5, GazetteRule.Copies(9));
    }

    [Fact]
    public void TheArchiveKeepsTheAlmanacsYears()
    {
        var kept = new List<GazetteIssue>();
        for (int n = 1; n <= 30; n++) GazetteRule.Keep(kept, new GazetteIssue { number = n, fromDay = (n - 1) * 5, toDay = n * 5 }, 1, 60);
        // One year of 60 days at 5 days an issue: twelve kept, the newest last.
        Assert.Equal(12, kept.Count);
        Assert.Equal(30, kept[^1].number);
        Assert.Equal(19, kept[0].number);
    }

    [Fact]
    public void HarvestAndFrostComeFromTheDifference()
    {
        var was = new GazetteTotals(100, 100, 0);
        var now = new GazetteTotals(140, 200, 10);
        GazetteTotals period = GazetteRule.Since(was, now);
        Assert.Equal(new GazetteTotals(40, 100, 10), period);
        var stories = GazetteRule.Harvest(period, 12, "Tarn", "t1", true).ToList();
        Assert.Equal(new[] { GazetteKind.Frost, GazetteKind.PoorHarvest }, stories.Select(static s => s.Kind));
        Assert.Equal(0.2, stories[0].Figure, 3);
        Assert.Equal(-0.6, stories[1].Figure, 3);
        // A quadrum's turn started the sums again: all of what is there now is new.
        Assert.Equal(new GazetteTotals(5, 6, 0), GazetteRule.Since(now, new GazetteTotals(5, 6, 0)));
        // An ordinary week is no news.
        Assert.Empty(GazetteRule.Harvest(new GazetteTotals(100, 100, 0), 12, "Tarn", "t1", true));
    }

    [Fact]
    public void AnIssueSurvivesItsSavedLine()
    {
        var facts = new[]
        {
            new GazetteStory(GazetteKind.Death, 12, "Anna; the cook|", "p42", true, 1, 0, 0, "raid^"),
            new GazetteStory(GazetteKind.PoorHarvest, 13, "a town", "t7", false, 0, 0, -0.25),
        };
        GazetteIssue issue = GazetteRule.Write(7, 10, 15, facts, 12, "Ed Smith");
        GazetteIssue back = GazetteIssue.Parse(issue.ToLine())!;
        Assert.Equal(issue.ToLine(), back.ToLine());
        Assert.Equal((7, 10, 15, 12, "Ed Smith"), (back.number, back.fromDay, back.toDay, back.skill, back.editor));
        Assert.False(back.stories[1].Heard);
        Assert.Equal(-0.25, back.stories[1].Figure);
        Assert.Null(GazetteIssue.Parse("not an issue"));
    }

    [Fact]
    public void AFullIssueIsSmall()
    {
        // The record's saved size (GZ6): a master's full issue of 13 stories with ordinary names, measured here.
        var facts = Enumerable.Range(0, 13).Select(i => new GazetteStory(GazetteKind.Robbed, 10 + i % 5, "Northwatch Hold " + i, "t" + (1000 + i), true, 0,
            -123.456 * i, -0.123, "a short note")).ToList();
        int bytes = Encoding.UTF8.GetByteCount(GazetteRule.Write(100, 10, 15, facts, 20, "Margaret Holloway").ToLine());
        Assert.InRange(bytes, 400, 1000);
    }

    [Fact]
    public void ABatchIsWhatTheBillStillWantsUpToTheMachine()
    {
        // GZ19, GZ20: the bill's count is copies, capped by the machine.
        Assert.Equal(7, GazetteRule.Batch(7, false, GazetteRule.DuplicatorBatch));
        Assert.Equal(25, GazetteRule.Batch(300, false, GazetteRule.DuplicatorBatch));
        Assert.Equal(200, GazetteRule.Batch(0, true, GazetteRule.PressBatch));
        Assert.Equal(1, GazetteRule.Batch(0, false, GazetteRule.PressBatch));
    }

    [Fact]
    public void PaperAndInkAreRoundedUpAndCopiesNeverExceedThem()
    {
        Assert.Equal((5, 1), (GazetteRule.NewsprintFor(25), GazetteRule.InkFor(25)));
        Assert.Equal((40, 8), (GazetteRule.NewsprintFor(200), GazetteRule.InkFor(200)));
        Assert.Equal((2, 1), (GazetteRule.NewsprintFor(7), GazetteRule.InkFor(7)));
        // Nothing from nothing: what was brought bounds the batch, whatever the bill asked.
        Assert.Equal(7, GazetteRule.Printed(2, 1, 7, GazetteRule.DuplicatorBatch));
        Assert.Equal(10, GazetteRule.Printed(2, 1, 25, GazetteRule.DuplicatorBatch));
        Assert.Equal(25, GazetteRule.Printed(40, 1, 200, GazetteRule.PressBatch));
        Assert.Equal(0, GazetteRule.Printed(0, 8, 200, GazetteRule.PressBatch));
    }

    [Fact]
    public void TownsBuyAndPayByTheirSize()
    {
        // GZ10, the owner's cards of 12 Dec 2026: 2 to 6 copies, 5 to 15 silver an issue.
        Assert.Equal(new[] { 2, 3, 4, 6 }, Enumerable.Range(0, 4).Select(GazetteRule.TownCopies));
        Assert.Equal(new[] { 5, 8, 11, 15 }, Enumerable.Range(0, 4).Select(GazetteRule.Subscription));
        // GZ11: a quarter of the shop, rounded down; nothing from an empty shop.
        Assert.Equal((0, 0, 2, 25), (GazetteRule.Brings(0), GazetteRule.Brings(3), GazetteRule.Brings(9), GazetteRule.Brings(100)));
        Assert.True(GazetteRule.Fresh(8, 10));
        Assert.False(GazetteRule.Fresh(7, 10));
        Assert.False(GazetteRule.Fresh(0, 1));
    }

    [Fact]
    public void NeedsAreTheShortestFirstAfterThePlayersOwn()
    {
        var stock = new[] { ("Steel", 50.0, 200.0), ("Medicine", 1.0, 12.0), ("Wood", 900.0, 300.0), ("Chemfuel", 30.0, 60.0), ("Cloth", 0.0, 0.0) };
        Assert.Equal(new[] { "Medicine", "Steel", "Chemfuel" }, GazetteRule.Needs(stock, new string[0], new string[0]));
        // "Always" first; "never" left out, even when short.
        Assert.Equal(new[] { "Wood", "Steel", "Chemfuel" }, GazetteRule.Needs(stock, new[] { "Wood" }, new[] { "Medicine" }));
        // Plenty: the most valuable stock, leaving out what is asked for.
        var worth = new[] { ("Gold", 3000.0), ("Wood", 900.0), ("Steel", 400.0), ("Jade", 50.0) };
        Assert.Equal(new[] { "Gold", "Wood", "Jade" }, GazetteRule.Plenty(worth, new[] { "Steel" }));
    }

    [Fact]
    public void AnIssueKeepsItsNeedsAndAnOlderLineStillReads()
    {
        GazetteIssue issue = GazetteRule.Write(3, 10, 15, new GazetteStory[0], 5, "Ada");
        issue.wanted.AddRange(new[] { "MedicineIndustrial", "Steel" });
        issue.plenty.Add("WoodLog");
        GazetteIssue back = GazetteIssue.Parse(issue.ToLine())!;
        Assert.Equal(issue.wanted, back.wanted);
        Assert.Equal(issue.plenty, back.plenty);
        // A line saved before Radio 0.407.0 has six fields.
        GazetteIssue old = GazetteIssue.Parse("4|10|15|5|Ada|")!;
        Assert.Equal(4, old.number);
        Assert.Empty(old.wanted);
    }

    [Fact]
    public void AnIssueTellsTheThreeNearestHallsAndCountsTheRest()
    {
        static GazetteStory Hall(int day, double away, string town) => new(GazetteKind.HallOpened, day, town, "words", true, 100, 0, away);
        var facts = new List<GazetteStory> { Hall(3, 40, "far"), Hall(4, 5, "near"), Hall(5, 20, "mid"), Hall(6, 90, "farthest"), Hall(6, 10, "next"), Hall(30, 1, "later"),
            new(GazetteKind.Death, 4, "Ada", "", true, 0, 1, 0) };
        List<GazetteStory> kept = GazetteRule.FewHalls(facts, 0, 15);
        Assert.Equal(new[] { "near", "next", "mid" }, kept.Where(f => f.Kind == GazetteKind.HallOpened).Select(f => f.Subject));
        Assert.Equal(2, kept.Single(f => f.Kind == GazetteKind.HallsMore).Figure);
        Assert.Contains(kept, f => f.Kind == GazetteKind.Death);
        Assert.DoesNotContain(GazetteRule.FewHalls(facts.Take(2).ToList(), 0, 15), f => f.Kind == GazetteKind.HallsMore);
    }
}
