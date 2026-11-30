using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>A contest's score and placing (Radio 0.119.0).</summary>
public class ContestRuleTests
{
    [Theory]
    [InlineData(0, 5, 0)]
    [InlineData(10, 0, 10)]
    [InlineData(12, 4, 48)]
    public void ContactsTimesAreas(int contacts, int areas, int score) => Assert.Equal(score, ContestRule.Score(contacts, areas));

    [Fact]
    public void TheMiddleScorePlacesMidField() => Assert.InRange(ContestRule.Placing(60, 60, 201), 99, 102);

    [Fact]
    public void NothingScoredIsLastAndAHugeScoreIsFirst()
    {
        Assert.Equal(200, ContestRule.Placing(0, 60, 200));
        Assert.Equal(1, ContestRule.Placing(100000, 60, 200));
    }

    [Fact]
    public void DoublingAScoreClimbsTheTable()
    {
        int middle = ContestRule.Placing(60, 60, 200);
        int doubled = ContestRule.Placing(120, 60, 200);
        // About 101st to 53rd of 200.
        Assert.True(doubled < middle - 40);
    }
}
