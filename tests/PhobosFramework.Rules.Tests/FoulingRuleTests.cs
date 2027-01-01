using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>What builds up in a large plant, and the turnaround that clears it (Framework 0.1027.0; docs/development/machines-and-chemistry/running-a-works.md, HM345 to HM352).</summary>
public class FoulingRuleTests
{
    readonly ITestOutputHelper output;
    public FoulingRuleTests(ITestOutputHelper output) => this.output = output;

    public static TheoryData<string> Fouling => new(ShippedPlants.Plants.Where(plant => plant.Value.fouling != null).Select(plant => plant.Key).ToArray());

    /// <summary>The plant at work with this much in it, its feeds kept full and its stores empty: what its turnaround's own figures are measured by.</summary>
    static PlantRun Working(string plant, double runs, double days, string? firing = null, double wear = 0)
    {
        PlantRun run = ShippedPlants.Make(plant);
        run.RestoreFouling(runs, 0, -1);
        run.WearFactor = wear;
        if (firing != null) run.Choose(run.Spec.Control("rate"), run.Spec.controls[run.Spec.Control("rate")].options.FindIndex(option => option.key == firing));
        Keep(plant, run, days);
        return run;
    }

    /// <summary>What it makes: for the column, the crude it takes in, kilograms a day, as every cut follows that; for the boiler, the heat it gives, kilowatts; for the kiln, its clinker, kilograms a day; for the blast
    /// furnace the ore it takes in, as its iron follows that and is tapped only now and then.</summary>
    static double MadeOf(string plant, PlantRun run) => plant switch
    {
        "PhobosPlant_CrudeColumn" => run.Plant.Substances.Select((_, s) => PlantReading.FlowPerDay(run, run.Spec.Device("feedPump"), s)).Sum(),
        "PhobosPlant_WorksBoiler" or "PhobosPlant_BoilerHouse" => run.DeviceOf("steam").MainKilowatts,
        "PhobosPlant_RotaryKiln" => PlantReading.FlowPerDay(run, run.Spec.Device("clinkerOut"), run.SubstanceOf("PhobosMatter_Clinker")),
        ShippedPlants.Furnace => OreOf(run),
        _ => throw new InvalidOperationException("nobody has said what is made by " + plant),
    };

    static double OreOf(PlantRun run) => PlantReading.FlowPerDay(run, run.Spec.Device("oreIn"), run.SubstanceOf("PhobosMatter_Haematite"));

    /// <summary>The heat it takes: kilowatts, for the boiler the wood it burns, kilograms a day, for the kiln its fire, kilowatts, and for the furnace its charcoal.</summary>
    static double HeatOf(string plant, PlantRun run) => plant is "PhobosPlant_WorksBoiler" or "PhobosPlant_BoilerHouse"
        ? PlantReading.FlowPerDay(run, run.Spec.Device("burner"), run.SubstanceOf("PhobosMatter_Wood"))
        : plant == "PhobosPlant_RotaryKiln" ? PlantReading.BurnedKilowatts(run.Plant, run.DeviceOf("chemfuelBurner"))
        : plant == ShippedPlants.Furnace ? PlantReading.FlowPerDay(run, run.Spec.Device("charcoalIn"), run.SubstanceOf("PhobosMatter_Charcoal"))
        : run.Plant.Kilowatts();

    /// <summary>The days until it is at its steady work: a kiln takes most of the first to come to white heat.</summary>
    static double Settles(string plant) => plant == ShippedPlants.Furnace ? 7 : plant == "PhobosPlant_RotaryKiln" ? 4 : 2;

    static void Keep(string plant, PlantRun run, double days, Action<PlantRun>? each = null)
    {
        for (int look = 0; look < Math.Round(days * 240); look++)
        {
            ShippedPlants.Feed(plant, run);
            ShippedPlants.Tap(run);
            if (run.WantsLighting()) run.Light();
            run.Advance(0.1, PlantSpec.Kelvin(15), true);
            each?.Invoke(run);
        }
    }

    [Fact]
    public void Its_turnaround_is_due_at_half_and_it_is_choked_at_twice_the_run()
    {
        Assert.Equal(0, FoulingRule.Dirt(0));
        Assert.Equal(0.5, FoulingRule.Dirt(FoulingRule.Due), 9);
        Assert.Equal(1, FoulingRule.Dirt(FoulingRule.Full));
        Assert.Equal(1, FoulingRule.Dirt(5));
        Assert.Equal(1, FoulingRule.Effect(0.7, 0));
        Assert.Equal(0.85, FoulingRule.Effect(0.7, 1), 9);
        Assert.Equal(0.7, FoulingRule.Effect(0.7, 9), 9);
    }

