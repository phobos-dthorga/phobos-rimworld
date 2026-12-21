using Phobos.Framework.Space;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Launch pads' numbers (LC1 in docs/development/launch-control.md).</summary>
public class LaunchPadRuleTests
{
    [Fact]
    public void AnOlderSavesPadsAreNumberedInTheOrderBuilt() =>
        Assert.Equal(new[] { 1, 2, 3 }, LaunchPadRule.Number(new[] { 0, 0, 0 }));

    [Fact]
    public void ANumberHeldIsNeverChanged() =>
        Assert.Equal(new[] { 4, 2, 9 }, LaunchPadRule.Number(new[] { 4, 2, 9 }));

    [Fact]
    public void ANewPadTakesTheLowestFreeNumber() =>
        // Pad 2 was taken down; the others keep theirs, and the new one is 2.
        Assert.Equal(new[] { 1, 3, 4, 2 }, LaunchPadRule.Number(new[] { 1, 3, 4, 0 }));

    [Fact]
    public void AnUnnumberedPadNeverTakesOneHeldByALaterPad() =>
        Assert.Equal(new[] { 2, 1, 3 }, LaunchPadRule.Number(new[] { 0, 1, 0 }));

    [Theory]
    [InlineData(new int[0], 1)]
    [InlineData(new[] { 1, 2, 3 }, 4)]
    [InlineData(new[] { 2, 3 }, 1)]
    [InlineData(new[] { 0, -5 }, 1)]
    public void TheLowestFreeNumber(int[] held, int expected) => Assert.Equal(expected, LaunchPadRule.LowestFree(held));

    [Fact]
    public void ANumberBelowOneCountsAsNone() => Assert.Equal(new[] { 1, 2 }, LaunchPadRule.Number(new[] { -1, 2 }));
}
