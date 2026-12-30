using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// Nuclear steps and the neutron source that drives them (Framework 0.1018.0; docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, fc-s18).
/// The step is the one Chemistry ships, carborane amine to lithium amine; the source is made up here, since no mod ships one yet.
/// </summary>
public class NuclearStepTests
{
    const string Amine = "PhobosMatter_CarboraneAmine", Lithium = "PhobosMatter_LithiumAmine", Helium = "PhobosMatter_Helium", Splitting = "PhobosReaction_BoronSplitting";
    /// <summary>Moles of amine in 1.5 kg of it, near enough: what seventy-five neutroamine are made from.</summary>
    const double Charge = 9.4, Look = 0.1, MegaElectronvolt = 96485332123.3;
    /// <summary>Two ways two heavy hydrogens join, as often as each other, and only the first gives a neutron.</summary>
    static readonly (string[] from, string[] to)[] Fusion = { (new[] { "2H", "2H" }, new[] { "3He", "n" }), (new[] { "2H", "2H" }, new[] { "3H", "1H" }) };

    static SubstanceFigures? Substance(string key) => ShippedPlants.Substances.GetValueOrDefault(key);

    static ReactionFigures? Reaction(string key) => ShippedPlants.Reactions.GetValueOrDefault(key);

    static NuclearChangeFigures Change(string[] from, string[] to) => new() { from = from.ToList(), to = to.ToList() };

    static NuclearFigures Step(string from = "10B n", string to = "7Li 4He", double turns = 0.00005, double escapes = 0.16) =>
        new() { from = from.Split(' ').ToList(), to = to.Split(' ').ToList(), turns = turns, escapes = escapes };

    /// <summary>A pot of carborane amine that loses its heat to the room, with a source on it that turns its share in so many hours.</summary>
    static PlantSpec Pot(double hours, double kilowattHours = 300000)
    {
        var spec = new PlantSpec
        {
            substances = { Amine, Lithium, Helium }, reactions = { Splitting },
            vessels = { new VesselSpec { key = "pot", litres = 20, wallKj = 20, holds = { new SubstanceAmount { substance = Amine, amount = Charge } } } },
        };
        spec.devices.Add(new DeviceSpec { key = "skin", kind = ProcessDeviceKind.Wall, from = "pot", rating = 0.01 });
        spec.devices.Add(new DeviceSpec
        {
            key = "source", kind = ProcessDeviceKind.NeutronSource, from = "pot", reaction = Splitting, rating = Charge * 0.00005 / hours, kilowattHoursPerMole = kilowattHours,
            bornBy = Fusion.Select(one => Change(one.from, one.to)).ToList(),
        });
        spec.readings.Add(new ReadingSpec { key = "turned", kind = PlantReadingKind.Turned, vessel = "pot", reaction = Splitting, most = 100 });
        return spec;
    }

    static List<string> Problems(PlantSpec spec) => PlantCheck.Problems(spec, Substance, Reaction);

    static PlantRun Make(PlantSpec spec)
    {
        PlantRun? run = PlantRun.Make(spec, Substance, Reaction, PlantSpec.Kelvin(15), out string error);
        Assert.Equal("", error);
        return run!;
    }

    static double Turned(PlantRun run) => PlantReading.Read(run, run.Spec.readings[0]);

    static double Held(PlantRun run, string substance) => run.VesselOf("pot").Moles[run.SubstanceOf(substance)];

    static void Run(PlantRun run, double hours, bool power = true)
    {
        for (int i = 0; i < Math.Round(hours / Look); i++) run.Advance(Look, PlantSpec.Kelvin(15), power);
    }

    // ---- What a formula and a change may say ----

    [Theory]
    [InlineData("[2H]2O", 20.0276)]
    [InlineData("C2[10B]H13N", 61.146)]
    [InlineData("([7Li]2O)2", 60.06)]
    public void A_formula_may_name_one_kind_of_atom(string formula, double grams)
    {
        Dictionary<string, int>? atoms = ChemicalFormula.Parse(formula, out string error);
        Assert.Equal("", error);
        Assert.Equal(grams, ChemicalFormula.MolarMass(atoms!), 0.011);
    }

