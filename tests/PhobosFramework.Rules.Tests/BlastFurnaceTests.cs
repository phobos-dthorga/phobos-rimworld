using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The blast furnace, the steel converter and the open hearth as they ship (docs/development/machines-and-chemistry/blast-furnace.md, HM190 to HM222), and the rules beside
/// them: the hearth that must not set, the ore in the ground, and who goes without power first.
/// </summary>
public class BlastFurnaceTests
{
    const string Furnace = ShippedPlants.Furnace, Converter = "PhobosPlant_SteelConverter", OpenHearth = "PhobosPlant_OpenHearth", Lances = "PhobosChemistry_UpgradeFurnaceLances";
    const double Look = 0.1, PigKg = 5;

    readonly ITestOutputHelper output;
    public BlastFurnaceTests(ITestOutputHelper output) => this.output = output;

    static PlantRun Choose(PlantRun run, string control, string option)
    {
        int at = run.Spec.Control(control), chosen = run.Spec.controls[at].options.FindIndex(each => each.key == option);
        Assert.True(chosen >= 0, control + " has no " + option);
        run.Choose(at, chosen);
        return run;
    }

    static PlantRun Make(string plant = Furnace, string? upgrade = null)
    {
        PlantRun run = ShippedPlants.Make(plant);
        run.WearFactor = 1;
        if (upgrade != null) run.Fit(ShippedPlants.Upgrades[upgrade].changes);
        return run;
    }

    static double Celsius(PlantRun run, string vessel = "hearth") => PlantSpec.Celsius(run.VesselOf(vessel).Kelvin);
    static double Held(PlantRun run, string vessel, string substance) => PlantReading.Kilograms(run.VesselOf(vessel), run.SubstanceOf("PhobosMatter_" + substance));

    /// <summary>A mean day's kilograms, each out of or into a store, and the kilowatts of electricity.</summary>
    record struct Work(double Iron, double Slag, double Gas, double Charcoal, double Ore, double Kilowatts, double Asphalt);

    static Work Run(PlantRun run, double hours, bool powered = true, bool tapped = true, double asphalt = 0, double steel = 0)
    {
        var sum = new Work();
        double Used(string store, string substance, double before) => (before - Held(run, store, substance)) * 24 / hours;
        for (int look = 0; look < Math.Round(hours / Look); look++)
        {
            ShippedPlants.Feed(Furnace, run);
            if (steel > 0) run.VesselOf("steel").Moles[run.SubstanceOf("PhobosMatter_Steel")] = steel;
            if (asphalt > 0) run.VesselOf("asphalt").Moles[run.SubstanceOf("PhobosMatter_Residue")] = asphalt;
            if (tapped) ShippedPlants.Tap(run);
            if (run.WantsLighting()) run.Light();
            double coal = Held(run, "charcoal", "Charcoal"), ore = Held(run, "ore", "Haematite") + Held(run, "ore", "Silica"), oil = asphalt > 0 ? Held(run, "asphalt", "Residue") : 0;
            run.Advance(Look, PlantSpec.Kelvin(15), powered);
            sum.Iron += Held(run, "pigs", "PigIron") * 24 / hours;
            sum.Slag += Held(run, "slag", "Slag") * 24 / hours;
            sum.Gas += (Held(run, "gas", "CarbonMonoxide") * 24 + PlantReading.FlowPerDay(run, run.Spec.Device("flare"), run.SubstanceOf("PhobosMatter_CarbonMonoxide")) * Look) / hours;
            sum.Charcoal += Used("charcoal", "Charcoal", coal);
            sum.Ore += (ore - Held(run, "ore", "Haematite") - Held(run, "ore", "Silica")) * 24 / hours;
            if (asphalt > 0) sum.Asphalt += Used("asphalt", "Residue", oil);
            sum.Kilowatts += run.Plant.Kilowatts() * Look / hours;
        }
        return sum;
    }

    /// <summary>A furnace a week after it was lit, at its steady work.</summary>
    static PlantRun Steady(Func<PlantRun, PlantRun>? set = null, string? upgrade = null, double asphalt = 0, double steel = 0)
    {
        PlantRun run = Make(upgrade: upgrade);
        set?.Invoke(run);
        Run(run, 24 * 7, asphalt: asphalt, steel: steel);
        return run;
    }

