using System.Collections.Generic;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The tank farm's rules (Framework 0.741.0; docs/development/tank-farm.md, TF2): the hatch both ways, one good at a time, and boil-off.</summary>
public class TankFarmTests
{
    [Fact]
    public void Haulers_bring_only_what_lies_beyond_the_count_left_out_and_only_up_to_the_fill_level()
    {
        // 8,000 kg tank holding 2,000: under a fill-to of 50 % there is room for 2,000 more.
        Assert.Equal(75, TwoWayHatchRule.ToBring(2000, 6000, 1, 0.5, outside: 100, keepOut: 25, forced: false));
        Assert.Equal(0, TwoWayHatchRule.ToBring(2000, 6000, 1, 0.5, outside: 25, keepOut: 25, forced: false));
        Assert.Equal(0, TwoWayHatchRule.ToBring(4000, 4000, 1, 0.5, outside: 500, keepOut: 25, forced: false));
        Assert.Equal(10, TwoWayHatchRule.ToBring(3990, 4010, 1, 0.5, outside: 500, keepOut: 25, forced: false));
        // By hand: to the top, and what is left out too.
        Assert.Equal(25, TwoWayHatchRule.ToBring(4000, 4000, 1, 0.5, outside: 25, keepOut: 25, forced: true));
    }

    [Fact]
    public void Haulers_take_out_only_what_the_colony_is_short_of_and_never_below_the_kept_level()
    {
        Assert.Equal(15, TwoWayHatchRule.ToGive(5000, 3000, 1, 0.25, outside: 10, keepOut: 25, forced: false));
        Assert.Equal(0, TwoWayHatchRule.ToGive(5000, 3000, 1, 0.25, outside: 25, keepOut: 25, forced: false));
        Assert.Equal(0, TwoWayHatchRule.ToGive(2000, 6000, 1, 0.25, outside: 0, keepOut: 25, forced: false));
        Assert.Equal(5, TwoWayHatchRule.ToGive(2005, 5995, 1, 0.25, outside: 0, keepOut: 25, forced: false));
        // Chemfuel at 0.8 kg a unit: 4 kg above the level is 5 units.
        Assert.Equal(5, TwoWayHatchRule.ToGive(2004, 5996, 0.8, 0.25, outside: 0, keepOut: 25, forced: false));
        Assert.Equal(2000, TwoWayHatchRule.ToGive(2000, 6000, 1, 0.25, outside: 900, keepOut: 25, forced: true));
    }

    [Theory]
    [InlineData(0.25, 0.5, 0, 25)]
    [InlineData(1.0, 0.0, 0, 0)]
    [InlineData(0.5, 0.5, 25, 25)]
    [InlineData(0.75, 0.1, 150, 75)]
    public void Goods_are_never_carried_in_and_straight_back_out(double fillTo, double keepAtLeast, int keepOut, int outsideStart)
    {
        // Whatever the levels and whatever lies about, the hatch never wants both at once.
        for (double held = 0; held <= 8000; held += 250)
        {
            for (int outside = outsideStart; outside < outsideStart + 400; outside += 7)
            {
                bool bring = TwoWayHatchRule.ToBring(held, 8000 - held, 1, fillTo, outside, keepOut, false) > 0;
                bool give = TwoWayHatchRule.ToGive(held, 8000 - held, 1, keepAtLeast, outside, keepOut, false) > 0;
                Assert.False(bring && give, "held " + held + ", outside " + outside);
            }
        }
    }

    [Fact]
    public void A_store_is_for_the_narrowest_good_that_covers_all_it_holds()
    {
        // Substances: 0 kerosene, 1 naphtha, 2 heavy cut. Goods: rocket kerosene, chemfuel.
        var goods = new List<IReadOnlyList<int>> { new[] { 0 }, new[] { 1, 0, 2 } };
        Assert.Equal(OneGoodRule.Any, OneGoodRule.For(new double[] { 0, 0, 0.01 }, goods, 0.05));
        Assert.Equal(0, OneGoodRule.For(new double[] { 400, 0, 0 }, goods, 0.05));
        Assert.Equal(1, OneGoodRule.For(new double[] { 400, 300, 100 }, goods, 0.05));
        Assert.Equal(1, OneGoodRule.For(new double[] { 400, 0.01, 100 }, goods, 0.05));
        Assert.Equal(OneGoodRule.None, OneGoodRule.For(new double[] { 0, 0, 100 }, new List<IReadOnlyList<int>> { new[] { 0 } }, 0.05));
        Assert.True(OneGoodRule.Allows(OneGoodRule.Any, 1));
        Assert.False(OneGoodRule.Allows(0, 1));
        Assert.False(OneGoodRule.Allows(OneGoodRule.None, 0));
    }

