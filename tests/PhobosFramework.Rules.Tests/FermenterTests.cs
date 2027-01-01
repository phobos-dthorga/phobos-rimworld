using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The living culture, what a works' food is worth, and the fermenter as it ships
/// (docs/development/machines-and-chemistry/fine-chemicals-medicines.md, FC81 and FC82).
/// </summary>
public class FermenterTests
{
    const string Works = "PhobosPlant_Fermenter";
    const double Look = 0.1;

    readonly ITestOutputHelper output;

    public FermenterTests(ITestOutputHelper output) => this.output = output;

    static double Kilograms(PlantRun run, string vessel, string substance) =>
        run.VesselOf(vessel).Moles[run.SubstanceOf("PhobosMatter_" + substance)] * run.Plant.Substances[run.SubstanceOf("PhobosMatter_" + substance)].MolarMass / 1000;

    static PlantRun Make(double proteinKilograms)
    {
        PlantRun run = ShippedPlants.Make(Works, 20);
        run.WearFactor = 0;
        int lysine = run.SubstanceOf("PhobosMatter_Lysine");
        run.VesselOf("hopper").Moles[lysine] = proteinKilograms * 1000 / run.Plant.Substances[lysine].MolarMass;
        return run;
    }

    // ---- CultureRule ----

    [Fact]
    public void A_kept_culture_grows_to_full_in_three_days()
    {
        double strength = CultureRule.Faint;
        for (double hours = 0; hours < CultureRule.GrowsOverDays * 24; hours += 1) (_, strength) = CultureRule.Live(0, strength, 1, true);
        Assert.Equal(1, strength, 3);
    }

    [Fact]
    public void An_unkept_culture_is_safe_for_six_hours_and_then_falls_away()
    {
        (double unkept, double strength) = (0.0, 1.0);
        for (double hours = 0; hours < CultureRule.Grace; hours += 0.5) (unkept, strength) = CultureRule.Live(unkept, strength, 0.5, false);
        Assert.Equal(1, strength, 6);
        Assert.Equal(CultureRule.Grace, unkept, 6);
        for (double hours = 0; hours < CultureRule.FallsOverDays * 24; hours += 0.5) (unkept, strength) = CultureRule.Live(unkept, strength, 0.5, false);
        Assert.True(strength <= CultureRule.Faint, $"after the grace and a day it is {strength:0.000}");
    }

    [Fact]
    public void Being_kept_needs_food_warmth_and_power()
    {
        Assert.True(CultureRule.Kept(true, 30, true));
        Assert.False(CultureRule.Kept(false, 30, true));
        Assert.False(CultureRule.Kept(true, 30, false));
        Assert.False(CultureRule.Kept(true, CultureRule.ColdestCelsius - 1, true));
        Assert.False(CultureRule.Kept(true, CultureRule.HottestCelsius + 1, true));
    }

    [Fact]
    public void A_dead_culture_starts_again_from_fresh_food()
    {
        (double unkept, double strength) = CultureRule.Live(40, 0, 1, true);
        Assert.Equal(0, unkept, 6);
        Assert.True(strength > 0, "fresh food starts another");
    }

    // ---- FoodFeedRule ----

    [Fact]
    public void Flesh_goes_twice_as_far_as_grain_or_greens()
    {
        Assert.Equal(2 * FoodFeedRule.OfFood(1, false), FoodFeedRule.OfFood(1, true), 9);
        Assert.Equal(0, FoodFeedRule.OfFood(0, true), 9);
        Assert.Equal(0, FoodFeedRule.OfFood(-1, true), 9);
    }

    [Fact]
    public void A_body_goes_in_as_what_is_left_of_it()
    {
        Assert.True(FoodFeedRule.OfBody(10) > FoodFeedRule.OfBody(5), "more leavings, more protein");
        Assert.Equal(0, FoodFeedRule.OfBody(0), 9);
    }

    // ---- The fermenter as it ships ----

    [Fact]
    public void It_makes_about_ten_drums_of_broth_a_day()
    {
        PlantRun run = Make(3);
        for (double hours = 0; hours < 24; hours += Look) run.Advance(Look, PlantSpec.Kelvin(20), true);
        double made = Kilograms(run, "drum", "Cadaverine") + Kilograms(run, "tank", "Cadaverine");
        double drums = made / 0.024;
        output.WriteLine($"a day gives {made:0.000} kg of the amine, {drums:0.0} drums; tank {run.VesselOf("tank").Kelvin - 273.15:0} C, food left {Kilograms(run, "hopper", "Lysine") + Kilograms(run, "tank", "Lysine"):0.00} kg");
        Assert.InRange(drums, 8, 13);
    }

    [Fact]
    public void A_culture_of_no_strength_makes_nothing()
    {
        PlantRun run = Make(3);
        run.VesselOf("tank").CatalystActivity = 0;
        for (double hours = 0; hours < 24; hours += Look) run.Advance(Look, PlantSpec.Kelvin(20), true);
        Assert.Equal(0, Kilograms(run, "drum", "Cadaverine") + Kilograms(run, "tank", "Cadaverine"), 6);
    }

    [Fact]
    public void Half_a_culture_makes_about_half_as_much()
    {
        PlantRun whole = Make(3), half = Make(3);
        half.VesselOf("tank").CatalystActivity = 0.5;
        for (double hours = 0; hours < 24; hours += Look)
        {
            whole.Advance(Look, PlantSpec.Kelvin(20), true);
            half.Advance(Look, PlantSpec.Kelvin(20), true);
        }
        double one = Kilograms(whole, "drum", "Cadaverine") + Kilograms(whole, "tank", "Cadaverine");
        double two = Kilograms(half, "drum", "Cadaverine") + Kilograms(half, "tank", "Cadaverine");
        output.WriteLine($"whole {one:0.000} kg, half {two:0.000} kg");
        Assert.InRange(two / one, 0.4, 0.6);
    }

    [Fact]
    public void With_nothing_to_eat_it_makes_nothing()
    {
        PlantRun run = Make(0);
        for (double hours = 0; hours < 24; hours += Look) run.Advance(Look, PlantSpec.Kelvin(20), true);
        Assert.Equal(0, Kilograms(run, "drum", "Cadaverine") + Kilograms(run, "tank", "Cadaverine"), 6);
    }

    [Fact]
    public void What_it_makes_weighs_what_its_food_weighed_less_the_gas()
    {
        PlantRun run = Make(1);
        double before = Kilograms(run, "hopper", "Lysine");
        for (double hours = 0; hours < 24 * 4; hours += Look) run.Advance(Look, PlantSpec.Kelvin(20), true);
        double lysine = before - Kilograms(run, "hopper", "Lysine") - Kilograms(run, "tank", "Lysine");
        double amine = Kilograms(run, "drum", "Cadaverine") + Kilograms(run, "tank", "Cadaverine");
        // Every mole of lysine (146.19 g) gives one of the amine (102.18 g) and one of carbon dioxide: 0.699 of the mass stays.
        output.WriteLine($"{lysine:0.000} kg of lysine gave {amine:0.000} kg of the amine, a share of {amine / lysine:0.000}");
        Assert.InRange(amine / lysine, 0.69, 0.71);
    }
}
