using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class CarriedBatteryRuleTests
{
    [Fact]
    public void UseDrainsAtItsHoursAndStopsAtNought()
    {
        // A day and a half from full to flat: twelve hours is a third.
        Assert.Equal(2.0 / 3.0, CarriedBatteryRule.Used(1, 12, 36), 9);
        Assert.Equal(0, CarriedBatteryRule.Used(0.1, 12, 36), 9);
        Assert.Equal(0.5, CarriedBatteryRule.Used(0.5, 0, 36), 9);
        Assert.Equal(0.5, CarriedBatteryRule.Used(0.5, 5, 0), 9);
    }

    [Fact]
    public void ChargingFillsAtItsHoursAndStopsAtWhole()
    {
        Assert.Equal(0.5, CarriedBatteryRule.Charged(0, 2, 4), 9);
        Assert.Equal(1, CarriedBatteryRule.Charged(0.9, 4, 4), 9);
        Assert.Equal(0.3, CarriedBatteryRule.Charged(0.3, -1, 4), 9);
    }

    [Fact]
    public void ItWarnsAboveTheFloorAndNeverRunsBelowIt()
    {
        Assert.True(CarriedBatteryRule.MayRun(0.06, 0.05));
        Assert.False(CarriedBatteryRule.MayRun(0.05, 0.05));
        Assert.True(CarriedBatteryRule.Warns(0.2, 0.2, 0.05));
        Assert.False(CarriedBatteryRule.Warns(0.21, 0.2, 0.05));
        // At the floor it is shut, not warning.
        Assert.False(CarriedBatteryRule.Warns(0.05, 0.2, 0.05));
    }

    [Fact]
    public void HoursLeftCountToTheFloor()
    {
        Assert.Equal(36 * 0.95, CarriedBatteryRule.HoursLeft(1, 0.05, 36), 9);
        Assert.Equal(0, CarriedBatteryRule.HoursLeft(0.04, 0.05, 36), 9);
        Assert.Equal(0, CarriedBatteryRule.HoursLeft(double.NaN, 0.05, 36), 9);
    }
}
