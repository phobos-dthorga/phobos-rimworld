using System;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The cell hall, its brine works and its two side works as they ship (docs/development/machines-and-chemistry/cell-hall.md, HM140 to HM167).</summary>
public class CellHallTests
{
    const string Hall = "PhobosPlant_CellHall", Saturator = "PhobosPlant_BrineSaturator", Absorber = "PhobosPlant_ChlorineAbsorber", Burner = "PhobosPlant_AcidBurner";
    const double Look = 0.1;

    readonly ITestOutputHelper output;
    public CellHallTests(ITestOutputHelper output) => this.output = output;

    static double Held(PlantRun run, string vessel, string substance) => PlantReading.Kilograms(run.VesselOf(vessel), run.SubstanceOf("PhobosMatter_" + substance));

    static PlantRun Choose(PlantRun run, string control, string option)
    {
        int at = run.Spec.Control(control), chosen = run.Spec.controls[at].options.FindIndex(each => each.key == option);
        Assert.True(chosen >= 0, control + " has no " + option);
        run.Choose(at, chosen);
        return run;
    }

    static PlantRun Make(string plant, params string[] upgrades)
    {
        PlantRun run = ShippedPlants.Make(plant);
        run.WearFactor = 1;
        foreach (string upgrade in upgrades) run.Fit(ShippedPlants.Upgrades[upgrade].changes);
        return run;
    }

    /// <summary>Runs a plant that is fed and emptied for some hours, and says what came into some stores in a day.</summary>
    static double[] Day(PlantRun run, string plant, double hours, params (string vessel, string substance)[] made)
    {
        var sums = new double[made.Length];
        for (int look = 0; look < Math.Round(hours / Look); look++)
        {
            ShippedPlants.Feed(plant, run);
            run.Advance(Look, PlantSpec.Kelvin(15), true);
            for (int i = 0; i < made.Length; i++) sums[i] += Held(run, made[i].vessel, made[i].substance) * 24 / hours;
        }
        return sums;
    }

    static double Share(double part, params double[] all) => part / all.Sum();

    static void Near(double wanted, double found, double within, string what) => Assert.True(Math.Abs(found - wanted) <= wanted * within, $"{what}: {found:F3}, wanted {wanted:F3}");

    [Fact]
    public void AtFullCurrentAHallMakesItsDescriptionsFiguresAndLosesNothing()
    {
        PlantRun hall = Make(Hall);
        Day(hall, Hall, 24, ("chlorine", "Chlorine"));
        double[] day = Day(hall, Hall, 24, ("chlorine", "Chlorine"), ("hydrogen", "Hydrogen"), ("liquor", "CausticSoda"), ("liquor", "Water"));
        output.WriteLine(string.Join(" ", day.Select(each => each.ToString("F2"))) + $" at {hall.Plant.Kilowatts():F2} kW and {PlantSpec.Celsius(hall.VesselOf("cells").Kelvin):F0} C");
        Near(153, day[0], 0.05, "chlorine");
        Near(4.4, day[1], 0.05, "hydrogen");
        Near(173, day[2], 0.05, "caustic soda");
        // Always all three, in the reaction's own shares: 2 NaOH and 1 H2 to each Cl2.
        Near(day[0] / 70.906, day[1] / 2.016, 0.02, "moles of hydrogen to chlorine");
        Near(2 * day[0] / 70.906, day[2] / 39.997, 0.02, "moles of caustic to chlorine");
        Near(0.32, Share(day[2], day[2], day[3]), 0.05, "strength of the liquor");
        Near(18, hall.Plant.Kilowatts(), 0.02, "power");
        Assert.InRange(PlantSpec.Celsius(hall.VesselOf("cells").Kelvin), 70, 95);
    }