    [Fact]
    public void Mended_alone_the_part_fails_again_each_half_run_more()
    {
        Assert.Equal(2, FoulingRule.FailsAt(0));
        Assert.Equal(2.5, FoulingRule.FailsAt(1));
        Assert.Equal(3, FoulingRule.FailsAt(2));
    }

    [Fact]
    public void Its_days_follow_its_pace_and_a_plant_that_stands_is_never_due()
    {
        Assert.Equal(60, FoulingRule.DaysTo(0.5, 1, 1 / 120.0), 6);
        Assert.Equal(0, FoulingRule.DaysTo(1.2, 1, 1 / 120.0));
        Assert.Equal(double.PositiveInfinity, FoulingRule.DaysTo(0.5, 1, 0));
        // The first figure is taken as it is; after it a day's stop moves the pace by less than a fifth.
        Assert.Equal(3, FoulingRule.Smoothed(-1, 3, 0.1));
        double pace = 1;
        for (int look = 0; look < 240; look++) pace = FoulingRule.Smoothed(pace, 0, 0.1);
        Assert.InRange(pace, 0.8, 0.85);
    }

    [Fact]
    public void A_turnarounds_sums()
    {
        Assert.Equal(0, TurnaroundRule.Goods(0));
        Assert.Equal(6, TurnaroundRule.Goods(10));
        Assert.Equal(1, TurnaroundRule.Goods(1));
        // Six builder-days with six pairs of hands: a day, and half a day to cool.
        Assert.Equal(1.5, TurnaroundRule.Days(6 * StagedBuildRule.WorkPerPersonDay, 6), 6);
        // The day after the usual first frost, today or next year.
        Assert.Equal(11, TurnaroundRule.DaysToHarvestIn(30, 40));
        Assert.Equal(0, TurnaroundRule.DaysToHarvestIn(41, 40));
        Assert.Equal(FrostCalendarRule.DaysAYear - 1, TurnaroundRule.DaysToHarvestIn(42, 40));
        Assert.Equal(1, TurnaroundRule.DaysToHarvestIn(0, FrostCalendarRule.DaysAYear));
    }

    /// <summary>What a fouled plant makes and draws, measured: the window's own figures, which its blueprint states, must be what comes of it.</summary>
    [Theory]
    [MemberData(nameof(Fouling))]
    public void What_the_window_says_it_costs_is_what_it_costs(string plant)
    {
        FoulingSpec fouling = ShippedPlants.Plants[plant].fouling!;
        (double made, double heat) clean = Day(plant, 0), full = Day(plant, FoulingRule.Full);
        double less = 1 - full.made / clean.made, more = full.heat / full.made / (clean.heat / clean.made) - 1;
        output.WriteLine($"{plant}: clean {clean.made:F1} a day for {clean.heat:F1}; full {full.made:F1} for {full.heat:F1}: makes {less:P1} less, needs {more:P1} more for each");
        Assert.InRange(less, fouling.makesLess - 0.05, fouling.makesLess + 0.05);
        Assert.InRange(more, fouling.burnsMore - 0.05, fouling.burnsMore + 0.05);
    }

    static (double made, double heat) Day(string plant, double runs)
    {
        PlantRun run = Working(plant, runs, Settles(plant));
        double made = 0, heat = 0;
        Keep(plant, run, 1, each =>
        {
            made += MadeOf(plant, each);
            heat += HeatOf(plant, each);
        });
        return (made / 240, heat / 240);
    }

    /// <summary>At full it is due after its run, and at double in half of it: by what passes, not by the calendar (HM345).</summary>
    [Fact]
    public void The_crude_column_cokes_by_what_passes()
    {
        const string Column = "PhobosPlant_CrudeColumn";
        PlantRun full = Working(Column, 0, 5, wear: 1), twice = Working(Column, 0, 5, "double", 1), standing = ShippedPlants.Make(Column);
        output.WriteLine($"at full due in {FoulingRule.DaysTo(full.Runs, 1, full.RunsPerDay):F0} days, at double in {FoulingRule.DaysTo(twice.Runs, 1, twice.RunsPerDay):F0}");
        Assert.InRange(1 / full.RunsPerDay, 100, 145);
        Assert.InRange(twice.RunsPerDay / full.RunsPerDay, 1.8, 2.2);
        // Its book has the same dirt (HM442).
        double before = full.Runs;
        full.Book.Turn(0, 0, 0);
        Keep(Column, full, 1, static _ => { });
        Assert.True(full.Runs > before);
        Assert.Equal(full.Runs - before, full.Book.Pages[^1].Dirt, 9);
        for (int look = 0; look < 240; look++) standing.Advance(0.1, PlantSpec.Kelvin(15), false);
        Assert.Equal(0, standing.Runs);
    }