    [Fact]
    public void A_named_atom_is_counted_apart_from_the_natural_mix()
    {
        Dictionary<string, int> heavy = ChemicalFormula.Parse("[2H]HO", out _)!;
        Assert.Equal(1, heavy["2H"]);
        Assert.Equal(1, heavy["H"]);
    }

    [Theory]
    [InlineData("[2HO")]
    [InlineData("[9B]2")]
    [InlineData("[n]")]
    [InlineData("[]")]
    [InlineData("2H]O")]
    public void A_named_atom_that_cannot_be_read_says_why(string formula)
    {
        Assert.Null(ChemicalFormula.Parse(formula, out string error));
        Assert.NotEqual("", error);
    }

    /// <summary>Published: 2.790 MeV for boron and a neutron, 3.269 and 4.033 for the two ways heavy hydrogen joins, 4.783 for lithium-6.</summary>
    [Theory]
    [InlineData("10B n", "7Li 4He", 2.790)]
    [InlineData("2H 2H", "3He n", 3.269)]
    [InlineData("2H 2H", "3H 1H", 4.033)]
    [InlineData("6Li n", "3H 4He", 4.783)]
    [InlineData("14N n", "14C 1H", 0.626)]
    public void The_heat_is_the_mass_that_goes_missing(string from, string to, double megaElectronvolts)
    {
        NuclearChange? change = NuclearChange.Make(Change(from.Split(' '), to.Split(' ')), out string error);
        Assert.Equal("", error);
        Assert.Equal(megaElectronvolts, change!.Heat / MegaElectronvolt, 0.001);
    }

    [Theory]
    [InlineData("10B n", "6Li 4He", "11 protons and neutrons before it and 10 after")]
    [InlineData("10B n", "7Li 3H n", "5 protons")]
    [InlineData("10B n", "9Li 2H", "no nuclide is called 9Li")]
    [InlineData("10B n", "", "no nuclide")]
    public void A_change_that_loses_a_proton_or_a_nucleon_is_refused(string from, string to, string says)
    {
        Assert.Null(NuclearChange.Make(Change(from.Split(' '), to.Split(' ')), out string error));
        Assert.Contains(says, error);
    }

    static List<string> Reacting(NuclearFigures? nuclear, double rate = 0, string makes = Lithium)
    {
        var figures = new ReactionFigures { uses = { new SubstanceAmount { substance = Amine } }, makes = { new SubstanceAmount { substance = makes }, new SubstanceAmount { substance = Helium } }, nuclear = nuclear, rate = rate };
        var problems = new List<string>();
        PlantCheck.CheckReaction("Step", figures, new[] { Amine, Lithium, Helium }.Select(key => Substance(key)!.Build(key)).ToList(), problems);
        return problems;
    }

    [Fact]
    public void The_step_balances_only_with_the_change_that_turns_its_boron()
    {
        Assert.Empty(Reacting(Step()));
        Assert.NotEmpty(Reacting(null));
        // The same atoms on both sides leave nothing for the change to turn.
        Assert.NotEmpty(Reacting(Step(), makes: Amine));
    }

    [Fact]
    public void A_step_that_could_not_be_says_why()
    {
        void Says(string words, NuclearFigures step, double rate = 0) => Assert.Contains(words, Assert.Single(Reacting(step, rate)));
        Says("with a rate", Step(), rate: 1);
        Says("takes no neutron", Step("2H 2H", "3H 1H"));
        Says("gives neutrons back", Step("2H n", "1H n n"));
        Says("takes in heat", Step("10B n", "7Li 3H 1H"));
        Says("not above 0", Step(turns: 0));
        Says("between 0 and 1", Step(escapes: 1.1));
        Says("nothing it uses holds", Step("6Li n", "3H 4He"));
        // Ten boron atoms, a fifth of them the kind that splits: never more than two of each cage, and one is what is asked.
        Assert.Empty(Reacting(Step(turns: 1)));
        Says("than nature puts in", Step("2H n", "3H", turns: 0.01));
    }

