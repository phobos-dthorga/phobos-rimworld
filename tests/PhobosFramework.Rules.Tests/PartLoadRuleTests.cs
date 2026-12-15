using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The one part-load line every burner of ours reads (Framework 0.722.1).</summary>
public class PartLoadRuleTests
{
    [Theory]
    [InlineData(0, 0.3)]
    [InlineData(0.5, 0.65)]
    [InlineData(1, 1)]
    public void ItRisesStraightFromItsIdleShareToFull(double load, double share) =>
        Assert.Equal(share, PartLoadRule.Share(0.3, load), 9);

    [Fact]
    public void AboveFullItRisesOnlyAsFarAsItsTopRating()
    {
        Assert.Equal(1, PartLoadRule.Share(0.25, 1.2), 9);
        Assert.Equal(0.25 + 0.75 * 1.2, PartLoadRule.Share(0.25, 1.2, 1.34), 9);
        Assert.Equal(0.25 + 0.75 * 1.34, PartLoadRule.Share(0.25, 2, 1.34), 9);
    }

    [Fact]
    public void ABrokenFigureNeverRunsAway()
    {
        Assert.Equal(0.3, PartLoadRule.Share(0.3, double.NaN), 9);
        Assert.Equal(0.3, PartLoadRule.Share(0.3, -1), 9);
        Assert.Equal(1, PartLoadRule.Share(2, 0), 9);
        Assert.Equal(0.5, PartLoadRule.Share(-1, 0.5), 9);
    }

    [Fact]
    public void BetweenItsTwoEndsMatchesTheShare()
    {
        // A generator set at 1.5 a day idle and 9 at full, half loaded: 5.25, as GeneratorRule's own test has it.
        Assert.Equal(5.25, PartLoadRule.Between(1.5, 9, 0.5), 9);
        Assert.Equal(9 * PartLoadRule.Share(1.5 / 9, 0.5), PartLoadRule.Between(1.5, 9, 0.5), 9);
        Assert.Equal(9, PartLoadRule.Between(1.5, 9, 3), 9);
    }
}
