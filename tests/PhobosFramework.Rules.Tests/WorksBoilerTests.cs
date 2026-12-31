using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The works boiler as it ships (docs/development/machines-and-chemistry/works-heat.md, HM115 to HM117): its steam, its fuels and what its fire does while nobody asks.</summary>
public class WorksBoilerTests
{
    const string Boiler = "PhobosPlant_WorksBoiler";
    /// <summary>As often as the game looks at a machine, hours.</summary>
    const double Look = 0.1;

    /// <summary>For each fuel of the control, its store, its burner, and a full store of it in moles; chemfuel's three cuts as its hatch splits them.</summary>
    static readonly Dictionary<string, (string store, string burner, (string substance, double moles)[] full)> Fuels = new()
    {
        ["wood"] = ("wood", "burner", new[] { ("Wood", 950.0) }),
        ["charcoal"] = ("charcoal", "charcoalBurner", new[] { ("Charcoal", 700.0) }),
        ["tar"] = ("tar", "tarBurner", new[] { ("WoodTar", 400.0) }),
        ["methanol"] = ("methanol", "methanolBurner", new[] { ("Methanol", 2000.0) }),
        ["chemfuel"] = ("chemfuel", "chemfuelBurner", new[] { ("Kerosene", 105.7), ("Naphtha", 119.8), ("GasOil", 44.2) }),
        ["tallow"] = ("tallow", "tallowBurner", new[] { ("Tallow", 60.0) }),
        ["asphalt"] = ("asphalt", "asphaltBurner", new[] { ("Residue", 120.0) }),
        ["coal"] = ("coal", "coalBurner", new[] { ("BrownCoal", 950.0) }),
        ["gas"] = ("gas", "gasBurner", new[] { ("Propane", 110.0) }),
        ["townGas"] = ("townGas", "townGasBurner", new[] { ("TownGas", 110.0) }),
        ["furnaceGas"] = ("furnaceGas", "furnaceGasBurner", new[] { ("CarbonMonoxide", 600.0) }),
    };

    static void Choose(PlantRun run, string control, string option)
    {
        int at = run.Spec.Control(control), chosen = run.Spec.controls[at].options.FindIndex(each => each.key == option);
        Assert.True(chosen >= 0, control + " has no " + option);
        run.Choose(at, chosen);
    }

    static PlantRun Make(string fuel = "wood", string fire = "banked")
    {
        PlantRun run = ShippedPlants.Make(Boiler);
        run.WearFactor = 0;
        Choose(run, "fuel", fuel);
        Choose(run, "fire", fire);
        return run;
    }

    static void Fill(PlantRun run, string vessel, string substance, double moles) => run.VesselOf(vessel).Moles[run.SubstanceOf("PhobosMatter_" + substance)] = moles;

    static double Drum(PlantRun run) => run.VesselOf("drum").Kelvin - PlantSpec.ZeroCelsius;

    /// <summary>Runs it with its stores filled as told; the mean kilowatts it gave and the kilograms of fuel it burned in a day.</summary>
    static (double given, double fuel) Run(PlantRun run, double hours, double asked, string fuel = "wood", bool fuelled = true, bool watered = true)
    {
        double given = 0, burned = 0;
        int looks = (int)Math.Round(hours / Look);
        (string store, _, (string substance, double moles)[] full) = Fuels[fuel];
        for (int look = 0; look < looks; look++)
        {
            if (fuelled) foreach ((string substance, double moles) in full) Fill(run, store, substance, moles);
            if (watered) Fill(run, "water", "Water", 5500);
            if (run.WantsLighting()) run.Light();
            given += ShippedPlants.Take(run, asked, Look) / looks;
            double before = PlantReading.Kilograms(run.VesselOf(store), -1);
            run.Advance(Look, PlantSpec.Kelvin(15), true);
            burned += (before - PlantReading.Kilograms(run.VesselOf(store), -1)) * 24 / hours;
        }
        return (given, burned);
    }

    [Fact]
    public void It_gives_high_steam_some_three_hours_after_it_is_lit()
    {
        PlantRun run = Make();
        double hours = 0;
        for (; hours < 10 && run.HeatOffer(run.HeatProduct, PlantSpec.Kelvin(ShippedPlants.Grades["PhobosHeat_HighSteam"].celsius), 360) <= 0; hours += Look) Run(run, Look, 20);
        Assert.InRange(hours, 2.5, 3.5);
    }

    [Theory]
    [InlineData("wood", 120, 140)]
    [InlineData("charcoal", 60, 80)]
    [InlineData("tar", 72, 92)]
    [InlineData("methanol", 92, 116)]
    [InlineData("chemfuel", 42, 52)]
    [InlineData("tallow", 46, 58)]
    [InlineData("coal", 75, 88)]
    [InlineData("asphalt", 42, 52)]
    [InlineData("gas", 40, 50)]
    [InlineData("townGas", 58, 70)]
    [InlineData("furnaceGas", 190, 225)]
    public void Each_fuel_gives_about_twenty_kilowatts_for_twenty_four_burned(string fuel, double least, double most)
    {
        PlantRun run = Make(fuel);
        Run(run, 24, 40, fuel);
        (double given, double burned) = Run(run, 24, 40, fuel);
        Assert.InRange(given, 19, 21);
        Assert.InRange(burned, least, most);
        Assert.InRange(PlantReading.Read(run, new ReadingSpec { kind = PlantReadingKind.HeatKept, device = Fuels[fuel].burner }), 82, 92);
        // The window's own reading names no burner, and is right on any fuel.
        Assert.InRange(PlantReading.Read(run, run.Spec.readings.Single(reading => reading.kind == PlantReadingKind.HeatKept)), 82, 92);
    }

