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

    [Theory]
    [InlineData(0f, 0.25f)]      // never less than a quarter hour
    [InlineData(100f, 0.25f)]
    [InlineData(1000f, 1f)]      // an hour a tonne
    [InlineData(2500f, 2.5f)]
    public void CargoTakesTimeByItsWeight(float kilograms, float hours) => Assert.Equal(hours, TownHelpRule.CargoHours(kilograms));

    [Theory]
    [InlineData(500f, 0.25f)]
    [InlineData(20000f, 2f)]     // ten tonnes an hour
    public void PumpingIsQuickerThanCarrying(float kilograms, float hours) => Assert.Equal(hours, TownHelpRule.PumpHours(kilograms));

    [Theory]
    [InlineData(100f, 100f, 0f, false)]     // just fits
    [InlineData(100f, 150f, 0f, true)]      // past its capacity
    [InlineData(100f, 150f, 60f, false)]    // what it gives makes the room
    [InlineData(-50f, 0f, 10f, false)]      // an overloaded vehicle may always give
    [InlineData(-50f, 10f, 20f, true)]      // but takes nothing while it stays overloaded
    public void AVehicleIsNeverLoadedPastItsCapacity(float room, float gains, float gives, bool overloads) =>
        Assert.Equal(overloads, TownHelpRule.Overloads(room, gains, gives));
}