    [Theory]
    [MemberData(nameof(Fouling))]
    public void Put_off_to_twice_its_run_its_foulest_part_fails_and_says_so_once(string plant)
    {
        PlantRun run = Working(plant, 0, Settles(plant), wear: 1);
        run.RestoreFouling(FoulingRule.Full - 1e-4, 0, run.RunsPerDay);
        int part = run.Spec.Part(run.Spec.fouling!.fails), told = 0;
        Keep(plant, run, 1, each => told += each.JustFailed == part ? 1 : 0);
        Assert.Equal(1, told);
        Assert.Equal(1, run.Failures);
        Assert.Equal(0, run.HealthOf(part));
        // Mended alone it works on, still choked, until half a run more has passed.
        run.SetHealth(part, 1);
        Assert.Equal(1, FoulingRule.Dirt(run.Runs));
        run.RestoreFouling(2.5 - 1e-4, 1, run.RunsPerDay);
        Keep(plant, run, 1);
        Assert.Equal(2, run.Failures);
    }

    [Theory]
    [MemberData(nameof(Fouling))]
    public void Shut_for_its_turnaround_it_cools_makes_nothing_and_is_made_good(string plant)
    {
        PlantRun run = Working(plant, 1.2, Settles(plant), wear: 1);
        for (int p = 0; p < run.Spec.parts.Count; p++) run.SetHealth(p, 0.4);
        run.Stop(true);
        double before = run.Runs, hours = 0;
        while (run.Hottest() > PlantSpec.Kelvin(TurnaroundRule.OpensBelow) && hours < 48)
        {
            // Its main is still asked for heat, as its net would, and gives what is left in it.
            if (run.HeatProduct >= 0) ShippedPlants.Take(run, 20);
            run.Advance(0.1, PlantSpec.Kelvin(15), true);
            hours += 0.1;
        }
        output.WriteLine($"{plant}: cool enough to open after {hours:F1} h");
        Assert.InRange(hours, 0.5, 14);
        Assert.Equal(before, run.Runs);
        for (int look = 0; look < 240; look++) run.Advance(0.1, PlantSpec.Kelvin(15), true);
        Assert.True(MadeOf(plant, run) < 1e-6);
        run.MakeGood();
        run.Stop(false);
        Assert.Equal(0, run.Runs);
        Assert.Equal(0, run.Failures);
        Assert.All(Enumerable.Range(0, run.Spec.parts.Count), p => Assert.Equal(1, run.HealthOf(p)));
        Keep(plant, run, Settles(plant) + 1);
        double made = 0;
        Keep(plant, run, 1, each => made += MadeOf(plant, each) / 240);
        Assert.True(made > 0.9 * Day(plant, 0).made, $"makes {made:F1} a day after its turnaround");
    }

    [Theory]
    [MemberData(nameof(Fouling))]
    public void What_built_up_is_saved_and_an_older_save_starts_clean(string plant)
    {
        PlantRun run = ShippedPlants.Make(plant), other = ShippedPlants.Make(plant), old = ShippedPlants.Make(plant);
        Assert.DoesNotContain(PlantRecord.Write(run), line => line.StartsWith("fouling"));
        run.RestoreFouling(1.375, 2, 0.0083);
        List<string> lines = PlantRecord.Write(run);
        PlantRecord.Read(other, lines);
        Assert.Equal((1.375, 2, 0.0083), (other.Runs, other.Failures, other.RunsPerDay));
        PlantRecord.Read(old, lines.Where(line => !line.StartsWith("fouling")).ToList());
        Assert.Equal((0, 0), (old.Runs, old.Failures));
    }

    /// <summary>The scaffold fits any plant: every piece lies over it, none below a hand's breadth, and most of the plant stays in sight.</summary>
    [Theory]
    [InlineData(4, 3)]
    [InlineData(3, 4)]
    [InlineData(6, 4)]
    [InlineData(12, 8)]
    [InlineData(18, 4)]
    [InlineData(24, 4)]
    [InlineData(30, 4)]
    public void The_scaffold_fits_the_plant(int width, int depth)
    {
        List<ScaffoldPiece> pieces = ScaffoldRule.Pieces(width, depth);
        Assert.Equal(new[] { "Corner", "Gear", "Hatch", "Hoist", "Tarpaulin", "Walkway" }, pieces.Select(piece => piece.Picture).Distinct().OrderBy(name => name));
        double hidden = 0;
        foreach (ScaffoldPiece piece in pieces)
        {
            (double w, double h) = piece.Turn == 90 ? (piece.H, piece.W) : (piece.W, piece.H);
            Assert.True(Math.Abs(piece.X) + w / 2 <= width / 2.0 + 0.01 && Math.Abs(piece.Z) + h / 2 <= depth / 2.0 + 0.01, piece + " stands out");
            Assert.True(Math.Min(w, h) > 0.4, piece + " is too small");
            hidden += w * h;
        }
        Assert.InRange(hidden / (width * depth), 0.1, 0.55);
    }
}
