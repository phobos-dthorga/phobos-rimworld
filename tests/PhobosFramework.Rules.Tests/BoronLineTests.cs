using System;
using System.Collections.Generic;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The boron line after the leaching tank, as it ships (docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC67 and FC72 to FC74), and the carbide it needs.</summary>
public class BoronLineTests
{
    const double Look = 0.1;

    readonly ITestOutputHelper output;

    public BoronLineTests(ITestOutputHelper output) => this.output = output;

    static double Read(PlantRun run, string reading) => PlantReading.Read(run, run.Spec.readings[run.Spec.Reading(reading)]);

    static void Hold(PlantRun run, string vessel, string substance, double kilograms)
    {
        int at = run.SubstanceOf("PhobosMatter_" + substance);
        run.VesselOf(vessel).Moles[at] = kilograms * 1000 / run.Plant.Substances[at].MolarMass;
    }

    static PlantRun Make(string plant)
    {
        PlantRun run = PlantRun.Make(ShippedPlants.Plants["PhobosPlant_" + plant], key => ShippedPlants.Substances.GetValueOrDefault(key), key => ShippedPlants.Reactions.GetValueOrDefault(key),
            PlantSpec.Kelvin(20), out string error)!;
        Assert.Equal("", error);
        run.Struck = true;
        return run;
    }

    /// <summary>Runs so many batches to their end, with what comes in by itself, and returns the hours and the kilowatt-hours.</summary>
    (double Hours, double KilowattHours) Batch(PlantRun run, Action? feed = null, string[]? show = null, double most = 80)
    {
        int finished = run.Batch!.Finished;
        double hours = 0, used = 0;
        string step = "";
        for (; run.Batch.Finished == finished && hours < most; hours += Look)
        {
            feed?.Invoke();
            run.Advance(Look, PlantSpec.Kelvin(20), true);
            used += run.Plant.Kilowatts() * Look;
            string now = run.Batch.Now?.key ?? "(none)";
            if (now == step && Math.Abs(hours % 4) > Look / 2) continue;
            step = now;
            output.WriteLine($"{hours,5:0.0} h {now,-16} {run.Batch.Waiting?.waits} " + string.Join(", ", Array.ConvertAll(show ?? Array.Empty<string>(), key => $"{key} {Read(run, key):0.00}")));
        }
        output.WriteLine($"done after {hours:0.0} h and {used:0.0} kWh, " + string.Join(", ", run.Spec.parts.ConvertAll(part => $"{part.key} {1 - run.HealthOf(run.Spec.Part(part.key)):0.0000} worn")));
        Assert.Equal(finished + 1, run.Batch.Finished);
        return (hours, used);
    }

    [Fact]
    public void The_roasting_furnace_makes_ten_kilograms_of_glass_out_of_eighteen_of_acid()
    {
        PlantRun run = Make("RoastingFurnace");
        Hold(run, "acid", "BoricAcid", 54);
        string[] show = { "furnace", "unroasted", "melt", "heat", "glassHeld" };
        (double hours, double used) = Batch(run, null, show);
        Assert.InRange(Read(run, "glassHeld"), 10.05, 10.2);
        Assert.InRange(hours, 2, 8);
        Assert.InRange(used, 8, 25);
        Batch(run, null, show);
        Assert.InRange(Read(run, "glassHeld"), 20.1, 20.4);
    }

    [Fact]
    public void The_hydride_line_makes_two_kilograms_of_decaborane_and_all_its_chlorine_leaves_as_acid()
    {
        PlantRun run = Make("HydrideLine");
        Hold(run, "glass", "BoronGlass", 12);
        Hold(run, "charcoal", "Charcoal", 9);
        Hold(run, "chlorine", "Chlorine", 28);
        void Feed()
        {
            Hold(run, "water", "Water", 50);
            run.VesselOf("hydrogen").Moles[run.SubstanceOf("PhobosMatter_Hydrogen")] = 90;
        }
        string[] show = { "furnace", "cooker", "cookerBar", "discharge", "unchlorinated", "boronGas", "hydrideGas", "made", "chlorineLeft", "acidHeld" };
        (double hours, double used) = Batch(run, Feed, show);
        Assert.InRange(Read(run, "hydrideHeld"), 2.0, 2.15);
        Assert.InRange(Read(run, "acidHeld"), 57, 60);
        Assert.InRange(28 - Read(run, "chlorineLeft"), 18, 18.7);
        Assert.InRange(hours, 12, 30);
        Assert.InRange(used, 45, 90);
        ProcessVessel acid = run.VesselOf("acid");
        int gas = run.SubstanceOf("PhobosMatter_HydrogenChloride");
        Assert.InRange(acid.Moles[gas] * run.Plant.Substances[gas].MolarMass / 1000 / Read(run, "acidHeld"), 0.31, 0.33);
        Hold(run, "chlorine", "Chlorine", 28);
        Hold(run, "acid", "HydrogenChloride", 0);
        Hold(run, "acid", "Water", 0);
        Batch(run, Feed, show);
        Assert.InRange(Read(run, "hydrideHeld"), 4.1, 4.3);
    }