    // ---- The furnace (HM195 to HM209) ----

    [Fact]
    public void It_makes_about_fifty_pigs_a_day_from_ore_stone_and_charcoal_and_has_gas_to_spare()
    {
        PlantRun run = Steady(each => Choose(each, "slag", "kept"));
        Work day = Run(run, 72);
        output.WriteLine($"{day}, hearth {Celsius(run):F0} C");
        Assert.InRange(day.Iron, 235, 265);
        Assert.InRange(day.Ore, 345, 395);
        Assert.InRange(day.Charcoal, 190, 225);
        Assert.InRange(day.Slag, 40, 62);
        Assert.InRange(day.Kilowatts, 4, 5);
        // Of the ore's iron, nearly all: 0.93 of it is haematite, and that is 0.70 iron.
        Assert.InRange(day.Iron / (day.Ore * 0.93 * 0.699), 0.93, 1.06);
        // Enough gas for one works boiler, no more: 10.1 MJ a kilogram.
        Assert.InRange(day.Gas * 10.1 / 86.4, 18, 32);
        Assert.InRange(Celsius(run), 1450, 1680);
    }

    /// <summary>From lighting to full work is most of a week: its brick weighs tons.</summary>
    [Fact]
    public void Newly_lit_it_comes_to_its_work_over_days()
    {
        PlantRun run = Make();
        double first = Run(run, 24).Iron, second = Run(run, 24).Iron;
        Run(run, 48);
        double fifth = Run(run, 24).Iron;
        output.WriteLine($"{first:F0}, {second:F0}, then {fifth:F0} on the fifth day");
        Assert.True(first < 60 && first < second && second < fifth && fifth > 220);
    }

    [Fact]
    public void Mined_steel_wants_less_charcoal_and_comes_out_as_no_more_than_itself()
    {
        PlantRun run = Steady(each => Choose(each, "charge", "steel"), steel: 17000);
        double before = 0, taken = 0;
        Work day = default;
        for (int part = 0; part < 30; part++)
        {
            Work some = Run(run, 2.4, steel: 17000);
            day.Iron += some.Iron / 30;
            day.Charcoal += some.Charcoal / 30;
            taken += PlantReading.FlowPerDay(run, run.Spec.Device("steelIn"), run.SubstanceOf("PhobosMatter_Steel")) / 30;
        }
        output.WriteLine($"{day.Iron:F0} kg of pig iron from {taken:F0} kg of steel on {day.Charcoal:F0} kg of charcoal a day ({before})");
        Assert.InRange(day.Iron, 310, 380);
        Assert.InRange(day.Charcoal, 120, 165);
        // Carbon and all, a few in the hundred more than the steel, and never a pig more than its 4 in the hundred of carbon and silicon.
        Assert.InRange(day.Iron / taken, 0.9, 1.1);
    }

    /// <summary>Nobody taps it: it goes on for some eight hours, then blows softly, takes no ore, and does not choke or go cold.</summary>
    [Fact]
    public void Left_untapped_it_slows_itself_and_a_tap_sets_it_right()
    {
        PlantRun run = Steady();
        run.SetHealth(run.Spec.Part("taphole"), 1);
        Assert.InRange(Run(run, 6, tapped: false).Ore, 300, 420);
        Run(run, 18, tapped: false);
        Work left = Run(run, 24, tapped: false);
        output.WriteLine($"untapped: {left}, hearth {Celsius(run):F0} C with {Held(run, "hearth", "PigIron"):F0} kg of iron");
        Assert.InRange(left.Ore, 0, 5);
        Assert.InRange(left.Iron, 0, 5);
        Assert.True(Celsius(run) > HearthRule.RunsAbove);
        Run(run, 24);
        Assert.InRange(Run(run, 24).Iron, 200, 290);
    }

    /// <summary>Banked with the power off it keeps its iron running for days, on charcoal and the draught of its own chimney; full on, with none, it does not last so long.</summary>
    [Fact]
    public void Banked_it_waits_out_days_with_no_power()
    {
        PlantRun run = Steady();
        Choose(run, "blast", "banked");
        Work rest = Run(run, 24 * 4, powered: false);
        output.WriteLine($"banked, no power, four days: {rest}, hearth {Celsius(run):F0} C");
        Assert.InRange(rest.Ore, 0, 1);
        // It burns what lies in its shaft, and asks no more of the bin.
        Assert.InRange(rest.Charcoal, 0, 80);
        Assert.True(Celsius(run) > HearthRule.SetsBelow + 50);
        Assert.InRange(rest.Kilowatts, 0, 0.01);
    }