    // ---- What a source does ----

    [Fact]
    public void A_pot_with_a_source_is_a_sound_plant() => Assert.Empty(Problems(Pot(24)));

    /// <summary>FC70: a stronger source is quicker, and gives not one atom more.</summary>
    [Fact]
    public void How_strong_a_source_is_sets_how_long_it_takes_and_never_how_much_it_makes()
    {
        double[] days = { 3, 1, 0.5 };
        var runs = days.Select(one => Make(Pot(one * 24))).ToList();
        for (int i = 0; i < runs.Count; i++)
        {
            Run(runs[i], days[i] * 12);
            Assert.Equal(50, Turned(runs[i]), 0.5);
            Run(runs[i], days[i] * 12 + 48);
            Assert.Equal(100, Turned(runs[i]), 6);
            Assert.Equal(Charge * 0.00005, Held(runs[i], Lithium), 1e-12);
            Assert.Equal(Charge * 0.00005, Held(runs[i], Helium), 1e-12);
            Assert.Equal(0, runs[i].DeviceOf("source").Kilowatts);
        }
    }

    [Fact]
    public void A_batch_draws_what_its_neutrons_cost()
    {
        PlantRun run = Make(Pot(24));
        Run(run, 48);
        Assert.Equal(Charge * 0.00005 * 300000, run.Plant.ElectricJoules / 3.6e6, 0.01);
        // What the boron gives is 35 kWh, over the day the batch takes; the rest of the nuclear heat is the source's own, and ends outside.
        Assert.Equal(35.1, run.Plant.NuclearJoules / 3.6e6 - Charge * 0.00005 * run.DeviceOf("source").OwnHeat / 3.6e6, 0.1);
    }

    [Fact]
    public void Nothing_turns_without_power_or_without_a_source()
    {
        PlantRun dark = Make(Pot(24));
        Run(dark, 24, power: false);
        Assert.Equal(0, Held(dark, Lithium));
        PlantSpec spec = Pot(24);
        spec.devices.RemoveAt(1);
        PlantRun alone = Make(spec);
        Run(alone, 240);
        Assert.Equal(0, Held(alone, Lithium));
        Assert.Equal(Charge, Held(alone, Amine), 9);
    }

    [Fact]
    public void Every_atom_and_every_joule_is_accounted_for()
    {
        PlantRun run = Make(Pot(24));
        var before = run.Plant.Atoms();
        double joules = run.Plant.Energy();
        Run(run, 36);
        var after = run.Plant.Atoms();
        foreach (string atom in before.Keys.Union(after.Keys)) Assert.Equal(before.GetValueOrDefault(atom), after.GetValueOrDefault(atom), 1e-9);
        Assert.True(run.Plant.NuclearJoules > 1e8);
        Assert.Equal(joules, run.Plant.Energy(), run.Plant.NuclearJoules * 1e-9);
        Assert.Equal(0.16 * Charge * 0.00005 * run.Plant.Reactions[0].Nuclear!.Change.Heat, run.Plant.RadiatedJoules, 1);
    }

    /// <summary>A pot that cannot shed its heat gets hot and stops there: no heat is lost off the top of the scale.</summary>
    [Fact]
    public void A_pot_with_nowhere_to_send_its_heat_never_loses_any()
    {
        PlantSpec spec = Pot(0.5);
        spec.devices.RemoveAt(0);
        spec.vessels[0].wallKj = 1;
        PlantRun run = Make(spec);
        double joules = run.Plant.Energy();
        Run(run, 48);
        Assert.True(run.VesselOf("pot").Kelvin is > 2000 and < ProcessVessel.HottestKelvin);
        Assert.Equal(joules, run.Plant.Energy(), run.Plant.NuclearJoules * 1e-9);
    }

