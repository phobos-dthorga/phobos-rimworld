using System;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The extractor as it ships (docs/development/machines-and-chemistry/fine-chemicals-medicines.md, FC83 to FC86): four kinds of batch begun by hand,
/// the wash between two kinds, and the solvent its switch measures out.
/// </summary>
public class ExtractorTests
{
    const string Works = "PhobosPlant_Extractor";
    const double Look = 0.1;
    /// <summary>The kilograms of the amine one drum of broth, one leaf and one neutroamine hold, as the hatches say.</summary>
    const double PerItem = 0.024;

    readonly ITestOutputHelper output;

    public ExtractorTests(ITestOutputHelper output) => this.output = output;

    static double Read(PlantRun run, string reading) => PlantReading.Read(run, run.Spec.readings[run.Spec.Reading(reading)]);

    static double Moles(PlantRun run, string substance, double kilograms) => kilograms * 1000 / run.Plant.Substances[run.SubstanceOf("PhobosMatter_" + substance)].MolarMass;

    /// <summary>
    /// Lets the works run for a couple of hours without a batch, as a standing machine does: its solvent device measures the next charge into the box
    /// meanwhile, and nothing begins until somebody begins it. A batch cannot begin before that charge is measured.
    /// </summary>
    static void Settle(PlantRun run)
    {
        for (int i = 0; i < 20; i++) run.Advance(Look, PlantSpec.Kelvin(20), true);
    }

    /// <summary>A works with sixty drums in its feed, twenty neutroamine, twenty yayo and twenty chemfuel, standing ready.</summary>
    static PlantRun Fed(double feedItems = 60, double amineItems = 20)
    {
        PlantRun run = ShippedPlants.Make(Works, 20);
        run.WearFactor = 0;
        run.VesselOf("feed").Moles[run.SubstanceOf("PhobosMatter_Cadaverine")] = Moles(run, "Cadaverine", feedItems * PerItem);
        run.VesselOf("amine").Moles[run.SubstanceOf("PhobosMatter_Cadaverine")] = Moles(run, "Cadaverine", amineItems * PerItem);
        run.VesselOf("yayo").Moles[run.SubstanceOf("PhobosMatter_Stimulant")] = Moles(run, "Stimulant", 20 * 0.02);
        foreach ((string cut, double share) in new[] { ("Naphtha", 0.30), ("Kerosene", 0.45), ("GasOil", 0.25) })
        {
            run.VesselOf("solvent").Moles[run.SubstanceOf("PhobosMatter_" + cut)] = Moles(run, cut, 20 * 0.8 * share);
        }
        Settle(run);
        return run;
    }

    /// <summary>Chooses what it makes next, by the control's option key, and lets the works measure out what that kind wants.</summary>
    static void Makes(PlantRun run, string option)
    {
        int control = run.Spec.Control("makes");
        run.Choose(control, run.Spec.controls[control].options.FindIndex(each => each.key == option));
        Settle(run);
    }

    /// <summary>Begins a batch, and says which of the kind's needs held it back when it will not begin.</summary>
    void Begins(PlantRun run)
    {
        if (run.Batch!.Begin()) return;
        Assert.Fail($"the works would not begin {run.Spec.AllBatches()[run.Batch.Kind].key}: {run.Batch.Waiting?.waits ?? "(nothing is waiting)"}; " + string.Join(", ",
            Array.ConvertAll(new[] { "wash", "loaded", "solventReady", "feedLeft", "amineLeft", "yayoLeft" }, key => $"{key} {Read(run, key):0.000}")));
    }

    /// <summary>Goes on until the batch reaches a step, and returns the hours.</summary>
    double To(PlantRun run, string step, double most = 60)
    {
        double hours = 0;
        string last = "";
        for (; run.Batch!.Now?.key != step && hours < most; hours += Look)
        {
            run.Advance(Look, PlantSpec.Kelvin(20), true);
            string now = run.Batch.Now?.key ?? "(none)";
            if (now == last) continue;
            last = now;
            output.WriteLine($"{hours,5:0.0} h {now,-16} {run.Batch.Waiting?.waits} " + string.Join(", ",
                Array.ConvertAll(new[] { "loaded", "spent", "solventReady", "feedLeft", "amineLeft", "yayoLeft", "tank" }, key => $"{key} {Read(run, key):0.00}")));
        }
        Assert.Equal(step, run.Batch.Now?.key);
        return hours;
    }

