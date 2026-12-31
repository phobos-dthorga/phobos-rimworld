using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>What the works sound like, from the plants and sounds our mods ship (docs/development/building-systems.md, "What a machine sounds like").</summary>
public class PlantSoundTests
{
    const string Kiln = "PhobosPlant_LimeKiln", Converter = "PhobosPlant_AmmoniaConverter", Holder = "PhobosPlant_GasHolder", Tanks = "PhobosPlant_SiloTanks", Boiler = "PhobosPlant_WorksBoiler", House = "PhobosPlant_BoilerHouse",
        Tower = "PhobosPlant_CoolingTower";
    /// <summary>As often as the game looks at a machine.</summary>
    const double Look = 0.1;

    static (PlantRun run, PlantSoundRun sounds) Heard(string plant, double start = 0)
    {
        PlantRun run = ShippedPlants.Make(plant);
        return (run, new PlantSoundRun(run, ShippedPlants.Sounds[plant], start));
    }

    static List<PlantSoundKind> Go(string plant, PlantRun run, PlantSoundRun sounds, double hours, bool power = true)
    {
        var heard = new List<int>();
        for (double done = 0; done < hours; done += Look)
        {
            if (plant != Holder) ShippedPlants.Feed(plant, run);
            if (plant is Kiln or Boiler or House or "PhobosPlant_RotaryKiln" or "PhobosPlant_CharcoalRetort" or ShippedPlants.Furnace or "PhobosPlant_OpenHearth" && run.WantsLighting()) run.Light();
            run.Advance(Look, PlantSpec.Kelvin(15), power);
            sounds.Look(Look, heard);
        }
        return heard.ConvertAll(i => ShippedPlants.Sounds[plant][i].kind);
    }

    static double Loop(string plant, PlantSoundRun sounds, string device) => sounds.Work(ShippedPlants.Sounds[plant].FindIndex(sound => sound.kind == PlantSoundKind.Works && sound.devices.Contains(device)));

    [Fact]
    public void Every_plant_has_sounds_that_name_only_what_it_has()
    {
        Assert.Equal(ShippedPlants.Plants.Keys.Order(), ShippedPlants.Sounds.Keys.Order());
        Assert.All(ShippedPlants.Sounds, plant => Assert.Empty(plant.Value.SelectMany(sound => sound.Problems(ShippedPlants.Plants[plant.Key]))));
        Assert.InRange(ShippedPlants.SoundsNamed.Count, 14, 100);
        Assert.Empty(ShippedPlants.SoundsNamed.Except(ShippedPlants.SoundDefs));
    }

    [Fact]
    public void A_machine_at_work_is_heard_and_one_without_power_is_silent()
    {
        // A tank is silent: it has nothing at work to hear. A fire burns on without power.
        foreach (string plant in ShippedPlants.Sounds.Keys.Where(plant => plant is not (Holder or Kiln or Boiler or House or Tower or Tanks or "PhobosPlant_CharcoalRetort") && ShippedPlants.Sounds[plant].Count > 0))
        {
            (PlantRun run, PlantSoundRun sounds) = Heard(plant);
            int loop = ShippedPlants.Sounds[plant].FindIndex(sound => sound.kind == PlantSoundKind.Works);
            Go(plant, run, sounds, 48);
            // One that goes in batches may be between two of them: the arc furnace pours and sets with its arc out.
            for (double more = 0; more < 24 && sounds.Work(loop) <= 0; more += Look) Go(plant, run, sounds, Look);
            Assert.True(sounds.Work(loop) > 0, plant);
            Assert.True(sounds.PoweredWork() && sounds.StopsWithPower(loop), plant);
            Go(plant, run, sounds, 0.2, power: false);
            Assert.Equal(0, sounds.Work(loop));
            Assert.False(sounds.PoweredWork());
        }
    }

    [Fact]
    public void A_kiln_burns_on_without_power_and_lets_its_gas_off_once()
    {
        (PlantRun run, PlantSoundRun sounds) = Heard(Kiln);
        Assert.Equal(0, Loop(Kiln, sounds, "burner"));
        List<PlantSoundKind> heard = Go(Kiln, run, sounds, 72, power: false);
        Assert.True(Loop(Kiln, sounds, "burner") > 0);
        Assert.InRange(heard.Count(kind => kind == PlantSoundKind.Begins), 1, 4);
    }

    [Fact]
    public void Worn_seals_hiss_louder_the_more_they_are_worn()
    {
        (PlantRun run, PlantSoundRun sounds) = Heard(Converter);
        Go(Converter, run, sounds, 24);
        Assert.Equal(0, Loop(Converter, sounds, "leak"));
        double last = 0;
        foreach (double health in new[] { 0.5, 0.3, 0.1 })
        {
            run.SetHealth(run.Spec.Part("seals"), health);
            Go(Converter, run, sounds, 1);
            double now = Loop(Converter, sounds, "leak");
            Assert.True(now > last, $"{now} at {health}");
            last = now;
        }
    }

    [Theory]
    [InlineData("PhobosPlant_AirSeparator", 10, 18)]
    [InlineData("PhobosPlant_UreaWorks", 1, 18)]
    public void What_comes_now_and_then_is_heard_some_times_a_day_and_no_more(string plant, int least, int most)
    {
        (PlantRun run, PlantSoundRun sounds) = Heard(plant);
        Go(plant, run, sounds, 48);
        Assert.InRange(Go(plant, run, sounds, 24).Count(kind => kind == PlantSoundKind.NowAndThen), least, most);
    }

    [Fact]
    public void A_holder_creaks_as_it_fills_and_is_let_out_with_one_sound()
    {
        (PlantRun run, PlantSoundRun sounds) = Heard(Holder);
        ProcessVessel store = run.VesselOf("gas");
        // As one hydrogen cell fills it: a third of it a day.
        int heard = 0;
        for (int look = 0; look < 240; look++)
        {
            store.Moles[0] += 2;
            heard += Go(Holder, run, sounds, Look).Count;
        }
        Assert.InRange(heard, 3, 5);
        var moment = new List<int>();
        Array.Clear(store.Moles);
        sounds.Moment(PlantSoundKind.LetOut, moment);
        Assert.Single(moment);
        Assert.Empty(Go(Holder, run, sounds, 2));
    }

    [Fact]
    public void Flickering_power_trips_a_machine_once_in_an_hour()
    {
        (PlantRun run, PlantSoundRun sounds) = Heard(Converter);
        var heard = new List<int>();
        for (int i = 0; i < 5; i++)
        {
            Go(Converter, run, sounds, 0.1);
            sounds.Moment(PlantSoundKind.Trips, heard);
        }
        Assert.Single(heard);
        Go(Converter, run, sounds, 1.2);
        sounds.Moment(PlantSoundKind.Trips, heard);
        Assert.Equal(2, heard.Count);
    }

    [Fact]
    public void A_sound_that_goes_by_nothing_is_a_mistake()
    {
        PlantSpec plant = ShippedPlants.Plants[Kiln];
        Assert.NotEmpty(new PlantSoundSpec { kind = PlantSoundKind.Works }.Problems(plant));
        Assert.NotEmpty(new PlantSoundSpec { kind = PlantSoundKind.Fills }.Problems(plant));
        Assert.NotEmpty(new PlantSoundSpec { kind = PlantSoundKind.Begins, devices = { "nothing" } }.Problems(plant));
        Assert.NotEmpty(new PlantSoundSpec { kind = PlantSoundKind.Trips, vessel = "gas" }.Problems(plant));
        Assert.Empty(new PlantSoundSpec { kind = PlantSoundKind.Trips }.Problems(plant));
    }
}
