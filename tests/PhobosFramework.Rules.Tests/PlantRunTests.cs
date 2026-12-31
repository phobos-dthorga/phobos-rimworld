using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The plants our mods ship: that their blueprints are right, and that each does what it says.</summary>
public class ShippedPlantTests
{
    const string Kiln = "PhobosPlant_LimeKiln", Cell = "PhobosPlant_HydrogenCell", Separator = "PhobosPlant_AirSeparator", Converter = "PhobosPlant_AmmoniaConverter",
        Urea = "PhobosPlant_UreaWorks";

    /// <summary>The hours between two looks at a building: 250 ticks.</summary>
    const double Look = 0.1;

    static SubstanceFigures? Substance(string key) => ShippedPlants.Substances.GetValueOrDefault(key);
    static ReactionFigures? Reaction(string key) => ShippedPlants.Reactions.GetValueOrDefault(key);

    static double Read(PlantRun run, string reading) => PlantReading.Read(run, run.Spec.readings[run.Spec.Reading(reading)]);

    static void Fill(PlantRun run, string vessel, string substance, double moles) => run.VesselOf(vessel).Moles[run.SubstanceOf(substance)] = moles;

    static void Set(PlantRun run, string control, string option) =>
        run.Choose(run.Spec.Control(control), run.Spec.controls[run.Spec.Control(control)].options.FindIndex(o => o.key == option));

    /// <summary>With somebody who sees to its adjustment, as a well-run colony has.</summary>
    static void Run(PlantRun run, double hours, bool power = true, Action<PlantRun>? each = null)
    {
        for (int i = 0; i < Math.Round(hours / Look); i++)
        {
            each?.Invoke(run);
            if (i % 240 == 0) ShippedPlants.Tend(run);
            run.Advance(Look, PlantSpec.Kelvin(15), power);
        }
    }

    [Fact]
    public void Every_plant_has_nothing_wrong_with_it()
    {
        Assert.Equal(34, ShippedPlants.Plants.Count);
        Assert.All(ShippedPlants.Plants, plant => Assert.Empty(PlantCheck.Problems(plant.Value, Substance, Reaction).Select(problem => plant.Key + ": " + problem)));
    }

    [Fact]
    public void Every_reaction_balances_and_every_figure_names_its_source()
    {
        var all = new List<Substance>();
        var problems = new List<string>();
        foreach (KeyValuePair<string, SubstanceFigures> one in ShippedPlants.Substances)
        {
            if (PlantCheck.Make(one.Key, one.Value, problems) is { } made) all.Add(made);
        }
        foreach (KeyValuePair<string, ReactionFigures> one in ShippedPlants.Reactions) PlantCheck.CheckReaction(one.Key, one.Value, all, problems);
        Assert.Empty(problems);
        Assert.All(ShippedPlants.Reactions.Keys, key => Assert.True(ShippedPlants.Sources.GetValueOrDefault(key, "").Length > 20, key + " names no source"));
        // Our own substances say it figure by figure (Framework 0.1001.0), each as measured, estimated or authored.
        Assert.All(ShippedPlants.Substances, one =>
        {
            (bool invented, string structure, SubstanceSources? sources) = ShippedPlants.SubstanceSources[one.Key];
            Assert.Empty(SubstanceSourceRule.Problems(one.Value, invented, structure, "", sources, everyFigure: true).Select(problem => one.Key + " " + problem));
        });
    }

    /// <summary>Neutroamine's three molecules ship marked invented, with every figure authored: no method reads a boron cage (chemistry-fine-chemicals.md, FC56).</summary>
    [Fact]
    public void Neutroamines_molecules_are_invented_and_claim_no_estimate()
    {
        foreach (string name in new[] { "PhobosMatter_Carborane", "PhobosMatter_CarboraneAmine", "PhobosMatter_LithiumAmine" })
        {
            (bool invented, _, SubstanceSources? sources) = ShippedPlants.SubstanceSources[name];
            Assert.True(invented, name);
            Assert.All(sources!.All().Where(one => one.Source != null), one => Assert.Equal(FigureKind.Authored, one.Source!.kind));
        }
        Assert.Equal(144.2, ShippedPlants.Substances["PhobosMatter_Carborane"].Build("x").MolarMass, 1);
    }

