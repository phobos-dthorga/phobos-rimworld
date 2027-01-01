using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Work a works does in batches (docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC66), on a made-up warming pot: fill, warm, empty.</summary>
public class PlantBatchTests
{
    const string Stone = "PhobosMatter_Limestone", Nitrogen = "PhobosMatter_Nitrogen", Oxygen = "PhobosMatter_Oxygen";
    const string Going = "going", Last = "last", Off = "off";

    /// <summary>The hours between two looks at a building: 250 ticks.</summary>
    const double Look = 0.1;

    static SubstanceFigures? Substance(string key) => ShippedPlants.Substances.GetValueOrDefault(key);
    static ReactionFigures? Reaction(string key) => ShippedPlants.Reactions.GetValueOrDefault(key);

    static PlantChange On(string device) => new() { at = device, figure = PlantFigure.Working, set = 1 };

    /// <summary>A batch is ten moles of stone: filled at twenty an hour, warmed for two hours and to 60 °C, and emptied.</summary>
    static PlantSpec Pot()
    {
        var spec = new PlantSpec
        {
            substances = { Nitrogen, Oxygen, Stone },
            vessels =
            {
                new VesselSpec { key = "hopper", store = true, room = 100 }, new VesselSpec { key = "bin", store = true, room = 15 },
                new VesselSpec { key = "pot", litres = 20, wallKj = 2 },
            },
            devices =
            {
                new DeviceSpec { key = "fill", kind = ProcessDeviceKind.Mover, from = "hopper", to = "pot", rating = 20, working = 0, mostMoles = 10, only = { Stone } },
                new DeviceSpec { key = "heater", kind = ProcessDeviceKind.Heater, to = "pot", rating = 1, working = 0, setCelsius = 80 },
                new DeviceSpec { key = "empty", kind = ProcessDeviceKind.Mover, from = "pot", to = "bin", rating = 20, working = 0, only = { Stone } },
            },
            readings =
            {
                new ReadingSpec { key = "step", label = "batch", kind = PlantReadingKind.Step },
                new ReadingSpec { key = "stone", label = "stone", kind = PlantReadingKind.Kilograms, vessel = "hopper", substance = Stone, most = 10 },
                new ReadingSpec { key = "charge", label = "charge", kind = PlantReadingKind.Kilograms, vessel = "pot", substance = Stone, most = 10 },
                new ReadingSpec { key = "warm", label = "pot", kind = PlantReadingKind.Celsius, vessel = "pot", most = 100 },
            },
            batch = new PlantBatchSpec
            {
                needs = { new PlantStepNeed { reading = "stone", atLeast = 1, waits = "It waits for stone." } },
                steps =
                {
                    new PlantStepSpec { key = "filling", label = "fill", changes = { On("fill") }, until = { new ReadingTest { reading = "charge", atLeast = 0.99 } } },
                    new PlantStepSpec { key = "warming", label = "warm", hours = 2, changes = { On("heater") }, until = { new ReadingTest { reading = "warm", atLeast = 60 } } },
                    new PlantStepSpec { key = "emptying", label = "empty", changes = { On("empty") }, until = { new ReadingTest { reading = "charge", atMost = 0.001 } } },
                },
            },
        };
        spec.controls.Add(new ControlSpec
        {
            key = "work", label = "work", start = Going,
            options =
            {
                new ControlOption { key = Going, label = "keep going" }, new ControlOption { key = Last, label = "finish this one", lastBatch = true },
                new ControlOption { key = Off, label = "off", off = true, changes = { new PlantChange { at = "fill", figure = PlantFigure.Working, set = 0 } } },
            },
        });
        return spec;
    }

    static List<string> Problems(PlantSpec spec) => PlantCheck.Problems(spec, Substance, Reaction);

    static PlantRun Make(double stone = 0)
    {
        PlantRun? run = PlantRun.Make(Pot(), Substance, Reaction, PlantSpec.Kelvin(15), out string error);
        Assert.Equal("", error);
        run!.VesselOf("hopper").Moles[run.SubstanceOf(Stone)] = stone;
        return run;
    }

    static double Held(PlantRun run, string vessel) => run.VesselOf(vessel).Moles[run.SubstanceOf(Stone)];

    static void Choose(PlantRun run, string option) => run.Choose(0, run.Spec.controls[0].options.FindIndex(one => one.key == option));

    static void Run(PlantRun run, double hours, bool power = true)
    {
        for (int i = 0; i < Math.Round(hours / Look); i++) run.Advance(Look, PlantSpec.Kelvin(15), power);
    }

