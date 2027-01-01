using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// What a crusher is worth to each machine that takes limestone (HM255 of docs/development/machines-and-chemistry/heavy-lifts.md; the owner's answer of 1 Jan 2027, "Kilns work faster on
/// it"): about 15 per cent more made in a day, with the changes that ship, and no more fuel for each kilogram than before.
/// </summary>
public class CrushedStoneTests
{
    const double Look = 0.1;
    readonly ITestOutputHelper output;
    public CrushedStoneTests(ITestOutputHelper output) => this.output = output;

    /// <summary>What a plant's stone hatch says of crushed stone, read from the file that ships.</summary>
    static List<PlantChange> Sized(string plant, [CallerFilePath] string here = "")
    {
        string file = Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "mods", "PhobosChemistry", "Common", "Defs", "Phobos", "Chemistry", "Plant_" + plant + ".xml");
        return XDocument.Load(file).Descendants("sized").Elements("li").Select(li => new PlantChange
        {
            at = li.Element("at")!.Value, figure = Enum.Parse<PlantFigure>(li.Element("figure")!.Value), times = double.Parse(li.Element("times")!.Value, CultureInfo.InvariantCulture),
        }).ToList();
    }

    static void Choose(PlantRun run, string control, string option)
    {
        int at = run.Spec.Control(control);
        run.Choose(at, run.Spec.controls[at].options.FindIndex(each => each.key == option));
    }

    /// <summary>A day's kilograms of what it makes, and of its fuel, once it is at its steady work.</summary>
    static (double made, double burned) Day(string plant, bool crushed, string store, string makes, string fuelStore, double hoursToSettle, Action<PlantRun>? set = null)
    {
        string name = "PhobosPlant_" + plant;
        PlantRun run = ShippedPlants.Make(name);
        run.WearFactor = 0;
        set?.Invoke(run);
        if (crushed) run.Fit(Sized(plant));
        double made = 0, burned = 0;
        int product = run.SubstanceOf("PhobosMatter_" + makes), settle = (int)(hoursToSettle / Look), all = settle + (int)(48 / Look);
        for (int look = 0; look < all; look++)
        {
            ShippedPlants.Feed(name, run);
            ShippedPlants.Tap(run);
            run.VesselOf(store).Moles[product] = 0;
            if (run.WantsLighting()) run.Light();
            double before = PlantReading.Kilograms(run.VesselOf(fuelStore), -1);
            run.Advance(Look, PlantSpec.Kelvin(15), true);
            if (look < settle) continue;
            made += PlantReading.Kilograms(run.VesselOf(store), product) / 2;
            burned += (before - PlantReading.Kilograms(run.VesselOf(fuelStore), -1)) / 2;
        }
        return (made, burned);
    }

    public static TheoryData<string, string, string, string, double, string> Machines => new()
    {
        { "LimeKiln", "lime", "Quicklime", "wood", 48, "" },
        { "RotaryKiln", "clinker", "Clinker", "chemfuel", 72, "" },
        { "RotaryKiln", "lime", "Quicklime", "chemfuel", 72, "lime" },
        { "BlastFurnace", "pigs", "PigIron", "charcoal", 168, "" },
    };

    [Theory, MemberData(nameof(Machines))]
    public void Crushed_stone_makes_about_a_seventh_more_for_no_more_fuel_each(string plant, string store, string makes, string fuel, double settles, string option)
    {
        Action<PlantRun>? set = option == "" ? null : run => Choose(run, "makes", option);
        (double plain, double plainFuel) = Day(plant, false, store, makes, fuel, settles, set);
        (double crushed, double crushedFuel) = Day(plant, true, store, makes, fuel, settles, set);
        output.WriteLine($"{plant} {makes}: {plain:F1} kg a day, crushed {crushed:F1} (x{crushed / plain:F3}); fuel a kilogram {plainFuel / plain:F3}, crushed {crushedFuel / crushed:F3}");
        Assert.InRange(crushed / plain, 1.10, 1.20);
        Assert.InRange(crushedFuel / crushed / (plainFuel / plain), 0.85, 1.03);
    }

    [Fact]
    public void Every_change_for_crushed_stone_names_something_the_machine_has()
    {
        foreach (string plant in new[] { "LimeKiln", "RotaryKiln", "BlastFurnace" })
        {
            List<PlantChange> changes = Sized(plant);
            var problems = new List<string>();
            PlantCheck.CheckChanges(ShippedPlants.Plants["PhobosPlant_" + plant], changes, plant, problems);
            Assert.NotEmpty(changes);
            Assert.Empty(problems);
        }
    }
}