    [Fact]
    public void A_figures_source_says_one_of_three_words_and_backs_it()
    {
        var figures = new SubstanceFigures { formula = "C2H6O", formationKj = -235, entropy = 281, heat = { new HeatRangeSpec { from = 298, to = 600, a = 65 } } };
        static FigureSource Of(FigureKind kind, string source = "", string method = "", string library = "") => new() { kind = kind, source = source, method = method, library = library };
        List<string> Ask(SubstanceSources? sources, bool invented = false, string structure = "CCO", string overall = "") => SubstanceSourceRule.Problems(figures, invented, structure, overall, sources);

        // The older one line still serves a real compound; nothing at all does not.
        Assert.Empty(Ask(null, overall: "A handbook"));
        Assert.Single(Ask(null));
        // An invented substance needs a source for each figure it carries, and only those: it has no density here.
        Assert.Equal(3, Ask(null, invented: true, overall: "A handbook").Count);
        var whole = new SubstanceSources { formation = Of(FigureKind.Estimated, method: "Joback", library: "thermo 0.6.1"), entropy = Of(FigureKind.Authored), heat = Of(FigureKind.Measured, "A handbook") };
        Assert.Empty(Ask(whole, invented: true));
        // Each word must be backed: a kind, a citation, a method with its library, a structure to work an estimate out from.
        Assert.Single(Ask(new SubstanceSources { formation = Of(FigureKind.Unsaid, "A handbook") }));
        Assert.Single(Ask(new SubstanceSources { formation = Of(FigureKind.Measured) }));
        Assert.Single(Ask(new SubstanceSources { formation = Of(FigureKind.Estimated, method: "Joback") }));
        Assert.Single(Ask(whole, structure: ""));
    }

    /// <summary>The shipped figures are the ones the published tables were checked against (<see cref="ReactionTests"/>).</summary>
    [Fact]
    public void The_shipped_substances_are_the_checked_ones()
    {
        var shipped = ShippedPlants.Substances.Values.Select(figures => figures.Build("x")).ToList();
        foreach (Substance known in Chem.All)
        {
            Assert.Contains(shipped, s => s.Formula == known.Formula && s.Phase == known.Phase && Math.Abs(s.Enthalpy(700) - known.Enthalpy(700)) < 1 && Math.Abs(s.Entropy(700) - known.Entropy(700)) < 0.01);
        }
        // An invented substance has no published table to be checked against: its figures are ours, and say so.
        Assert.Equal(Chem.All.Length, shipped.Count - ShippedPlants.SubstanceSources.Values.Count(one => one.Invented));
    }

    static PlantRun LitKiln()
    {
        PlantRun kiln = ShippedPlants.Make(Kiln);
        Feed(kiln);
        kiln.Light();
        return kiln;
    }

    static void Feed(PlantRun kiln)
    {
        Fill(kiln, "stone", "PhobosMatter_Limestone", 900);
        Fill(kiln, "wood", "PhobosMatter_Wood", 380);
        kiln.VesselOf("lime").Moles[kiln.SubstanceOf("PhobosMatter_Quicklime")] = 0;
        kiln.VesselOf("gas").Moles[kiln.SubstanceOf("PhobosMatter_CarbonDioxide")] = 0;
    }

    // ---- What the upgrades are worth ----

    static PlantRun Fitted(string plant, params string[] upgrades)
    {
        PlantRun run = ShippedPlants.Make(plant);
        run.Fit(upgrades.SelectMany(name => ShippedPlants.Upgrades["PhobosChemistry_Upgrade" + name].changes).ToList());
        return run;
    }

    /// <summary>The lime made in a day by a hot kiln, kilograms, and the moles of wood burned for each.</summary>
    static (double lime, double woodPerKilogram) BurnLime(params string[] upgrades)
    {
        PlantRun kiln = Fitted(Kiln, upgrades);
        Feed(kiln);
        kiln.Light();
        Run(kiln, 48, each: Feed);
        double lime = 0, wood = 0;
        for (int i = 0; i < 240; i++)
        {
            Feed(kiln);
            kiln.Advance(Look, PlantSpec.Kelvin(15), true);
            lime += 0.05608 * kiln.VesselOf("lime").Moles[kiln.SubstanceOf("PhobosMatter_Quicklime")];
            wood += 380 - kiln.VesselOf("wood").Moles[kiln.SubstanceOf("PhobosMatter_Wood")];
        }
        return (lime, wood / lime);
    }

    [Fact]
    public void Brick_and_a_flue_heater_each_burn_less_wood_for_the_same_lime()
    {
        (double lime, double wood) = BurnLime();
        (double brickLime, double brickWood) = BurnLime("KilnBrick");
        (double flueLime, double flueWood) = BurnLime("FlueHeater");
        (_, double bothWood) = BurnLime("KilnBrick", "FlueHeater");
        Assert.True(brickLime > lime && flueLime > lime);
        Assert.True(brickWood < 0.8 * wood && flueWood < 0.8 * wood && bothWood < Math.Min(brickWood, flueWood));
    }

