using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class KnowledgeRuleTests
{
    static KnownFact Fact(int knower, int subject, string way, int learned, int until, SubjectKind kind = SubjectKind.Thing) => new()
    {
        knowerKind = KnowerKind.Faction, knower = knower, subjectKind = kind, subject = subject, way = way, learned = learned, until = until,
    };

    [Fact]
    public void AFactHoldsUntilItsTickAndOneThatNeverEndsAlways()
    {
        KnownFact heard = Fact(1, 2, "heard", 0, 100);
        Assert.True(KnowledgeRule.Holds(heard, 99));
        Assert.False(KnowledgeRule.Holds(heard, 100));
        Assert.True(KnowledgeRule.Holds(Fact(1, 2, "picture", 0, KnowledgeRule.Never), int.MaxValue));
    }

    [Fact]
    public void HeardAgainMovesTheEndOnAndKeepsTheDateOfLearning()
    {
        // As radars heard did before the kit (SkyHeard): heard again within the time, the tick moves on, and it is no news.
        var facts = new List<KnownFact>();
        KnowledgeRule.Note(facts, Fact(1, 2, "heard", 10, 110), NewerFact.Extend, dropEnded: true, 10, out bool first);
        KnowledgeRule.Note(facts, Fact(1, 2, "heard", 50, 150), NewerFact.Extend, dropEnded: true, 50, out bool again);
        Assert.True(first);
        Assert.False(again);
        Assert.Single(facts);
        Assert.Equal(10, facts[0].learned);
        Assert.Equal(150, facts[0].until);
    }

    [Fact]
    public void HeardAfterItEndedIsNewsAndLearnedAnew()
    {
        var facts = new List<KnownFact>();
        KnowledgeRule.Note(facts, Fact(1, 2, "heard", 10, 110), NewerFact.Extend, dropEnded: false, 10, out _);
        KnowledgeRule.Note(facts, Fact(1, 2, "heard", 200, 300), NewerFact.Extend, dropEnded: false, 200, out bool news);
        Assert.True(news);
        Assert.Single(facts);
        Assert.Equal(200, facts[0].learned);
    }

    [Fact]
    public void ANoteDropsTheEndedFactsOfItsWayOnly()
    {
        // As NoteHeard did: every ended hearing goes, of any faction; a fact of another way stays, ended or not.
        var facts = new List<KnownFact> { Fact(1, 2, "heard", 0, 50), Fact(3, 4, "heard", 0, 50), Fact(1, 5, "fixed", 0, 50) };
        KnowledgeRule.Note(facts, Fact(6, 7, "heard", 60, 160), NewerFact.Extend, dropEnded: true, 60, out _);
        Assert.Equal(2, facts.Count);
        Assert.Contains(facts, one => one.way == "fixed");
        Assert.Contains(facts, one => one.knower == 6);
    }

    [Fact]
    public void ANewerPictureTakesTheOlderOnesPlace()
    {
        var facts = new List<KnownFact>();
        KnownFact older = Fact(1, 9, "picture", 10, KnowledgeRule.Never, SubjectKind.Map);
        older.detail.AddRange(new[] { 1, 2, 3 });
        KnowledgeRule.Note(facts, older, NewerFact.Replace, dropEnded: false, 10, out _);
        KnownFact newer = Fact(1, 9, "picture", 90, KnowledgeRule.Never, SubjectKind.Map);
        newer.detail.Add(4);
        KnowledgeRule.Note(facts, newer, NewerFact.Replace, dropEnded: false, 90, out bool news);
        Assert.False(news);
        Assert.Single(facts);
        Assert.Same(newer, facts[0]);
        // Another faction's picture of the same home, and the same faction's of another, are facts of their own.
        KnowledgeRule.Note(facts, Fact(2, 9, "picture", 95, KnowledgeRule.Never, SubjectKind.Map), NewerFact.Replace, false, 95, out _);
        KnowledgeRule.Note(facts, Fact(1, 8, "picture", 95, KnowledgeRule.Never, SubjectKind.Map), NewerFact.Replace, false, 95, out _);
        Assert.Equal(3, facts.Count);
    }

    [Fact]
    public void AThingAndAMapOfTheSameNumberAreDifferentSubjects()
    {
        var facts = new List<KnownFact>();
        KnowledgeRule.Note(facts, Fact(1, 9, "picture", 0, KnowledgeRule.Never, SubjectKind.Map), NewerFact.Replace, false, 0, out _);
        KnowledgeRule.Note(facts, Fact(1, 9, "picture", 0, KnowledgeRule.Never, SubjectKind.Thing), NewerFact.Replace, false, 0, out bool news);
        Assert.True(news);
        Assert.Equal(2, facts.Count);
    }

    [Fact]
    public void OverTheCapTheEndedGoFirstThenTheLongestKnown()
    {
        var held = new List<KnownFact> { Fact(1, 1, "w", 30, KnowledgeRule.Never), Fact(1, 2, "w", 10, KnowledgeRule.Never), Fact(1, 3, "w", 50, 60), Fact(1, 4, "w", 40, KnowledgeRule.Never) };
        List<KnownFact> over = KnowledgeRule.OverCap(held, 2, 100);
        Assert.Equal(new[] { 3, 2 }, over.ConvertAll(one => one.subject));
        Assert.Empty(KnowledgeRule.OverCap(held, 0, 100));
        Assert.Empty(KnowledgeRule.OverCap(held, 4, 100));
    }

    [Fact]
    public void APictureIsOfUseWithinItsDaysTheEdgeCounting()
    {
        // As WatcherSightings.Fresh did: taken >= now - fresh days.
        KnownFact picture = Fact(1, 9, "picture", 1000, KnowledgeRule.Never, SubjectKind.Map);
        Assert.True(KnowledgeRule.LearnedWithin(picture, 500, 1500));
        Assert.False(KnowledgeRule.LearnedWithin(picture, 500, 1501));
    }

    [Fact]
    public void AWaysLastingInTicks()
    {
        Assert.Equal(15000, KnowledgeRule.Lasting(6f, 2500));
        Assert.Equal(KnowledgeRule.Never, KnowledgeRule.Lasting(0f, 2500));
    }
}
