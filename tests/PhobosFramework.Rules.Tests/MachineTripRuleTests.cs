using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

/// <summary>What trips a machine aboard a ship, and what a ramming takes from a tank (docs/development/secured-aboard.md, SA11 and SA13).</summary>
public class MachineTripRuleTests
{
    [Theory]
    [InlineData(59, 600, false)]
    [InlineData(60, 600, true)]
    [InlineData(400, 600, true)]
    [InlineData(10, 0, false)]
    public void One_blow_of_a_tenth_trips(double damage, double full, bool trips) => Assert.Equal(trips, MachineTripRule.ByBlow(damage, full));

    [Theory]
    [InlineData(4.9, false)]
    [InlineData(5, true)]
    [InlineData(30, true)]
    public void A_ramming_trips_from_five_g(double g, bool trips) => Assert.Equal(trips, MachineTripRule.ByRamming(g));

    [Theory]
    [InlineData(5, 1, 0)]
    [InlineData(3, 1, 0)]
    [InlineData(15, 1, 0.2)]
    [InlineData(15, 0.5, 0.1)]
    [InlineData(15, 0, 0)]
    [InlineData(15, 4, 0.2)]
    [InlineData(500, 1, 1)]
    public void A_full_tank_feels_it_most_and_an_empty_one_rides_it_out(double g, double full, double share) =>
        Assert.Equal(share, MachineTripRule.TankShare(g, full), 6);

    /// <summary>A tank leaks below half its hit points. A sound, brim-full one is holed by one ramming only at 30 g, which only a very hard one gives, close by.</summary>
    [Fact]
    public void One_ramming_holes_a_sound_tank_only_close_to_a_very_hard_one()
    {
        const double peak = 10, nearCells = 10, nearFactor = 3;
        Assert.True(MachineTripRule.TankShare(JoltRule.Ramming(peak, 0, nearCells, nearFactor), 1) >= 0.5);
        Assert.True(MachineTripRule.TankShare(JoltRule.Ramming(peak, 1, nearCells, nearFactor), 1) < 0.5);
        Assert.Equal(0.1, MachineTripRule.TankShare(JoltRule.Ramming(peak, 40, nearCells, nearFactor), 1), 6);
    }
}
