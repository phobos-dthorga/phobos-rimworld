using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class ManyHandsRuleTests
{
    [Theory]
    [InlineData(1, 2)]
    [InlineData(6, 2)]
    [InlineData(7, 3)]
    [InlineData(15, 3)]
    [InlineData(16, 4)]
    [InlineData(60, 4)]
    public void TheNumberGoesBySize(int cells, int workers) => Assert.Equal(workers, ManyHandsRule.BySize(cells));

    [Fact]
    public void TheSettingMovesItBothWays()
    {
        Assert.Equal(5, ManyHandsRule.Workers(20, 1));
        Assert.Equal(2, ManyHandsRule.Workers(20, -2));
    }

    [Fact]
    public void NeverFewerThanOne() => Assert.Equal(1, ManyHandsRule.Workers(4, -3));
}
