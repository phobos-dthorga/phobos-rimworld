using Phobos.MissilePatches.Rules;
using Xunit;

namespace Phobos.MissilePatches.Rules.Tests;

public class IrbmBudgetRuleTests
{
    [Fact]
    public void ThePlayersBudgetStaysWithinItsBounds()
    {
        Assert.Equal(IrbmBudgetRule.MinFrameBudgetMs, IrbmBudgetRule.FrameBudget(0f, false, 100f));
        Assert.Equal(IrbmBudgetRule.MaxFrameBudgetMs, IrbmBudgetRule.FrameBudget(1000f, false, 100f));
        Assert.Equal(12f, IrbmBudgetRule.FrameBudget(12f, false, 0f));
    }

    [Fact]
    public void WhileTheScreenIsWhiteTheBlastTakesMore()
    {
        Assert.Equal(IrbmBudgetRule.WhiteScreenBudgetMs, IrbmBudgetRule.FrameBudget(12f, true, 1f));
        Assert.Equal(12f, IrbmBudgetRule.FrameBudget(12f, true, IrbmBudgetRule.WhiteScreenSeconds + 0.1f));
        Assert.Equal(12f, IrbmBudgetRule.FrameBudget(12f, false, 1f));
        // A player who allows more than the white-screen budget keeps their own.
        Assert.Equal(50f, IrbmBudgetRule.FrameBudget(50f, true, 1f));
    }
}

public class SweepOrderRuleTests
{
    [Fact]
    public void TheCentreGoesFirstAndTheCornersLast()
    {
        long centre = SweepOrderRule.Rank(125, 125, 125, 125);
        long near = SweepOrderRule.Rank(128, 121, 125, 125);
        long corner = SweepOrderRule.Rank(0, 249, 125, 125);
        Assert.Equal(0, centre);
        Assert.True(centre < near);
        Assert.True(near < corner);
    }
}
