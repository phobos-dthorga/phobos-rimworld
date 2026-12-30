using System;
using System.Collections.Generic;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The tank farm's TF5 (Framework 0.744.0; docs/development/tank-farm.md): a store kept hot by its own heater, a silo that remembers which of its alike goods went
/// in, and a dry store's spill, which does not slow as it empties.
/// </summary>
public class AsphaltAndSiloTests
{
    static double K(double celsius) => PlantSpec.Kelvin(celsius);

    const double Held = 18.8e6, Loss = 12, Heater = 2000;

    [Fact]
    public void A_store_at_its_setting_is_held_there_on_what_its_lagging_loses()
    {
        double after = HeatedStoreRule.Step(K(150), K(20), Held, Heater, Loss, K(150), 3600, out double watts);
        Assert.Equal(K(150), after, 6);
        Assert.Equal(12 * 130, watts, 6);
        Assert.Equal(12 * 130, HeatedStoreRule.Wants(K(150), K(20), Heater, Loss, K(150)), 6);
        // Below its setting it asks for all its rating.
        Assert.Equal(Heater, HeatedStoreRule.Wants(K(120), K(20), Heater, Loss, K(150)), 6);
    }

    [Fact]
    public void One_long_look_and_many_short_ones_agree()
    {
        foreach ((double from, double rating) in new[] { (K(20), Heater), (K(150), 0.0), (K(160), Heater), (K(140), Heater) })
        {
            double once = HeatedStoreRule.Step(from, K(20), Held, rating, Loss, K(150), 50 * 3600, out double onceWatts);
            double many = from, drawn = 0;
            for (int i = 0; i < 200; i++)
            {
                many = HeatedStoreRule.Step(many, K(20), Held, rating, Loss, K(150), 50 * 3600 / 200.0, out double watts);
                drawn += watts / 200;
            }
            Assert.Equal(once, many, 6);
            // The thermostat holds within a twentieth of a kelvin, so the means differ by a hair of a watt.
            Assert.Equal(onceWatts, drawn, 1);
        }
    }

    /// <summary>A tank with a steam coil (Framework 0.1027.0; works-heat.md, HM111 and HM112).</summary>
    [Fact]
    public void A_store_asks_a_main_as_it_asks_its_heater_but_nothing_while_it_is_hotter_than_the_main_can_hold_it()
    {
        double held = HeatMainRule.Holds(K(130), K(150));
        Assert.Equal(Heater, HeatedStoreRule.AsksMain(K(20), K(20), Heater, Loss, held), 6);
        Assert.Equal(12 * 90, HeatedStoreRule.AsksMain(held, K(20), Heater, Loss, held), 6);
        Assert.Equal(0, HeatedStoreRule.AsksMain(K(110.1), K(20), Heater, Loss, held));
        Assert.Equal(0, HeatedStoreRule.AsksMain(K(150), K(20), Heater, Loss, held));
        // High steam can hold it at its own setting, and then it asks just what its heater would.
        held = HeatMainRule.Holds(K(250), K(150));
        foreach (double celsius in new[] { 20.0, 120, 150 }) Assert.Equal(HeatedStoreRule.Wants(K(celsius), K(20), Heater, Loss, K(150)), HeatedStoreRule.AsksMain(K(celsius), K(20), Heater, Loss, held));
        // In air as hot as that, holding it takes nothing.
        Assert.Equal(0, HeatedStoreRule.AsksMain(K(150), K(160), Heater, Loss, held));
        Assert.Equal(0, HeatedStoreRule.AsksMain(K(20), K(20), 0, Loss, held));
    }