    [Fact]
    public void ACellRoomIsAThirdOfAHall()
    {
        PlantRun room = Make(Hall), hall = Make(Hall);
        // As the building gives them: its own changes, then its upgrades'.
        var evaporator = ShippedPlants.Upgrades["PhobosChemistry_UpgradeEvaporator"].changes;
        room.Fit(ShippedPlants.Makes["PhobosChemistry_CellRoom"].changes.Concat(evaporator).ToList());
        hall.Fit(evaporator);
        foreach (PlantRun run in new[] { room, hall }) Day(run, Hall, 48);
        (string, string)[] made = { ("chlorine", "Chlorine"), ("hydrogen", "Hydrogen"), ("strong", "CausticSoda") };
        double[] small = Day(room, Hall, 24, made), great = Day(hall, Hall, 24, made);
        output.WriteLine(string.Join(" ", small.Concat(great).Select(each => each.ToString("F2"))) + $" at {room.Plant.Kilowatts():F2} kW");
        for (int i = 0; i < made.Length; i++) Near(great[i] / 3, small[i], 0.05, made[i].Item1);
        Near(6, room.Plant.Kilowatts(), 0.02, "power");
    }

    [Fact]
    public void AnEvaporatorBringsTheLiquorToHalfAndHalf()
    {
        PlantRun without = Make(Hall), with = Make(Hall, "PhobosChemistry_UpgradeEvaporator");
        Day(with, Hall, 48);
        double[] none = Day(without, Hall, 24, ("strong", "CausticSoda"), ("pan", "CausticSoda"));
        double[] day = Day(with, Hall, 24, ("strong", "CausticSoda"), ("strong", "Water"));
        output.WriteLine($"{day[0]:F1} caustic and {day[1]:F1} water in drums; the pan at {PlantSpec.Celsius(with.VesselOf("pan").Kelvin):F0} C");
        Assert.Equal(0, none[0] + none[1], 6);
        Near(0.5, Share(day[0], day[0], day[1]), 0.05, "strength in drums");
        Near(173, day[0], 0.08, "caustic soda in drums");
    }

    [Theory]
    [InlineData("chlorine", "Chlorine", 2100)]
    [InlineData("liquor", "CausticSoda", 12000)]
    public void AFullTankHoldsTheCellsBackAndLosesNoGas(string vessel, string substance, double room)
    {
        PlantRun hall = Make(Hall);
        for (int look = 0; look < 240; look++)
        {
            ShippedPlants.Feed(Hall, hall);
            hall.VesselOf(vessel).Moles[hall.SubstanceOf("PhobosMatter_" + substance)] = room;
            hall.Advance(Look, PlantSpec.Kelvin(15), true);
        }
        Assert.Equal(0, hall.Plant.Kilowatts(), 1);
    }

    [Fact]
    public void SodaAshTakesNearlyAllTheHardnessOutAndLeavesTheBrineStrong()
    {
        PlantRun soft = Make(Saturator), hard = Choose(Make(Saturator), "treatment", "off");
        var made = new[] { ("brine", "Salt"), ("brine", "Water"), ("brine", "Hardness") };
        Day(soft, Saturator, 48);
        Day(hard, Saturator, 48);
        double[] with = Day(soft, Saturator, 24, made), without = Day(hard, Saturator, 24, made);
        output.WriteLine(string.Join(" ", with.Concat(without).Select(each => each.ToString("F3"))));
        Near(340, with[0], 0.05, "salt a day");
        Near(0.26, Share(with[0], with), 0.03, "strength of the brine");
        Assert.True(with[2] < without[2] * 0.03, "hardness left with ash");
        Assert.Equal(0.004, without[2] / (without[0] + without[2]), 3);
    }

    /// <summary>Untreated brine carries four parts of hardness in a thousand of salt: 4.9 moles in the hall's full tank, against a twentieth with ash.</summary>
    static double DaysOfMembrane(double hardness)
    {
        PlantRun hall = Make(Hall);
        int membranes = hall.Spec.Part("membranes");
        for (double hours = 0; hours < 24 * 130; hours += 0.5)
        {
            ShippedPlants.Feed(Hall, hall);
            hall.VesselOf("brine").Moles[hall.SubstanceOf("PhobosMatter_Hardness")] = hardness;
            for (int part = 0; part < hall.Spec.parts.Count; part++)
            {
                if (part != membranes) hall.SetHealth(part, 1);
            }
            hall.Advance(0.5, PlantSpec.Kelvin(15), true);
            if (hall.HealthOf(membranes) <= 0.2) return hours / 24;
        }
        return 130;
    }

