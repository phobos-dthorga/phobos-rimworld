using System;
using System.Collections.Generic;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The arc furnace as it ships, and its sums (docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM300 to HM310).</summary>
public class ArcFurnaceTests
{
    const string Steel = "PhobosMatter_Steel", Molten = "PhobosMatter_MoltenSteel";
    const double Look = 0.1;

    readonly ITestOutputHelper output;

    public ArcFurnaceTests(ITestOutputHelper output) => this.output = output;

    static double Read(PlantRun run, string reading) => PlantReading.Read(run, run.Spec.readings[run.Spec.Reading(reading)]);

    static PlantRun Make(double kilograms = 750, bool struck = true)
    {
        PlantRun run = PlantRun.Make(ShippedPlants.Plants["PhobosPlant_ArcFurnace"], key => ShippedPlants.Substances.GetValueOrDefault(key), key => ShippedPlants.Reactions.GetValueOrDefault(key),
            PlantSpec.Kelvin(20), out string error)!;
        Assert.Equal("", error);
        run.VesselOf("basket").Moles[run.SubstanceOf(Steel)] = kilograms * 1000 / run.Plant.Substances[run.SubstanceOf(Steel)].MolarMass;
        run.Struck = struck;
        return run;
    }

    static double Until(PlantRun run, Func<bool> done, double most = 60, bool power = true)
    {
        double hours = 0;
        for (; !done() && hours < most; hours += Look) run.Advance(Look, PlantSpec.Kelvin(20), power);
        return hours;
    }

    [Fact]
    public void Steel_melts_where_iron_does()
    {
        PlantRun run = Make();
        ProcessVessel hearth = run.VesselOf("hearth");
        hearth.Moles[run.SubstanceOf(Steel)] = 4477;
        run.Choose(0, 0);
        foreach ((double celsius, bool melts) in new[] { (1525.0, false), (1545.0, true) })
        {
            hearth.Kelvin = PlantSpec.Kelvin(celsius);
            double before = hearth.Moles[run.SubstanceOf(Molten)];
            run.Advance(0.025, PlantSpec.Kelvin(20), true);
            Assert.Equal(melts, hearth.Moles[run.SubstanceOf(Molten)] > before);
        }
    }

    [Fact]
    public void A_heat_gives_ten_billets_for_about_110_kilowatt_hours()
    {
        PlantRun run = Make();
        var kilowattHours = new List<double>();
        for (int heat = 1; heat <= 3; heat++)
        {
            double used = 0, melted = 0, hours = 0;
            for (; run.Batch!.Finished < heat && hours < 40; hours += Look)
            {
                run.Advance(Look, PlantSpec.Kelvin(20), true);
                used += run.Plant.Kilowatts() * Look;
                if (run.Batch.Now?.key == "melting") melted += Look;
            }
            kilowattHours.Add(used);
            output.WriteLine($"heat {heat}: {hours:0.0} h, {melted:0.0} h of melting, {used:0.0} kWh, electrodes {run.HealthOf(run.Spec.Part("electrodes")):0.000}, lining {run.HealthOf(run.Spec.Part("lining")):0.000}, pumps {run.HealthOf(run.Spec.Part("pumps")):0.000}");
            Assert.InRange(Read(run, "rack"), heat * 250 - 3, heat * 250 + 1);
            Assert.InRange(melted, 3, 5);
        }
        Assert.InRange(kilowattHours[0], 100, 120);
        Assert.InRange(1 / (1 - run.HealthOf(run.Spec.Part("electrodes"))) * 3, 35, 47);
    }

    [Fact]
    public void Without_a_struck_arc_it_is_charged_and_waits()
    {
        PlantRun run = Make(struck: false);
        Until(run, () => false, 5);
        Assert.Equal("melting", run.Batch!.Now!.key);
        Assert.True(run.WantsArc);
        Assert.Equal(0, run.Plant.Kilowatts());
        Assert.InRange(Read(run, "hearth"), 15, 25);
        run.Struck = true;
        Until(run, () => false, 1);
        Assert.True(Read(run, "hearth") > 200);
    }