    [Fact]
    public void The_cage_reactor_closes_two_kilograms_of_decaborane_and_never_squeezes_its_acetylene()
    {
        PlantRun run = Make("CageReactor");
        Hold(run, "hydride", "Decaborane", 6);
        Hold(run, "carbide", "CalciumCarbide", 5);
        double worst = 0;
        void Feed()
        {
            Hold(run, "water", "Water", 9);
            int gas = run.SubstanceOf("PhobosMatter_Acetylene");
            foreach (string vessel in new[] { "generator", "reactor" })
            {
                ProcessVessel each = run.VesselOf(vessel);
                worst = Math.Max(worst, each.Moles[gas] * each.BarPerMole());
            }
        }
        string[] show = { "reactor", "pressure", "generator", "unclosed", "made", "carbideLeft", "cageHeld" };
        (double hours, double used) = Batch(run, Feed, show);
        Assert.InRange(Read(run, "cageHeld"), 2.28, 2.4);
        Assert.InRange(hours, 6, 20);
        Batch(run, Feed, show);
        Assert.InRange(Read(run, "cageHeld"), 4.65, 4.8);
        output.WriteLine($"acetylene at most {worst:0.00} bar");
        Assert.InRange(worst, 0.5, 2);
    }

    [Fact]
    public void The_arc_furnace_makes_thirty_kilograms_of_carbide_and_its_lining_is_spared()
    {
        PlantRun run = Make("ArcFurnace");
        Hold(run, "lime", "Quicklime", 54);
        Hold(run, "charcoal", "Charcoal", 49);
        Hold(run, "basket", "Steel", 500);
        int makes = run.Spec.Control("makes");
        run.Choose(makes, 1);
        string[] show = { "hearth", "mould", "unburnt", "carbideHot", "setting", "carbideHeld", "arc" };
        (double hours, double used) = Batch(run, null, show);
        Assert.InRange(Read(run, "carbideHeld"), 29, 30);
        Assert.InRange(hours, 4, 16);
        Assert.InRange(used, 75, 150);
        Assert.InRange(1 - run.HealthOf(run.Spec.Part("lining")), 0, 0.02);
        Assert.InRange(Read(run, "charge"), 499, 501);
        // And steel after it, as ever.
        run.Choose(makes, 0);
        Batch(run, null, new[] { "hearth", "unmelted", "molten", "rack" });
        Assert.InRange(Read(run, "rack"), 246, 251);
    }

    /// <summary>Lime and charcoal only part with their gas in an arc's heat: real furnaces run at 1800 to 2200 °C.</summary>
    [Theory]
    [InlineData(1500, false)]
    [InlineData(2000, true)]
    public void Carbide_is_made_only_in_an_arcs_heat(double celsius, bool made)
    {
        PlantRun run = Make("ArcFurnace");
        run.Choose(0, 0);
        ProcessVessel hearth = run.VesselOf("hearth");
        Hold(run, "hearth", "Quicklime", 26);
        Hold(run, "hearth", "Charcoal", 23);
        for (int i = 0; i < 20; i++)
        {
            hearth.Kelvin = PlantSpec.Kelvin(celsius);
            run.Advance(0.025, PlantSpec.Kelvin(20), true);
        }
        output.WriteLine($"{celsius} C: {Read(run, "carbideHot"):0.00} kg");
        Assert.Equal(made, Read(run, "carbideHot") > 1);
    }
}