    [Fact]
    public void Without_power_it_cools_towards_the_air_as_fast_as_the_hours_to_cool_say()
    {
        double hours = HeatedStoreRule.HoursToCool(K(150), K(100), K(20), Held, Loss);
        double after = HeatedStoreRule.Step(K(150), K(20), Held, 0, Loss, K(150), hours * 3600, out double watts);
        Assert.Equal(K(100), after, 6);
        Assert.Equal(0, watts);
        // Never below the air, and never cooled to a heat the air is above.
        Assert.True(HeatedStoreRule.Step(K(150), K(20), Held, 0, Loss, K(150), 1e9, out _) >= K(20) - 1e-6);
        Assert.True(double.IsPositiveInfinity(HeatedStoreRule.HoursToCool(K(150), K(10), K(20), Held, Loss)));
    }

    [Fact]
    public void Warming_from_cold_reaches_the_setting_when_the_hours_to_warm_say_and_is_then_held()
    {
        double hours = HeatedStoreRule.HoursToWarm(K(20), K(150), K(20), Held, Heater, Loss);
        double at = HeatedStoreRule.Step(K(20), K(20), Held, Heater, Loss, K(150), hours * 3600 * 0.999, out double watts);
        Assert.True(at < K(150) && at > K(149), "at " + at);
        Assert.Equal(Heater, watts, 6);
        // Past it, the thermostat holds the setting, and the heater's mean is between its rating and what holding takes.
        double held = HeatedStoreRule.Step(K(20), K(20), Held, Heater, Loss, K(150), hours * 3600 * 2, out watts);
        Assert.Equal(K(150), held, 6);
        Assert.InRange(watts, 12 * 130, Heater);
    }

    [Fact]
    public void In_bitter_cold_the_heater_keeps_only_what_its_rating_can()
    {
        // At -20 °C, 2 kW against 12 W a kelvin keeps 146.7 °C at most, short of its 150.
        double most = K(-20) + Heater / Loss;
        double after = HeatedStoreRule.Step(K(150), K(-20), Held, Heater, Loss, K(150), 1e9, out double watts);
        Assert.Equal(most, after, 3);
        Assert.Equal(Heater, watts, 6);
        Assert.True(double.IsPositiveInfinity(HeatedStoreRule.HoursToWarm(K(140), K(150), K(-20), Held, Heater, Loss)));
        Assert.True(double.IsPositiveInfinity(HeatedStoreRule.HoursToWarm(K(20), K(100), K(20), Held, 0, Loss)));
    }

    [Fact]
    public void What_comes_in_cold_is_mixed_in_by_its_heat()
    {
        Assert.Equal(K(85), HeatedStoreRule.Mix(K(150), 1000, 1000, K(20)), 9);
        Assert.Equal(K(150), HeatedStoreRule.Mix(K(150), 1000, 0, K(20)), 9);
        Assert.Equal(K(20), HeatedStoreRule.Mix(K(150), 0, 1000, K(20)), 9);
        Assert.True(HeatedStoreRule.Runs(K(100), K(100)));
        Assert.False(HeatedStoreRule.Runs(K(99.9), K(100)));
    }

    [Fact]
    public void Heating_figures_that_cannot_work_are_problems()
    {
        Assert.Null(HeatedStoreRule.Problem(new VesselSpec { store = true }));
        Assert.Null(HeatedStoreRule.Problem(new VesselSpec { store = true, heating = new HeatingSpec() }));
        Assert.NotNull(HeatedStoreRule.Problem(new VesselSpec { store = false, heating = new HeatingSpec() }));
        Assert.NotNull(HeatedStoreRule.Problem(new VesselSpec { store = true, heating = new HeatingSpec { kilowatts = 0 } }));
        Assert.NotNull(HeatedStoreRule.Problem(new VesselSpec { store = true, heating = new HeatingSpec { lossWattsPerKelvin = 0 } }));
        Assert.NotNull(HeatedStoreRule.Problem(new VesselSpec { store = true, heating = new HeatingSpec { flowsCelsius = 150 } }));
    }

