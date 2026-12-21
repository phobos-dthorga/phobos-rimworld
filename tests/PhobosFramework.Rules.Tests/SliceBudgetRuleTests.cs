using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class SliceBudgetRuleTests
{
    [Fact]
    public void ASliceAlwaysTakesItsMinimumEvenPastItsBudget()
    {
        Assert.True(SliceBudgetRule.MayContinue(elapsedMs: 500, budgetMs: 12f, doneThisSlice: 0, minimumSteps: 8));
        Assert.True(SliceBudgetRule.MayContinue(elapsedMs: 500, budgetMs: 12f, doneThisSlice: 7, minimumSteps: 8));
        Assert.False(SliceBudgetRule.MayContinue(elapsedMs: 500, budgetMs: 12f, doneThisSlice: 8, minimumSteps: 8));
    }

    [Fact]
    public void WithinTheBudgetASliceKeepsGoing()
    {
        Assert.True(SliceBudgetRule.MayContinue(elapsedMs: 11.9, budgetMs: 12f, doneThisSlice: 5000, minimumSteps: 1));
        Assert.False(SliceBudgetRule.MayContinue(elapsedMs: 12.0, budgetMs: 12f, doneThisSlice: 5000, minimumSteps: 1));
    }

    [Fact]
    public void ClampKeepsAValueInItsBounds()
    {
        Assert.Equal(2f, SliceBudgetRule.Clamp(0f, 2f, 50f));
        Assert.Equal(50f, SliceBudgetRule.Clamp(1000f, 2f, 50f));
        Assert.Equal(12f, SliceBudgetRule.Clamp(12f, 2f, 50f));
    }

    /// <summary>A painting is slow once it has run 0.35 s with more than 0.5 s still to go (Framework 0.844.0; LC39 in docs/development/launch-control.md).</summary>
    [Theory]
    [InlineData(0.30f, 0.01f, false)] // too soon to say
    [InlineData(0.40f, 0.90f, false)] // nearly there
    [InlineData(0.40f, 0.20f, true)]  // 1.6 s to go
    [InlineData(1.00f, 0.70f, false)] // 0.43 s to go
    [InlineData(1.00f, 0.60f, true)]  // 0.67 s to go
    [InlineData(0.40f, 0.00f, true)]  // nothing done at all
    public void SlowOnceItHasRunAWhileWithAWhileToGo(float seconds, float done, bool slow) => Assert.Equal(slow, SliceBudgetRule.IsSlow(seconds, done));
}
