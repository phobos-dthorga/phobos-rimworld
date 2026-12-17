using System.Collections.Generic;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The tank farm feeding the launch silo by liquid pipe (Framework 0.750.0, Chemistry 0.17.0; docs/development/tank-farm.md, TF7), on the plants as they ship.</summary>
public class TankFeedTests
{
    static readonly IReadOnlyList<string> Kerosene = ShippedPlants.Liquids["PhobosLiquid_RocketKerosene"];

    static void Fill(PlantRun run, string vessel, string substance, double moles) => run.VesselOf(vessel).Moles[run.SubstanceOf(substance)] = moles;

    static double Held(PlantRun run, string vessel, string substance) => run.VesselOf(vessel).Moles[run.SubstanceOf(substance)];

    static double Feed(List<(ProcessVessel, PortRole)> run, params double[] floors) =>
        PipeRunRule.Share(run, new IReadOnlyCollection<string>?[] { null, Kerosene, Kerosene }, floors, holdersFill: true);

    [Fact]
    public void The_silo_takes_rocket_kerosene_and_liquid_oxygen_by_pipe()
    {
        Assert.Contains(("kerosene", "PhobosLiquid_RocketKerosene", PortRole.Takes), ShippedPlants.LiquidPorts["PhobosPlant_SiloTanks"]);
        Assert.Contains(("oxygen", "PhobosLiquid_LiquidOxygen", PortRole.Takes), ShippedPlants.LiquidPorts["PhobosPlant_SiloTanks"]);
    }

    [Fact]
    public void A_tank_a_tenth_full_fills_the_silo_to_full_where_levelling_would_leave_it_a_tenth_full()
    {
        PlantRun silo = ShippedPlants.Make("PhobosPlant_SiloTanks"), tank = ShippedPlants.Make("PhobosPlant_FuelTank");
        double room = silo.VesselOf("kerosene").Room;
        Fill(tank, "fuel", "PhobosMatter_Kerosene", 4700);
        var run = new List<(ProcessVessel, PortRole)> { (silo.VesselOf("kerosene"), PortRole.Takes), (tank.VesselOf("fuel"), PortRole.Holds) };
        PipeRunRule.Share(run, new IReadOnlyCollection<string>?[] { null, Kerosene }, null, holdersFill: true);
        Assert.Equal(room, Held(silo, "kerosene", "PhobosMatter_Kerosene"), 6);
        Assert.Equal(4700 - room, Held(tank, "fuel", "PhobosMatter_Kerosene"), 6);
        // The gas pipe's way levels them: the silo would hold only a tenth of its own room, never enough for a launch.
        Fill(silo, "kerosene", "PhobosMatter_Kerosene", 0);
        Fill(tank, "fuel", "PhobosMatter_Kerosene", 4700);
        PipeRunRule.Share(run);
        Assert.True(Held(silo, "kerosene", "PhobosMatter_Kerosene") < 0.11 * room);
    }

    [Fact]
    public void Keep_at_least_bounds_what_a_tank_gives_the_silo()
    {
        PlantRun silo = ShippedPlants.Make("PhobosPlant_SiloTanks"), tank = ShippedPlants.Make("PhobosPlant_FuelTank"), other = ShippedPlants.Make("PhobosPlant_FuelTank");
        Fill(tank, "fuel", "PhobosMatter_Kerosene", 1000);
        var run = new List<(ProcessVessel, PortRole)> { (silo.VesselOf("kerosene"), PortRole.Takes), (tank.VesselOf("fuel"), PortRole.Holds), (other.VesselOf("fuel"), PortRole.Holds) };
        // Held at its floor, it gives nothing.
        Assert.Equal(0, Feed(run, 0, 1000, 0));
        Assert.Equal(0, Held(silo, "kerosene", "PhobosMatter_Kerosene"));
        // 100 mol above its floor, it gives only those.
        Assert.Equal(100, Feed(run, 0, 900, 0), 6);
        Assert.Equal(900, Held(tank, "fuel", "PhobosMatter_Kerosene"), 6);
        Assert.Equal(100, PipeRunRule.Spare(1000, 900));
        Assert.Equal(0, PipeRunRule.Spare(800, 900));
    }