    /// <summary>Runs until a step begins, and says how long that took.</summary>
    static double Until(PlantRun run, int step, double most = 48)
    {
        double hours = 0;
        for (; run.Batch!.Step != step && hours < most; hours += Look) Run(run, Look);
        Assert.Equal(step, run.Batch.Step);
        return hours;
    }

    [Fact]
    public void A_plant_with_a_batch_is_checked_and_its_steps_are_the_stages_of_its_step_reading()
    {
        PlantSpec spec = Pot();
        Assert.Empty(Problems(spec));
        spec.NameSteps();
        spec.NameSteps();
        ReadingSpec step = spec.readings[0];
        Assert.Equal(new[] { "filling", "warming", "emptying" }, step.stages.Select(stage => stage.key));
        Assert.Equal(new[] { 1.0, 2, 3 }, step.stages.Select(stage => stage.from));
        Assert.Equal((0, 4), (step.least, step.most));
    }

    [Fact]
    public void A_batch_waits_for_its_goods_says_so_and_rests_until_they_come()
    {
        PlantRun run = Make();
        Run(run, 1);
        Assert.Equal(0, run.Batch!.Step);
        Assert.Equal("It waits for stone.", run.Batch.Waiting!.waits);
        Assert.True(run.Resting);
        run.Put(run.Spec.Vessel("hopper"), run.SubstanceOf(Stone), 2);
        Run(run, 0.3);
        Assert.Equal(1, run.Batch.Step);
        Assert.Null(run.Batch.Waiting);
    }

    [Fact]
    public void Each_step_works_its_own_devices_and_ends_when_its_time_and_its_test_are_both_done()
    {
        PlantRun run = Make(10);
        Until(run, 1);
        Assert.Equal((1.0, 0.0, 0.0), Working(run));
        Until(run, 2);
        Assert.InRange(Held(run, "pot"), 9.9, 10);
        Assert.Equal((0.0, 1.0, 0.0), Working(run));
        Assert.InRange(Until(run, 3), 1.9, 2.3);
        Assert.True(PlantReading.Read(run, run.Spec.readings[3]) >= 60);
        Assert.Equal((0.0, 0.0, 1.0), Working(run));
        Until(run, 0);
        Assert.Equal(10, Held(run, "bin") + Held(run, "pot") + Held(run, "hopper"), 6);
        Assert.InRange(Held(run, "bin"), 9.9, 10);
        Assert.Equal(1, run.Batch!.Finished);
        static (double, double, double) Working(PlantRun run)
        {
            run.Tune();
            return (run.DeviceOf("fill").Working, run.DeviceOf("heater").Working, run.DeviceOf("empty").Working);
        }
    }

    [Fact]
    public void A_step_whose_test_does_not_hold_goes_on_past_its_time_and_never_reads_as_the_next()
    {
        PlantRun run = Make(20);
        // The bin has room for five moles more, so the pot cannot be emptied.
        run.VesselOf("bin").Moles[run.SubstanceOf(Stone)] = 10;
        Until(run, 3);
        Run(run, 24);
        Assert.Equal(3, run.Batch!.Step);
        Assert.Equal(5, Held(run, "pot"), 6);
        run.VesselOf("bin").Moles[run.SubstanceOf(Stone)] = 0;
        Until(run, 1);
        Assert.Equal(1, run.Batch.Finished);
    }

    [Fact]
    public void A_step_that_lacks_what_it_needs_stands_still_and_goes_on_from_there()
    {
        PlantSpec spec = Pot();
        spec.batch!.steps[1].needs.Add(new PlantStepNeed { reading = "stone", atLeast = 0.1, waits = "It waits for more stone." });
        PlantRun run = PlantRun.Make(spec, Substance, Reaction, PlantSpec.Kelvin(15), out _)!;
        run.VesselOf("hopper").Moles[run.SubstanceOf(Stone)] = 12;
        Until(run, 2);
        Run(run, 1);
        double at = run.Batch!.At;
        Assert.InRange(at, 2.4, 2.6);
        run.VesselOf("hopper").Moles[run.SubstanceOf(Stone)] = 0;
        Run(run, 5);
        Assert.Equal(at, run.Batch.At, 9);
        Assert.Equal("It waits for more stone.", run.Batch.Waiting!.waits);
        run.VesselOf("hopper").Moles[run.SubstanceOf(Stone)] = 5;
        Until(run, 3);
    }