    [Fact]
    public void It_burns_by_what_is_taken_and_a_banked_fire_burns_far_less_than_one_kept_up()
    {
        double Burns(string fire, double asked)
        {
            PlantRun run = Make(fire: fire);
            Run(run, 48, asked);
            return Run(run, 24, asked).fuel;
        }
        double full = Burns("banked", 40), half = Burns("banked", 10), up = Burns("steamUp", 0), banked = Burns("banked", 0);
        Assert.True(full > 1.7 * half && half > 1.5 * up && up > 5 * banked && banked > 1, $"{full:0} {half:0} {up:0} {banked:0}");
    }

    [Theory]
    [InlineData("banked", 0.4, 1.2)]
    [InlineData("steamUp", 0, 0)]
    public void A_fire_kept_up_answers_at_once_and_a_banked_one_within_the_hour_or_so(string fire, double least, double most)
    {
        PlantRun run = Make(fire: fire);
        Run(run, 24, 20);
        Run(run, 72, 0);
        double hours = 0;
        for (; hours < 10 && Run(run, Look, 20).given <= 0; hours += Look) { }
        Assert.InRange(hours, least, most);
    }

    [Fact]
    public void Without_water_or_fuel_it_gives_nothing_and_harms_nothing_and_it_never_gets_far_past_its_blow_off()
    {
        PlantRun run = Make();
        double blowsAt = run.Spec.devices[run.Spec.Device("blowOff")].setCelsius;
        Assert.InRange(Run(run, 24, 20).given, 15, 21);
        Run(run, 48, 20, watered: false);
        Assert.Equal(0, Run(run, 2, 20, watered: false).given);
        Assert.True(Drum(run) < blowsAt + 5);
        Assert.Equal(PlantCause.NoFeed, PlantStandingRule.Of(run, Look, true, false).Cause);
        Assert.InRange(Run(run, 6, 20).given, 15, 21);
        // The wood runs out: the fire goes out, and more wood wants somebody to light it.
        Run(run, 48, 20, fuelled: false);
        Assert.False(run.DeviceOf("burner").Lit);
        Assert.False(run.WantsLighting());
        Fill(run, "wood", "Wood", 950);
        Assert.True(run.WantsLighting());
    }

    [Fact]
    public void With_its_fire_out_it_is_cool_enough_to_mend_within_six_hours()
    {
        PlantRun run = Make();
        Run(run, 24, 20);
        Choose(run, "fire", "out");
        Assert.True(run.ShutOff);
        Run(run, 6, 20);
        Assert.True(Drum(run) < 65, Drum(run) + " degrees");
        Assert.True(run.VesselOf("fire").Kelvin < PlantSpec.Kelvin(65));
    }

    /// <summary>Lit from cold it is out of its trouble before anybody is told of it, and what stops it in its work puts it there.</summary>
    [Fact]
    public void Only_a_drum_gone_cold_and_a_dry_tank_are_trouble()
    {
        PlantRun run = Make();
        ReadingLevel Level(string reading)
        {
            ReadingSpec spec = run.Spec.readings[run.Spec.Reading(reading)];
            return spec.stages.FirstOrDefault(stage => stage.Holds(PlantReading.Read(run, spec)))?.level ?? ReadingLevel.Fine;
        }
        Assert.Equal(ReadingLevel.Trouble, Level("drum"));
        Run(run, 1, 0);
        Assert.Equal(ReadingLevel.Fine, Level("drum"));
        Run(run, 72, 0);
        Assert.Equal((ReadingLevel.Fine, ReadingLevel.Fine), (Level("drum"), Level("water")));
        Assert.Equal(new[] { "drum", "water" }, run.Spec.readings.Where(reading => reading.stages.Any(stage => stage.level == ReadingLevel.Trouble)).Select(reading => reading.key));
    }

    /// <summary>Every fire of it is worked by every choice: one that a choice forgets would burn on, or burn beside the one chosen.</summary>
    [Fact]
    public void Each_fuel_burns_alone_and_out_puts_out_them_all()
    {
        string[] burners = ShippedPlants.Plants[Boiler].devices.Where(device => device.kind == ProcessDeviceKind.Burner).Select(device => device.key).ToArray();
        Assert.Equal(Fuels.Values.Select(fuel => fuel.burner).Order(), burners.Order());
        Assert.Equal(Fuels.Keys.Order(), ShippedPlants.Plants[Boiler].controls.Single(control => control.key == "fuel").options.Select(option => option.key).Order());
        foreach ((string fuel, (_, string burner, _)) in Fuels)
        {
            PlantRun run = Make(fuel);
            Assert.Equal(new[] { burner }, burners.Where(each => run.DeviceOf(each) is { Working: > 0, Rating: > 0 }));
            Choose(run, "fire", "steamUp");
            Assert.Equal(0.3, run.DeviceOf(burner).Least);
            Choose(run, "fire", "out");
            Assert.All(burners, each => Assert.Equal(0, run.DeviceOf(each).Working));
        }
    }

    [Fact]
    public void It_gives_to_high_steam_through_its_own_main()
    {
        Assert.Equal(("drum", "PhobosHeat_HighSteam", "steam", 0d, PortRole.Gives), Assert.Single(ShippedPlants.HeatPorts[Boiler]));
        Assert.All(ShippedPlants.HeatPorts.Values.SelectMany(ports => ports), port => Assert.Contains(port.grade, ShippedPlants.Grades.Keys));
    }
}
