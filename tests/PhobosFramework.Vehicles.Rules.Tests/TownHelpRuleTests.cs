using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class TownHelpRuleTests
{
    [Theory]
    [InlineData(0.5f, 75, 20f, 40)]   // as many whole things as the room takes
    [InlineData(0.5f, 30, 20f, 30)]   // never more than there are
    [InlineData(2f, 10, -5f, 0)]      // an overloaded vehicle takes nothing
    [InlineData(0f, 10, 0f, 10)]      // what weighs nothing always fits
    public void AStackGoesInAsFarAsItsRoomTakes(float massEach, int count, float room, int fits) =>
        Assert.Equal(fits, TownHelpRule.Fits(massEach, count, room));
}
