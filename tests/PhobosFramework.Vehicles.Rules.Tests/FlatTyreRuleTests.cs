using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class FlatTyreRuleTests
{
    [Fact]
    public void NoFlatsNoDrag() => Assert.Equal(1, FlatTyreRule.RollingFactor(0, FlatTyreRule.FlatDrag));

    [Fact]
    public void AllFlatsRollAtThreeTimes() => Assert.Equal(3, FlatTyreRule.RollingFactor(1, FlatTyreRule.FlatDrag), 6);

    [Fact]
    public void RunFlatsDragFarLess()
    {
        // The run-flats' 0.4 (the knock-out rules'): half the wheels flat roll at 1.2 times, against 2 times on plain tyres.
        Assert.Equal(1.2, FlatTyreRule.RollingFactor(0.5, 0.4), 6);
        Assert.Equal(2, FlatTyreRule.RollingFactor(0.5, FlatTyreRule.FlatDrag), 6);
    }

    [Fact]
    public void AShareBeyondOneCountsAsOne() => Assert.Equal(3, FlatTyreRule.RollingFactor(1.5, FlatTyreRule.FlatDrag), 6);
}