    // ---- The lime kiln's oil burner (Framework 0.774.0, Chemistry 0.21.0; tank farm TF9), laid on by its Rimefeller patch ----

    static void Oil(PlantRun kiln) => Fill(kiln, "oil", "PhobosMatter_Residue", 50);

    [Fact]
    public void Without_its_upgrade_the_oil_burner_never_burns_nor_wants_lighting()
    {
        PlantRun kiln = ShippedPlants.Make(Kiln);
        Oil(kiln);
        Assert.False(kiln.WantsLighting());
        kiln.Light();
        Run(kiln, 6, each: Oil);
        Assert.Equal(50, kiln.VesselOf("oil").Moles[kiln.SubstanceOf("PhobosMatter_Residue")], 6);
        Assert.True(kiln.VesselOf("fire").Kelvin < PlantSpec.Kelvin(100));
    }

    [Fact]
    public void With_its_upgrade_asphalt_alone_fires_the_kiln_at_about_eleven_kilograms_a_day()
    {
        PlantRun kiln = Fitted(Kiln, "OilBurner");
        Fill(kiln, "stone", "PhobosMatter_Limestone", 900);
        Oil(kiln);
        Assert.True(kiln.WantsLighting());
        kiln.Light();
        Run(kiln, 24, each: run => { Fill(run, "stone", "PhobosMatter_Limestone", 900); Oil(run); });
        Assert.True(kiln.VesselOf("fire").Kelvin > PlantSpec.Kelvin(850));
        double burned = 0;
        for (int i = 0; i < 240; i++)
        {
            Fill(kiln, "stone", "PhobosMatter_Limestone", 900);
            Oil(kiln);
            kiln.Advance(Look, PlantSpec.Kelvin(15), true);
            burned += 50 - kiln.VesselOf("oil").Moles[kiln.SubstanceOf("PhobosMatter_Residue")];
        }
        // 0.4228 kg a mole of triacontane; held hot by the fire box's watch, it burns at most its 5.5 kW: about 10.9 kg a day.
        Assert.InRange(burned * 0.4228, 3, 11.5);
        Assert.True(kiln.VesselOf("lime").Moles[kiln.SubstanceOf("PhobosMatter_Quicklime")] > 1);
    }

    [Fact]
    public void Putting_the_fire_out_puts_the_oil_burner_out_too()
    {
        PlantRun kiln = Fitted(Kiln, "OilBurner");
        Oil(kiln);
        Set(kiln, "fire", "out");
        Assert.False(kiln.WantsLighting());
        Assert.Equal(0, kiln.DeviceOf("oilBurner").Working);
        Set(kiln, "fire", "banked");
        Assert.Equal(5.5 * 0.545, kiln.DeviceOf("oilBurner").Rating, 6);
    }

    [Fact]
    public void A_second_stack_makes_twice_the_hydrogen_for_twice_the_power_and_stays_as_cool()
    {
        PlantRun one = Fitted(Cell), two = Fitted(Cell, "SecondStack");
        foreach (PlantRun cell in new[] { one, two }) Run(cell, 48, each: run => ShippedPlants.Feed(Cell, run));
        Assert.Equal(2, Read(two, "made") / Read(one, "made"), 2);
        Assert.Equal(2, Read(two, "power") / Read(one, "power"), 2);
        Assert.Equal(Read(one, "lye"), Read(two, "lye"), 0);
    }

    /// <summary>The ammonia a converter makes in a day once it has settled, kilograms, given so much hydrogen an hour.</summary>
    static (double made, PlantRun run) MakeAmmonia(double hydrogenPerHour, string purge, params string[] upgrades)
    {
        PlantRun converter = Fitted(Converter, upgrades);
        Set(converter, "purge", purge);
        int hydrogen = converter.SubstanceOf("PhobosMatter_Hydrogen");
        void Give(PlantRun run)
        {
            double held = run.VesselOf("hydrogen").Moles[hydrogen];
            ShippedPlants.Feed(Converter, run);
            run.VesselOf("hydrogen").Moles[hydrogen] = Math.Min(100, held + hydrogenPerHour * Look);
        }
        Run(converter, 144, each: Give);
        double made = 0;
        for (int i = 0; i < 240; i++)
        {
            Give(converter);
            converter.Advance(Look, PlantSpec.Kelvin(15), true);
            made += 0.017031 * converter.VesselOf("ammonia").Moles[converter.SubstanceOf("PhobosMatter_LiquidAmmonia")];
        }
        return (made, converter);
    }

    /// <summary>What one cell makes, and more than any works will.</summary>
    const double OneCell = 22.9 / 2, Plenty = 1e9;

