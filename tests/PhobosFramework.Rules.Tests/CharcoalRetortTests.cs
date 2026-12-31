using System;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The charcoal retort as it ships (docs/development/machines-and-chemistry/blast-furnace.md, HM188 and HM189), and the owner's two choices of 31 Dec 2026: by-products kept or burnt.</summary>
public class CharcoalRetortTests
{
    const string Retort = "PhobosPlant_CharcoalRetort";
    const double Look = 0.1;

    readonly ITestOutputHelper output;
    public CharcoalRetortTests(ITestOutputHelper output) => this.output = output;

    static double Kilograms(PlantRun run, string vessel, string substance) => PlantReading.Kilograms(run.VesselOf(vessel), run.SubstanceOf("PhobosMatter_" + substance));

    static void Choose(PlantRun run, string control, string option)
    {
        int at = run.Spec.Control(control);
        run.Choose(at, run.Spec.controls[at].options.FindIndex(each => each.key == option));
    }

    /// <summary>One batch's figures, kilograms, and its hours.</summary>
    record struct Made(double Hours, double Charcoal, double Tar, double Acid, double Spirit, double Wood);

    /// <summary>Works it for some batches and gives the last: the first is lit from cold and burns wood alone.</summary>
    Made Batches(PlantRun run, int batches = 2)
    {
        var made = new Made();
        for (int b = 0; b < batches; b++)
        {
            ShippedPlants.Feed(Retort, run);
            double wood = Kilograms(run, "wood", "Wood"), hours = 0;
            for (int finished = run.Batch!.Finished; run.Batch.Finished == finished && hours < 80; hours += Look)
            {
                if (run.WantsLighting()) run.Light();
                run.Advance(Look, PlantSpec.Kelvin(15), true);
            }
            made = new Made(hours, Kilograms(run, "charcoal", "Charcoal"), Kilograms(run, "tar", "WoodTar"), Kilograms(run, "acid", "AceticAcid"), Kilograms(run, "spirit", "Methanol"),
                wood - Kilograms(run, "wood", "Wood"));
            output.WriteLine($"batch {b + 1}: {made}");
        }
        return made;
    }

    static PlantRun Make(string byproducts = "kept", string door = "cold")
    {
        PlantRun run = ShippedPlants.Make(Retort);
        run.WearFactor = 0;
        Choose(run, "byproducts", byproducts);
        Choose(run, "door", door);
        return run;
    }

    [Fact]
    public void Three_hundred_kilograms_of_wood_gives_near_a_third_of_it_as_charcoal_within_the_day()
    {
        Made batch = Batches(Make());
        Assert.InRange(batch.Hours, 11, 17);
        Assert.InRange(batch.Charcoal, 84, 96);
        Assert.InRange(batch.Tar, 50, 62);
        Assert.InRange(batch.Acid, 12, 17);
        Assert.InRange(batch.Spirit, 4, 6);
        // Its own gas does nearly all the heating.
        Assert.InRange(batch.Wood, 300, 325);
    }

    [Fact]
    public void Burnt_its_by_products_never_have_to_be_carried_and_the_charcoal_is_the_same()
    {
        Made kept = Batches(Make()), burnt = Batches(Make("burnt"), 3);
        Assert.Equal((0, 0, 0), (burnt.Tar, burnt.Acid, burnt.Spirit));
        Assert.InRange(burnt.Charcoal / kept.Charcoal, 0.95, 1.05);
        Assert.True(burnt.Wood <= kept.Wood + 1, $"{burnt.Wood:F0} against {kept.Wood:F0}");
    }

    [Fact]
    public void Opened_hot_it_is_quicker_and_loses_much_of_its_charcoal_to_the_air()
    {
        Made cold = Batches(Make()), hot = Batches(Make(door: "hot"));
        Assert.True(hot.Hours < cold.Hours - 1, $"{hot.Hours:F1} against {cold.Hours:F1}");
        Assert.InRange(hot.Charcoal / cold.Charcoal, 0.2, 0.75);
    }

    [Fact]
    public void A_full_tank_of_vinegar_holds_up_the_next_batch_until_it_is_emptied_or_burnt()
    {
        PlantRun run = Make();
        run.VesselOf("acid").Moles[run.SubstanceOf("PhobosMatter_AceticAcid")] = 1000;
        run.VesselOf("wood").Moles[run.SubstanceOf("PhobosMatter_Wood")] = 3700;
        for (int look = 0; look < 20; look++) run.Advance(Look, PlantSpec.Kelvin(15), true);
        Assert.Equal("acidHeld", run.Batch!.Waiting?.reading);
        run.Shovel(run.Spec.Vessel("acid"), run.SubstanceOf("PhobosMatter_AceticAcid"), 1000);
        for (int look = 0; look < 5; look++) run.Advance(Look, PlantSpec.Kelvin(15), true);
        Assert.Null(run.Batch.Waiting);
    }

    [Fact]
    public void Burnt_a_tank_already_full_does_not_hold_it_up_for_ever()
    {
        PlantRun run = Make("burnt");
        run.VesselOf("acid").Moles[run.SubstanceOf("PhobosMatter_AceticAcid")] = 1000;
        run.VesselOf("wood").Moles[run.SubstanceOf("PhobosMatter_Wood")] = 3700;
        run.Light();
        for (int look = 0; look < 240 && run.Batch!.Waiting != null || look < 5; look++) run.Advance(Look, PlantSpec.Kelvin(15), true);
        Assert.Null(run.Batch!.Waiting);
    }

    /// <summary>Its charcoal, tar, vinegar and spirit are all the carbon that did not go up the chimney: nothing is made of nothing.</summary>
    [Fact]
    public void What_comes_out_was_in_the_wood()
    {
        PlantRun run = Make();
        ShippedPlants.Feed(Retort, run);
        var atoms = run.Plant.Atoms();
        run.Light();
        for (int look = 0; look < 300; look++) run.Advance(Look, PlantSpec.Kelvin(15), true);
        foreach ((string atom, double moles) in run.Plant.Atoms()) Assert.Equal(atoms[atom], moles, 1e-4 * Math.Max(1, Math.Abs(atoms[atom])));
    }
}