    [Fact]
    public void Boil_off_compounds_so_two_half_days_lose_what_one_day_does()
    {
        Assert.Equal(0.002, StoreLossRule.Share(0.002, 24), 9);
        double halves = 1 - (1 - StoreLossRule.Share(0.002, 12)) * (1 - StoreLossRule.Share(0.002, 12));
        Assert.Equal(StoreLossRule.Share(0.002, 24), halves, 12);
        Assert.Equal(0, StoreLossRule.Share(0, 24));
        Assert.Equal(0, StoreLossRule.Share(0.002, 0));
    }

    [Fact]
    public void A_store_leaks_only_below_its_share_of_hit_points_and_more_the_more_it_is_holed()
    {
        Assert.Equal(0, StoreBreachRule.Holed(1, 0.5));
        Assert.Equal(0, StoreBreachRule.Holed(0.5, 0.5));
        Assert.Equal(0.5, StoreBreachRule.Holed(0.25, 0.5), 9);
        Assert.Equal(1, StoreBreachRule.Holed(0, 0.5));
        Assert.Equal(0, StoreBreachRule.Holed(0.1, 0));
    }

    [Fact]
    public void A_leak_follows_the_square_root_of_how_full_the_store_is()
    {
        // 8,000 kg full, 1 % an hour at no hit points: half holed and full, 40 kg an hour.
        Assert.Equal(40, StoreBreachRule.KilogramsPerHour(8000, 1, 0.5, 0.01), 9);
        // A quarter full (2,000 kg) loses half as fast as full, not a quarter: the head over the hole is what drives it.
        Assert.Equal(20, StoreBreachRule.KilogramsPerHour(2000, 0.25, 0.5, 0.01), 9);
        Assert.Equal(0, StoreBreachRule.KilogramsPerHour(0, 0, 0.5, 0.01));
        Assert.Equal(0, StoreBreachRule.KilogramsPerHour(8000, 1, 0, 0.01));
    }

    [Fact]
    public void A_spill_makes_whole_puddles_and_carries_the_rest()
    {
        Assert.Equal(2, StoreBreachRule.Puddles(25, 10, out double over));
        Assert.Equal(5, over, 9);
        Assert.Equal(0, StoreBreachRule.Puddles(9.9, 10, out over));
        Assert.Equal(9.9, over, 9);
        Assert.Equal(1, StoreBreachRule.Puddles(10, 10, out over));
    }

    [Fact]
    public void A_burst_grows_with_the_cube_root_of_what_was_held_and_a_vent_never_bursts()
    {
        var fuel = new BreachSpec { kind = BreachKind.Spills, bursts = true, burstKilograms = 8000, burstRadius = 9, burstMost = 9 };
        Assert.Equal(9, StoreBreachRule.BurstRadius(8000, fuel), 4);
        Assert.Equal(4.5, StoreBreachRule.BurstRadius(1000, fuel), 4);
        Assert.Equal(0, StoreBreachRule.BurstRadius(0, fuel));
        var cold = new BreachSpec { kind = BreachKind.Vents, fireKilograms = 1000, fireRadius = 4, fireMost = 8, fireGrowthPerTonne = 0.5 };
        Assert.Equal(0, StoreBreachRule.BurstRadius(8000, cold));
        Assert.Equal(8, StoreBreachRule.FireRadius(8000, cold), 4);
        Assert.Equal(0.05, StoreBreachRule.FireGrowth(1000, 0.1, cold), 9);
        Assert.Equal(0, StoreBreachRule.FireRadius(1000, fuel));
        Assert.Equal(0, StoreBreachRule.FireGrowth(1000, 0.1, fuel));
    }