    [Fact]
    public void HardBrineCutsAMembranesLifeToAThird()
    {
        double soft = DaysOfMembrane(0.05), hard = DaysOfMembrane(4.9);
        output.WriteLine($"{soft:F0} days on treated brine, {hard:F0} on hard");
        Assert.InRange(soft, 80, 110);
        Assert.InRange(soft / hard, 3, 5);
    }

    [Fact]
    public void FreshMembranesTakeTheHardnessOfTheOldOnesWithThem()
    {
        PlantRun hall = Make(Hall);
        int at = hall.SubstanceOf("PhobosMatter_Hardness"), membranes = hall.Spec.Part("membranes");
        hall.VesselOf("cells").Moles[at] = 150;
        hall.SetHealth(membranes, 0);
        hall.SetHealth(membranes, 1);
        Assert.Equal(0, hall.VesselOf("cells").Moles[at], 6);
    }

    [Fact]
    public void AWornSealLeaksWithNoBlowStruck()
    {
        BreachSpec breach = ShippedPlants.Plants[Hall].vessels[ShippedPlants.Plants[Hall].Vessel("chlorine")].breach!;
        Assert.Equal("seals", breach.seals);
        Assert.Equal(0, StoreBreachRule.Holed(0.5, breach.sealsBelow));
        Assert.True(StoreBreachRule.Holed(0.1, breach.sealsBelow) > 0.5);
    }

    [Fact]
    public void AnAbsorberMakesBleachOfItsPipesChlorineAndTakesALeakInFirst()
    {
        PlantRun making = Make(Absorber), guard = Choose(Make(Absorber), "making", "guard");
        var made = new[] { ("bleach", "Bleach"), ("bleach", "Salt"), ("bleach", "Water") };
        Day(making, Absorber, 24);
        double[] day = Day(making, Absorber, 24, made);
        output.WriteLine(string.Join(" ", day.Select(each => each.ToString("F2"))) + $" at {PlantSpec.Celsius(making.VesselOf("tower").Kelvin):F0} C");
        Near(118, day.Sum(), 0.05, "bleach a day");
        Near(0.15, Share(day[0], day), 0.05, "its strength");
        // On guard it draws nothing, and 20 kg of a leak are gone in a few hours.
        Assert.Equal(0, Day(guard, Absorber, 24, made)[0], 3);
        int chlorine = guard.SubstanceOf("PhobosMatter_Chlorine");
        guard.Put(guard.Spec.Vessel("caught"), chlorine, 20);
        Day(guard, Absorber, 12);
        Assert.True(guard.VesselOf("caught").Moles[chlorine] < 1, $"the caught chlorine: {guard.VesselOf("caught").Moles[chlorine]:F0} mol left, {guard.VesselOf("tower").Moles[chlorine]:F1} in the tower");
    }

    [Fact]
    public void AnAcidBurnerMakesStrongAcid()
    {
        PlantRun burner = Make(Burner);
        Day(burner, Burner, 24);
        double[] day = Day(burner, Burner, 24, ("acid", "HydrogenChloride"), ("acid", "Water"));
        output.WriteLine(string.Join(" ", day.Select(each => each.ToString("F2"))) + $" at {PlantSpec.Celsius(burner.VesselOf("shell").Kelvin):F0} C");
        Near(54, day.Sum(), 0.05, "acid a day");
        Near(0.32, Share(day[0], day), 0.05, "its strength");
    }

    [Theory]
    [InlineData(1, 1, 30, 0, 0, 1)]
    [InlineData(1, 1, 15, 0, 0, 0.5)]
    [InlineData(1, 1, 60, 0, 0, 1.5)]
    [InlineData(0.5, 0.5, 30, 0, 0, 0.25)]
    [InlineData(1, 1, 30, 0.5, 0, 0)]
    [InlineData(1, 1, 30, 0, 0.5, 0)]
    [InlineData(1, 1, -5, 0, 0, 0)]
    [InlineData(0, 1, 30, 0, 0, 0)]
    [InlineData(1, 0, 30, 0, 0, 0)]
    public void ASaltPanDriesByTheWeatherItHas(double light, double open, double celsius, double rain, double snow, double share) =>
        Assert.Equal(share, SunDryingRule.Share(light, open, celsius, rain, snow), 6);
}
