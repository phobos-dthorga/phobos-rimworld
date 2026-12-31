using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The boiler house (Framework 0.1040.0, HM130): four works boilers, so its plant is held field by field to theirs. Every amount is four times as much; every heat, share,
/// time and name is the same. Whoever changes one of the two changes the other, with a tie-in's fuels too.
/// </summary>
public class BoilerHouseTests
{
    const double Times = 4;
    static readonly PlantSpec Boiler = ShippedPlants.Plants["PhobosPlant_WorksBoiler"], House = ShippedPlants.Plants["PhobosPlant_BoilerHouse"];

    /// <summary>The fields that are amounts, so are four times as much; and a reading's most, where it reads an amount.</summary>
    static bool Amount(object holder, FieldInfo field) => (holder, field.Name) switch
    {
        (VesselSpec, "litres" or "room" or "wallKj") or (DeviceSpec, "rating") or (FoulingSpec, "fullKilowatts") => true,
        (SubstanceAmount, "amount") => true,
        (PlantChange { figure: PlantFigure.Rating }, "set") => true,
        (ReadingSpec { kind: PlantReadingKind.Kilograms or PlantReadingKind.Kilowatts }, "most") => true,
        _ => false,
    };

    /// <summary>Words may differ, as four drums are not one; a stage of an amount may begin at more.</summary>
    static bool Free(object holder, FieldInfo field) => field.Name is "label" or "description" or "entered" || (holder is ReadingStage && field.Name is "from" or "to");

    static void Same(object one, object four, string at, List<string> wrong)
    {
        Type type = one.GetType();
        if (one is System.Collections.IList ones)
        {
            var fours = (System.Collections.IList)four;
            if (ones.Count != fours.Count) wrong.Add($"{at}: {ones.Count} and {fours.Count}");
            else for (int i = 0; i < ones.Count; i++) Same(ones[i]!, fours[i]!, at + "[" + i + "]", wrong);
            return;
        }
        if (type.IsPrimitive || type.IsEnum || one is string)
        {
            if (!one.Equals(four)) wrong.Add($"{at}: {one} and {four}");
            return;
        }
        foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            (object? a, object? b) = (field.GetValue(one), field.GetValue(four));
            if (Free(one, field)) continue;
            if (a == null || b == null)
            {
                if (a != b) wrong.Add(at + "." + field.Name + " is only in one");
            }
            else if (Amount(one, field))
            {
                (double small, double large) = ((double)a, (double)b);
                if (!(double.IsNaN(small) && double.IsNaN(large)) && Math.Abs(large - Times * small) > 1e-6 * Math.Max(1, large)) wrong.Add($"{at}.{field.Name}: {large} is not four times {small}");
            }
            else Same(a, b, at + "." + field.Name, wrong);
        }
    }

    [Fact]
    public void Its_plant_is_four_works_boilers_in_every_figure()
    {
        var wrong = new List<string>();
        Same(Boiler, House, "plant", wrong);
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
        Assert.Equal(ShippedPlants.HeatPorts["PhobosPlant_WorksBoiler"], ShippedPlants.HeatPorts["PhobosPlant_BoilerHouse"]);
        Assert.Equal(ShippedPlants.Hatches["PhobosPlant_WorksBoiler"], ShippedPlants.Hatches["PhobosPlant_BoilerHouse"]);
        Assert.Equal(ShippedPlants.LiquidPorts["PhobosPlant_WorksBoiler"], ShippedPlants.LiquidPorts["PhobosPlant_BoilerHouse"]);
        Assert.Equal(ShippedPlants.Services["PhobosPlant_WorksBoiler"], ShippedPlants.Services["PhobosPlant_BoilerHouse"]);
    }

    [Fact]
    public void It_gives_eighty_kilowatts()
    {
        PlantRun run = ShippedPlants.Make("PhobosPlant_BoilerHouse");
        run.WearFactor = 0;
        double given = 0;
        for (int look = 0; look < 480; look++)
        {
            ShippedPlants.Feed("PhobosPlant_BoilerHouse", run);
            if (run.WantsLighting()) run.Light();
            run.Advance(0.1, PlantSpec.Kelvin(15), true);
            if (look >= 240) given += run.DeviceOf("steam").MainKilowatts / 240;
        }
        Assert.InRange(given, 76, 80.001);
    }
}