    [Fact]
    public void Cold_and_iron_make_more_only_where_there_is_hydrogen_to_spare()
    {
        double plain = MakeAmmonia(Plenty, "little").made, iron = MakeAmmonia(Plenty, "little", "IronBed").made;
        (double cold, PlantRun chilled) = MakeAmmonia(Plenty, "little", "Refrigerator");
        double both = MakeAmmonia(Plenty, "little", "Refrigerator", "IronBed").made;
        Assert.True(iron > 1.1 * plain && cold > 1.25 * plain && both > Math.Max(iron, cold));
        // It freezes, so its coil is seen to frost over.
        Assert.True(chilled.VesselOf("cold").Kelvin < PlantSpec.Kelvin(-15));
        Assert.Equal(MakeAmmonia(OneCell, "little").made, MakeAmmonia(OneCell, "little", "Refrigerator", "IronBed").made, 1);
    }

    [Fact]
    public void A_membrane_wins_back_the_hydrogen_of_a_wide_purge_and_lets_the_argon_go()
    {
        (double lost, PlantRun without) = MakeAmmonia(OneCell, "wide");
        (double kept, PlantRun with) = MakeAmmonia(OneCell, "wide", "GasRecovery");
        Assert.True(kept > 1.15 * lost);
        Assert.True(Read(with, "argon") < 1.3 * Read(without, "argon"));
        // The loop keeps about its three to one, as what is lost now is mostly nitrogen and a little more of it is let in.
        Assert.True(MakeAmmonia(2 * OneCell, "little", "GasRecovery").made >= MakeAmmonia(2 * OneCell, "little").made);
        Assert.True(MakeAmmonia(Plenty, "little", "GasRecovery").made > 0.9 * MakeAmmonia(Plenty, "little").made);
    }

    [Fact]
    public void A_kiln_waits_to_be_lit_and_then_burns_lime()
    {
        PlantRun kiln = ShippedPlants.Make(Kiln);
        Assert.False(kiln.WantsLighting());
        Feed(kiln);
        Assert.True(kiln.WantsLighting());
        Run(kiln, 5);
        Assert.True(Read(kiln, "fireBox") < 20);
        kiln.Light();
        Run(kiln, 48, each: Feed);
        Assert.False(kiln.WantsLighting());
        Assert.InRange(Read(kiln, "fireBox"), 900, 1070);
        Assert.InRange(Read(kiln, "lime"), 10, 18);
        // The gate keeps up with the fire, and leaves a bed of lime behind.
        Assert.InRange(kiln.VesselOf("shaft").Moles[kiln.SubstanceOf("PhobosMatter_Quicklime")], 25, 45);
        // By weight, quicklime and the gas that left it are 56 to 44.
        Assert.Equal(56.08 / 44.01, Read(kiln, "lime") / Read(kiln, "gas"), 1);
    }

    [Fact]
    public void With_no_power_a_kiln_still_burns_lime_and_its_gas_blows_off()
    {
        PlantRun kiln = LitKiln();
        Run(kiln, 48, power: false, each: Feed);
        Assert.InRange(Read(kiln, "lime"), 6, 14);
        Assert.Equal(0, Read(kiln, "gas"));
        Assert.InRange(kiln.VesselOf("shaft").Bar(), 1, 1.8);
    }

    [Fact]
    public void A_kiln_out_of_wood_goes_out_and_wants_lighting_again()
    {
        PlantRun kiln = LitKiln();
        Fill(kiln, "wood", "PhobosMatter_Wood", 5);
        Run(kiln, 12);
        Assert.False(kiln.DeviceOf("burner").Lit);
        Assert.False(kiln.WantsLighting());
        Feed(kiln);
        Assert.True(kiln.WantsLighting());
    }

    [Fact]
    public void A_cold_plant_rests_until_something_changes()
    {
        PlantRun kiln = ShippedPlants.Make(Kiln);
        Run(kiln, 1);
        Assert.True(kiln.Resting);
        Feed(kiln);
        kiln.Touch();
        kiln.Light();
        Run(kiln, 1);
        Assert.False(kiln.Resting);
        Assert.True(Read(kiln, "fireBox") > 100);
    }

    [Fact]
    public void A_cell_takes_what_the_energy_department_says_and_keeps_cool()
    {
        PlantRun cell = ShippedPlants.Make(Cell);
        Run(cell, 24, each: c =>
        {
            Fill(c, "water", "PhobosMatter_Water", 5500);
            Fill(c, "gas", "PhobosMatter_Hydrogen", 0);
        });
        Assert.InRange(Read(cell, "perKilogram"), 51, 55);
        Assert.InRange(Read(cell, "lye"), 68, 75);
        Assert.Equal(1.1, Read(cell, "made"), 1);
    }

