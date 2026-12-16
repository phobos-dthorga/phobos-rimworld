using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class PlantSumsRuleTests
{
    static List<SpellHour> Hours(int count, double glow = 0.0, double temperature = 20.0) =>
        Enumerable.Range(0, count).Select(i => new SpellHour(temperature, glow, (i % 24) / 24.0)).ToList();

    [Fact]
    public void AGeneratorRunsUntilItsFuelIsGoneThenTheNetFails()
    {
        // 1,000 W generator with 10 units at 1 an hour, a 500 W draw, no batteries: powered ten hours, then not.
        var net = new PlantNet(new[] { new PlantSource(1000, FuelHeld: 10, FuelPerHour: 1) }, 500, 0, 0);
        NetRun run = PlantSumsRule.Run(net, Hours(24));
        Assert.Equal(10.0, run.PoweredHours, 6);
        Assert.Equal(10.0, run.FailedAfterHours);
        Assert.Equal(0.0, run.FuelLeft[0], 6);
    }

    [Fact]
    public void BatteriesCarryTheNetPastTheLastFuel()
    {
        // As above, with 2,000 Wd of batteries already full: 500 W draws 2,000 Wd in 96 hours.
        var net = new PlantNet(new[] { new PlantSource(1000, FuelHeld: 10, FuelPerHour: 1) }, 500, 2000, 2000);
        NetRun run = PlantSumsRule.Run(net, Hours(48));
        Assert.Equal(48.0, run.PoweredHours, 6);
        Assert.Null(run.FailedAfterHours);
        Assert.Equal(2000 - 38 * 500 / 24.0, run.StoredAfter, 3);
    }

    [Fact]
    public void SurplusChargesAtTheBatteriesEfficiencyAndNeverPastFull()
    {
        var net = new PlantNet(new[] { new PlantSource(600) }, 0, 0, 10);
        NetRun run = PlantSumsRule.Run(net, Hours(1));
        Assert.Equal(10.0, run.StoredAfter, 6);
        var slow = new PlantNet(new[] { new PlantSource(240) }, 0, 0, 100);
        Assert.Equal(240 / 24.0 * 0.5, PlantSumsRule.Run(slow, Hours(1)).StoredAfter, 6);
    }

    [Fact]
    public void ASunSourceFollowsEachHoursLightAndANetComesBackAtDawn()
    {
        var net = new PlantNet(new[] { new PlantSource(0, SunWatts: 1700) }, 500, 0, 0);
        var hours = new List<SpellHour> { new(20, 1.0, 0.5), new(20, 0.0, 0.9), new(20, 1.0, 0.5) };
        NetRun run = PlantSumsRule.Run(net, hours);
        Assert.Equal(new[] { true, false, true }, run.Powered);
        Assert.Equal(2.0, run.PoweredHours, 6);
        Assert.Equal(1.0, run.FailedAfterHours);
    }

    [Fact]
    public void ANetWithNoDrawIsNeverOutOfPower() =>
        Assert.Equal(5.0, PlantSumsRule.Run(new PlantNet(new PlantSource[0], 0, 0, 0), Hours(5)).PoweredHours, 6);

    [Fact]
    public void RoomsJoinIntoOnePlant()
    {
        PlantNet joined = PlantSumsRule.Join(new[]
        {
            new PlantNet(new[] { new PlantSource(1000) }, 200, 10, 20, 0.5),
            new PlantNet(new PlantSource[0], 300, 5, 5, 0.9),
        });
        Assert.Single(joined.Sources);
        Assert.Equal(500, joined.DrawWatts);
        Assert.Equal(15, joined.StoredWattDays);
        Assert.Equal(25, joined.StoredMaxWattDays);
        Assert.Equal(0.5, joined.ChargeEfficiency);
    }

    [Fact]
    public void ARoomHoldsItsAirWhilePoweredAndDriftsAfter()
    {
        List<SpellHour> hours = Hours(48, temperature: 20);
        var powered = Enumerable.Repeat(true, 48).ToList();
        // A freezer at -5 °C with power throughout: nothing rots.
        Assert.Equal(0.0, PlantSumsRule.RoomRotHours(-5, powered, hours, RoomSpoilRule.DefaultDriftHours), 6);
        // Power gone from the first hour: it drifts to 20 °C and rots most of the spell at full speed.
        var none = Enumerable.Repeat(false, 48).ToList();
        double rot = PlantSumsRule.RoomRotHours(-5, none, hours, RoomSpoilRule.DefaultDriftHours);
        Assert.InRange(rot, 30.0, 47.0);
    }

    [Fact]
    public void ChargeAndFuelLastByTheirRates()
    {
        Assert.Equal(24.0, PlantSumsRule.ChargeHours(1000, 1500, 500), 6);
        Assert.True(double.IsPositiveInfinity(PlantSumsRule.ChargeHours(1000, 400, 500)));
        Assert.Equal(5.0, PlantSumsRule.FuelHours(new PlantSource(1000, 10, 2)), 6);
        Assert.True(double.IsPositiveInfinity(PlantSumsRule.FuelHours(new PlantSource(1000))));
    }

    [Fact]
    public void APatrolEndsWithItsShortestStock()
    {
        (double? days, PatrolLimit limit) = PlantSumsRule.DaysLeft(new (PatrolLimit, double?)[]
        {
            (PatrolLimit.Food, 70), (PatrolLimit.Water, null), (PatrolLimit.Fuel, 12.5), (PatrolLimit.Oxygen, double.PositiveInfinity),
        });
        Assert.Equal(12.5, days);
        Assert.Equal(PatrolLimit.Fuel, limit);
        Assert.Equal((null, PatrolLimit.None), PlantSumsRule.DaysLeft(new (PatrolLimit, double?)[] { (PatrolLimit.Food, null) }));
    }
}
