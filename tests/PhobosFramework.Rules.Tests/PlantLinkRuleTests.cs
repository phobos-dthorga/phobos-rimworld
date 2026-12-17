using System;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A plant's link to another mod's network (Framework 0.670.0; fractional-distillation.md, FD4), and the crude column with nobody taking its gas.</summary>
public class PlantLinkRuleTests
{
    [Fact]
    public void A_link_moves_its_rate_and_never_more_than_one_side_has_or_the_other_has_room_for()
    {
        Assert.Equal(4, PlantLinkRule.Units(40, 0.1, 100, 100), 9);
        Assert.Equal(2.5, PlantLinkRule.Units(40, 0.1, 2.5, 100), 9);
        Assert.Equal(1, PlantLinkRule.Units(40, 0.1, 100, 1), 9);
        // Too little to be worth it waits; nothing, or nothing to give or no room, moves nothing.
        Assert.Equal(0, PlantLinkRule.Units(40, 0.1, 0.005, 100));
        Assert.Equal(0, PlantLinkRule.Units(40, 0, 100, 100));
        Assert.Equal(0, PlantLinkRule.Units(0, 1, 100, 100));
        Assert.Equal(0, PlantLinkRule.Units(40, 1, -3, 100));
        Assert.Equal(0, PlantLinkRule.Units(40, 1, 100, double.NaN));
    }

    [Fact]
    public void A_tank_joined_both_ways_evens_out_with_the_pipelines_tanks()
    {
        // Ours 1,000 of 10,000 units, the pipeline's 900 of 1,000: both at a share of 1,900 / 11,000.
        double even = 1900.0 * 10000 / 11000 - 1000;
        Assert.Equal(even, PlantLinkRule.Even(1000, 9000, 900, 100, 1, 0, 10000, 1), 6);
        // The other way: ours full, the pipeline's nearly empty, so ours gives.
        double back = 10100.0 * 10000 / 11000 - 10000;
        Assert.Equal(back, PlantLinkRule.Even(10000, 0, 100, 900, 1, 0, 10000, 1), 6);
        Assert.True(back < 0);
        // Afterwards both stand at one share, so nothing more moves.
        Assert.Equal(0, PlantLinkRule.Even(1000 + even, 9000 - even, 900 - even, 100 + even, 1, 0, 10000, 1));
    }

    [Fact]
    public void An_even_tank_moves_nothing_and_the_rate_caps_the_rest()
    {
        // Within two points of each other is even.
        Assert.Equal(0, PlantLinkRule.Even(5000, 5000, 510, 490, 1, 0, 200, 1));
        // A big difference moves no more than the hours allow, either way.
        Assert.Equal(20, PlantLinkRule.Even(0, 10000, 1000, 0, 1, 0, 200, 0.1), 9);
        Assert.Equal(-20, PlantLinkRule.Even(10000, 0, 0, 1000, 1, 0, 200, 0.1), 9);
    }

    [Fact]
    public void The_tanks_own_levels_bound_what_the_pipeline_moves()
    {
        // Filled to half at most: an empty tank beside a full pipeline takes only to half.
        Assert.Equal(5000, PlantLinkRule.Even(0, 10000, 100000, 0, 0.5, 0, 1e9, 1), 6);
        Assert.Equal(0, PlantLinkRule.Even(5000, 5000, 100000, 0, 0.5, 0, 1e9, 1));
        // Kept at least a quarter: a full tank beside an empty pipeline gives down to a quarter.
        Assert.Equal(-7500, PlantLinkRule.Even(10000, 0, 0, 100000, 1, 0.25, 1e9, 1), 6);
        Assert.Equal(0, PlantLinkRule.Even(2500, 7500, 0, 100000, 1, 0.25, 1e9, 1));
    }