    [Fact]
    public void A_cell_with_a_broken_cooler_holds_itself_back()
    {
        PlantRun cell = ShippedPlants.Make(Cell);
        cell.SetHealth(cell.Spec.Part("cooler"), 0);
        Run(cell, 72, each: c =>
        {
            Fill(c, "water", "PhobosMatter_Water", 5500);
            Fill(c, "gas", "PhobosMatter_Hydrogen", 0);
        });
        Assert.InRange(Read(cell, "lye"), 88, 98.1);
        Assert.InRange(Read(cell, "power"), 0.1, 1.5);
    }

    [Fact]
    public void Worn_pellets_let_oxygen_through_and_the_power_stops_everything()
    {
        PlantRun separator = ShippedPlants.Make(Separator);
        void Empty(PlantRun s) => Array.Clear(s.VesselOf("gas").Moles);
        Run(separator, 1, each: Empty);
        Assert.Equal(0, Read(separator, "oxygen"));
        Assert.Equal(1.18, Read(separator, "argon"), 1);
        separator.SetHealth(separator.Spec.Part("pellets"), 0.4);
        Run(separator, 1, each: Empty);
        Assert.InRange(Read(separator, "oxygen"), 1, 4);
        Run(separator, 1, power: false, each: Empty);
        Assert.Equal(0, Read(separator, "made"));
    }

    static void Gases(PlantRun converter) => ShippedPlants.Feed(Converter, converter);

    [Fact]
    public void A_converter_with_all_the_gas_it_wants_is_held_back_by_its_iron()
    {
        PlantRun converter = ShippedPlants.Make(Converter);
        Run(converter, 72, each: Gases);
        Assert.InRange(Read(converter, "bed"), 445, 480);
        Assert.InRange(Read(converter, "pressure"), 135, 151);
        Assert.True(Read(converter, "share") < Read(converter, "mostShare"));
        double one = Read(converter, "made");
        Assert.InRange(one, 5, 12);
        // Near its balance point more iron gives little by itself; a colder separator, which sends back gas with less ammonia in it, frees the iron to work.
        var iron = new PlantChange { at = "bed", figure = PlantFigure.CatalystKg, set = 4 };
        converter.Fit(new[] { iron });
        Run(converter, 72, each: Gases);
        double more = Read(converter, "made");
        Assert.InRange(more / one, 1.02, 1.2);
        converter.Fit(new[] { iron, new PlantChange { at = "coil", figure = PlantFigure.Working, set = 0 }, new PlantChange { at = "refrigerator", figure = PlantFigure.Working, set = 1 } });
        Run(converter, 72, each: Gases);
        Assert.True(Read(converter, "made") > one * 1.3);
    }

    [Fact]
    public void Too_hot_kills_the_iron_and_fresh_iron_mends_it()
    {
        PlantRun cool = ShippedPlants.Make(Converter), hot = ShippedPlants.Make(Converter);
        Set(hot, "heat", "c550");
        Run(cool, 240, each: Gases);
        Run(hot, 240, each: Gases);
        int iron = hot.Spec.Part("iron");
        Assert.True(cool.HealthOf(iron) > 0.99);
        Assert.InRange(hot.HealthOf(iron), 0, 0.95);
        hot.SetHealth(iron, 1);
        Assert.Equal(1, hot.VesselOf("bed").CatalystActivity);
    }

    [Fact]
    public void A_shut_purge_lets_argon_gather()
    {
        PlantRun purged = ShippedPlants.Make(Converter), shut = ShippedPlants.Make(Converter);
        Set(shut, "purge", "shut");
        Run(purged, 240, each: Gases);
        Run(shut, 240, each: Gases);
        Assert.True(Read(shut, "argon") > 2 * Read(purged, "argon"));
        Assert.True(Read(shut, "made") < Read(purged, "made"));
    }

    [Fact]
    public void Idling_keeps_the_urea_works_hot_and_off_lets_it_cool()
    {
        PlantRun works = ShippedPlants.Make(Urea);
        Run(works, 72, each: FeedUrea);
        Assert.True(Read(works, "made") > 5);
        Assert.InRange(Read(works, "turned"), 45, 75);
        Assert.True(Read(works, "pure") > 90);
        Set(works, "run", "idle");
        Run(works, 48);
        Assert.InRange(Read(works, "reactor"), 170, 195);
        Set(works, "run", "off");
        Run(works, 96);
        Assert.True(Read(works, "reactor") < 60);
    }

