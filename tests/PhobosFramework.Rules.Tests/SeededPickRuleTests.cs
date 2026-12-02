using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class SeededPickRuleTests
{
    [Fact]
    public void TheSameSeedChoosesTheSame() =>
        Assert.Equal(SeededPickRule.Weighted(77, new[] { 1.0, 2, 3, 4 }, 3), SeededPickRule.Weighted(77, new[] { 1.0, 2, 3, 4 }, 3));

    [Fact]
    public void NothingIsChosenTwiceAndNothingWithoutWeight()
    {
        for (int seed = 0; seed < 500; seed++)
        {
            var chosen = SeededPickRule.Weighted(seed, new[] { 1.0, 0, 3, -2, 1 }, 5);
            Assert.Equal(3, chosen.Count);
            Assert.Equal(3, chosen.Distinct().Count());
            Assert.DoesNotContain(1, chosen);
            Assert.DoesNotContain(3, chosen);
        }
    }

    [Fact]
    public void MoreWeightIsChosenMoreOften()
    {
        int heavy = Enumerable.Range(0, 4000).Count(seed => SeededPickRule.Weighted(seed, new[] { 1.0, 3 }, 1)[0] == 1);
        Assert.InRange(heavy, 2800, 3200);
    }

    [Fact]
    public void AnEmptyListGivesNothing() => Assert.Empty(SeededPickRule.Weighted(1, new double[0], 2));

    [Fact]
    public void OneOfAFewIsSpreadAcrossThem()
    {
        var counts = Enumerable.Range(0, 3000).GroupBy(quadrum => SeededPickRule.One(12345, quadrum, 3)).ToDictionary(group => group.Key, group => group.Count());
        Assert.Equal(3, counts.Count);
        Assert.All(counts.Values, count => Assert.InRange(count, 850, 1150));
    }
}
