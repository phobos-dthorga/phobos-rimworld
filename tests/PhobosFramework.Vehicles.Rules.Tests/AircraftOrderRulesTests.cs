using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class AircraftOrderRulesTests
{
    [Theory]
    [InlineData(0, true, 90)]
    [InlineData(0, false, 270)]
    [InlineData(270, true, 0)]
    [InlineData(90, false, 0)]
    [InlineData(45, true, 90)]
    [InlineData(45, false, 0)]
    [InlineData(315, true, 0)]
    [InlineData(-90, true, 0)]
    [InlineData(89.999, true, 180)]
    [InlineData(90.001, false, 0)]
    public void ATurnEndsAtTheNextOfTheFourHeadings(double from, bool clockwise, int expected) =>
        Assert.Equal(expected, SpotTurnRule.Next(from, clockwise));

    [Fact]
    public void ALongerAircraftTakesLongerToTurnAndAnEighthTakesHalf()
    {
        Assert.True(SpotTurnRule.Ticks(9, 90) > SpotTurnRule.Ticks(4, 90));
        Assert.Equal(SpotTurnRule.Ticks(8, 90) / 2, SpotTurnRule.Ticks(8, 45));
        Assert.Equal(SpotTurnRule.Ticks(8, 90), SpotTurnRule.Ticks(8, -90));
        Assert.True(SpotTurnRule.Ticks(0, 0) >= 1);
    }

    [Fact]
    public void ItRunsDryOnlyAfterItHeldRounds()
    {
        // Sent up empty: never dry.
        (bool held, bool dry) = DryWatchRule.Look(false, armed: true, rounds: false);
        Assert.False(held);
        Assert.False(dry);
        // Loaded, then fired out: dry, and still so until the caller has acted.
        (held, dry) = DryWatchRule.Look(held, armed: true, rounds: true);
        Assert.True(held);
        Assert.False(dry);
        (held, dry) = DryWatchRule.Look(held, armed: true, rounds: false);
        Assert.True(held);
        Assert.True(dry);
        // Its last weapon taken off: nothing to run dry.
        (held, dry) = DryWatchRule.Look(held, armed: false, rounds: false);
        Assert.False(held);
        Assert.False(dry);
    }
}