    [Fact]
    public void An_overflow_tank_takes_only_what_the_pipeline_cannot_hold_and_gives_only_to_keep_it_from_running_dry()
    {
        // The pipeline's tanks at 99 of 100: ours takes them down to 95.
        Assert.Equal(4, PlantLinkRule.Share(LinkShare.Overflow, 1000, 9000, 99, 1, 1, 0, 1e9, 1), 6);
        // At half, nothing moves, however empty ours is.
        Assert.Equal(0, PlantLinkRule.Share(LinkShare.Overflow, 0, 10000, 50, 50, 1, 0, 1e9, 1));
        Assert.Equal(0, PlantLinkRule.Share(LinkShare.Overflow, 10000, 0, 50, 50, 1, 0, 1e9, 1));
        // At 4, ours gives them back up to 10.
        Assert.Equal(-6, PlantLinkRule.Share(LinkShare.Overflow, 5000, 5000, 4, 96, 1, 0, 1e9, 1), 6);
        // Its levels still hold: kept at least half, a half-full tank gives nothing.
        Assert.Equal(0, PlantLinkRule.Share(LinkShare.Overflow, 5000, 5000, 4, 96, 1, 0.5, 1e9, 1));
        // Below its keep-at-least already, it neither gives nor, by that, takes.
        Assert.Equal(0, PlantLinkRule.Share(LinkShare.Overflow, 1000, 9000, 50, 50, 1, 0.5, 1e9, 1));
        Assert.Equal(0, PlantLinkRule.Share(LinkShare.Even, 1000, 9000, 0, 100, 1, 0.5, 1e9, 1));
        // Above its fill-to already, it takes nothing.
        Assert.Equal(0, PlantLinkRule.Share(LinkShare.Even, 8000, 2000, 100, 0, 0.5, 0, 1e9, 1));
    }

    [Fact]
    public void A_tank_that_only_gives_never_takes_and_fills_the_pipelines_room()
    {
        Assert.Equal(0, PlantLinkRule.Share(LinkShare.OnlyGive, 0, 10000, 100, 0, 1, 0, 1e9, 1));
        Assert.Equal(-60, PlantLinkRule.Share(LinkShare.OnlyGive, 5000, 5000, 40, 60, 1, 0, 1e9, 1), 6);
        // No more than the hours allow, nor below its keep-at-least.
        Assert.Equal(-20, PlantLinkRule.Share(LinkShare.OnlyGive, 5000, 5000, 0, 1000, 1, 0, 200, 0.1), 6);
        Assert.Equal(-500, PlantLinkRule.Share(LinkShare.OnlyGive, 3000, 7000, 0, 1000, 1, 0.25, 1e9, 1), 6);
    }

    [Fact]
    public void A_pipeline_with_no_tanks_or_a_tank_with_no_room_moves_nothing()
    {
        Assert.Equal(0, PlantLinkRule.Even(1000, 9000, 0, 0, 1, 0, 200, 1));
        Assert.Equal(0, PlantLinkRule.Even(0, 0, 500, 500, 1, 0, 200, 1));
        Assert.Equal(0, PlantLinkRule.Even(1000, 9000, 900, 100, 1, 0, 0, 1));
        Assert.Equal(0, PlantLinkRule.Even(1000, 9000, double.NaN, 100, 1, 0, 200, 1));
    }

    [Fact]
    public void A_crude_column_with_no_gas_pipe_flares_its_gas_and_goes_on_making_kerosene()
    {
        const string Column = "PhobosPlant_CrudeColumn";
        PlantRun run = ShippedPlants.Make(Column);
        ProcessVessel gas = run.VesselOf("gas");
        double kerosene = 0, most = 0;
        for (int look = 0; look < 5 * 240; look++)
        {
            if (look % 240 == 0) ShippedPlants.Tend(run);
            run.Advance(0.1, PlantSpec.Kelvin(15), true);
            if (look >= 480)
            {
                kerosene += run.Plant.Substances[run.SubstanceOf("PhobosMatter_Kerosene")].Kilograms(run.VesselOf("kerosene").Moles[run.SubstanceOf("PhobosMatter_Kerosene")]);
                most = Math.Max(most, gas.AllMoles());
            }
            // Fed and emptied as ever, but nothing takes the gas.
            double[] kept = gas.Moles.ToArray();
            ShippedPlants.Feed(Column, run);
            Array.Copy(kept, gas.Moles, kept.Length);
        }
        Assert.InRange(kerosene / 3, 15, 90);
        // The drum fills, and what more comes is flared.
        Assert.InRange(most, 0.95 * gas.Room, gas.Room + 0.5);
    }
}
