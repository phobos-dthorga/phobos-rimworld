using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>An aircraft bought whole and delivered (docs/development/vehicle-f35b.md, JK19 and JK23).</summary>
public class AircraftSaleRuleTests
{
    const long Day = 60000, Due = 5 * Day, Until = 20 * Day;

    [Fact]
    public void An_ally_asks_its_value_and_a_dealer_half_as_much_again()
    {
        Assert.Equal(18000, AircraftSaleRule.Price(18000, 1));
        Assert.Equal(27000, AircraftSaleRule.Price(18000, 1.5));
        Assert.Equal(12350, AircraftSaleRule.Price(8234, 1.5));
        Assert.Equal(0, AircraftSaleRule.Price(-5, 1));
        Assert.Equal(0, AircraftSaleRule.Price(double.NaN, 1));
    }

    [Theory]
    [InlineData(18000, 9000, 9000)]
    [InlineData(12345, 6173, 6172)]
    [InlineData(0, 0, 0)]
    public void Half_is_paid_now_and_the_rest_as_it_arrives(int price, int now, int then)
    {
        Assert.Equal(now, AircraftSaleRule.Deposit(price, 0.5));
        Assert.Equal(then, AircraftSaleRule.Balance(price, now));
    }

    /// <summary>The figure shown is the figure that comes: the same seller and season give the same hours, always within the range.</summary>
    [Fact]
    public void The_hours_follow_from_who_sells_it_and_stay_in_their_range()
    {
        for (int seed = -200; seed < 200; seed++)
        {
            double hours = AircraftSaleRule.Between(150, 600, seed);
            Assert.InRange(hours, 150, 600);
            Assert.Equal(hours, AircraftSaleRule.Between(150, 600, seed));
        }
        Assert.NotEqual(AircraftSaleRule.Between(150, 600, 7), AircraftSaleRule.Between(150, 600, 8));
        Assert.Equal(40, AircraftSaleRule.Between(40, 5, 3), 6);
    }

    [Fact]
    public void Its_hours_wear_it_and_never_right_out()
    {
        Assert.Equal(0, AircraftSaleRule.WornShare(0, 1000));
        Assert.Equal(0.3, AircraftSaleRule.WornShare(300, 1000), 6);
        Assert.Equal(AircraftSaleRule.MostWorn, AircraftSaleRule.WornShare(5000, 1000));
        Assert.Equal(0, AircraftSaleRule.WornShare(300, 0));
    }

    static DeliveryWait At(long now, bool enemies = false, bool danger = false, bool ground = true, bool silver = true) =>
        AircraftSaleRule.Waits(now, Due, Until, enemies, danger, ground, silver);

    [Fact]
    public void It_comes_when_due_with_ground_peace_and_silver()
    {
        Assert.Equal(DeliveryWait.Time, At(Due - 1, ground: false));
        Assert.Equal(DeliveryWait.None, At(Due));
        Assert.Equal(DeliveryWait.None, At(Until + Day));
    }

    [Fact]
    public void It_waits_for_one_thing_at_a_time_and_then_no_longer()
    {
        Assert.Equal(DeliveryWait.Danger, At(Due, danger: true, ground: false, silver: false));
        Assert.Equal(DeliveryWait.Ground, At(Due, ground: false, silver: false));
        Assert.Equal(DeliveryWait.Silver, At(Due, silver: false));
        Assert.Equal(DeliveryWait.TooLong, At(Until, silver: false));
        Assert.True(AircraftSaleRule.Off(At(Until, ground: false)));
        Assert.False(AircraftSaleRule.Off(At(Due, ground: false)));
    }

    [Fact]
    public void An_enemy_sends_nothing_even_before_its_day()
    {
        Assert.Equal(DeliveryWait.Enemies, At(0, enemies: true));
        Assert.True(AircraftSaleRule.Off(DeliveryWait.Enemies));
    }
}
