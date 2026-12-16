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
    public void The_shipped_cold_sphere_loses_a_fifth_of_a_percent_a_day_and_the_fuel_tank_nothing()
    {
        PlantRun sphere = ShippedPlants.Make("PhobosPlant_ColdSphere");
        int oxygen = sphere.SubstanceOf("PhobosMatter_LiquidOxygen");
        // 250,000 mol of oxygen is 7,999.5 kg.
        double full = sphere.Put(0, oxygen, 9000);
        Assert.InRange(full, 7990, 8010);
        Assert.Equal(full * 0.002, sphere.Lose(24), 6);
        Assert.Equal(full * 0.998, sphere.Stock(0, oxygen).held, 6);

        PlantRun tank = ShippedPlants.Make("PhobosPlant_FuelTank");
        int kerosene = tank.SubstanceOf("PhobosMatter_Kerosene");
        // About 8,000 kg of rocket kerosene fits (47,000 mol of dodecane), with no loss.
        Assert.InRange(tank.Put(0, kerosene, 9000), 7990, 8020);
        Assert.Equal(0, tank.Lose(240));
    }
}
