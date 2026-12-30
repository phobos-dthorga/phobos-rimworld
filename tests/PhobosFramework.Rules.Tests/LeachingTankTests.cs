using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The leaching tank as it ships (docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC62 and FC67): the first works that goes in batches.</summary>
public class LeachingTankTests
{
    const string Tank = "PhobosPlant_LeachingTank", Ore = "PhobosMatter_Colemanite", Acid = "PhobosMatter_BoricAcid", Lime = "PhobosMatter_Limestone",
        Gas = "PhobosMatter_CarbonDioxide", Water = "PhobosMatter_Water";
    const double Look = 0.1;

    readonly ITestOutputHelper output;

    public LeachingTankTests(ITestOutputHelper output) => this.output = output;

    static double Read(PlantRun run, string reading) => PlantReading.Read(run, run.Spec.readings[run.Spec.Reading(reading)]);

    static double Kilograms(PlantRun run, string vessel, string substance) =>
        run.VesselOf(vessel).Moles[run.SubstanceOf(substance)] * run.Plant.Substances[run.SubstanceOf(substance)].MolarMass / 1000;

    static PlantRun Make(double airCelsius = 15, double gas = 100)
    {
        PlantRun run = PlantRun.Make(ShippedPlants.Plants[Tank], key => ShippedPlants.Substances.GetValueOrDefault(key), key => ShippedPlants.Reactions.GetValueOrDefault(key),
            PlantSpec.Kelvin(airCelsius), out string error)!;
        Assert.Equal("", error);
        run.VesselOf("ore").Moles[run.SubstanceOf(Ore)] = 180;
        run.VesselOf("water").Moles[run.SubstanceOf(Water)] = 5500;
        run.VesselOf("gas").Moles[run.SubstanceOf(Gas)] = gas;
        return run;
    }

    /// <summary>With the kiln's gas coming at so many moles an hour, and a well.</summary>
    static void Run(PlantRun run, double hours, double gas = 11, double airCelsius = 15, bool power = true)
    {
        for (int i = 0; i < Math.Round(hours / Look); i++)
        {
            if (i % 240 == 0) ShippedPlants.Tend(run);
            double[] store = run.VesselOf("gas").Moles;
            store[run.SubstanceOf(Gas)] = Math.Min(120, store[run.SubstanceOf(Gas)] + gas * Look);
            double[] water = run.VesselOf("water").Moles;
            water[run.SubstanceOf(Water)] = Math.Min(5500, water[run.SubstanceOf(Water)] + 277 * Look);
            run.Advance(Look, PlantSpec.Kelvin(airCelsius), power);
        }
    }

    static double Finish(PlantRun run, double gas = 11, double airCelsius = 15)
    {
        double hours = 0;
        for (int begun = run.Batch!.Finished; run.Batch.Finished == begun && hours < 60; hours += Look) Run(run, Look, gas, airCelsius);
        return hours;
    }

    [Fact]
    public void A_batch_gives_nine_tenths_of_the_ores_weight_in_acid_and_half_of_it_in_limestone()
    {
        PlantRun run = Make();
        double hours = Finish(run);
        output.WriteLine($"{hours:0.0} h");
        Assert.InRange(hours, 9, 14);
        Assert.InRange(Kilograms(run, "acid", Acid), 13.0, 13.6);
        Assert.InRange(Kilograms(run, "lime", Lime), 7.0, 7.4);
        Assert.InRange(Kilograms(run, "ore", Ore), 58.9, 59.1);
        // The water stays for the next batch.
        Assert.InRange(Read(run, "liquor"), 55, 60);
    }

    [Fact]
    public void One_lime_kilns_gas_is_enough_for_about_two_batches_a_day()
    {
        PlantRun run = Make(gas: 0);
        for (int day = 0; day < 4; day++)
        {
            ShippedPlants.Feed(Tank, run);
            run.VesselOf("gas").Moles[run.SubstanceOf(Gas)] = 0;
            Run(run, 24);
        }
        Assert.InRange(run.Batch!.Finished, 7, 9);
    }

    [Fact]
    public void Without_gas_it_fills_and_warms_and_then_says_what_it_waits_for()
    {
        PlantRun run = Make(gas: 0);
        Run(run, 24, gas: 0);
        Assert.Equal("leaching", run.Batch!.Now!.key);
        Assert.Equal("It waits for carbon dioxide.", run.Batch.Waiting!.waits);
        Assert.InRange(Read(run, "unleached"), 14.5, 15.1);
        Assert.True(Finish(run) < 16);
    }

    [Theory]
    [InlineData(-30)]
    [InlineData(48)]
    public void A_batch_comes_to_its_end_in_any_weather(double airCelsius)
    {
        PlantRun run = Make(airCelsius);
        Assert.True(Finish(run, airCelsius: airCelsius) < 16);
    }

    [Fact]
    public void A_full_bin_holds_the_next_batch_and_says_so()
    {
        PlantRun run = Make();
        run.VesselOf("acid").Moles[run.SubstanceOf(Acid)] = 900;
        Run(run, 2);
        Assert.Equal(0, run.Batch!.Step);
        Assert.Equal("It waits for somebody to empty the boric acid bin.", run.Batch.Waiting!.waits);
        run.VesselOf("acid").Moles[run.SubstanceOf(Acid)] = 0;
        Run(run, 0.3);
        Assert.Equal(1, run.Batch.Step);
    }

    [Fact]
    public void Clogged_cloths_leave_limestone_in_the_tank_and_new_ones_bring_it_out()
    {
        PlantRun run = Make();
        run.SetHealth(run.Spec.Part("cloths"), 0);
        Finish(run);
        double left = Kilograms(run, "tank", Lime);
        Assert.InRange(left, 4, 7);
        run.SetHealth(run.Spec.Part("cloths"), 1);
        Finish(run);
        Assert.True(Kilograms(run, "tank", Lime) < 0.2);
    }

    [Fact]
    public void Its_cloths_want_changing_after_about_two_weeks_and_nothing_else_does()
    {
        PlantRun run = Make();
        for (int day = 0; day < 10; day++)
        {
            ShippedPlants.Feed(Tank, run);
            Run(run, 24);
        }
        foreach (string part in new[] { "stirrer", "pumps", "heater", "cloths", "adjustment" }) output.WriteLine($"{part} {run.HealthOf(run.Spec.Part(part)):0.000} after {run.Batch!.Finished} batches");
        Assert.InRange(run.HealthOf(run.Spec.Part("cloths")), 0.55, 0.75);
        foreach (string part in new[] { "stirrer", "pumps", "heater" }) Assert.InRange(run.HealthOf(run.Spec.Part(part)), 0.85, 0.97);
    }

    [Fact]
    public void No_boron_is_lost_through_two_batches()
    {
        PlantRun run = Make();
        double before = Boron(run);
        Finish(run);
        Finish(run);
        Assert.Equal(before, Boron(run), 6);
        static double Boron(PlantRun run) => run.Plant.Vessels.Sum(vessel => 6 * vessel.Moles[run.SubstanceOf(Ore)] + vessel.Moles[run.SubstanceOf(Acid)]);
    }
}