    [Fact]
    public void Breach_figures_that_cannot_work_are_problems()
    {
        Assert.Null(StoreBreachRule.Problem(new VesselSpec { store = true }));
        Assert.NotNull(StoreBreachRule.Problem(new VesselSpec { store = false, breach = new BreachSpec { fullPerHour = 0.01, spill = "Filth_Fuel" } }));
        Assert.NotNull(StoreBreachRule.Problem(new VesselSpec { store = true, breach = new BreachSpec { fullPerHour = 0, spill = "Filth_Fuel" } }));
        Assert.NotNull(StoreBreachRule.Problem(new VesselSpec { store = true, breach = new BreachSpec { fullPerHour = 0.01 } }));
        Assert.NotNull(StoreBreachRule.Problem(new VesselSpec { store = true, breach = new BreachSpec { kind = BreachKind.Vents, fullPerHour = 0.2, bursts = true } }));
    }

    [Fact]
    public void The_shipped_fuel_tank_leaks_kerosene_below_half_and_the_cold_sphere_vents_far_faster()
    {
        PlantRun tank = ShippedPlants.Make("PhobosPlant_FuelTank");
        int kerosene = tank.SubstanceOf("PhobosMatter_Kerosene");
        double full = tank.Put(0, kerosene, 9000);
        Assert.Equal(0, tank.LeakRate(0, 0.5));
        double rate = tank.LeakRate(0, 0.25);
        // Half holed, about full: 1 % of a full tank an hour, halved.
        Assert.InRange(rate, 35, 45);
        Assert.Equal(rate, tank.Drain(0, rate), 6);
        Assert.Equal(full - rate, tank.Held(0), 6);
        Assert.True(tank.Spec.vessels[0].breach!.bursts);

        PlantRun sphere = ShippedPlants.Make("PhobosPlant_ColdSphere");
        sphere.Put(0, sphere.SubstanceOf("PhobosMatter_LiquidOxygen"), 9000);
        double vent = sphere.LeakRate(0, 0.25);
        Assert.True(vent > rate * 10, "the sphere vents " + vent + " kg an hour, the tank leaks " + rate);
        Assert.Equal(BreachKind.Vents, sphere.Spec.vessels[0].breach!.kind);
        Assert.False(sphere.Spec.vessels[0].breach!.bursts);
        Assert.Empty(PlantCheck.Problems(tank.Spec, name => ShippedPlants.Substances.GetValueOrDefault(name), name => ShippedPlants.Reactions.GetValueOrDefault(name)));
        Assert.Empty(PlantCheck.Problems(sphere.Spec, name => ShippedPlants.Substances.GetValueOrDefault(name), name => ShippedPlants.Reactions.GetValueOrDefault(name)));
    }

    [Fact]
    public void A_cold_sphere_is_kept_for_oxygen_until_the_player_says_ammonia_and_only_its_oxygen_feeds_fires()
    {
        PlantRun sphere = ShippedPlants.Make("PhobosPlant_ColdSphere");
        string[] oxygen = { "PhobosMatter_LiquidOxygen" }, ammonia = { "PhobosMatter_LiquidAmmonia" };
        // A sphere from an older save has no such line in it, and stays an oxygen sphere.
        PlantRecord.Read(sphere, new[] { "vessel cold kelvin 288 PhobosMatter_LiquidOxygen 1000" });
        Assert.True(sphere.MayBeGiven("cold", oxygen));
        Assert.False(sphere.MayBeGiven("cold", ammonia));
        Assert.Equal(1, sphere.FeedsFires(0), 9);

        int control = sphere.Spec.Control("keeps");
        sphere.Choose(control, sphere.Spec.controls[control].options.FindIndex(option => option.key == "ammonia"));
        Assert.False(sphere.MayBeGiven("cold", oxygen));
        Assert.True(sphere.MayBeGiven("cold", ammonia));
        // The choice moves nothing by itself, and is saved.
        Assert.Equal(1000, sphere.VesselOf("cold").Moles[sphere.SubstanceOf("PhobosMatter_LiquidOxygen")], 9);
        PlantRun loaded = ShippedPlants.Make("PhobosPlant_ColdSphere");
        PlantRecord.Read(loaded, PlantRecord.Write(sphere));
        Assert.True(loaded.MayBeGiven("cold", ammonia));

        PlantRun full = ShippedPlants.Make("PhobosPlant_ColdSphere");
        Assert.Equal(0, full.FeedsFires(0));
        full.Put(0, full.SubstanceOf("PhobosMatter_LiquidAmmonia"), 4000);
        Assert.Equal(0, full.FeedsFires(0));
        Assert.True(full.LeakRate(0, 0.25) > 0);
        // A store no control keeps takes whatever it knows.
        Assert.True(ShippedPlants.Make("PhobosPlant_FuelTank").MayBeGiven("fuel", oxygen));
    }