    /// <summary>A colony's kiln is ready long before its converter, or the other way about. Given one feed for days, the reactor must not lock itself full of it.</summary>
    [Theory]
    [InlineData("gas", "PhobosMatter_CarbonDioxide", 110)]
    [InlineData("ammonia", "PhobosMatter_LiquidAmmonia", 700)]
    public void Either_feed_may_come_to_the_urea_works_first(string inlet, string feed, double moles)
    {
        PlantRun works = ShippedPlants.Make(Urea);
        Run(works, 72, each: one => Fill(one, inlet, feed, moles));
        Assert.Equal(0, Read(works, "made"));
        Run(works, 48, each: FeedUrea);
        Assert.True(Read(works, "made") > 5);
    }

    static void FeedUrea(PlantRun works) => ShippedPlants.Feed(Urea, works);

    /// <summary>The five buildings joined by their pipes, as a colony would have them, against the whole works worked out as one plant.</summary>
    [Fact]
    public void Five_buildings_and_their_pipes_make_fertiliser_from_stone_wood_water_and_air()
    {
        (double made, double power) = TheWholeWorks(tended: true);
        Assert.InRange(made, 8, 14);
        Assert.InRange(power, 4, 7);
        // With nobody who has a head for it, it goes on, and makes less.
        (double left, _) = TheWholeWorks(tended: false);
        Assert.True(left / made is > 0.8 and < 0.95, $"{left:0.00} of {made:0.00} kg a day, {power:0.00} kW");
    }

    static (double made, double power) TheWholeWorks(bool tended)
    {
        PlantRun kiln = LitKiln(), cell = ShippedPlants.Make(Cell), separator = ShippedPlants.Make(Separator), converter = ShippedPlants.Make(Converter), urea = ShippedPlants.Make(Urea);
        PlantRun[] works = { kiln, cell, separator, converter, urea };
        // One pipe for each gas, joined to the ports the buildings ship with.
        string[] names = { Kiln, Cell, Separator, Converter, Urea };
        (ProcessVessel, PortRole)[][] pipes = ShippedPlants.Gases.Keys
            .Select(gas => works.Zip(names).SelectMany(pair => ShippedPlants.Ports[pair.Second].Where(port => port.gas == gas).Select(port => (pair.First.VesselOf(port.vessel), port.role))).ToArray()).ToArray();
        pipes = pipes.Where(pipe => pipe.Length > 0).ToArray();
        Assert.All(pipes, pipe => Assert.Equal(new[] { PortRole.Takes, PortRole.Gives }, pipe.Select(port => port.Item2).OrderBy(role => role)));
        double made = 0, power = 0;
        const int Days = 12, Counted = 4;
        for (int look = 0; look < Days * 24 / Look; look++)
        {
            Fill(kiln, "stone", "PhobosMatter_Limestone", 900);
            Fill(kiln, "wood", "PhobosMatter_Wood", 380);
            Array.Clear(kiln.VesselOf("lime").Moles);
            Fill(cell, "water", "PhobosMatter_Water", 5500);
            if (tended && look % 360 == 0) Array.ForEach(works, ShippedPlants.Tend);
            foreach (PlantRun one in works) one.Advance(Look, PlantSpec.Kelvin(15), true);
            foreach ((ProcessVessel, PortRole)[] pipe in pipes) PipeRunRule.Share(pipe);
            if (look < (Days - Counted) * 24 / Look)
            {
                Array.Clear(urea.VesselOf("sacks").Moles);
                continue;
            }
            made += urea.VesselOf("sacks").Moles[urea.SubstanceOf("PhobosMatter_Urea")] * 0.060056 / Counted;
            power += works.Sum(one => one.Plant.Kilowatts()) * Look / 24 / Counted;
            Array.Clear(urea.VesselOf("sacks").Moles);
        }
        return (made, power);
    }

    /// <summary>
    /// One converter takes hydrogen faster than one cell makes it, so a holder fills while the converter rests: here for two days, as for a new lining or a shut valve. Then the
    /// cell rests, and the converter works on from the holder alone.
    /// </summary>
    [Fact]
    public void A_gas_holder_lets_one_machine_rest_while_the_other_works()
    {
        double without = AmmoniaAfterTheCellStops(holder: false, out _), with = AmmoniaAfterTheCellStops(holder: true, out double kept);
        Assert.InRange(kept, 700, 1500);
        Assert.True(with > 4 * without, $"{with:0} mol of ammonia with a holder, {without:0} without");
        // Three of hydrogen make two of ammonia; some goes off with the argon and some waits in the loop.
        Assert.InRange(with, 0.6 * kept * 2 / 3, kept * 2 / 3 + 150);
    }