    [Fact]
    public void The_shipped_asphalt_tank_holds_eight_tonnes_cools_in_about_nine_days_and_warms_in_about_twelve()
    {
        PlantRun tank = ShippedPlants.Make("PhobosPlant_AsphaltTank");
        HeatingSpec heating = tank.Spec.vessels[0].heating!;
        double full = tank.Put(0, tank.SubstanceOf("PhobosMatter_Residue"), 9000);
        Assert.InRange(full, 7980, 8000);
        double joules = tank.HeatHeld(0, K(150));
        Assert.InRange(joules, 18.5e6, 19.1e6);
        Assert.InRange(HeatedStoreRule.HoldingWatts(K(20), heating.lossWattsPerKelvin, K(heating.setCelsius)), 1500, 1600);
        Assert.InRange(K(-20) + heating.kilowatts * 1000 / heating.lossWattsPerKelvin, K(140), K(heating.setCelsius));
        double cool = HeatedStoreRule.HoursToCool(K(heating.setCelsius), K(heating.flowsCelsius), K(20), joules, heating.lossWattsPerKelvin);
        Assert.InRange(cool / 24, 8.5, 9.5);
        double warm = HeatedStoreRule.HoursToWarm(K(20), K(heating.flowsCelsius), K(20), tank.HeatHeld(0, K(60)), heating.kilowatts * 1000, heating.lossWattsPerKelvin);
        Assert.InRange(warm / 24, 11, 13);
        // Thick, so it leaks far slower than the fuel tank, and it never bursts.
        PlantRun fuel = ShippedPlants.Make("PhobosPlant_FuelTank");
        fuel.Put(0, fuel.SubstanceOf("PhobosMatter_Kerosene"), 9000);
        Assert.InRange(tank.LeakRate(0, 0.25), 7, 9);
        Assert.True(tank.LeakRate(0, 0.25) < fuel.LeakRate(0, 0.25) / 4);
        Assert.False(tank.Spec.vessels[0].breach!.bursts);
        Assert.Empty(PlantCheck.Problems(tank.Spec, name => ShippedPlants.Substances.GetValueOrDefault(name), name => ShippedPlants.Reactions.GetValueOrDefault(name)));
    }

    [Fact]
    public void A_bigger_heater_warms_the_shipped_asphalt_tank_sooner_and_holds_it_on_the_same_draw()
    {
        PlantRun tank = ShippedPlants.Make("PhobosPlant_AsphaltTank");
        HeatingSpec heating = tank.Spec.vessels[0].heating!;
        tank.Put(0, tank.SubstanceOf("PhobosMatter_Residue"), 9000);
        double joules = tank.HeatHeld(0, K(60));
        // The steps run from as built to the card's 10 kW, and never below as built.
        Assert.Equal(heating.kilowatts * 1000, HeatedStoreRule.HeaterWatts(heating.kilowatts, HeatedStoreRule.HeaterSteps[0]), 6);
        Assert.Equal(10000, HeatedStoreRule.HeaterWatts(heating.kilowatts, HeatedStoreRule.HeaterSteps[^1]), 6);
        Assert.Equal(heating.kilowatts * 1000, HeatedStoreRule.HeaterWatts(heating.kilowatts, 0.2), 6);
        double last = double.PositiveInfinity;
        foreach (float times in HeatedStoreRule.HeaterSteps)
        {
            double watts = HeatedStoreRule.HeaterWatts(heating.kilowatts, times);
            double warm = HeatedStoreRule.HoursToWarm(K(20), K(heating.flowsCelsius), K(20), joules, watts, heating.lossWattsPerKelvin);
            Assert.True(warm < last);
            last = warm;
            // Once at its setting, it asks only what the lagging loses, whatever its heater.
            Assert.Equal(HeatedStoreRule.HoldingWatts(K(20), heating.lossWattsPerKelvin, K(heating.setCelsius)),
                HeatedStoreRule.Wants(K(heating.setCelsius), K(20), watts, heating.lossWattsPerKelvin, K(heating.setCelsius)), 3);
        }
        // At 10 kW a full cold tank runs again in about two days, as the card said.
        Assert.InRange(last / 24, 1.5, 2.5);
    }

