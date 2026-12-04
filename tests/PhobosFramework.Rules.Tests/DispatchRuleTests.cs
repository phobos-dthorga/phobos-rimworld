using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class DispatchRuleTests
{
    [Fact]
    public void AValueBuysTheNearestWholeNumber()
    {
        Assert.Equal(33, DispatchRule.CountFor(800, 24));
        Assert.Equal(44, DispatchRule.CountFor(800, 18));
    }

    [Fact]
    public void AThingDearerThanTheValueStillComesOnce() => Assert.Equal(1, DispatchRule.CountFor(100, 900));

    [Fact]
    public void AWorthlessThingDoesNotComeWithoutEnd() => Assert.Equal(8000, DispatchRule.CountFor(800, 0));

    [Fact]
    public void TheyWaitTwoDaysAndNoLonger()
    {
        Assert.False(DispatchRule.GivesUp(-1, 10_000_000));
        Assert.False(DispatchRule.GivesUp(1000, 1000 + DispatchRule.PatienceTicks - 1));
        Assert.True(DispatchRule.GivesUp(1000, 1000 + DispatchRule.PatienceTicks));
    }
}