    static double AmmoniaAfterTheCellStops(bool holder, out double kept)
    {
        PlantRun cell = ShippedPlants.Make(Cell), tank = ShippedPlants.Make("PhobosPlant_GasHolder"), converter = ShippedPlants.Make(Converter);
        ProcessVessel ammonia = converter.VesselOf("ammonia");
        var pipe = new List<(ProcessVessel, PortRole)> { (cell.VesselOf("gas"), PortRole.Gives), (converter.VesselOf("hydrogen"), PortRole.Takes) };
        if (holder) pipe.Add((tank.VesselOf("gas"), PortRole.Holds));
        double made = 0;
        kept = 0;
        for (int look = 0; look < 120 / Look; look++)
        {
            bool filling = look * Look < 48;
            Fill(cell, "water", "PhobosMatter_Water", 5500);
            Fill(converter, "nitrogen", "PhobosMatter_Nitrogen", 49.4);
            Fill(converter, "nitrogen", "PhobosMatter_Argon", 0.6);
            Array.Clear(ammonia.Moles);
            if (filling) cell.Advance(Look, PlantSpec.Kelvin(15), true);
            else converter.Advance(Look, PlantSpec.Kelvin(15), true);
            PipeRunRule.Share(pipe);
            if (filling) kept = tank.VesselOf("gas").AllMoles();
            else made += ammonia.AllMoles();
        }
        return made;
    }
}

public class PlantRunTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(0.6, 1)]
    [InlineData(0.325, 0.5)]
    [InlineData(0.05, 0)]
    [InlineData(0, 0)]
    public void A_part_does_its_whole_work_until_it_is_worn(double health, double does) => Assert.Equal(does, PlantRun.Effect(new PartEffect(), health), 6);

    [Fact]
    public void Wear_can_add_as_well_as_take_away() => Assert.Equal(2.5, PlantRun.Effect(new PartEffect { from = 1, to = 0, sound = 1, failed = 4 }, 0.5), 6);

    [Fact]
    public void Starting_from_cold_costs_the_lining_and_loading_a_save_does_not()
    {
        PlantRun kiln = ShippedPlants.Make("PhobosPlant_LimeKiln");
        int lining = kiln.Spec.Part("lining");
        kiln.VesselOf("fire").Kelvin = PlantSpec.Kelvin(600);
        kiln.NoteStarts();
        kiln.Advance(0.1, PlantSpec.Kelvin(15), true);
        Assert.True(kiln.HealthOf(lining) > 0.999);
        kiln.VesselOf("fire").Kelvin = PlantSpec.Kelvin(15);
        kiln.VesselOf("fire").Moles[0] = 1;
        kiln.Advance(0.1, PlantSpec.Kelvin(15), true);
        kiln.VesselOf("fire").Kelvin = PlantSpec.Kelvin(600);
        kiln.Touch();
        kiln.Advance(0.1, PlantSpec.Kelvin(15), true);
        Assert.InRange(kiln.HealthOf(lining), 0.985, 0.995);
    }

    /// <summary>Half a day after a save, a plant made from its lines is where the one it was written from is.</summary>
    [Fact]
    public void A_plant_put_back_from_its_lines_goes_on_as_it_was()
    {
        PlantRun kiln = ShippedPlants.Make("PhobosPlant_LimeKiln");
        kiln.VesselOf("stone").Moles[kiln.SubstanceOf("PhobosMatter_Limestone")] = 900;
        kiln.VesselOf("wood").Moles[kiln.SubstanceOf("PhobosMatter_Wood")] = 380;
        kiln.Choose(kiln.Spec.Control("fire"), 1);
        kiln.SetHealth(kiln.Spec.Part("gate"), 0.4);
        kiln.Light();
        double air = PlantSpec.Kelvin(15);
        for (int look = 0; look < 240; look++) kiln.Advance(0.1, air, true);
        PlantRun again = ShippedPlants.Make("PhobosPlant_LimeKiln");
        PlantRecord.Read(again, PlantRecord.Write(kiln));
        Assert.Equal(1, again.Chosen[again.Spec.Control("fire")]);
        for (int look = 0; look < 120; look++)
        {
            kiln.Advance(0.1, air, true);
            again.Advance(0.1, air, true);
        }
        Assert.Equal(kiln.VesselOf("shaft").Kelvin, again.VesselOf("shaft").Kelvin, 2);
        Assert.Equal(kiln.VesselOf("lime").AllMoles(), again.VesselOf("lime").AllMoles(), 3);
        Assert.Equal(kiln.HealthOf(kiln.Spec.Part("lining")), again.HealthOf(again.Spec.Part("lining")), 6);
        Assert.True(kiln.VesselOf("lime").AllMoles() > 1);
    }

    [Fact]
    public void Lines_a_plant_no_longer_knows_change_nothing_else()
    {
        PlantRun kiln = ShippedPlants.Make("PhobosPlant_LimeKiln");
        PlantRecord.Read(kiln, new[]
        {
            "", "vessel", "vessel attic kelvin 900", "part wheel 0.2", "part grate rust", "control fire sideways", "fire cellar",
            "vessel shaft kelvin NaN PhobosMatter_Limestone 12 PhobosMatter_Phlogiston 4",
        });
        Assert.Equal(12, kiln.VesselOf("shaft").AllMoles());
        Assert.Equal(PlantSpec.Kelvin(15), kiln.VesselOf("shaft").Kelvin);
        Assert.Equal(1, kiln.HealthOf(kiln.Spec.Part("grate")));
        Assert.Equal("full", kiln.Spec.controls[0].options[kiln.Chosen[0]].key);
    }

    [Fact]
    public void An_upgrade_sets_first_and_multiplies_after()
    {
        PlantRun cell = ShippedPlants.Make("PhobosPlant_HydrogenCell");
        cell.Choose(cell.Spec.Control("current"), 1);
        cell.Fit(new[] { new PlantChange { at = "stack", figure = PlantFigure.Rating, set = 4.8 } });
        Assert.Equal(2.4, cell.DeviceOf("stack").Rating, 9);
        cell.Fit(Array.Empty<PlantChange>());
        Assert.Equal(1.2, cell.DeviceOf("stack").Rating, 9);
    }

    [Fact]
    public void A_blueprint_says_what_is_wrong_with_it()
    {
        PlantSpec spec = new() { substances = { "PhobosMatter_Water" }, vessels = { new VesselSpec { key = "pot" }, new VesselSpec { key = "pot" } } };
        spec.devices.Add(new DeviceSpec { key = "fire", kind = ProcessDeviceKind.Heater, to = "pan", rating = 1 });
        spec.parts.Add(new PartSpec { key = "lid" });
        List<string> problems = PlantCheck.Problems(spec, key => ShippedPlants.Substances.GetValueOrDefault(key), key => ShippedPlants.Reactions.GetValueOrDefault(key));
        Assert.Contains("two things are called pot", problems);
        Assert.Contains("the device fire names pan, which is no vessel of the plant", problems);
        Assert.Contains("the device fire holds no heat: it has no setCelsius", problems);
        Assert.Contains("the part lid drives nothing", problems);
    }
}

