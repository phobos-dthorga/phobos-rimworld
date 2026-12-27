using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

public class QuietPlantRuleTests
{
    [Theory]
    [InlineData(1000, 1000, 1000, 4)]        // full, a day's charge: the share decides
    [InlineData(250, 1000, 1000, 1)]         // a quarter: just enough
    [InlineData(600, 600, 9600, 0.5)]        // full, and flat in an hour and a half: the hours decide
    [InlineData(100, 1000, 0, 0.4)]          // nearly flat is low, though nothing draws on it
    [InlineData(0, 0, 500, 0)]               // no battery to take over
    public void Her_reserve_is_the_worse_of_share_and_hours(double stored, double full, double draw, double expected) =>
        Assert.Equal(expected, QuietPlantRule.Reserve(stored, full, draw), 6);

    [Fact]
    public void With_no_battery_and_nothing_to_carry_the_generators_may_stop() =>
        Assert.False(QuietPlantRule.RunsOn(false, QuietPlantRule.Reserve(0, 0, 0)));

    [Theory]
    [InlineData(false, 1.0, false)]
    [InlineData(false, 0.99, true)]
    [InlineData(true, 1.0, true)]
    [InlineData(true, 2.0, true)]
    [InlineData(true, 2.01, false)]
    public void They_run_on_when_it_is_low_and_stop_again_only_well_past_it(bool was, double reserve, bool runs) =>
        Assert.Equal(runs, QuietPlantRule.RunsOn(was, reserve));

    /// <summary>The order never flattens a battery: whatever the bank and the draw, looked at every 250 ticks, the generators are back long before it is
    /// empty, and they do not start and stop more often than the charge between the two marks allows.</summary>
    [Theory]
    [InlineData(600, 500, 5000)]
    [InlineData(600, 4800, 5000)]
    [InlineData(2400, 3000, 5000)]
    [InlineData(12000, 9000, 12000)]
    public void The_order_never_flattens_a_battery(double full, double draw, double made)
    {
        double stored = full, lowest = full;
        bool runsOn = false;
        int changes = 0;
        const double lookHours = 0.1;
        for (int look = 0; look < 2400; look++)
        {
            bool now = QuietPlantRule.RunsOn(runsOn, QuietPlantRule.Reserve(stored, full, draw));
            if (now != runsOn) changes++;
            runsOn = now;
            stored = System.Math.Min(full, System.Math.Max(0, stored + ((runsOn ? made : 0) - draw) * lookHours / 24.0));
            lowest = System.Math.Min(lowest, stored);
        }
        Assert.True(lowest > 0.2 * full, $"fell to {lowest:0} of {full:0}");
        Assert.True(changes <= 240 / QuietPlantRule.LeastHours, $"{changes} changes in ten days");
    }

    [Theory]
    [InlineData(true, false, true, true, true, PlantHold.NoAir)]      // no order lights a fire with no air
    [InlineData(true, true, true, false, false, PlantHold.Quiet)]
    [InlineData(true, true, true, false, true, PlantHold.Runs)]       // her charge is low
    [InlineData(true, true, true, true, false, PlantHold.Runs)]       // switched on by hand
    [InlineData(false, false, true, false, false, PlantHold.Quiet)]   // a press needs no air
    [InlineData(true, true, false, false, false, PlantHold.Runs)]
    public void Air_comes_first_then_the_order(bool burns, bool breathes, bool quiet, bool crews, bool runsOn, PlantHold expected) =>
        Assert.Equal(expected, QuietPlantRule.Hold(burns, breathes, quiet, crews, runsOn));
}
