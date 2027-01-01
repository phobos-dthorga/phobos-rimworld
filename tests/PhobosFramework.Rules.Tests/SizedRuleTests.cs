using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Crushed stone in a store (docs/development/machines-and-chemistry/heavy-lifts.md, HM255).</summary>
public class SizedRuleTests
{
    [Fact]
    public void WhatIsUsedLeavesTheShareAsItWas()
    {
        SizedStock stock = default(SizedStock).With(300, false).With(600, true);
        Assert.Equal(2.0 / 3.0, stock.Share, 9);
        Assert.Equal(2.0 / 3.0, stock.At(90).Share, 9);
        Assert.Equal(default, stock.At(0));
    }

    [Fact]
    public void WhatCameByHandWasNotCrushed()
    {
        SizedStock stock = default(SizedStock).With(400, true).At(1000);
        Assert.Equal(0.4, stock.Share, 9);
        Assert.Equal(1000, stock.Held, 9);
    }

    [Fact]
    public void ItCountsFromHalfAndHoldsToFourTenths()
    {
        Assert.False(SizedRule.Counts(new SizedStock(49, 100), false));
        Assert.True(SizedRule.Counts(new SizedStock(50, 100), false));
        Assert.True(SizedRule.Counts(new SizedStock(41, 100), true));
        Assert.False(SizedRule.Counts(new SizedStock(39, 100), true));
        Assert.False(SizedRule.Counts(default, false));
    }
}