    [Fact]
    public void Two_tanks_give_at_once_each_by_what_it_can_spare()
    {
        PlantRun silo = ShippedPlants.Make("PhobosPlant_SiloTanks"), one = ShippedPlants.Make("PhobosPlant_FuelTank"), two = ShippedPlants.Make("PhobosPlant_FuelTank");
        double room = silo.VesselOf("kerosene").Room;
        Fill(one, "fuel", "PhobosMatter_Kerosene", 3000);
        Fill(two, "fuel", "PhobosMatter_Kerosene", 1000);
        var run = new List<(ProcessVessel, PortRole)> { (silo.VesselOf("kerosene"), PortRole.Takes), (one.VesselOf("fuel"), PortRole.Holds), (two.VesselOf("fuel"), PortRole.Holds) };
        // The first keeps 2,000 mol and the second none, so each can spare 1,000 and gives half.
        Feed(run, 0, 2000, 0);
        Assert.Equal(3000 - room / 2, Held(one, "fuel", "PhobosMatter_Kerosene"), 6);
        Assert.Equal(1000 - room / 2, Held(two, "fuel", "PhobosMatter_Kerosene"), 6);
    }

    [Fact]
    public void A_tank_of_chemfuel_is_not_all_rocket_kerosene_so_it_stands_apart_from_the_silo()
    {
        PlantRun tank = ShippedPlants.Make("PhobosPlant_FuelTank");
        Fill(tank, "fuel", "PhobosMatter_Naphtha", 300);
        Fill(tank, "fuel", "PhobosMatter_Kerosene", 450);
        Fill(tank, "fuel", "PhobosMatter_GasOil", 250);
        Assert.False(PipeNetRule.IsAll(tank.VesselOf("fuel"), Kerosene));
        // Kerosene with only dregs of another cut is still rocket kerosene; what it gives the silo is its kerosene alone.
        Fill(tank, "fuel", "PhobosMatter_Naphtha", PipeNetRule.Dregs / 2);
        Fill(tank, "fuel", "PhobosMatter_GasOil", 0);
        Assert.True(PipeNetRule.IsAll(tank.VesselOf("fuel"), Kerosene));
        PlantRun silo = ShippedPlants.Make("PhobosPlant_SiloTanks");
        var run = new List<(ProcessVessel, PortRole)> { (silo.VesselOf("kerosene"), PortRole.Takes), (tank.VesselOf("fuel"), PortRole.Holds) };
        PipeRunRule.Share(run, new IReadOnlyCollection<string>?[] { null, Kerosene }, null, holdersFill: true);
        Assert.Equal(PipeNetRule.Dregs / 2, Held(tank, "fuel", "PhobosMatter_Naphtha"), 9);
    }

    [Fact]
    public void A_cold_sphere_fills_the_silos_oxygen_tank()
    {
        PlantRun silo = ShippedPlants.Make("PhobosPlant_SiloTanks"), sphere = ShippedPlants.Make("PhobosPlant_ColdSphere");
        Fill(sphere, "cold", "PhobosMatter_LiquidOxygen", 10000);
        var run = new List<(ProcessVessel, PortRole)> { (silo.VesselOf("oxygen"), PortRole.Takes), (sphere.VesselOf("cold"), PortRole.Holds) };
        PipeRunRule.Share(run, new IReadOnlyCollection<string>?[] { null, ShippedPlants.Liquids["PhobosLiquid_LiquidOxygen"] }, null, holdersFill: true);
        Assert.Equal(silo.VesselOf("oxygen").Room, Held(silo, "oxygen", "PhobosMatter_LiquidOxygen"), 6);
    }
}