    [Fact]
    public void Off_holds_a_batch_where_it_stands_and_no_power_does_the_same()
    {
        PlantRun run = Make(10);
        Until(run, 2);
        Run(run, 0.5);
        double at = run.Batch!.At;
        Choose(run, Off);
        Run(run, 10);
        Assert.Equal(at, run.Batch.At, 9);
        Assert.Equal(0, run.DeviceOf("heater").Working);
        Choose(run, Going);
        Run(run, 10, power: false);
        Assert.Equal(at, run.Batch.At, 9);
        Until(run, 3);
    }

    [Fact]
    public void Asked_for_no_more_it_finishes_the_batch_under_way_and_begins_no_other()
    {
        PlantRun run = Make(50);
        Until(run, 2);
        Choose(run, Last);
        Until(run, 0);
        Run(run, 10);
        Assert.Equal((0, 1), (run.Batch!.Step, run.Batch.Finished));
        Assert.Null(run.Batch.Waiting);
        Choose(run, Going);
        Until(run, 1);
    }

    [Fact]
    public void A_save_keeps_the_step_by_its_key_and_how_far_through_it()
    {
        PlantRun run = Make(10);
        Until(run, 2);
        Run(run, 0.7);
        List<string> saved = PlantRecord.Write(run);
        PlantRun again = Make();
        PlantRecord.Read(again, saved);
        Assert.Equal(run.Batch!.At, again.Batch!.At, 6);
        Run(run, 1);
        Run(again, 1);
        Assert.Equal(run.Batch.At, again.Batch.At, 6);
        Assert.Equal(run.VesselOf("pot").Kelvin, again.VesselOf("pot").Kelvin, 3);
        // A step the blueprint has lost leaves no batch under way, and what is in the pot stays there.
        PlantRun older = Make();
        PlantRecord.Read(older, saved.Select(line => line.Replace("warming", "roasting")).ToArray());
        Assert.Equal(0, older.Batch!.Step);
        Assert.InRange(Held(older, "pot"), 9.9, 10);
    }

    [Fact]
    public void A_long_absence_is_caught_up_step_by_step_and_loses_nothing()
    {
        PlantRun run = Make(10);
        run.Advance(12, PlantSpec.Kelvin(15), true);
        Assert.Equal((0, 1), (run.Batch!.Step, run.Batch.Finished));
        Assert.Equal(10, Held(run, "bin") + Held(run, "pot") + Held(run, "hopper"), 6);
    }

    /// <summary>The pot with a second kind of batch, which only warms and empties; an option asks for each.</summary>
    static PlantSpec Two()
    {
        PlantSpec spec = Pot();
        (spec.batch!.key, spec.batch.label) = ("stew", "stew");
        spec.batches.Add(new PlantBatchSpec
        {
            key = "glue", label = "glue",
            needs = { new PlantStepNeed { reading = "stone", atLeast = 2, waits = "It waits for stone for the glue." } },
            steps =
            {
                new PlantStepSpec { key = "gluing", label = "make glue", hours = 1, changes = { On("fill") } },
                new PlantStepSpec { key = "glueOut", label = "pour glue", changes = { On("empty") }, until = { new ReadingTest { reading = "charge", atMost = 0.001 } } },
            },
        });
        spec.controls.Add(new ControlSpec
        {
            key = "makes", label = "makes", start = "stew",
            options = { new ControlOption { key = "stew", label = "stew", batch = "stew" }, new ControlOption { key = "glue", label = "glue", batch = "glue" } },
        });
        return spec;
    }

    static PlantRun MakeTwo(double stone)
    {
        PlantRun run = PlantRun.Make(Two(), Substance, Reaction, PlantSpec.Kelvin(15), out string error)!;
        Assert.Equal("", error);
        run.VesselOf("hopper").Moles[run.SubstanceOf(Stone)] = stone;
        return run;
    }

    [Fact]
    public void A_plant_that_makes_two_things_makes_the_one_asked_for_and_finishes_what_it_began()
    {
        PlantRun run = MakeTwo(40);
        Assert.Empty(Problems(Two()));
        Assert.Equal("stew", run.Batch!.Making);
        Until(run, 2);
        // Asked for glue, it finishes the stew first.
        run.Choose(1, 1);
        Run(run, 0.5);
        Assert.Equal(("warming", "stew"), (run.Batch.Now!.key, run.Batch.Making));
        for (double hours = 0; run.Batch.Finished == 0 && hours < 20; hours += Look) Run(run, Look);
        Run(run, Look);
        Assert.Equal(("gluing", "glue"), (run.Batch.Now!.key, run.Batch.Making));
        // The step reading counts over both, so its stages never share a number.
        Assert.InRange(PlantReading.Read(run, run.Spec.readings[0]), 4, 5);
        Assert.True(Held(run, "pot") > 0);
        // A save finds it again by its step alone, whatever the control then asks for.
        PlantRun again = MakeTwo(0);
        PlantRecord.Read(again, PlantRecord.Write(run));
        again.Choose(1, 0);
        Assert.Equal(("gluing", "glue"), (again.Batch!.Now!.key, again.Batch.Making));
    }

