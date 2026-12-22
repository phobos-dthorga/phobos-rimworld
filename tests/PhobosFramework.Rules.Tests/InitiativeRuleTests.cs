using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The initiative kit's sums (IN1 to IN4, piece 2 of world industry slice 3): the highest above its line wins, ties by a seed, never by chance.</summary>
public class InitiativeRuleTests
{
    const int Year = 3_600_000;

    [Fact]
    public void TheHighestAboveItsLineWins()
    {
        Assert.Equal(1, InitiativeRule.Pick(new[] { 2.0, 5.0, 3.0 }, new[] { 1.0, 1.0, 1.0 }, 7));
        Assert.Equal(2, InitiativeRule.Pick(new[] { 2.0, 5.0, 3.0 }, new[] { 1.0, 6.0, 1.0 }, 7));
    }

    [Fact]
    public void NothingStartsBelowItsLine()
    {
        Assert.Equal(-1, InitiativeRule.Pick(new[] { 0.5, 0.9 }, new[] { 1.0, 1.0 }, 7));
        Assert.Equal(-1, InitiativeRule.Pick(new double[0], new double[0], 7));
    }

    [Fact]
    public void AScoreThatIsNoNumberNeverStarts()
    {
        Assert.Equal(-1, InitiativeRule.Pick(new[] { double.NaN, double.PositiveInfinity }, new[] { 0.0, 0.0 }, 7));
        Assert.False(InitiativeRule.Clears(double.NaN, 0));
        Assert.True(InitiativeRule.Clears(1, 1));
    }

    [Fact]
    public void ATieFallsTheSameWayForTheSameSeed()
    {
        double[] scores = { 4.0, 2.0, 4.0, 4.0 };
        double[] lines = { 1.0, 1.0, 1.0, 1.0 };
        int first = InitiativeRule.Pick(scores, lines, 12345);
        Assert.Contains(first, new[] { 0, 2, 3 });
        for (int i = 0; i < 20; i++) Assert.Equal(first, InitiativeRule.Pick(scores, lines, 12345));
    }

    [Fact]
    public void DifferentSeedsSpreadATie()
    {
        double[] scores = { 4.0, 4.0, 4.0 };
        double[] lines = { 1.0, 1.0, 1.0 };
        var picked = new System.Collections.Generic.HashSet<int>();
        for (int seed = 0; seed < 60; seed++) picked.Add(InitiativeRule.Pick(scores, lines, seed));
        Assert.Equal(3, picked.Count);
    }

    [Fact]
    public void OneAtATimeAndTheLeastGapByPace()
    {
        int ordinary = InitiativeRule.LeastGapTicks(InitiativePaceKind.Ordinary, Year);
        Assert.Equal(2 * Year, ordinary);
        Assert.Equal(Year, InitiativeRule.LeastGapTicks(InitiativePaceKind.Busy, Year));
        Assert.Equal(4 * Year, InitiativeRule.LeastGapTicks(InitiativePaceKind.Slow, Year));
        Assert.True(InitiativeRule.MayStart(false, -1, 10, ordinary));
        Assert.False(InitiativeRule.MayStart(true, -1, 10, ordinary));
        Assert.False(InitiativeRule.MayStart(false, 0, 2 * Year - 1, ordinary));
        Assert.True(InitiativeRule.MayStart(false, 0, 2 * Year, ordinary));
    }

    [Fact]
    public void OffStartsNothing()
    {
        int off = InitiativeRule.LeastGapTicks(InitiativePaceKind.Off, Year);
        Assert.False(InitiativeRule.MayStart(false, -1, 10 * Year, off));
    }

    [Fact]
    public void EachActorHasAFixedDayOfTheQuadrum()
    {
        for (int id = -40; id < 400; id++)
        {
            int day = InitiativeRule.DayOf(id);
            Assert.InRange(day, 0, InitiativeRule.DaysPerQuadrum - 1);
            Assert.Equal(day, InitiativeRule.DayOf(id));
        }
        Assert.NotEqual(InitiativeRule.DayOf(1), InitiativeRule.DayOf(2));
    }

    [Fact]
    public void AStageTakesLongerForEachLevel()
    {
        Assert.Equal(120_000, InitiativeRule.StageTicks(2f, 1f, 0, 60_000));
        Assert.Equal(240_000, InitiativeRule.StageTicks(2f, 1f, 2, 60_000));
        Assert.Equal(120_000, InitiativeRule.StageTicks(2f, 1f, -3, 60_000));
        Assert.Equal(0, InitiativeRule.StageTicks(-5f, 0f, 0, 60_000));
        Assert.True(InitiativeRule.StageTicks(1e9f, 0f, 0, 60_000) < PlanLifeRule.Forever);
    }

    [Fact]
    public void FirstStartsAreSpreadOverOneGap()
    {
        var starts = Enumerable.Range(0, 400).Select(seed => InitiativeRule.FirstStart(seed, 1000, 2 * Year)).ToList();
        Assert.All(starts, start => Assert.InRange(start, 1000, 1000 + 2 * Year));
        Assert.True(starts.Count(start => start < 1000 + Year) is > 140 and < 260);
        Assert.Equal(starts[7], InitiativeRule.FirstStart(7, 1000, 2 * Year));
        Assert.Equal(1000, InitiativeRule.FirstStart(7, 1000, 0));
    }
}
