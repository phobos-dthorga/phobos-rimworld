using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The tank farm's TF9 (Framework 0.774.0; docs/development/tank-farm.md, card tf9-asphalt-user): a generator hall's day tank moves its asphalt into the hall's
/// fuel tank, counted by asphalt's energy, as far as the fuel tank has room.
/// </summary>
public class PipedFuelRuleTests
{
    /// <summary>A kilogram of asphalt, 40 MJ, in units of a hall's fuel tank, a litre of chemfuel's 34.2 MJ.</summary>
    static readonly double PerKilogram = FuelEnergyRule.UnitsPerItem(40, 34.2);

    [Fact]
    public void All_the_day_tank_holds_goes_in_while_there_is_room()
    {
        Assert.Equal(20, PipedFuelRule.Kilograms(20, 60, PerKilogram), 6);
    }

    [Fact]
    public void A_nearly_full_fuel_tank_takes_only_what_fills_it()
    {
        // Two units of room take about 1.7 kg of asphalt; the rest waits in the day tank.
        Assert.Equal(2 / PerKilogram, PipedFuelRule.Kilograms(40, 2, PerKilogram), 6);
        Assert.Equal(1.71, PipedFuelRule.Kilograms(40, 2, PerKilogram), 2);
        Assert.Equal(0, PipedFuelRule.Kilograms(40, 0, PerKilogram), 6);
    }

    [Fact]
    public void A_fuel_that_gives_nothing_moves_nothing()
    {
        Assert.Equal(0, PipedFuelRule.Kilograms(40, 60, 0), 6);
        Assert.Equal(0, PipedFuelRule.Kilograms(-1, 60, PerKilogram), 6);
    }

    [Fact]
    public void The_large_hall_burns_about_36_kg_a_day_at_full_load()
    {
        // 42 units of 34.2 MJ a day, from asphalt of 40 MJ a kilogram; a column at full firing makes 139 kg a day, enough for nearly four.
        double kilogramsPerDay = 42 / PerKilogram;
        Assert.Equal(35.9, kilogramsPerDay, 1);
        Assert.Equal(3.9, 139 / kilogramsPerDay, 1);
    }
}
