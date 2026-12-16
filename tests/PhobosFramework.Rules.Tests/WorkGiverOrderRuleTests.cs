using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class WorkGiverOrderRuleTests
{
    [Fact]
    public void TheBottomIsOneBelowTheLowestGiver() =>
        Assert.Equal(9, WorkGiverOrderRule.Bottom(new[] { 110, 100, 50, 10 }));

    [Fact]
    public void TheOrderTheGiversAreListedInDoesNotMatter() =>
        Assert.Equal(9, WorkGiverOrderRule.Bottom(new[] { 50, 10, 110 }));

    [Fact]
    public void ATypeWhoseLowestGiverIsZeroGoesBelowZero() =>
        Assert.Equal(-1, WorkGiverOrderRule.Bottom(new[] { 0, 20 }));

    [Fact]
    public void ATypeWithNoGiversTakesZero() =>
        Assert.Equal(0, WorkGiverOrderRule.Bottom(System.Array.Empty<int>()));
}
