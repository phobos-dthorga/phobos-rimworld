using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The rotary kiln as it ships, in its three lengths, and what stopping it hot does (docs/development/machines-and-chemistry/kiln-and-cement.md, HM280 to HM291).</summary>
public class RotaryKilnTests
{
    const string Kiln = "PhobosPlant_RotaryKiln", Of30 = "", Of24 = "PhobosChemistry_RotaryKilnMedium", Of18 = "PhobosChemistry_RotaryKilnShort";
    const double Look = 0.1;

    readonly ITestOutputHelper output;
    public RotaryKilnTests(ITestOutputHelper output) => this.output = output;

    static void Choose(PlantRun run, string control, string option)
    {
        int at = run.Spec.Control(control), chosen = run.Spec.controls[at].options.FindIndex(each => each.key == option);
        Assert.True(chosen >= 0, control + " has no " + option);
        run.Choose(at, chosen);
    }

    static PlantRun Make(string length = Of30, string fuel = "chemfuel", string makes = "clinker")
    {
        PlantRun run = ShippedPlants.Make(Kiln);
        run.WearFactor = 0;
        if (length != Of30) run.Fit(ShippedPlants.Makes[length].changes);
        Choose(run, "fuel", fuel);
        Choose(run, "makes", makes);
        return run;
    }

    static double Celsius(PlantRun run) => run.VesselOf("burning").Kelvin - PlantSpec.ZeroCelsius;

    /// <summary>A day's figures: the kilograms made of clinker and of quicklime, and the mean kilowatts of its fire and of its steam.</summary>
    record struct Work(double Clinker, double Lime, double Fire, double Steam)
    {
        public double GigajoulesATonne => Fire * 86.4 / (Clinker + Lime);
    }

    static Work Run(PlantRun run, double hours, bool powered = true)
    {
        var sum = new Work();
        int looks = (int)Math.Round(hours / Look), clinkerOut = run.Spec.Device("clinkerOut"), limeOut = run.Spec.Device("limeOut");
        for (int look = 0; look < looks; look++)
        {
            ShippedPlants.Feed(Kiln, run);
            run.VesselOf("charcoal").Moles[run.SubstanceOf("PhobosMatter_Charcoal")] = 1500;
            run.VesselOf("tar").Moles[run.SubstanceOf("PhobosMatter_WoodTar")] = 1100;
            run.VesselOf("methanol").Moles[run.SubstanceOf("PhobosMatter_Methanol")] = 6000;
            if (powered && run.WantsLighting()) run.Light();
            run.Advance(Look, PlantSpec.Kelvin(15), powered);
            sum.Clinker += PlantReading.FlowPerDay(run, clinkerOut, run.SubstanceOf("PhobosMatter_Clinker")) / looks;
            sum.Lime += PlantReading.FlowPerDay(run, limeOut, run.SubstanceOf("PhobosMatter_Quicklime")) / looks;
            foreach (ProcessDevice device in run.Plant.Devices.Where(device => device.Kind == ProcessDeviceKind.Burner)) sum.Fire += PlantReading.BurnedKilowatts(run.Plant, device) / looks;
            sum.Steam += run.DeviceOf("steam").MainKilowatts / looks;
        }
        return sum;
    }

    /// <summary>What each length is for: less made from more fuel, the shorter it is, as its smoke leaves hotter (HM283).</summary>
    [Theory]
    [InlineData(Of30, 280, 320, 5.3, 6.3)]
    [InlineData(Of24, 215, 255, 6.3, 7.3)]
    [InlineData(Of18, 175, 210, 7.2, 8.4)]
    public void Each_length_makes_its_clinker_for_its_fuel(string length, double least, double most, double leastFuel, double mostFuel)
    {
        PlantRun run = Make(length);
        Run(run, 72);
        Work day = Run(run, 24);
        output.WriteLine($"{length}: {day}, {day.GigajoulesATonne:F1} GJ/t at {Celsius(run):F0} C");
        Assert.InRange(day.Clinker, least, most);
        Assert.InRange(day.GigajoulesATonne, leastFuel, mostFuel);
        Assert.InRange(Celsius(run), 1400, 1500);
        Assert.True(day.Steam > 1);
        Assert.Equal(0, day.Lime);
    }

    [Fact]
    public void Its_first_clinker_comes_within_the_day()
    {
        foreach ((string length, double least, double most) in new[] { (Of30, 15.0, 22.0), (Of24, 18, 25), (Of18, 22, 30) })
        {
            PlantRun run = Make(length);
            double hours = 0;
            for (; hours < 48 && Run(run, Look).Clinker <= 0; hours += Look) { }
            output.WriteLine($"{length}: first clinker after {hours:F1} h");
            Assert.InRange(hours, least, most);
        }
    }