    [Fact]
    public void What_the_step_makes_can_be_led_away()
    {
        PlantSpec spec = Pot(24);
        spec.devices[1].outlets.Add(new OutletSpec { substance = Helium, vessel = "air" });
        Assert.Empty(Problems(spec));
        PlantRun run = Make(spec);
        Run(run, 48);
        Assert.Equal(0, Held(run, Helium));
        Assert.Equal(Charge * 0.00005, run.Plant.Sent[run.SubstanceOf(Helium)], 1e-12);
        Assert.Equal(100, Turned(run), 6);
    }

    // ---- No reactor of ours, anywhere (the owner, 15 Dec 2026) ----

    /// <summary>What a source must draw is more than boron and heavy hydrogen give together, 2.79 and 7.30 MeV for each neutron: about 270,000 kWh a mole.</summary>
    [Theory]
    [InlineData(269000, true)]
    [InlineData(272000, false)]
    public void A_source_that_gives_more_than_it_draws_is_refused(double kilowattHours, bool refused)
    {
        List<string> problems = Problems(Pot(24, kilowattHours));
        if (refused) Assert.Contains("it would be a reactor", Assert.Single(problems));
        else Assert.Empty(problems);
    }

    [Fact]
    public void A_source_that_is_no_source_says_why()
    {
        void Says(string words, Action<DeviceSpec, PlantSpec> spoil)
        {
            PlantSpec spec = Pot(24);
            spoil(spec.devices[1], spec);
            Assert.Contains(Problems(spec), problem => problem.Contains(words, StringComparison.Ordinal));
        }
        Says("takes no electricity", (source, _) => source.unpowered = true);
        Says("into no vessel", (source, _) => source.from = "");
        Says("into a store", (_, spec) => spec.vessels[0].store = true);
        Says("drives no nuclear step", (_, spec) => spec.reactions.Clear());
        Says("make no neutrons", (source, _) => source.bornBy.RemoveAt(0));
        Says("could never tell", (source, _) => source.outlets.Add(new OutletSpec { substance = Lithium, vessel = "air" }));
        Says("only a neutron source can", (source, _) => source.kind = ProcessDeviceKind.Cell);
        Says("which nothing may", (_, spec) => spec.controls.Add(new ControlSpec
        {
            key = "thrift", start = "off", options = { new ControlOption { key = "off" }, new ControlOption { key = "on", changes = { new PlantChange { at = "source", figure = PlantFigure.KilowattHoursPerMole, times = 0.1 } } } },
        }));
        Says("has neither", (_, spec) => spec.readings.Add(new ReadingSpec { key = "holds", kind = PlantReadingKind.HoldsBar, vessel = "pot", reaction = Splitting, most = 1 }));
    }

    [Fact]
    public void How_far_a_step_has_come_is_read_of_a_nuclear_step_alone()
    {
        PlantSpec spec = Pot(24);
        spec.substances.AddRange(new[] { "PhobosMatter_Water", "PhobosMatter_Steam" });
        string boiling = ShippedPlants.Reactions.First(one => one.Value.uses.Count == 1 && one.Value.uses[0].substance == "PhobosMatter_Water" && one.Value.makes.Count == 1).Key;
        spec.reactions.Add(boiling);
        spec.readings.Add(new ReadingSpec { key = "boiled", kind = PlantReadingKind.Turned, vessel = "pot", reaction = boiling, most = 100 });
        Assert.Contains("of a reaction that is none", Assert.Single(Problems(spec)));
    }

    /// <summary>A plant of ours that ships a source is held to all of this by <see cref="PlantRunTests"/>; until then nothing in the game can drive the step.</summary>
    [Fact]
    public void No_plant_of_ours_has_a_nuclear_step_without_a_source()
    {
        foreach (PlantSpec plant in ShippedPlants.Plants.Values)
        {
            foreach (string step in plant.reactions.Where(key => Reaction(key)?.nuclear != null)) Assert.Contains(plant.devices, one => one.kind == ProcessDeviceKind.NeutronSource && one.reaction == step);
        }
    }
}
