using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class TooBigForBayTests
{
    [Fact]
    public void TheGlobemasterIsTooBigAtTheDefault()
    {
        // The C-17's footprint is 11 by 29 cells.
        Assert.True(ReachRule.TooBigForBay(11, 29, 20));
        Assert.True(ReachRule.TooBigForBay(29, 11, 20));
    }

    [Fact]
    public void ATruckStillGoesToTheBay()
    {
        Assert.False(ReachRule.TooBigForBay(3, 7, 20));
        Assert.True(ReachRule.TooBigForBay(3, 20, 20));
    }

    [Fact]
    public void ZeroTurnsItOff()
    {
        Assert.False(ReachRule.TooBigForBay(11, 29, 0));
    }
}
