using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class PlantSceneTests
{
    const string Kiln = "PhobosPlant_LimeKiln", Cell = "PhobosPlant_HydrogenCell", Separator = "PhobosPlant_AirSeparator", Converter = "PhobosPlant_AmmoniaConverter",
        Urea = "PhobosPlant_UreaWorks", Tank = "PhobosPlant_LeachingTank", Boiler = "PhobosPlant_WorksBoiler", House = "PhobosPlant_BoilerHouse", Turbine = "PhobosPlant_TurbineHouse",
        Tower = "PhobosPlant_CoolingTower", Roaster = "PhobosPlant_RoastingFurnace", Hydride = "PhobosPlant_HydrideLine", Cage = "PhobosPlant_CageReactor", Kettle = "PhobosPlant_NeutroamineKettle",
        Fusor = "PhobosPlant_Fusor", HeavyWater = "PhobosPlant_HeavyWaterPlant";

    static PlantRun AtWork(double hours, bool lit = true) => AtWork(Kiln, hours, lit);

    static PlantRun AtWork(string plant, double hours, bool on = true, bool upgraded = false)
    {
        PlantRun run = ShippedPlants.Make(plant);
        if (upgraded) FitAll(run, plant);
        double air = PlantSpec.Kelvin(15);
        for (double done = 0; done < hours; done += 0.1)
        {
            ShippedPlants.Feed(plant, run);
            if (done == 0 && on && plant is Kiln or Boiler or House or "PhobosPlant_RotaryKiln" or ShippedPlants.Furnace && run.WantsLighting()) run.Light();
            run.Advance(0.1, air, on);
        }
        return run;
    }

    static void FitAll(PlantRun run, string plant) =>
        run.Fit(ShippedPlants.Upgrades.Values.Where(upgrade => upgrade.plants.Contains(plant)).SelectMany(upgrade => upgrade.changes).ToList());

    /// <summary>A works that goes in batches, some way into one of its steps.</summary>
    static PlantRun AtStep(string plant, int step, double share, bool upgraded = false)
    {
        PlantRun run = ShippedPlants.Make(plant);
        if (upgraded) FitAll(run, plant);
        for (double done = 0; done < 60 && !(run.Batch!.Step == step && StepRule.Share(run.Batch.At) >= share); done += 0.1)
        {
            ShippedPlants.Feed(plant, run);
            if (run.WantsLighting()) run.Light();
            run.Advance(0.1, PlantSpec.Kelvin(15), true);
        }
        Assert.Equal(step, run.Batch!.Step);
        return run;
    }

    static PlantScene Scene(PlantRun run, string plant, bool upgraded = false) =>
        new(run, ShippedPlants.Views[plant], i => ShippedPlants.Colours[run.Spec.substances[i]], _ => upgraded);

    public static TheoryData<string> Painted => new(ShippedPlants.Views.Keys.ToArray());

    [Theory]
    [MemberData(nameof(Painted))]
    public void Every_shipped_view_names_only_what_its_plant_has(string plant) => Assert.Empty(ShippedPlants.Views[plant].Problems(ShippedPlants.Plants[plant]));

    [Fact]
    public void A_cold_kiln_is_dark_and_still_and_a_lit_one_burns_and_glows()
    {
        PlantScene cold = Scene(AtWork(2, lit: false), Kiln);
        cold.Draw(0.1);
        Assert.DoesNotContain(cold.Behind, piece => piece.Picture is ScenePicture.Flame1 or ScenePicture.Flame2 or ScenePicture.GlowUp or ScenePicture.Puff);
        Assert.DoesNotContain(cold.Over, piece => piece.Picture == ScenePicture.Mark);
        List<ScenePiece> was = cold.Behind.ToList();
        cold.Draw(5);
        Assert.Equal(was, cold.Behind);

        PlantScene hot = Scene(AtWork(30), Kiln);
        hot.Draw(0.1);
        foreach (ScenePicture picture in new[] { ScenePicture.Flame1, ScenePicture.GlowUp, ScenePicture.Puff, ScenePicture.Log }) Assert.Contains(hot.Behind, piece => piece.Picture == picture);
        Assert.Contains(hot.Over, piece => piece.Picture == ScenePicture.Mark);
        // Lime lies at the foot of the shaft and limestone at its head: the lumps are whiter lower down.
        List<ScenePiece> lumps = hot.Behind.Where(piece => piece.Picture is >= ScenePicture.Lump1 and <= ScenePicture.Lump4 && piece.Y < 820).ToList();
        Assert.InRange(lumps.Count, 60, 200);
        // A picture is drawn each frame: it must stay a few hundred pieces.
        Assert.InRange(hot.Behind.Count + hot.Over.Count, 50, 450);
    }

    [Fact]
    public void What_a_plant_shows_on_the_map_is_its_own()
    {
        Assert.Contains("PhobosPlant_GasHolder", ShippedPlants.Maps.Keys);
        Assert.Equal(ShippedPlants.Plants.Keys.Order(), ShippedPlants.Maps.Keys.Order());
        Assert.All(ShippedPlants.Maps, map => Assert.Empty(map.Value.Problems(ShippedPlants.Plants[map.Key])));
        Assert.All(ShippedPlants.Maps.Values.SelectMany(map => map.looks).Where(look => look.with + look.without != ""), look => Assert.Contains(look.with + look.without, ShippedPlants.Upgrades.Keys));
    }

    static double[] OnMap(PlantRun run, string plant, MapLookKind kind) => ShippedPlants.Maps[plant].looks.Where(look => look.kind == kind).Select(look => look.Shown(run)).ToArray();

    [Fact]
    public void A_kiln_glows_and_smokes_on_the_map_only_while_it_burns()
    {
        PlantRun cold = AtWork(2, lit: false), hot = AtWork(48);
        Assert.All(OnMap(cold, Kiln, MapLookKind.Glow).Concat(OnMap(cold, Kiln, MapLookKind.Smoke)), shown => Assert.Equal(0, shown));
        Assert.False(ShippedPlants.Maps[Kiln].Shines(cold));
        Assert.All(OnMap(hot, Kiln, MapLookKind.Glow), shown => Assert.InRange(shown, 0.4, 1));
        // The wood fire's smoke, first; the oil burner's (its Rimefeller patch, laid on last) stays still without its upgrade.
        Assert.True(OnMap(hot, Kiln, MapLookKind.Smoke).First() > 0);
        Assert.Equal(0, OnMap(hot, Kiln, MapLookKind.Smoke).Last());
        Assert.True(ShippedPlants.Maps[Kiln].Shines(hot));
        // Nobody has taken the lime away.
        Assert.InRange(Assert.Single(OnMap(hot, Kiln, MapLookKind.Heap)), 0.02, 1);
        // The wood runs out: no more smoke, and the glow goes out as it cools.
        for (int look = 0; look < 1500; look++)
        {
            Array.Clear(hot.VesselOf("wood").Moles);
            hot.Advance(0.1, PlantSpec.Kelvin(15), true);
        }
        Assert.All(OnMap(hot, Kiln, MapLookKind.Glow).Concat(OnMap(hot, Kiln, MapLookKind.Smoke)), shown => Assert.Equal(0, shown));
        Assert.False(ShippedPlants.Maps[Kiln].Shines(hot));
    }

    /// <summary>How high a works' smoke stands for whoever sees it from far (Framework 0.1021.0, HM421 and HM422).</summary>
    [Fact]
    public void A_kilns_smoke_stands_high_only_while_it_burns_and_a_hot_fire_shows_less()
    {
        double Rise(PlantRun run) => ShippedPlants.Maps[Kiln].looks.Max(look => look.Rise(run));
        Assert.Equal(0, Rise(AtWork(2, lit: false)));
        PlantRun hot = AtWork(48);
        MapLook smoke = ShippedPlants.Maps[Kiln].looks.First(look => look.kind == MapLookKind.Smoke);
        double whole = smoke.riseMetres * smoke.Shown(hot);
        Assert.InRange(Rise(hot), whole * 0.5, whole);
        // Its glow, its gauge and its heap stand no higher than it does.
        Assert.All(ShippedPlants.Maps[Kiln].looks.Where(look => look.kind is not (MapLookKind.Smoke or MapLookKind.Steam)), look => Assert.Equal(0, look.Rise(hot)));
        Assert.Contains(ShippedPlants.Maps[Separator].looks, look => look.Rise(AtWork(Separator, 3)) > 0);
    }

    [Fact]
    public void Fans_turn_and_steam_rises_while_their_machines_work_and_frost_wants_the_refrigerator()
    {
        Assert.True(Assert.Single(OnMap(AtWork(Cell, 3), Cell, MapLookKind.Fan)) > 0.5);
        Assert.Equal(0, Assert.Single(OnMap(AtWork(Cell, 3, on: false), Cell, MapLookKind.Fan)));
        Assert.True(Assert.Single(OnMap(AtWork(Separator, 3), Separator, MapLookKind.Steam)) > 0.5);
        PlantRun plain = AtWork(Converter, 48), chilled = AtWork(Converter, 48, upgraded: true);
        Assert.Equal((0, 0), (Assert.Single(OnMap(plain, Converter, MapLookKind.Frost)), Assert.Single(OnMap(plain, Converter, MapLookKind.Fan))));
        Assert.True(Assert.Single(OnMap(chilled, Converter, MapLookKind.Frost)) > 0.3);
        Assert.True(Assert.Single(OnMap(chilled, Converter, MapLookKind.Fan)) > 0);
        PlantRun urea = AtWork(Urea, 60);
        double steam = 0;
        for (int look = 0; look < 60; look++)
        {
            ShippedPlants.Feed(Urea, urea);
            urea.Advance(0.1, PlantSpec.Kelvin(15), true);
            steam = Math.Max(steam, Assert.Single(OnMap(urea, Urea, MapLookKind.Steam)));
        }
        Assert.True(steam > 0);
    }

    [Fact]
    public void Every_plant_with_anything_at_work_has_its_picture_and_it_stays_a_few_hundred_pieces()
    {
        // The mill has none: a turning drum shows nothing of what is in it, and its window says the rest. The cell hall's three side works and the mercury hall have none yet: no painting was made for them.
        // The fermenter and the extractor have none yet either (Framework 0.1072.0): their eleven pictures are asked for and not yet drawn, so they borrow another works' on the map meanwhile.
        string[] none =
        {
            "PhobosPlant_CementMill", "PhobosPlant_BrineSaturator", "PhobosPlant_ChlorineAbsorber", "PhobosPlant_AcidBurner", "PhobosPlant_MercuryHall",
            "PhobosPlant_Fermenter", "PhobosPlant_Extractor",
        };
        Assert.Equal(ShippedPlants.Plants.Where(plant => plant.Value.devices.Count > 0 && !none.Contains(plant.Key)).Select(plant => plant.Key).Order(), ShippedPlants.Views.Keys.Order());
        foreach (string plant in ShippedPlants.Views.Keys)
        {
            // One that goes in batches is looked at in a step that moves something, counted from 1.
            PlantScene scene = Scene(ShippedPlants.Plants[plant].batch == null ? AtWork(plant, 60) : AtStep(plant, plant switch
            {
                "PhobosPlant_RoastingFurnace" => 4,
                "PhobosPlant_BoneWorks" or "PhobosPlant_CharcoalRetort" or "PhobosPlant_SteelConverter" => 3,
                _ => 2,
            }, 0.2), plant);
            for (int i = 0; i < 20; i++)
            {
                scene.Draw(0.5);
                Assert.InRange(scene.Behind.Count + scene.Over.Count, 20, 620);
            }
            Assert.True(scene.Over.Concat(scene.Behind).Any(piece => piece.Picture == ScenePicture.Mark), plant + ": nothing is seen to flow");
        }
    }

    [Fact]
    public void The_separators_beds_take_turns_and_worn_pellets_let_the_oxygen_through()
    {
        // How red each tower's lowest and highest pellets are, over a while.
        static (double left, double right, double top) Reddest(PlantScene scene)
        {
            static double Red(IEnumerable<ScenePiece> pieces) => pieces.Average(piece => piece.Colour.R / piece.Colour.G);
            List<ScenePiece> grains = scene.Behind.Where(piece => piece.Picture == ScenePicture.Grain).ToList();
            return (Red(grains.Where(g => g.X < 700 && g.Y > 640)), Red(grains.Where(g => g.X > 700 && g.Y > 640)), Red(grains.Where(g => g.X < 700 && g.Y < 240)));
        }
        static (bool leftFirst, bool rightFirst, double top) Watch(PlantRun run)
        {
            PlantScene scene = Scene(run, Separator);
            (bool left, bool right, double top) = (false, false, 0);
            for (int i = 0; i < 200; i++)
            {
                scene.Draw(0.1);
                (double l, double r, double t) = Reddest(scene);
                left |= l > r * 1.2;
                right |= r > l * 1.2;
                top = Math.Max(top, t);
            }
            return (left, right, top);
        }
        PlantRun sound = AtWork(Separator, 2), worn = AtWork(Separator, 2);
        worn.SetHealth(worn.Spec.Part("pellets"), 0.1);
        (bool left, bool right, double soundTop) = Watch(sound);
        Assert.True(left && right);
        Assert.True(Watch(worn).top > soundTop * 1.2);
    }

    /// <summary>An upgrade and its picture agree both ways: each is seen in its machine's window while it is fitted, and nothing of it is while it is not.</summary>
    [Fact]
    public void Every_upgrade_is_seen_in_its_machines_window()
    {
        Assert.NotEmpty(ShippedPlants.Upgrades);
        foreach ((string name, (List<string> plants, _)) in ShippedPlants.Upgrades)
        {
            foreach (string plant in plants)
            {
                PlantRun run = AtWork(plant, 1);
                // A piece of its own, or more of what is there already: a longer bed is more iron.
                int Seen(bool fitted)
                {
                    var scene = new PlantScene(run, ShippedPlants.Views[plant], i => ShippedPlants.Colours[run.Spec.substances[i]], upgrade => fitted && upgrade == name);
                    scene.Draw(0);
                    List<ScenePiece> all = scene.Behind.Concat(scene.Over).ToList();
                    return all.Any(piece => piece.Path != null) ? int.MaxValue : all.Count;
                }
                Assert.True(Seen(true) > Seen(false), name + " is not seen in the window of " + plant);
            }
        }
        foreach ((string plant, PlantViewSpec view) in ShippedPlants.Views)
        {
            Assert.All(view.layers.SelectMany(layer => new[] { layer.with, layer.without }).Where(name => name != ""), name => Assert.Contains(plant, ShippedPlants.Upgrades[name].plants));
        }
    }

    [Fact]
    public void Ammonia_drips_off_the_cold_coil_and_frost_comes_only_with_the_cold()
    {
        PlantRun converter = AtWork(Converter, 72);
        PlantScene scene = Scene(converter, Converter);
        scene.Draw(1);
        Assert.Contains(scene.Behind, piece => piece.Picture == ScenePicture.Atom);
        Assert.DoesNotContain(scene.Over, piece => piece.Picture == ScenePicture.Frost);
        converter.VesselOf("cold").Kelvin = PlantSpec.Kelvin(-20);
        scene.Draw(1);
        Assert.Contains(scene.Over, piece => piece.Picture == ScenePicture.Frost);
    }

    [Fact]
    public void A_bin_of_urea_is_a_heap_that_grows()
    {
        PlantRun works = AtWork(Urea, 1);
        int Heap(double moles)
        {
            works.VesselOf("sacks").Moles[works.SubstanceOf("PhobosMatter_Urea")] = moles;
            PlantScene scene = Scene(works, Urea);
            scene.Draw(0.1);
            return scene.Behind.Count(piece => piece.Picture == ScenePicture.Grain);
        }
        Assert.Equal(0, Heap(0));
        Assert.True(Heap(20) > 0 && Heap(1900) > 5 * Heap(20));
    }

    [Fact]
    public void No_time_passing_moves_nothing()
    {
        PlantScene scene = Scene(AtWork(30), Kiln);
        scene.Draw(1);
        List<ScenePiece> was = scene.Behind.Concat(scene.Over).ToList();
        scene.Draw(0);
        Assert.Equal(was, scene.Behind.Concat(scene.Over).ToList());
    }

    [Fact]
    public void Things_glow_redder_then_whiter_as_they_heat()
    {
        Assert.Equal(0, PlantScene.Glow(600));
        SceneColour red = PlantScene.HotColour(850), yellow = PlantScene.HotColour(1300);
        Assert.True(red.R > 0.5 && red.G < 0.35);
        Assert.True(yellow.G > red.G && yellow.R >= red.R);
    }

    [Fact]
    public void A_porthole_shows_what_is_there_in_its_shares_and_flashes_only_when_something_reacts()
    {
        PlantRun kiln = AtWork(30);
        var shaft = new PortholeScene(kiln, kiln.Spec.Vessel("shaft"));
        shaft.Draw(1, 1.4);
        shaft.Draw(1, 1.4);
        Assert.Equal(0, shaft.Shown[kiln.SubstanceOf("PhobosMatter_Nitrogen")]);
        Assert.True(shaft.Shown[kiln.SubstanceOf("PhobosMatter_Quicklime")] > 5);
        Assert.Equal(46, shaft.Shown.Sum());
        // Burning lime takes heat in, so its flashes are blue.
        List<ScenePiece> rings = shaft.Pieces.Where(piece => piece.Picture == ScenePicture.Ring).ToList();
        Assert.NotEmpty(rings);
        Assert.All(rings, ring => Assert.True(ring.Colour.B > ring.Colour.R));
        Assert.All(shaft.Pieces, piece => Assert.True(piece.X is > -0.05 and < 1.05 && piece.Y is > -0.05 and < 1.05));
        var cold = new PortholeScene(AtWork(1, lit: false), kiln.Spec.Vessel("fire"));
        cold.Draw(2, 1.4);
        Assert.DoesNotContain(cold.Pieces, piece => piece.Picture == ScenePicture.Ring);
    }

    /// <summary>Writes the pieces of a working plant for scripts/art/draw_plant_view.py to draw, when it asks: what it shows is what the game draws.</summary>
    [Fact]
    public void The_pieces_can_be_written_out_to_be_drawn()
    {
        string? folder = Environment.GetEnvironmentVariable("PHOBOS_PLANT_VIEWS");
        if (string.IsNullOrEmpty(folder)) return;
        // Each plant cold, at work in two ways, and with the part that shows its wear nearly gone; and what its porthole looks into.
        foreach ((string plant, string name, double hours, string worn, double bin, string vessel) in new[]
        {
            (Kiln, "cold", 2.0, "", 0.0, "shaft"), (Kiln, "warming", 7.0, "", 0.0, "shaft"), (Kiln, "working", 40.0, "", 0.0, "shaft"), (Kiln, "worn", 40.0, "lining", 0.0, "shaft"),
            (Cell, "cold", 2.0, "", 0.0, "cell"), (Cell, "working", 40.0, "", 0.0, "cell"), (Separator, "cold", 1.0, "", 0.0, "gas"), (Separator, "working", 2.0, "", 0.0, "gas"),
            (Separator, "worn", 2.0, "pellets", 0.0, "gas"), (Converter, "cold", 1.0, "", 0.0, "bed"), (Converter, "working", 72.0, "", 0.0, "bed"),
            (Urea, "cold", 1.0, "", 0.0, "reactor"), (Urea, "working", 72.0, "", 1100.0, "reactor"),
            (Tank, "cold", 1.0, "", 0.0, "tank"), (Tank, "leaching", 2.3, "", 0.0, "tank"), (Tank, "filtering", 3.2, "", 0.0, "tank"), (Tank, "emptying", 5.3, "", 0.0, "tank"),
            (Boiler, "cold", 1.0, "", 0.0, "drum"), (Boiler, "working", 40.0, "", 0.0, "drum"),
            (House, "cold", 1.0, "", 0.0, "drum"), (House, "working", 40.0, "", 0.0, "drum"), (Turbine, "cold", 0.0, "", 0.0, "chest"), (Turbine, "working", 40.0, "", 0.0, "chest"),
            (Tower, "cold", 0.0, "", 0.0, "packing"), (Tower, "working", 40.0, "", 0.0, "packing"),
            (Kiln, "upgraded", 40.0, "", 0.0, "shaft"), (Cell, "upgraded", 40.0, "", 0.0, "cell"), (Converter, "upgraded", 72.0, "", 0.0, "bed"),
            (Roaster, "cold", 1.0, "", 0.0, "furnace"), (Roaster, "roasting", 3.9, "", 0.0, "furnace"), (Roaster, "running", 4.05, "lining", 0.0, "furnace"),
            (Hydride, "cold", 1.0, "", 0.0, "furnace"), (Hydride, "gassing", 2.6, "", 0.0, "furnace"), (Hydride, "cooking", 3.4, "", 0.0, "furnace"),
            (Cage, "cold", 1.0, "", 0.0, "reactor"), (Cage, "closing", 2.6, "", 0.0, "reactor"),
            (Kettle, "cold", 1.0, "", 0.0, "pot"), (Kettle, "aminating", 2.4, "", 0.0, "pot"), (Kettle, "shining", 3.5, "", 0.0, "pot"), (Kettle, "ready", 5.0, "", 0.0, "pot"), (Kettle, "upgraded", 2.4, "", 0.0, "pot"),
            (Fusor, "cold", 0.0, "", 0.0, "chamber"), (Fusor, "working", 6.0, "", 0.0, "chamber"), (HeavyWater, "cold", 0.0, "", 0.0, "hot"), (HeavyWater, "working", 30.0, "", 0.0, "hot"),
        })
        {
            // For one that goes in batches, the hours are the step it is at, and how far through it.
            PlantRun run = name != "cold" && ShippedPlants.Plants[plant].batch != null ? AtStep(plant, (int)hours, hours % 1, name == "upgraded") : AtWork(plant, hours, name != "cold", name == "upgraded");
            if (worn != "") run.SetHealth(run.Spec.Part(worn), 0.2);
            if (bin > 0) run.VesselOf("sacks").Moles[run.SubstanceOf("PhobosMatter_Urea")] = bin;
            PlantScene scene = Scene(run, plant, name == "upgraded");
            var porthole = new PortholeScene(run, run.Spec.Vessel(vessel));
            for (int i = 0; i < 120; i++)
            {
                scene.Draw(0.05);
                porthole.Draw(0.05, 1.5);
            }
            var text = new StringBuilder();
            foreach ((string layer, List<ScenePiece> pieces) in new[] { ("behind", scene.Behind), ("over", scene.Over), ("porthole", porthole.Pieces) })
            {
                foreach (ScenePiece p in pieces)
                {
                    text.AppendLine(string.Join(' ', new object[] { layer, p.Path == null ? p.Picture : p.Path + (p.Flip ? "|flip" : ""), p.X, p.Y, p.W, p.H, p.Turn, p.Colour.R, p.Colour.G, p.Colour.B, p.Colour.A }
                        .Select(value => Convert.ToString(value, CultureInfo.InvariantCulture))));
                }
            }
            foreach (ViewTag tag in ShippedPlants.Views[plant].tags)
            {
                double value = tag.reading != "" ? PlantReading.Read(run, run.Spec.readings[run.Spec.Reading(tag.reading)]) : 100 * run.HealthOf(run.Spec.Part(tag.part));
                text.AppendLine(string.Create(CultureInfo.InvariantCulture, $"tag {(tag.reading != "" ? tag.reading : tag.part)} {tag.at.x} {tag.at.y} {value:F1}"));
            }
            File.WriteAllText(Path.Combine(folder, plant + "-" + name + ".txt"), text.ToString());
        }
    }
}