    [Fact]
    public void Poisonous_gas_goes_by_the_kilograms_let_out_alone()
    {
        Assert.Equal(10, ToxicReleaseRule.Cells(50, 5), 9);
        Assert.Equal(0, ToxicReleaseRule.Cells(50, 0));
        Assert.Equal(0, ToxicReleaseRule.Cells(-1, 5));
        Assert.Equal(2, ToxicReleaseRule.Radius(4 * System.Math.PI), 9);
        Assert.Equal(0, ToxicReleaseRule.Radius(0));
    }

    [Fact]
    public void A_nearly_empty_sphere_of_ammonia_still_fills_the_urea_works()
    {
        PlantRun converter = ShippedPlants.Make("PhobosPlant_AmmoniaConverter"), urea = ShippedPlants.Make("PhobosPlant_UreaWorks"), sphere = ShippedPlants.Make("PhobosPlant_ColdSphere");
        ProcessVessel outlet = converter.VesselOf("ammonia"), inlet = urea.VesselOf("ammonia"), cold = sphere.VesselOf("cold");
        outlet.Moles[converter.SubstanceOf("PhobosMatter_LiquidAmmonia")] = 700;
        // What is made reaches the works and the sphere.
        PipeRunRule.Share(new[] { (outlet, PortRole.Gives), (cold, PortRole.Holds) }, null, null, true);
        Assert.True(cold.AllMoles() > 690, "the sphere took " + cold.AllMoles());
        cold.Moles[sphere.SubstanceOf("PhobosMatter_LiquidAmmonia")] = 1500;
        var run = new[] { (cold, PortRole.Holds), (inlet, PortRole.Takes) };
        // Levelled as a gas holder is, a sphere under a hundredth full would leave the inlet as empty.
        PipeRunRule.Share(run);
        Assert.True(inlet.AllMoles() < 10);
        PipeRunRule.Share(run, null, null, true);
        Assert.Equal(inlet.Room, inlet.AllMoles(), 6);
    }

    [Fact]
    public void The_shipped_cold_sphere_loses_a_fifth_of_a_percent_a_day_and_the_fuel_tank_nothing()
    {
        PlantRun sphere = ShippedPlants.Make("PhobosPlant_ColdSphere");
        int oxygen = sphere.SubstanceOf("PhobosMatter_LiquidOxygen");
        // 250,000 mol of oxygen is 7,999.5 kg.
        double full = sphere.Put(0, oxygen, 9000);
        Assert.InRange(full, 7990, 8010);
        Assert.Equal(full * 0.002, sphere.Lose(24), 6);
        Assert.Equal(full * 0.998, sphere.Stock(0, oxygen).held, 6);

        // Ammonia (Framework 0.858.0) boils off at a fourteenth of that, and the same room holds about 4,260 kg of it.
        PlantRun cold = ShippedPlants.Make("PhobosPlant_ColdSphere");
        double ammonia = cold.Put(0, cold.SubstanceOf("PhobosMatter_LiquidAmmonia"), 9000);
        Assert.InRange(ammonia, 4240, 4275);
        Assert.Equal(ammonia * 0.00014, cold.Lose(24), 6);

        PlantRun tank = ShippedPlants.Make("PhobosPlant_FuelTank");
        int kerosene = tank.SubstanceOf("PhobosMatter_Kerosene");
        // About 8,000 kg of rocket kerosene fits (47,000 mol of dodecane), with no loss.
        Assert.InRange(tank.Put(0, kerosene, 9000), 7990, 8020);
        Assert.Equal(0, tank.Lose(240));
    }
}