    [Theory]
    [InlineData("charcoal")]
    [InlineData("tar")]
    [InlineData("methanol")]
    public void Each_fuel_is_hot_enough_for_clinker(string fuel)
    {
        PlantRun run = Make(fuel: fuel);
        Run(run, 72);
        Work day = Run(run, 24);
        output.WriteLine($"{fuel}: {day} at {Celsius(run):F0} C");
        Assert.InRange(day.Clinker, 240, 330);
    }

    [Fact]
    public void Set_to_quicklime_it_makes_nothing_else_at_a_lower_heat()
    {
        PlantRun run = Make(makes: "lime");
        Run(run, 72);
        Work day = Run(run, 24);
        Assert.InRange(day.Lime, 210, 260);
        Assert.Equal(0, day.Clinker);
        Assert.InRange(Celsius(run), 1080, 1200);
        // The shorter ones make less of it as well.
        PlantRun shorter = Make(Of18, makes: "lime");
        Run(shorter, 72);
        Assert.InRange(Run(shorter, 24).Lime / day.Lime, 0.5, 0.8);
    }

    [Fact]
    public void Banked_it_burns_a_tenth_takes_no_stone_and_is_ready_within_hours()
    {
        PlantRun run = Make();
        Run(run, 72);
        double full = Run(run, 24).Fire;
        Choose(run, "fire", "banked");
        Run(run, 72);
        Work banked = Run(run, 24);
        Assert.InRange(banked.Fire / full, 0.04, 0.15);
        Assert.InRange(banked.Clinker, 0, 1e-6);
        Assert.InRange(Celsius(run), 900, 1000);
        Choose(run, "fire", "full");
        double hours = 0;
        for (; hours < 24 && Run(run, Look).Clinker <= 0; hours += Look) { }
        output.WriteLine($"clinker again after {hours:F1} h from banked");
        Assert.InRange(hours, 0, 14);
    }

    /// <summary>The power fails: its fan stops and the fire goes out, but the heat stays in the brick for days, which is what bends it.</summary>
    [Fact]
    public void Without_power_its_fire_goes_out_and_it_stays_hot_far_longer_than_it_may_stand()
    {
        PlantRun run = Make();
        Run(run, 72);
        Run(run, 1, powered: false);
        Assert.False(run.DeviceOf("chemfuelBurner").Lit);
        Assert.Equal(0, run.DeviceOf("drive").Working);
        Run(run, KilnRule.BendsAfter * 4, powered: false);
        Assert.True(Celsius(run) > KilnRule.HotAbove, Celsius(run) + " degrees");
        Assert.False(run.ShutOff);
    }

    [Fact]
    public void With_its_fire_set_to_out_it_is_cool_enough_to_mend_in_about_a_day_and_turns_all_the_while()
    {
        PlantRun run = Make();
        Run(run, 72);
        Choose(run, "fire", "out");
        Assert.True(run.ShutOff);
        double hours = 0, still = 0;
        for (; hours < 80 && Celsius(run) > 65; hours += Look)
        {
            Run(run, Look);
            still = KilnRule.Stood(still, Look, run.Duty(run.Spec.Device("drive")) > 0.01, Celsius(run));
            Assert.Equal(0, still);
        }
        output.WriteLine($"cool enough to mend after {hours:F1} h");
        Assert.InRange(hours, 16, 32);
    }

    [Fact]
    public void Its_books_keep_whole_with_the_smoke_going_back_up_it_and_the_air_coming_through_its_cooler()
    {
        PlantRun run = Make();
        Run(run, 48);
        double energy = run.Plant.Energy();
        SortedDictionary<string, double> atoms = run.Plant.Atoms();
        for (int look = 0; look < 240; look++) run.Advance(Look, PlantSpec.Kelvin(15), true);
        Assert.Equal(energy, run.Plant.Energy(), 21.0 * 86.4e6 * 1e-4);
        foreach ((string atom, double moles) in run.Plant.Atoms()) Assert.Equal(atoms[atom], moles, 1e-4 * Math.Max(1, Math.Abs(atoms[atom])));
    }

    // ---- The shell that must turn (HM289 to HM291) ----

    [Fact]
    public void A_hot_kiln_that_stands_bends_after_four_hours_and_one_that_turns_or_is_cool_never_does()
    {
        double Stands(double hours, bool turns, double celsius)
        {
            double stood = 0;
            for (double done = 0; done < hours - 1e-9; done += Look) stood = KilnRule.Stood(stood, Look, turns, celsius);
            return stood;
        }
        Assert.False(KilnRule.Bends(Stands(3.8, false, 1450)));
        Assert.True(KilnRule.Bends(Stands(4.1, false, 1450)));
        Assert.False(KilnRule.Bends(Stands(100, true, 1450)));
        Assert.False(KilnRule.Bends(Stands(100, false, KilnRule.HotAbove - 1)));
        // Turned once in good time, it starts again from nothing.
        Assert.Equal(0, KilnRule.Stood(3.9, Look, true, 1450));
    }