    [Fact]
    public void Half_blast_makes_about_half()
    {
        PlantRun run = Steady(each => Choose(each, "blast", "half"));
        Work day = Run(run, 72);
        output.WriteLine($"half: {day}");
        Assert.InRange(day.Iron, 105, 150);
        Assert.InRange(day.Kilowatts, 1.6, 3.2);
    }

    // ---- Its lances (HM205 to HM207) ----

    [Fact]
    public void Oil_at_the_tuyeres_saves_a_fifth_of_the_charcoal_and_none_of_the_iron()
    {
        PlantRun plain = Steady(upgrade: Lances), oiled = Steady(each => Choose(each, "lances", "asphalt"), Lances, asphalt: 180), dry = Steady(each => Choose(each, "lances", "asphalt"), Lances);
        Work without = Run(plain, 72), with = Run(oiled, 72, asphalt: 180), empty = Run(dry, 72);
        output.WriteLine($"without {without}\nwith {with}\nwith none piped in {empty}");
        Assert.InRange(with.Charcoal / without.Charcoal, 0.72, 0.86);
        // Within a tap's worth in three days, and on a little more electricity: the blower squeezes the oil's air too, into a fuller hearth.
        Assert.InRange(with.Iron / without.Iron, 0.9, 1.1);
        Assert.InRange(with.Ore / without.Ore, 0.98, 1.02);
        Assert.InRange(with.Kilowatts / without.Kilowatts, 1, 1.2);
        Assert.InRange(with.Asphalt, 20, 32);
        // An empty tank saves nothing: what it saves is the oil's own heat and breath.
        Assert.InRange(empty.Charcoal / without.Charcoal, 0.97, 1.03);
        Assert.InRange(Celsius(oiled), 1450, 1750);
    }

    // ---- What becomes of the iron (HM214 to HM218) ----

    static (double hours, double billets, double pigs, double scrap, double steam, double oxygen, double gas) Heat(PlantRun run, int heats, double limit)
    {
        string plant = ShippedPlants.Plants.First(each => each.Value == run.Spec).Key;
        double hours = 0, billets = 0, pigs = 0, scrap = 0, steam = 0, oxygen = 0, gas = 0;
        while (billets < 249 * heats && hours < limit)
        {
            ShippedPlants.Feed(plant, run);
            if (run.WantsLighting()) run.Light();
            double iron = Held(run, "pigs", "PigIron"), steel = Held(run, "scrap", "Steel"), breath = plant == Converter ? Held(run, "oxygen", "LiquidOxygen") : 0, fuel = plant == OpenHearth ? Held(run, "gas", "CarbonMonoxide") : 0;
            run.Advance(Look, PlantSpec.Kelvin(15), true);
            hours += Look;
            billets += Held(run, "billets", "Steel");
            pigs += iron - Held(run, "pigs", "PigIron");
            scrap += steel - Held(run, "scrap", "Steel");
            if (plant == Converter) oxygen += breath - Held(run, "oxygen", "LiquidOxygen");
            else gas += fuel - Held(run, "gas", "CarbonMonoxide");
        }
        return (hours, billets, pigs, scrap, steam, oxygen, gas);
    }

    [Fact]
    public void The_converter_blows_a_heat_in_a_few_hours_and_its_steel_is_no_more_than_went_in()
    {
        var one = Heat(Make(Converter), 1, 24);
        output.WriteLine($"converter: {one}");
        Assert.InRange(one.billets, 248, 251);
        Assert.InRange(one.hours, 3, 7);
        Assert.InRange(one.pigs, 185, 205);
        Assert.InRange(one.scrap, 58, 68);
        Assert.InRange(one.oxygen, 20, 34);
        Assert.True(one.billets < one.pigs + one.scrap);
    }