public class PipeRunRuleTests
{
    static readonly Substance[] Gas = { Chem.All[Chem.N2], Chem.All[Chem.Ar] }, Other = { Chem.All[Chem.Ar], Chem.All[Chem.N2] };

    static ProcessVessel Store(Substance[] substances, double room, params double[] moles)
    {
        var store = new ProcessVessel("s", substances, 100, 0, 288, store: true) { Room = room };
        moles.CopyTo(store.Moles, 0);
        return store;
    }

    [Fact]
    public void What_is_made_goes_to_those_who_want_it_and_keeps_its_mixture()
    {
        ProcessVessel gives = Store(Gas, 100, 90, 10), takes = Store(Other, 100);
        Assert.Equal(50, PipeRunRule.Share(new[] { (gives, PortRole.Gives), (takes, PortRole.Takes) }), 6);
        Assert.Equal(new[] { 5.0, 45.0 }, takes.Moles.Select(n => Math.Round(n, 6)));
        Assert.Equal(new[] { 45.0, 5.0 }, gives.Moles.Select(n => Math.Round(n, 6)));
    }

    [Fact]
    public void Nothing_goes_back_to_a_machine_that_only_gives()
    {
        ProcessVessel gives = Store(Gas, 100), takes = Store(Gas, 100, 80, 0);
        Assert.Equal(0, PipeRunRule.Share(new[] { (gives, PortRole.Gives), (takes, PortRole.Takes) }));
        Assert.Equal(80, takes.Moles[0]);
    }

    [Fact]
    public void A_holder_takes_what_is_spare_and_gives_it_back()
    {
        ProcessVessel gives = Store(Gas, 100, 100, 0), holder = Store(Gas, 1000), takes = Store(Gas, 100);
        var run = new[] { (gives, PortRole.Gives), (holder, PortRole.Holds), (takes, PortRole.Takes) };
        PipeRunRule.Share(run);
        Assert.True(holder.Moles[0] > 30 && takes.Moles[0] >= 50);
        Assert.Equal(100, gives.Moles[0] + holder.Moles[0] + takes.Moles[0], 6);
        gives.Moles[0] = takes.Moles[0] = 0;
        holder.Moles[0] = 1000;
        PipeRunRule.Share(run);
        Assert.Equal(0, gives.Moles[0]);
        Assert.InRange(takes.Moles[0], 90, 100);
    }
}
