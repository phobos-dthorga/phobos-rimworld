using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A town's kept motor pool (Framework 0.799.0, FA37 and FA46).</summary>
public class MotorPoolRuleTests
{
    const int Day = 60000;

    [Fact]
    public void Lost_vehicles_come_back_one_at_a_time()
    {
        Assert.Equal(0, MotorPoolRule.Back(3, 14 * Day, 15 * Day));
        Assert.Equal(1, MotorPoolRule.Back(3, 15 * Day, 15 * Day));
        Assert.Equal(2, MotorPoolRule.Back(3, 31 * Day, 15 * Day));
        Assert.Equal(3, MotorPoolRule.Back(3, 500 * Day, 15 * Day));
    }

    [Fact]
    public void Nothing_comes_back_with_nothing_missing_or_no_clock()
    {
        Assert.Equal(0, MotorPoolRule.Back(0, 100 * Day, 15 * Day));
        Assert.Equal(0, MotorPoolRule.Back(2, 100 * Day, 0));
        Assert.Equal(0, MotorPoolRule.Back(2, -5, 15 * Day));
    }

    /// <summary>Framework 0.856.0: a cheap truck's place takes no tank unless the budget has room for one.</summary>
    [Fact]
    public void A_new_kind_fits_the_room_the_old_one_leaves()
    {
        Assert.Equal(200.0, MotorPoolRule.Room(1000, 800, 200), 6);
        Assert.Equal(700.0, MotorPoolRule.Room(1000, 300, 200), 6);
        Assert.Equal(200.0, MotorPoolRule.Room(500, 800, 200), 6);
        Assert.Equal(0.0, MotorPoolRule.Room(0, 0, 0), 6);
    }

    [Fact]
    public void Aircraft_follow_the_people_up_to_a_limit()
    {
        Assert.Equal(0, MotorPoolRule.Aircraft(130, 400, 3));
        Assert.Equal(0, MotorPoolRule.Aircraft(399, 400, 3));
        Assert.Equal(1, MotorPoolRule.Aircraft(450, 400, 3));
        Assert.Equal(2, MotorPoolRule.Aircraft(1100, 400, 3));
        Assert.Equal(3, MotorPoolRule.Aircraft(4000, 400, 3));
        Assert.Equal(0, MotorPoolRule.Aircraft(4000, 0, 3));
    }

    [Fact]
    public void An_aircraft_strikes_half_as_far_as_it_flies()
    {
        Assert.Equal(50.0, MotorPoolRule.StrikeReach(100, 0), 6);
        Assert.Equal(20.0, MotorPoolRule.StrikeReach(100, 40), 6);
        Assert.Equal(0.0, MotorPoolRule.StrikeReach(0, 0), 6);
        Assert.True(MotorPoolRule.InReach(49, 50));
        Assert.False(MotorPoolRule.InReach(51, 50));
        Assert.False(MotorPoolRule.InReach(double.PositiveInfinity, 50));
    }
}
