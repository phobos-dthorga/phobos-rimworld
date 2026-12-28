using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Whose figures are right (Radio 0.582.0; docs/development/research-letters-and-payback.md, RW8).</summary>
public class FiguresRuleTests
{
    static readonly BenchCare Town = new(10, 1.0, 9);

    [Fact]
    public void FourTimesTheHoursHalveTheError() =>
        Assert.Equal(2 * FiguresRule.Sureness(Town), FiguresRule.Sureness(Town with { Hours = 36 }), 9);

    [Theory]
    [InlineData(11, 1.0, 9, true)]
    [InlineData(9, 1.0, 9, false)]
    [InlineData(10, 0.75, 9, false)]
    [InlineData(10, 1.0, 12, true)]
    [InlineData(8, 0.75, 13, false)]
    [InlineData(12, 1.1, 7, true)]
    [InlineData(10, 1.0, 9, true)]
    public void MoreAndBetterBenchWorkIsRight(double skill, double bench, double hours, bool ours) => Assert.Equal(ours, FiguresRule.OursRight(new BenchCare(skill, bench, hours), Town));

    [Fact]
    public void NoWorkAtAllIsNeverRightAgainstSome() => Assert.False(FiguresRule.OursRight(new BenchCare(0, 0, 0), Town));

    [Fact]
    public void AnAverageIsByTheWorkBehindIt()
    {
        Assert.Equal(8, FiguresRule.Mean(0, 0, 8, 100), 9);
        Assert.Equal(12, FiguresRule.Mean(8, 100, 16, 100), 9);
        Assert.Equal(8, FiguresRule.Mean(8, 100, 16, 0), 9);
        // Work from before it was counted says nothing about how good it was.
        Assert.Equal(16, FiguresRule.Mean(0, 500, 16, 100), 9);
    }

    [Fact]
    public void ATownsResearcherIsBetterInACityAndInItsOwnField()
    {
        Assert.Equal(5, FiguresRule.TownSkill(2, 0, 0, false));
        Assert.Equal(7, FiguresRule.TownSkill(3, 0, 0, false));
        Assert.Equal(9, FiguresRule.TownSkill(4, 10, -1, false));
        Assert.Equal(16, FiguresRule.TownSkill(4, 10, 3, true));
        Assert.Equal(20, FiguresRule.TownSkill(6, 16, 3, true));
        Assert.True(FiguresRule.TownBench(3) < FiguresRule.TownBench(4));
    }
}