    [Fact]
    public void A_plant_that_makes_two_things_waits_in_the_words_of_the_one_asked_for()
    {
        PlantRun run = MakeTwo(0);
        Run(run, Look);
        Assert.Equal("It waits for stone.", run.Batch!.Waiting!.waits);
        run.Choose(1, 1);
        Run(run, Look);
        Assert.Equal("It waits for stone for the glue.", run.Batch.Waiting!.waits);
    }

    [Theory]
    [InlineData(false, 0.32)]
    [InlineData(true, 0.01)]
    public void A_step_may_spare_a_part_the_heat_it_would_wear_by(bool spares, double most)
    {
        PlantSpec spec = Pot();
        spec.parts.Add(new PartSpec { key = "liner", label = "liner", description = "Brick.", wear = new WearSpec { perDay = 0.01, vessel = "pot", hardAbove = 40, doublesEvery = 8 }, does = { new PartEffect { at = "heater", figure = PlantFigure.Working } } });
        if (spares) foreach (PlantStepSpec step in spec.batch!.steps) step.spares.Add("liner");
        PlantRun run = PlantRun.Make(spec, Substance, Reaction, PlantSpec.Kelvin(15), out string error)!;
        Assert.Equal("", error);
        run.VesselOf("hopper").Moles[run.SubstanceOf(Stone)] = 10;
        for (double hours = 0; run.Batch!.Finished == 0 && hours < 20; hours += Look) Run(run, Look);
        double worn = 1 - run.HealthOf(0);
        Assert.InRange(worn, spares ? 0 : 0.011, most);
    }

    [Fact]
    public void What_is_wrong_with_several_kinds_of_batch_is_said()
    {
        Assert.Contains(Problems(With(spec => spec.batches[0].label = "")), problem => problem.Contains("a key and a label"));
        Assert.Contains(Problems(With(spec => spec.batches[0].key = "stew")), problem => problem.Contains("two batches are called stew"));
        Assert.Contains(Problems(With(spec => spec.controls[1].options.RemoveAt(1))), problem => problem.Contains("glue is asked for by no option"));
        Assert.Contains(Problems(With(spec => spec.controls[1].options[1].batch = "paste")), problem => problem.Contains("makes paste"));
        Assert.Contains(Problems(With(spec => spec.batches[0].steps[0].key = "filling")), problem => problem.Contains("filling"));
        Assert.Contains(Problems(With(spec => spec.batches[0].steps[0].spares.Add("liner"))), problem => problem.Contains("spares liner"));
        static PlantSpec With(Action<PlantSpec> change)
        {
            PlantSpec spec = Two();
            change(spec);
            return spec;
        }
    }

    [Fact]
    public void What_is_wrong_with_a_batch_is_said()
    {
        Assert.Contains(Problems(With(spec => spec.readings.RemoveAt(0))), problem => problem.Contains("one reading of the kind Step"));
        Assert.Contains(Problems(With(spec => spec.batch = null)), problem => problem.Contains("the plant has no batch"));
        Assert.Contains(Problems(With(spec => spec.batch!.steps[1].needs.Add(new PlantStepNeed { reading = "stone", atLeast = 1 }))), problem => problem.Contains("no words for waiting"));
        Assert.Contains(Problems(With(spec => spec.batch!.steps[0].until[0].reading = "step")), problem => problem.Contains("tests 'step'"));
        Assert.Contains(Problems(With(spec => spec.batch!.steps[0].until[0].atLeast = double.NaN)), problem => problem.Contains("against nothing"));
        Assert.Contains(Problems(With(spec => spec.batch!.steps[0].until.Clear())), problem => problem.Contains("needs hours, or until, or both"));
        Assert.Contains(Problems(With(spec => spec.batch!.steps[0].changes[0].at = "nowhere")), problem => problem.Contains("nowhere"));
        Assert.Contains(Problems(With(spec => spec.batch!.steps[0].key = "fill it")), problem => problem.Contains("space in its key"));
        static PlantSpec With(Action<PlantSpec> change)
        {
            PlantSpec spec = Pot();
            change(spec);
            return spec;
        }
    }
}
