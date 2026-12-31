using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The bone works as it ships, and what a body comes apart into (docs/development/machines-and-chemistry/works-grim-side.md, HM470 to HM474).</summary>
public class BoneWorksTests
{
    const string Works = "PhobosPlant_BoneWorks";
    const double Look = 0.1;

    readonly ITestOutputHelper output;

    public BoneWorksTests(ITestOutputHelper output) => this.output = output;

    static double Kilograms(PlantRun run, string vessel, string substance) =>
        run.VesselOf(vessel).Moles[run.SubstanceOf("PhobosMatter_" + substance)] * run.Plant.Substances[run.SubstanceOf("PhobosMatter_" + substance)].MolarMass / 1000;

    static PlantRun Make(double bodies, double fat = BodyRule.UsualFat, double wood = 380, bool dried = false)
    {
        PlantRun run = ShippedPlants.Make(Works);
        run.WearFactor = 0;
        run.VesselOf("wood").Moles[run.SubstanceOf("PhobosMatter_Wood")] = wood;
        ShippedPlants.Bodies(run, bodies, fat, dried: dried);
        return run;
    }

    /// <summary>The hours until a batch is through, lit at the start and never again.</summary>
    double Finish(PlantRun run, double steam = 0, bool light = true)
    {
        double hours = 0;
        if (light) run.Light();
        for (int begun = run.Batch!.Finished; run.Batch.Finished == begun && hours < 60; hours += Look)
        {
            if (steam > 0) ShippedPlants.Gets(run, "steamIn", steam, Look);
            run.Advance(Look, PlantSpec.Kelvin(15), true);
        }
        output.WriteLine($"{hours:0.0} h; drum {run.VesselOf("drum").Kelvin - 273.15:0} C; tallow {Kilograms(run, "tallow", "Tallow"):0.0}, meal {Kilograms(run, "meal", "BoneMeal"):0.0}, leavings {Kilograms(run, "leavings", "Leavings"):0.0}, wood {Kilograms(run, "wood", "Wood"):0.0}, wet {Kilograms(run, "drum", "Water"):0.0}");
        return hours;
    }

    [Fact]
    public void A_body_comes_apart_into_all_of_itself()
    {
        BodyParts pig = BodyRule.Of(100, 0.25, 0.08, false), cow = BodyRule.Of(400, 0.10, 0.0875, false);
        Assert.Equal(100, pig.All, 6);
        Assert.Equal(25, pig.Tallow, 6);
        Assert.Equal(8, pig.Bone, 6);
        Assert.Equal(40, cow.Tallow, 6);
        Assert.Equal(35, cow.Bone, 6);
        Assert.InRange(cow.Water / cow.All, 0.55, 0.70);
    }

    [Fact]
    public void A_dried_body_has_no_fat_and_no_water_and_all_its_bone()
    {
        BodyParts dried = BodyRule.Of(100, 0.25, 0.08, true);
        Assert.Equal((0, 8, 0), (dried.Tallow, dried.Bone, dried.Water));
        Assert.InRange(dried.Leavings, 1, 15);
    }

    [Fact]
    public void A_pig_gives_its_tallow_and_its_meal_within_the_day()
    {
        PlantRun run = Make(100, 0.25);
        Assert.InRange(Finish(run), 6, 16);
        Assert.InRange(Kilograms(run, "tallow", "Tallow"), 24, 25.1);
        Assert.InRange(Kilograms(run, "meal", "BoneMeal"), 8, 8.6);
    }

    [Fact]
    public void Its_leavings_cook_the_next_batch_and_spare_the_wood()
    {
        PlantRun run = Make(250);
        Finish(run);
        double wood = Kilograms(run, "wood", "Wood");
        ShippedPlants.Bodies(run, 250);
        double hours = Finish(run, light: false);
        double second = wood - Kilograms(run, "wood", "Wood");
        output.WriteLine($"first {380 * 0.16214 - wood:0.0} kg of wood, second {second:0.0} kg");
        Assert.True(second < 0.5 * (380 * 0.16214 - wood));
        Assert.InRange(hours, 6, 20);
    }

    [Fact]
    public void Low_steam_cooks_a_batch_with_no_fire()
    {
        PlantRun run = Make(250, wood: 0);
        Assert.InRange(Finish(run, steam: 40, light: false), 5, 24);
        Assert.InRange(Kilograms(run, "tallow", "Tallow"), 24, 25.1);
    }

    [Fact]
    public void With_no_fire_and_no_steam_it_cooks_nothing()
    {
        PlantRun run = Make(100, wood: 0);
        Assert.True(Finish(run, light: false) >= 60);
        Assert.Equal(0, Kilograms(run, "tallow", "Tallow"), 6);
    }

    [Fact]
    public void Less_than_a_batch_waits()
    {
        PlantRun run = Make(40);
        run.Light();
        run.Advance(1, PlantSpec.Kelvin(15), true);
        Assert.Equal("loaded", run.Batch!.Waiting?.reading);
    }

    [Fact]
    public void Dried_bodies_go_through_too()
    {
        PlantRun run = Make(400, dried: true);
        Assert.InRange(Finish(run), 4, 16);
        Assert.InRange(Kilograms(run, "meal", "BoneMeal"), 32, 34.1);
    }

    [Fact]
    public void Nothing_is_made_or_lost_but_what_goes_up_the_flue()
    {
        PlantRun run = Make(250);
        SortedDictionary<string, double> before = run.Plant.Atoms();
        Finish(run);
        foreach (KeyValuePair<string, double> atom in run.Plant.Atoms()) Assert.Equal(before.GetValueOrDefault(atom.Key), atom.Value, Math.Max(1e-6, Math.Abs(atom.Value) * 1e-9));
    }
}
