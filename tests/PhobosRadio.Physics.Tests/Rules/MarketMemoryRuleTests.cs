using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class MarketMemoryRuleTests
{
    [Fact]
    public void ATownIsShortOnceOrdersTakeTheShare()
    {
        Assert.True(MarketMemoryRule.Short(75, 100, 0.75f));
        Assert.False(MarketMemoryRule.Short(74, 100, 0.75f));
        // Nothing held, nothing ordered, or no share: never short.
        Assert.False(MarketMemoryRule.Short(10, 0, 0.75f));
        Assert.False(MarketMemoryRule.Short(0, 100, 0.75f));
        Assert.False(MarketMemoryRule.Short(100, 100, 0f));
    }

    [Fact]
    public void NeighboursRiseOncePerShortTownUpToTheMost()
    {
        Assert.Equal(1f, MarketMemoryRule.NeighbourFactor(0, 0.1f, 0.2f));
        Assert.Equal(1.1f, MarketMemoryRule.NeighbourFactor(1, 0.1f, 0.2f), 5);
        Assert.Equal(1.2f, MarketMemoryRule.NeighbourFactor(2, 0.1f, 0.2f), 5);
        Assert.Equal(1.2f, MarketMemoryRule.NeighbourFactor(5, 0.1f, 0.2f), 5);
        Assert.Equal(1f, MarketMemoryRule.NeighbourFactor(3, 0f, 0.2f));
    }

    [Fact]
    public void RegularsAndTheirDiscount()
    {
        Assert.True(MarketMemoryRule.Regular(3, 3));
        Assert.False(MarketMemoryRule.Regular(2, 3));
        Assert.False(MarketMemoryRule.Regular(10, 0));
        Assert.Equal(0.95f, MarketMemoryRule.RegularFactor(0.05f), 5);
        Assert.Equal(1f, MarketMemoryRule.RegularFactor(-1f));
        Assert.Equal(0f, MarketMemoryRule.RegularFactor(2f));
    }
}
