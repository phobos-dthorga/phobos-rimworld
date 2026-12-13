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