    [Fact]
    public void Without_power_a_melt_sets_in_about_half_a_day_and_is_melted_again()
    {
        PlantRun run = Make();
        Until(run, () => run.Batch!.Now?.key == "pouring");
        run.Struck = false;
        double hours = Until(run, () => Read(run, "molten") < 125, power: false), all = hours + Until(run, () => Read(run, "molten") < 5, power: false);
        output.WriteLine($"half set in {hours:0.0} h, all in {all:0.0} h, at {Read(run, "hearth"):0} C");
        Assert.InRange(all, 8, 18);
        run.Struck = true;
        Until(run, () => run.Batch!.Finished == 1);
        Assert.InRange(Read(run, "rack"), 245, 251);
    }

    [Fact]
    public void Held_it_keeps_its_melt_on_a_tenth_of_the_arc()
    {
        PlantRun run = Make(250);
        Until(run, () => run.Batch!.Now?.key == "melting" && Read(run, "molten") > 200);
        run.EaseTo(1);
        double before = Read(run, "molten");
        Until(run, () => false, 5);
        output.WriteLine($"{before:0} to {Read(run, "molten"):0} kg molten");
        Assert.InRange(run.Plant.Kilowatts(), 0.5, 2.75);
        Assert.True(Read(run, "molten") >= before - 5 || run.Batch!.Now?.key != "melting");
    }

    [Fact]
    public void The_hours_to_the_pour_are_the_hours_it_takes()
    {
        PlantRun run = Make();
        Until(run, () => run.Batch!.Now?.key == "melting");
        run.Advance(Look, PlantSpec.Kelvin(20), true);
        double said = ArcMeltRule.HoursToPour(run.VesselOf("hearth"), run.SubstanceOf(Steel), run.SubstanceOf(Molten), PlantSpec.Kelvin(1590), 27, run.DeviceOf("lining").Rating, PlantSpec.Kelvin(20));
        double took = Until(run, () => run.Batch!.Now?.key == "pouring");
        output.WriteLine($"said {said:0.0}, took {took:0.0}");
        Assert.InRange(took, said * 0.85, said * 1.15);
    }

    [Theory]
    [InlineData(50, 30, 2, 0, 0, 22)]
    [InlineData(20, 18, 0, 200, 200, 32)]
    [InlineData(20, 18, 0, 80, 200, 2)]
    [InlineData(0, 10, 0, 0, 0, 0)]
    public void An_arc_asks_what_the_line_has_to_spare(double supply, double draw, double own, double stored, double holds, double spare) =>
        Assert.Equal(spare, ArcStrikeRule.Spare(supply, draw, own, stored, holds, 4), 3);

    [Fact]
    public void Nothing_can_be_made_and_melted_for_gain()
    {
        // The smelter gives a quarter of what a thing was made of; some mods let it give all.
        foreach (double share in new[] { 0, 0.25, 0.5, 1, 3 }) Assert.True(ScrapRule.Steel(100, 100 * share) <= 90);
        Assert.Equal(31.25, ScrapRule.Steel(100, 25));
        Assert.Equal(50 * ScrapRule.KilogramsPerSteel * 0.9, ScrapRule.Kilograms(50, 1000));
    }

    [Theory]
    [InlineData(0, 0, 4, 1)]
    [InlineData(4, 0, 4, 2f / 3f)]
    [InlineData(0, 2, 4, 0.75)]
    [InlineData(9, 9, 2, 0.5)]
    [InlineData(1, 0, 0, 1)]
    public void Forged_parts_wear_by_their_mean(int forged, int fine, int all, float wear) => Assert.Equal(wear, ForgedRule.Wear(forged, fine, all), 4);
}