    [Fact]
    public void The_open_hearth_takes_most_of_a_day_and_twice_the_scrap_on_nothing_but_furnace_gas()
    {
        PlantRun hearth = Make(OpenHearth);
        var first = Heat(hearth, 1, 60);
        var next = Heat(hearth, 1, 60);
        output.WriteLine($"open hearth: {first}, then {next}");
        Assert.InRange(next.billets, 248, 251);
        Assert.InRange(next.hours, 10, 18);
        Assert.InRange(next.scrap, 115, 135);
        Assert.True(next.billets < next.pigs + next.scrap);
        // One furnace has the gas to spare for it.
        Assert.InRange(next.gas * 24 / next.hours, 80, 160);
    }

    // ---- The rules beside them ----

    [Fact]
    public void A_hearth_is_told_of_a_day_before_it_sets_and_again_at_six_hours()
    {
        double cooling = 0;
        double celsius = 1500;
        for (int look = 0; look < 60; look++, celsius -= 1) cooling = HearthRule.Cooling(cooling, celsius, celsius - 1, Look);
        Assert.InRange(cooling, 9.9, 10.01);
        Assert.Equal((celsius - HearthRule.SetsBelow) / cooling, HearthRule.HoursLeft(celsius, cooling), 6);
        Assert.Equal(double.PositiveInfinity, HearthRule.HoursLeft(1500, -3));
        Assert.Equal(double.PositiveInfinity, HearthRule.HoursLeft(1500, 0.2));
        Assert.Equal(0, HearthRule.HoursLeft(900, 5));
        Assert.Equal(0, HearthRule.Said(0, 30));
        Assert.Equal(1, HearthRule.Said(0, 20));
        Assert.Equal(2, HearthRule.Said(1, 5));
        // It eases a little and is not said again until it has had its day back.
        Assert.Equal(1, HearthRule.Said(1, 23));
        Assert.Equal(2, HearthRule.Said(2, 10));
        Assert.Equal(0, HearthRule.Said(2, 100));
        Assert.True(HearthRule.Sets(1099) && !HearthRule.Sets(1101));
        Assert.False(HearthRule.Charged(10));
        Assert.True(HearthRule.Charged(60));
        Assert.Equal(12, HearthRule.Pigs(62, PigKg));
        Assert.Equal(12, HearthRule.Pigs(60, PigKg));
        Assert.Equal(0, HearthRule.Pigs(4, PigKg));
    }

    [Fact]
    public void Ore_lies_only_in_iron_country_and_where_nobody_knows_only_in_hills()
    {
        Assert.Equal(0, SeedOreRule.Lumps(11, 0.44));
        Assert.True(SeedOreRule.Lumps(11, 0.5) < SeedOreRule.Lumps(11, 0.9));
        Assert.Equal(SeedOreRule.Lumps(11, 1), SeedOreRule.Lumps(11, 3));
        Assert.Equal(0, SeedOreRule.LumpsByHills(8));
        Assert.InRange(SeedOreRule.LumpsByHills(15), 1, 3);
    }

    [Fact]
    public void As_few_machines_as_may_be_go_out_for_the_furnace_and_none_in_vain()
    {
        Assert.Empty(PowerFirstRule.PutOut(5000, 4500, new double[] { 100, 200 })!);
        // The smallest that is enough by itself.
        Assert.Equal(new[] { 2 }, PowerFirstRule.PutOut(-500, 4500, new double[] { 900, 12000, 6000, 300 })!);
        // None is: the largest first, then the smallest that makes up the rest.
        Assert.Equal(new[] { 1, 3 }, PowerFirstRule.PutOut(0, 4500, new double[] { 2500, 4000, 2000, 600 })!);
        // All of them together are not enough, so nothing goes out.
        Assert.Null(PowerFirstRule.PutOut(0, 4500, new double[] { 1000, 2000 }));
        Assert.Null(PowerFirstRule.PutOut(0, 4500, Array.Empty<double>()));
    }

    [Fact]
    public void The_standby_blower_burns_a_kilogram_and_a_third_an_hour()
    {
        Assert.InRange(StandbyRule.KilogramsPerHour(4.5), 1.2, 1.5);
        Assert.Equal(0, StandbyRule.KilogramsPerHour(-1));
    }

    [Fact]
    public void A_tap_hole_just_opened_wants_nobody()
    {
        Assert.False(PlantCareRule.WantsHands(1));
        Assert.True(PlantCareRule.WantsHands(0.9));
        Assert.True(PlantCareRule.HandsLate < PlantCareRule.LongLeft);
    }
}