    [Fact]
    public void A_store_of_alike_goods_gives_back_the_one_that_went_in()
    {
        // Substances: 0 chalk, 1 quicklime. Goods: quicklime, limestone blocks, limestone chunks, marble blocks.
        var goods = new List<IReadOnlyList<int>> { new[] { 1 }, new[] { 0 }, new[] { 0 }, new[] { 0 } };
        double[] chalk = { 400, 0 };
        Assert.Equal(1, OneGoodRule.For(chalk, goods, 0.05));
        Assert.Equal(2, OneGoodRule.For(chalk, goods, 0.05, remembered: 2));
        Assert.Equal(3, OneGoodRule.For(chalk, goods, 0.05, remembered: 3));
        // A remembered good the store cannot be holding (quicklime, in a silo of chalk) is no answer.
        Assert.Equal(1, OneGoodRule.For(chalk, goods, 0.05, remembered: 0));
        // Empty, it is for any good, whatever was in it last.
        Assert.Equal(OneGoodRule.Any, OneGoodRule.For(new double[] { 0, 0 }, goods, 0.05, remembered: 2));
        Assert.Equal(0, OneGoodRule.For(new double[] { 0, 400 }, goods, 0.05, remembered: 2));
    }

    [Fact]
    public void A_dry_store_spills_as_fast_however_full_it_is()
    {
        Assert.Equal(20, StoreBreachRule.KilogramsPerHour(8000, 1, 0.5, 0.005, dry: true), 9);
        Assert.Equal(20, StoreBreachRule.KilogramsPerHour(2000, 0.25, 0.5, 0.005, dry: true), 9);
        Assert.Equal(0, StoreBreachRule.KilogramsPerHour(0, 0, 0.5, 0.005, dry: true));
        Assert.NotNull(StoreBreachRule.Problem(new VesselSpec { store = true, breach = new BreachSpec { kind = BreachKind.Vents, dry = true, fullPerHour = 0.1 } }));
        Assert.NotNull(StoreBreachRule.Problem(new VesselSpec { store = true, breach = new BreachSpec { dry = true, bursts = true, fullPerHour = 0.1, spill = "Filth_Dirt" } }));
    }

    [Fact]
    public void The_shipped_silo_holds_eight_tonnes_of_limestone_less_of_lime_and_urea_and_loses_none()
    {
        PlantRun silo = ShippedPlants.Make("PhobosPlant_BulkSilo");
        double stone = silo.Put(0, silo.SubstanceOf("PhobosMatter_Limestone"), 9000);
        Assert.InRange(stone, 7990, 8020);
        Assert.Equal(0, silo.Lose(240));
        Assert.Equal(0, silo.LeakRate(0, 0.5));
        double full = silo.LeakRate(0, 0.25);
        Assert.InRange(full, 19, 21);
        silo.Drain(0, stone * 0.75);
        Assert.Equal(full, silo.LeakRate(0, 0.25), 6);

        PlantRun lime = ShippedPlants.Make("PhobosPlant_BulkSilo");
        Assert.InRange(lime.Put(0, lime.SubstanceOf("PhobosMatter_Quicklime"), 9000), 4400, 4600);
        PlantRun urea = ShippedPlants.Make("PhobosPlant_BulkSilo");
        Assert.InRange(urea.Put(0, urea.SubstanceOf("PhobosMatter_Urea"), 9000), 4700, 4900);
        Assert.True(silo.Spec.vessels[0].breach!.dry);
        Assert.Empty(PlantCheck.Problems(silo.Spec, name => ShippedPlants.Substances.GetValueOrDefault(name), name => ShippedPlants.Reactions.GetValueOrDefault(name)));
    }
}