    [Fact]
    public void It_makes_four_things_and_each_has_a_step_to_wait_in()
    {
        PlantSpec spec = ShippedPlants.Plants[Works];
        Assert.Equal("neutroamine", spec.batch!.key);
        Assert.Equal(new[] { "penoxycyline", "wakeUp", "goJuice" }, spec.batches.ConvertAll(kind => kind.key).ToArray());
        foreach (PlantBatchSpec kind in spec.AllBatches())
        {
            Assert.True(kind.steps.Count >= 4, kind.key + " has too few steps");
            // Every kind is begun by somebody, the drugs as well as the neutroamine: a kind that forgets to say so starts itself as soon as its goods are there,
            // and then refuses the colonist who comes to begin it.
            Assert.True(kind.byHand, kind.key + " would begin by itself");
        }
        int makes = spec.Control("makes");
        Assert.Equal(4, spec.controls[makes].options.Count);
        foreach (ControlOption option in spec.controls[makes].options) Assert.True(spec.AllBatches().Exists(kind => kind.key == option.batch), option.key + " chooses no kind");
    }

    [Fact]
    public void Nothing_begins_until_somebody_begins_it()
    {
        PlantRun run = Fed();
        for (int i = 0; i < 20; i++) run.Advance(Look, PlantSpec.Kelvin(20), true);
        Assert.Null(run.Batch!.Now);
        Assert.True(run.Batch.WaitsToBegin);
        Begins(run);
        Assert.Equal("charging", run.Batch.Now!.key);
    }

    /// <summary>
    /// What a works standing idle must never do: empty its own hoppers into the tank. Its feed movers are switched on by the charging step alone, so a day of
    /// standing about leaves every good where a hauler put it. An earlier draft marked them as needing no electricity, and they ran whenever the works stood still.
    /// </summary>
    [Fact]
    public void Standing_idle_it_moves_nothing_out_of_its_hoppers()
    {
        PlantRun run = Fed();
        for (int i = 0; i < 240; i++) run.Advance(Look, PlantSpec.Kelvin(20), true);
        Assert.Null(run.Batch!.Now);
        Assert.Equal(0, Read(run, "loaded"), 3);
        Assert.InRange(Read(run, "feedLeft"), 1.43, 1.45);
        Assert.InRange(Read(run, "amineLeft"), 0.47, 0.49);
        Assert.InRange(Read(run, "yayoLeft"), 0.39, 0.41);
    }

    [Fact]
    public void Sixty_drums_make_a_batch_of_neutroamine_in_about_eight_hours()
    {
        PlantRun run = Fed();
        Begins(run);
        double hours = To(run, "ready", 24);
        output.WriteLine($"ready after {hours:0.0} h with {Read(run, "loaded"):0.000} kg of the amine in the tank");
        Assert.InRange(hours, 6, 12);
        // Sixty items of 24 grams: the whole 1.44 kg is there to be drawn off as sixty neutroamine.
        Assert.InRange(Read(run, "loaded"), 1.40, 1.45);
        // The spent solvent has gone to the waste pot, so emptying the tank gives the product and nothing else.
        Assert.InRange(Read(run, "spent"), 0, 0.05);
    }

    [Fact]
    public void A_batch_cannot_begin_without_its_goods()
    {
        Assert.False(Fed(feedItems: 30).Batch!.Begin());
        PlantRun dry = Fed();
        // Both the drum it draws from and the charge already measured out, or it would begin on what the box holds.
        Array.Clear(dry.VesselOf("solvent").Moles);
        Array.Clear(dry.VesselOf("solventBox").Moles);
        Assert.False(dry.Batch!.Begin());
    }

    [Fact]
    public void Go_juice_wants_yayo_and_the_others_do_not()
    {
        PlantRun run = Fed();
        run.VesselOf("yayo").Moles[run.SubstanceOf("PhobosMatter_Stimulant")] = 0;
        for (int i = 0; i < 20; i++) run.Advance(Look, PlantSpec.Kelvin(20), true);
        Makes(run, "goJuice");
        Assert.False(run.Batch!.Begin());
        Makes(run, "wakeUp");
        Begins(run);
    }

