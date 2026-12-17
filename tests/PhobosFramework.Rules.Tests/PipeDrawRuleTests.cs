using System.Collections.Generic;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A vehicle's tank on our own pipes (Framework 0.777.0; the owner's card pu-vehicles-our-pipes), on the fuel tank as it ships.</summary>
public class PipeDrawRuleTests
{
    static readonly (string, double)[] Chemfuel = { ("PhobosMatter_Naphtha", 0.30), ("PhobosMatter_Kerosene", 0.45), ("PhobosMatter_GasOil", 0.25) };

    static double Kilograms(PlantRun run, string vessel)
    {
        ProcessVessel store = run.VesselOf(vessel);
        double kilograms = 0;
        for (int i = 0; i < store.Moles.Length; i++) kilograms += store.Substances[i].Kilograms(store.Moles[i]);
        return kilograms;
    }

    [Fact]
    public void A_bowser_gives_chemfuel_into_a_fuel_tank_and_takes_it_back_with_nothing_made_or_lost()
    {
        PlantRun tank = ShippedPlants.Make("PhobosPlant_FuelTank");
        var stores = new List<ProcessVessel> { tank.VesselOf("fuel") };
        IReadOnlyList<(string, double)> mixture = PipeDrawRule.MixtureOf(ShippedPlants.Liquids["PhobosLiquid_Chemfuel"], Chemfuel);
        double given = PipeDrawRule.Give(stores, mixture, 400);
        Assert.Equal(400, given, 6);
        Assert.Equal(400, Kilograms(tank, "fuel"), 6);
        double taken = PipeDrawRule.Take(stores, new double[] { 0 }, ShippedPlants.Liquids["PhobosLiquid_Chemfuel"], 150);
        Assert.Equal(150, taken, 6);
        Assert.Equal(250, Kilograms(tank, "fuel"), 6);
    }

    [Fact]
    public void A_tank_never_gives_below_its_floor()
    {
        PlantRun tank = ShippedPlants.Make("PhobosPlant_FuelTank");
        ProcessVessel fuel = tank.VesselOf("fuel");
        PipeDrawRule.Give(new[] { fuel }, PipeDrawRule.MixtureOf(new[] { "PhobosMatter_Kerosene" }, new (string, double)[0]), 100);
        double moles = fuel.AllMoles();
        double taken = PipeDrawRule.Take(new[] { fuel }, new[] { moles / 2 }, null, 1000);
        Assert.Equal(50, taken, 6);
    }

    [Fact]
    public void Nothing_goes_past_a_tanks_room()
    {
        PlantRun tank = ShippedPlants.Make("PhobosPlant_FuelTank");
        ProcessVessel fuel = tank.VesselOf("fuel");
        IReadOnlyList<(string, double)> mixture = PipeDrawRule.MixtureOf(ShippedPlants.Liquids["PhobosLiquid_Chemfuel"], Chemfuel);
        double room = PipeDrawRule.RoomKilograms(fuel, mixture);
        Assert.True(room > 0);
        Assert.Equal(room, PipeDrawRule.Give(new[] { fuel }, mixture, room * 10), 6);
        Assert.Equal(0, PipeDrawRule.Give(new[] { fuel }, mixture, 10), 9);
    }

    [Fact]
    public void A_good_of_several_cuts_with_no_shares_is_not_given()
    {
        Assert.Empty(PipeDrawRule.MixtureOf(ShippedPlants.Liquids["PhobosLiquid_Chemfuel"], new (string, double)[0]));
        Assert.Single(PipeDrawRule.MixtureOf(ShippedPlants.Liquids["PhobosLiquid_RocketKerosene"], new (string, double)[0]));
    }

    [Fact]
    public void Only_the_runs_own_good_is_taken_from_a_mixed_store()
    {
        PlantRun tank = ShippedPlants.Make("PhobosPlant_FuelTank");
        ProcessVessel fuel = tank.VesselOf("fuel");
        PipeDrawRule.Give(new[] { fuel }, PipeDrawRule.MixtureOf(ShippedPlants.Liquids["PhobosLiquid_Chemfuel"], Chemfuel), 100);
        double taken = PipeDrawRule.Take(new[] { fuel }, new double[] { 0 }, ShippedPlants.Liquids["PhobosLiquid_RocketKerosene"], 1000);
        Assert.Equal(45, taken, 6);
    }
}
