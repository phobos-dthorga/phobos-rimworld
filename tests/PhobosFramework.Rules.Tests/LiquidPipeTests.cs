using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The liquid pipe (Framework 0.743.0, Chemistry 0.12.0; docs/development/tank-farm.md, TF3), on the plants as they ship.</summary>
public class LiquidPipeTests
{
    static void Fill(PlantRun run, string vessel, string substance, double moles) => run.VesselOf(vessel).Moles[run.SubstanceOf(substance)] = moles;

    static double Held(PlantRun run, string vessel, string substance) => run.VesselOf(vessel).Moles[run.SubstanceOf(substance)];

    [Fact]
    public void Every_liquid_port_names_a_liquid_its_plant_knows_and_every_tank_knows_one()
    {
        Assert.Equal(new[] { "PhobosLiquid_Asphalt", "PhobosLiquid_Brine", "PhobosLiquid_Caustic", "PhobosLiquid_Chemfuel", "PhobosLiquid_HeavyCut", "PhobosLiquid_LiquidOxygen", "PhobosLiquid_RocketKerosene" }, ShippedPlants.Liquids.Keys.OrderBy(name => name));
        foreach ((string plant, List<(string vessel, string liquid, PortRole role)> ports) in ShippedPlants.LiquidPorts)
        {
            List<string> knows = ShippedPlants.Plants[plant].substances;
            foreach ((string vessel, string liquid, PortRole role) in ports)
            {
                if (liquid == "")
                {
                    Assert.Equal(PortRole.Holds, role);
                    Assert.Contains(ShippedPlants.Liquids.Values, substances => substances.All(knows.Contains));
                }
                else Assert.All(ShippedPlants.Liquids[liquid], substance => Assert.Contains(substance, knows));
            }
        }
        Assert.Contains(("kerosene", "PhobosLiquid_RocketKerosene", PortRole.Gives), ShippedPlants.LiquidPorts["PhobosPlant_KeroseneStill"]);
        Assert.Contains(("oxygen", "PhobosLiquid_LiquidOxygen", PortRole.Gives), ShippedPlants.LiquidPorts["PhobosPlant_CryogenicAirPlant"]);
        Assert.Contains(("kerosene", "PhobosLiquid_RocketKerosene", PortRole.Gives), ShippedPlants.LiquidPorts["PhobosPlant_CrudeColumn"]);
        // One holder port each: the whole underside joins the pipe (Framework 0.760.0), so a pipe beside any edge reaches it.
        Assert.All(new[] { "PhobosPlant_FuelTank", "PhobosPlant_ColdSphere" }, tank => Assert.Equal(1, ShippedPlants.LiquidPorts[tank].Count(port => port is { liquid: "", role: PortRole.Holds })));
        // The heated asphalt pipe (TF8): the column's black drum gives asphalt, and the tank holds it.
        Assert.Contains(("residue", "PhobosLiquid_Asphalt", PortRole.Gives), ShippedPlants.LiquidPorts["PhobosPlant_CrudeColumn"]);
        Assert.Equal(1, ShippedPlants.LiquidPorts["PhobosPlant_AsphaltTank"].Count(port => port is { vessel: "asphalt", liquid: "", role: PortRole.Holds }));
    }

    [Fact]
    public void The_still_pipes_its_kerosene_into_a_fuel_tank_and_keeps_the_off_cut_as_its_hatch_does()
    {
        PlantRun still = ShippedPlants.Make("PhobosPlant_KeroseneStill"), tank = ShippedPlants.Make("PhobosPlant_FuelTank");
        Fill(still, "kerosene", "PhobosMatter_Kerosene", 300);
        Fill(still, "kerosene", "PhobosMatter_Naphtha", 12);
        var run = new List<(ProcessVessel, PortRole)> { (still.VesselOf("kerosene"), PortRole.Gives), (tank.VesselOf("fuel"), PortRole.Holds) };
        double moved = PipeRunRule.Share(run, new IReadOnlyCollection<string>?[] { ShippedPlants.Liquids["PhobosLiquid_RocketKerosene"], null });
        Assert.True(moved > 290, $"{moved:0.0} mol moved");
        Assert.Equal(0, Held(tank, "fuel", "PhobosMatter_Naphtha"));
        Assert.Equal(12, Held(still, "kerosene", "PhobosMatter_Naphtha"), 9);
        Assert.Equal(300, Held(tank, "fuel", "PhobosMatter_Kerosene") + Held(still, "kerosene", "PhobosMatter_Kerosene"), 6);
        // Without the filter, a gas pipe's way, the off-cut would go too.
        Fill(still, "kerosene", "PhobosMatter_Kerosene", 300);
        PipeRunRule.Share(run);
        Assert.True(Held(tank, "fuel", "PhobosMatter_Naphtha") > 0);
    }

    [Fact]
    public void The_air_plant_fills_a_cold_sphere_by_pipe()
    {
        PlantRun plant = ShippedPlants.Make("PhobosPlant_CryogenicAirPlant"), sphere = ShippedPlants.Make("PhobosPlant_ColdSphere");
        Fill(plant, "oxygen", "PhobosMatter_LiquidOxygen", 3000);
        var run = new List<(ProcessVessel, PortRole)> { (plant.VesselOf("oxygen"), PortRole.Gives), (sphere.VesselOf("cold"), PortRole.Holds) };
        PipeRunRule.Share(run, new IReadOnlyCollection<string>?[] { ShippedPlants.Liquids["PhobosLiquid_LiquidOxygen"], null });
        // The sphere is forty times the drum, so nearly all of it goes.
        Assert.True(Held(sphere, "cold", "PhobosMatter_LiquidOxygen") > 2900);
    }
}