    [Fact]
    public void A_drug_takes_twenty_neutroamine_and_ten_drums_and_about_a_day()
    {
        PlantRun run = Fed(feedItems: 10);
        for (int i = 0; i < 20; i++) run.Advance(Look, PlantSpec.Kelvin(20), true);
        Makes(run, "penoxycyline");
        Begins(run);
        double hours = To(run, "penoxyReady", 40);
        output.WriteLine($"ready after {hours:0.0} h with {Read(run, "loaded"):0.000} kg in the tank");
        Assert.InRange(hours, 20, 30);
        // Thirty items of 24 grams: 0.72 kg, which comes out as thirty doses.
        Assert.InRange(Read(run, "loaded"), 0.70, 0.73);
        Assert.InRange(Read(run, "amineLeft"), 0, 0.01);
        Assert.InRange(Read(run, "feedLeft"), 0, 0.01);
    }

    // ---- Washing between two kinds (FC85) ----

    [Fact]
    public void Staying_with_one_kind_never_asks_for_a_wash()
    {
        PlantRun run = Fed();
        Assert.False(run.Batch!.NeedsWash);
        Begins(run);
        To(run, "ready", 24);
        Assert.False(run.Batch.NeedsWash);
        Assert.Equal(0, Read(run, "wash"), 6);
    }

    [Fact]
    public void Changing_what_it_makes_asks_for_a_wash_and_holds_the_next_batch()
    {
        PlantRun run = Fed(feedItems: 120);
        Begins(run);
        To(run, "ready", 24);
        // Emptying it, as a colonist would, leaves the works with the last kind still in its pipes.
        run.Drain(run.Spec.Vessel("tank"), run.Held(run.Spec.Vessel("tank")), new Passage(StreamRoute.Hands, "test"));
        Array.Clear(run.VesselOf("tank").Moles);
        for (int i = 0; i < 20 && run.Batch!.Now != null; i++) run.Advance(Look, PlantSpec.Kelvin(20), true);
        Assert.Equal("neutroamine", run.Batch!.MadeLast);
        Assert.False(run.Batch.NeedsWash);
        Makes(run, "wakeUp");
        Assert.True(run.Batch.NeedsWash);
        Assert.Equal(100, Read(run, "wash"), 6);
        Assert.False(run.Batch.Begin());
        Assert.Contains("washed", run.Batch.Waiting!.waits);
        run.Batch.Wash();
        Assert.False(run.Batch.NeedsWash);
        Assert.Equal("", run.Batch.MadeLast);
    }

    [Fact]
    public void A_wash_put_back_from_a_save_remembers_which_kind_was_last()
    {
        PlantRun run = Fed();
        run.Batch!.RestoreMadeLast("wakeUp");
        Assert.Equal("wakeUp", run.Batch.MadeLast);
        Assert.True(run.Batch.NeedsWash);
        run.Batch.RestoreMadeLast("a kind the blueprint has not");
        Assert.Equal("", run.Batch.MadeLast);
        Assert.False(run.Batch.NeedsWash);
    }

    // ---- The solvent switch (FC86) ----

    [Fact]
    public void Burning_the_waste_measures_out_two_chemfuel_more()
    {
        PlantSpec spec = ShippedPlants.Plants[Works];
        int waste = spec.Control("waste");
        ControlOption pour = spec.controls[waste].options.Find(each => each.key == "pour")!;
        ControlOption burn = spec.controls[waste].options.Find(each => each.key == "burn")!;
        double PourRoom(ControlOption option) => option.changes.Find(change => change.at == "solventBox" && change.figure == PlantFigure.Room)!.set;
        // Five chemfuel is 4 kg and seven is 5.6 kg, at 6.74 moles a kilogram of the mixture.
        Assert.InRange(PourRoom(burn) / PourRoom(pour), 1.38, 1.42);
        output.WriteLine($"pour {PourRoom(pour):0.00} moles, burn {PourRoom(burn):0.00} moles");
    }
}