    [Fact]
    public void The_standby_drive_creeps_while_its_tank_lasts()
    {
        double held = PlantReading.Kilograms(Filled("standby"), -1), hours = 0;
        for (; hours < 200; hours++)
        {
            (double burns, bool enough) = KilnRule.Creeps(held, 12, 1);
            Assert.True(burns <= held);
            held -= burns;
            if (!enough) break;
        }
        Assert.InRange(hours / 24, 2, 3.5);
        Assert.Equal((0, false), KilnRule.Creeps(0, 12, 1));

        static ProcessVessel Filled(string tank)
        {
            PlantRun run = ShippedPlants.Make(Kiln);
            int at = run.Spec.Vessel(tank);
            foreach ((string cut, double share) in new[] { ("Naphtha", 0.30), ("Kerosene", 0.45), ("GasOil", 0.25) })
            {
                run.Put(at, run.SubstanceOf("PhobosMatter_" + cut), 32 * share);
            }
            return run.Plant.Vessels[at];
        }
    }

    [Fact]
    public void Its_band_of_light_comes_up_one_side_and_goes_down_the_other()
    {
        Assert.Equal(-1, KilnRule.Shine(0).across, 6);
        Assert.Equal((0, 1), (Math.Round(KilnRule.Shine(0.5).across, 6), Math.Round(KilnRule.Shine(0.5).strength, 6)));
        Assert.InRange(KilnRule.Shine(0.999).across, 0.99, 1);
        Assert.InRange(KilnRule.Shine(7.999).strength, 0, 0.01);
        Assert.Equal(KilnRule.Shine(0.25), KilnRule.Shine(3.25));
    }

    /// <summary>A bent shell turns, moves and burns nothing, so the kiln waits for its mending and never half works.</summary>
    [Fact]
    public void Bent_it_does_nothing_at_all()
    {
        PlantRun run = Make();
        Run(run, 72);
        run.SetHealth(run.Spec.Part("shell"), 0);
        Work day = Run(run, 24);
        Assert.InRange(day.Fire, 0, 1.2);
        Assert.InRange(day.Clinker, 0, 25);
        Assert.InRange(run.DeviceOf("drive").Working, 0, 0.06);
    }

    // ---- The mill beside it (HM292 to HM294) ----

    [Fact]
    public void The_mill_grinds_two_kilns_clinker_and_loses_none_of_it()
    {
        PlantRun mill = ShippedPlants.Make("PhobosPlant_CementMill");
        mill.WearFactor = 0;
        double made = 0, power = 0;
        int clinker = mill.SubstanceOf("PhobosMatter_Clinker");
        for (int look = 0; look < 240; look++)
        {
            ShippedPlants.Feed("PhobosPlant_CementMill", mill);
            mill.Advance(Look, PlantSpec.Kelvin(15), true);
            made += PlantReading.Kilograms(mill.VesselOf("cement"), clinker);
            power += mill.Plant.Kilowatts() / 240;
        }
        output.WriteLine($"{made:F0} kg of cement a day for {power:F1} kW");
        Assert.InRange(made, 560, 640);
        Assert.InRange(power, 2.5, 3.6);
        // Without power it grinds nothing.
        ShippedPlants.Feed("PhobosPlant_CementMill", mill);
        mill.Advance(1, PlantSpec.Kelvin(15), false);
        Assert.Equal(0, PlantReading.Kilograms(mill.VesselOf("cement"), clinker));
    }

    /// <summary>A blast furnace's slag goes in with the clinker, as much again and never more, and none of it alone (HM293).</summary>
    [Theory]
    [InlineData(620, 1)]
    [InlineData(0, 0)]
    public void Slag_makes_as_much_cement_again_and_none_without_clinker(double clinkerMoles, double times)
    {
        PlantRun mill = ShippedPlants.Make("PhobosPlant_CementMill");
        mill.WearFactor = 0;
        int clinker = mill.SubstanceOf("PhobosMatter_Clinker"), slag = mill.SubstanceOf("PhobosMatter_Slag");
        double ground = 0, beside = 0;
        for (int look = 0; look < 240; look++)
        {
            ShippedPlants.Feed("PhobosPlant_CementMill", mill);
            mill.VesselOf("clinker").Moles[clinker] = clinkerMoles;
            mill.VesselOf("slag").Moles[slag] = 1200;
            mill.Advance(Look, PlantSpec.Kelvin(15), true);
            ground += PlantReading.Kilograms(mill.VesselOf("cement"), clinker);
            beside += PlantReading.Kilograms(mill.VesselOf("cement"), slag);
        }
        output.WriteLine($"{ground:F0} kg of clinker and {beside:F0} kg of slag a day");
        Assert.InRange(beside, 0, ground * 1.03 + 0.01);
        if (times > 0) Assert.InRange(beside / ground, 0.95, 1.03);
    }
}
