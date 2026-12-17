using System;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class WarheadRuleTests
{
    [Fact]
    public void EveryBombletFallsInsideTheRing()
    {
        var spread = WarheadRule.Spread(24, 18).ToList();
        Assert.Equal(24, spread.Count);
        Assert.All(spread, p => Assert.True(Math.Sqrt(p.X * p.X + p.Z * p.Z) <= 18 + 1e-9));
    }

    [Fact]
    public void ThePatternIsTheSameEveryTime()
    {
        Assert.Equal(WarheadRule.Spread(12, 10).ToList(), WarheadRule.Spread(12, 10).ToList());
    }

    [Fact]
    public void NoTwoFallTooClose()
    {
        // Spread evenly: for 24 over a ring of 18 cells, no two within 3 cells (the ring's area shared out is about 6 cells across each).
        var spread = WarheadRule.Spread(24, 18).ToList();
        for (int i = 0; i < spread.Count; i++)
            for (int j = i + 1; j < spread.Count; j++)
                Assert.True(Math.Sqrt(Math.Pow(spread[i].X - spread[j].X, 2) + Math.Pow(spread[i].Z - spread[j].Z, 2)) > 3);
    }

    [Fact]
    public void NothingForNoneOrNoRing()
    {
        Assert.Empty(WarheadRule.Spread(0, 10));
        Assert.Empty(WarheadRule.Spread(10, 0));
    }
}
