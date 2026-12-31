using System;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The mercury hall as it ships, what it loses and does to people, and who is kept at a machine (docs/development/machines-and-chemistry/cell-hall.md, HM168 to HM176).</summary>
public class MercuryHallTests
{
    const string Hall = "PhobosPlant_MercuryHall";

    readonly ITestOutputHelper output;
    public MercuryHallTests(ITestOutputHelper output) => this.output = output;

    static void Near(double wanted, double found, double within, string what) => Assert.True(Math.Abs(found - wanted) <= wanted * within, $"{what}: {found:F3}, wanted {wanted:F3}");

    static double Held(PlantRun run, string vessel, string substance) => PlantReading.Kilograms(run.VesselOf(vessel), run.SubstanceOf("PhobosMatter_" + substance));

    static PlantRun Make(double wear = 1)
    {
        PlantRun run = ShippedPlants.Make(Hall);
        run.WearFactor = wear;
        return run;
    }

    static double[] Day(PlantRun run, double hours, params (string vessel, string substance)[] made)
    {
        const double look = 0.1;
        var sums = new double[made.Length];
        for (int i = 0; i < Math.Round(hours / look); i++)
        {
            ShippedPlants.Feed(Hall, run);
            run.Advance(look, PlantSpec.Kelvin(15), true);
            for (int each = 0; each < made.Length; each++) sums[each] += Held(run, made[each].vessel, made[each].substance) * 24 / hours;
        }
        return sums;
    }

    [Fact]
    public void ItMakesItsDescriptionsFiguresAtMoreElectricityForEachKilogramAndStrongLiquor()
    {
        PlantRun hall = Make(0);
        Day(hall, 72);
        double[] day = Day(hall, 24, ("chlorine", "Chlorine"), ("hydrogen", "Hydrogen"), ("liquor", "CausticSoda"), ("liquor", "Water"));
        double hardness = Held(hall, "cells", "Hardness");
        output.WriteLine(string.Join(" ", day.Select(each => each.ToString("F2"))) + $" at {hall.Plant.Kilowatts():F2} kW and {PlantSpec.Celsius(hall.VesselOf("cells").Kelvin):F0} C; {hardness:F3} kg of hardness in the cells");
        Near(85, day[0], 0.05, "chlorine");
        Near(2.4, day[1], 0.05, "hydrogen");
        Near(96, day[2], 0.05, "caustic soda");
        Near(0.5, day[2] / (day[2] + day[3]), 0.05, "strength of the liquor");
        Near(12, hall.Plant.Kilowatts(), 0.02, "power");
        // 0.241 kWh a mole against the membrane hall's 0.199.
        Near(0.241, hall.Plant.Kilowatts() * 24 / (day[0] * 1000 / 70.906), 0.03, "kWh a mole of chlorine");
        Assert.InRange(PlantSpec.Celsius(hall.VesselOf("cells").Kelvin), 70, 95);
    }

    [Fact]
    public void HardBrineNeverGathersInIt()
    {
        PlantRun hall = Make();
        Day(hall, 24 * 5);
        double before = Held(hall, "cells", "Hardness");
        Day(hall, 24 * 5);
        Near(before, Held(hall, "cells", "Hardness"), 0.05, "hardness after five days more");
    }

    /// <summary>With no mercury at all it makes nothing: a pool of 2 kg above what it needs lasts most of a year in a hall kept as well as people keep one.</summary>
    [Fact]
    public void ItsPoolLastsMostOfAYearAndAnEmptyOneStopsIt()
    {
        double days = 2000 / MercuryRule.GramsLost(85, 0.66);
        Assert.InRange(days, 120, 200);
        PlantRun hall = Make();
        Day(hall, 24);
        hall.SetHealth(hall.Spec.Part("mercury"), 0);
        hall.Advance(0.5, PlantSpec.Kelvin(15), true);
        Assert.Equal(0, hall.Plant.Kilowatts(), 1);
    }

    /// <summary>Its skimming falls below the asking point about twice a day, as its own words say.</summary>
    [Fact]
    public void ItIsSkimmedAboutTwiceADay()
    {
        PlantRun hall = Make();
        hall.WearFactor = 1;
        int skimming = hall.Spec.Part("skimming"), times = 0;
        const double askedBelow = 0.4;
        for (int look = 0; look < 240; look++)
        {
            Day(hall, 0.1);
            if (hall.HealthOf(skimming) >= askedBelow) continue;
            hall.SetHealth(skimming, 1);
            times++;
        }
        Assert.InRange(times, 1, 3);
    }

    [Theory]
    [InlineData(1, 75)]
    [InlineData(0.6667, 150)]
    [InlineData(0, 300)]
    [InlineData(-3, 300)]
    public void CarefulUpkeepHalvesTheLossAndNeglectDoublesIt(double kept, double grams) => Assert.Equal(grams, MercuryRule.GramsPerTonne(kept), 1);

    [Fact]
    public void AnHourByTheCellsWeighsWhatTheAirTheHelmetAndTheBodySay()
    {
        Assert.Equal(0.01, MercuryRule.Adds(0.01, 1, true, 1, 0), 6);
        Assert.Equal(0.0025, MercuryRule.Adds(0.01, 1, false, 1, 0), 6);
        Assert.Equal(0, MercuryRule.Adds(0.01, 1, true, 0, 0), 6);
        Assert.Equal(0.005, MercuryRule.Adds(0.01, 1, true, 1, 0.5), 6);
        Assert.Equal(0, MercuryRule.Adds(0.01, 1, true, 1, 1.4), 6);
        // Two hours and a half a day, less what goes by itself: hands tremble in about ten days, and three months clear what makes them shake.
        double gain = 2.5 * 0.01 - 0.005;
        Assert.InRange(MercuryRule.Tremor / gain, 8, 12);
        Assert.Equal(90, MercuryRule.DaysToClear(MercuryRule.Shakes, 0.005));
    }

    [Fact]
    public void APrisonerIsKeptAtItByDayAndRunsOnlyAfterAnHourUnwatched()
    {
        Assert.True(KeptAtWorkRule.MayWork(6, 0.5f, 0.5f));
        Assert.False(KeptAtWorkRule.MayWork(5, 1, 1));
        Assert.False(KeptAtWorkRule.MayWork(22, 1, 1));
        Assert.False(KeptAtWorkRule.MayWork(12, 0.2f, 1));
        Assert.False(KeptAtWorkRule.MayWork(12, 1, 0.2f));
        int unwatched = 0, warned = 0, looks = 0;
        while (!KeptAtWorkRule.Runs(unwatched))
        {
            int before = unwatched;
            unwatched = KeptAtWorkRule.Unwatched(before, false, 250);
            if (KeptAtWorkRule.Warns(before, unwatched)) warned++;
            looks++;
        }
        Assert.Equal((1, 10), (warned, looks));
        Assert.Equal(0, KeptAtWorkRule.Unwatched(2250, true, 250));
    }
}
