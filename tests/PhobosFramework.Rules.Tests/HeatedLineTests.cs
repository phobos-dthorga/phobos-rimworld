using System;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The tank farm's TF8 (Framework 0.758.0; docs/development/tank-farm.md): the heated asphalt pipe keeps warm on a little power a cell, sets solid within hours
/// when its power fails, and runs again once warmed.
/// </summary>
public class HeatedLineTests
{
    static double K(double celsius) => PlantSpec.Kelvin(celsius);

    static readonly HeatedLineSpec Line = new();

    readonly ITestOutputHelper output;
    public HeatedLineTests(ITestOutputHelper output) => this.output = output;

    /// <summary>
    /// Card tf8-line-power (Framework 0.764.0): the crude column at work loses heat through its walls, and a line joined to it takes up a share of that before it
    /// draws power. Run as the shipped column is in its own tests, two days to warm and one counted, with the air at 15 °C.
    /// </summary>
    [Fact]
    public void A_working_crude_column_spares_a_line_some_heat()
    {
        const string Column = "PhobosPlant_CrudeColumn";
        const double Look = 0.1;
        PlantRun run = ShippedPlants.Make(Column);
        double lost = 0;
        int looks = (int)Math.Round(3 * 24 / Look), from = (int)Math.Round(2 * 24 / Look);
        for (int i = 0; i < looks; i++)
        {
            if (i % 240 == 0) ShippedPlants.Tend(run);
            run.Advance(Look, K(15), true);
            if (i >= from) lost += run.GivenOff;
            ShippedPlants.Feed(Column, run);
        }
        double watts = lost / (24 * 3600), spare = HeatedLineRule.Spare(Line, watts), held = Line.lossWattsPerKelvin * (150 - 15);
        output.WriteLine($"the column loses {watts:F0} W through its walls; a line takes {spare:F0} W of it, enough to hold {spare / held:F1} lengths at 15 C");
        Assert.True(spare > held, $"spare {spare:F0} W holds less than one length");
    }

    [Fact]
    public void A_warm_line_is_held_on_less_than_its_rating()
    {
        double after = HeatedLineRule.Step(Line, K(150), K(20), true, 3600, out double watts);
        Assert.Equal(K(150), after, 6);
        // 0.35 W a kelvin over 130 K: about 45 W a cell, under the cable's 60.
        Assert.Equal(0.35 * 130, watts, 6);
        Assert.Equal(0.35 * 130, HeatedLineRule.Wants(Line, K(150), K(20)), 6);
        Assert.Equal(60, HeatedLineRule.Wants(Line, K(40), K(20)), 6);
    }

    [Fact]
    public void Without_power_it_sets_within_a_night_and_says_when()
    {
        double hours = HeatedLineRule.HoursToSet(Line, K(150), K(20));
        // A cell holds 20 kJ a kelvin and loses 0.35 W a kelvin: about 16 hours a time constant, so about 8 hours from 150 to 100 °C at 20 °C outside.
        Assert.InRange(hours, 7, 9);
        double after = HeatedLineRule.Step(Line, K(150), K(20), false, hours * 3600, out double watts);
        Assert.Equal(K(100), after, 6);
        Assert.Equal(0, watts);
        Assert.False(HeatedLineRule.Runs(Line, new[] { after - 0.01 }));
        // A hot day keeps it running without power.
        Assert.True(double.IsPositiveInfinity(HeatedLineRule.HoursToSet(Line, K(150), K(110))));
    }

    [Fact]
    public void Warmed_again_it_runs_when_the_hours_to_run_say()
    {
        double hours = HeatedLineRule.HoursToRun(Line, K(20), K(20));
        Assert.InRange(hours, 9, 12);
        double after = HeatedLineRule.Step(Line, K(20), K(20), true, hours * 3600, out _);
        Assert.Equal(K(100), after, 6);
        Assert.True(HeatedLineRule.Runs(Line, new[] { after + 1e-9 }));
        // In hard frost the cable can hold it no higher than the air and 60 / 0.35, about 171 kelvin above: at -80 °C it never runs.
        Assert.True(double.IsPositiveInfinity(HeatedLineRule.HoursToRun(Line, K(-80), K(-80))));
    }

    [Fact]
    public void One_long_look_and_many_short_ones_agree()
    {
        foreach ((double from, bool powered) in new[] { (K(20), true), (K(150), false), (K(120), true) })
        {
            double once = HeatedLineRule.Step(Line, from, K(5), powered, 20 * 3600, out _);
            double many = from;
            for (int i = 0; i < 100; i++) many = HeatedLineRule.Step(Line, many, K(5), powered, 20 * 3600 / 100.0, out _);
            Assert.Equal(once, many, 6);
        }
    }

    [Fact]
    public void One_cold_length_stops_the_whole_line()
    {
        Assert.True(HeatedLineRule.Runs(Line, new[] { K(150), K(140), K(101) }));
        Assert.False(HeatedLineRule.Runs(Line, new[] { K(150), K(140), K(20) }));
        Assert.Equal(K(20), HeatedLineRule.Coldest(new[] { K(150), K(20), K(140) }));
        Assert.True(HeatedLineRule.Runs(Line, Array.Empty<double>()));
    }

    [Fact]
    public void Its_draw_is_shared_evenly_among_the_machines_with_power_of_their_own()
    {
        Assert.Equal(300, HeatedLineRule.Share(900, 3), 6);
        Assert.Equal(0, HeatedLineRule.Share(900, 0));
        Assert.Equal(0, HeatedLineRule.Share(-5, 2));
    }

    [Fact]
    public void Spare_heat_goes_first_and_the_cable_draws_only_the_rest()
    {
        // Card tf8-line-power (Framework 0.764.0): a warm cell takes about 45 W; 30 W of spare heat leaves the grid about 15 W, and 100 W leaves it nothing.
        double takes = HeatedLineRule.Takes(Line, K(150), K(20), 60);
        Assert.Equal(0.35 * 130, takes, 6);
        Assert.Equal(30, HeatedLineRule.FromSpare(takes, 30), 6);
        Assert.Equal(0.35 * 130 - 30, HeatedLineRule.FromGrid(takes, 30), 6);
        Assert.Equal(0, HeatedLineRule.FromGrid(takes, 100), 6);
        // A machine losing 1 kW through its walls offers the line 30 % of it.
        Assert.Equal(300, HeatedLineRule.Spare(Line, 1000), 6);
        Assert.Equal(0, HeatedLineRule.Spare(Line, -50));
    }

    [Fact]
    public void Without_power_spare_heat_alone_warms_it_but_never_past_its_cable()
    {
        Assert.Equal(60, HeatedLineRule.Heat(60, true, 500));
        Assert.Equal(30, HeatedLineRule.Heat(60, false, 30));
        Assert.Equal(60, HeatedLineRule.Heat(60, false, 500));
        Assert.Equal(0, HeatedLineRule.Heat(60, false, 0));
        // 30 W a cell keeps a line at 20 °C outside above 20 + 30 / 0.35, about 106 °C: it runs without power. At 0 °C it ends near 86 °C and sets, later than with none.
        Assert.True(double.IsPositiveInfinity(HeatedLineRule.HoursToSet(Line, K(150), K(20), 30)));
        double spared = HeatedLineRule.HoursToSet(Line, K(150), K(0), 30), bare = HeatedLineRule.HoursToSet(Line, K(150), K(0));
        Assert.True(spared > bare);
        double after = HeatedLineRule.Step(Line, K(150), K(0), 30, spared * 3600, out double mean);
        Assert.Equal(K(100), after, 6);
        Assert.Equal(30, mean, 6);
    }

    [Fact]
    public void The_heater_setting_makes_its_cable_stronger_too()
    {
        // Card tf8-heater-setting: the same steps as a heated tank's heater.
        Assert.Equal(60, HeatedLineRule.CableWatts(Line, 1), 6);
        Assert.Equal(300, HeatedLineRule.CableWatts(Line, 5), 6);
        Assert.Equal(60, HeatedLineRule.CableWatts(Line, 0.5), 6);
        double asBuilt = HeatedLineRule.HoursToRun(Line, K(20), K(20), 60), five = HeatedLineRule.HoursToRun(Line, K(20), K(20), 300);
        Assert.Equal(HeatedLineRule.HoursToRun(Line, K(20), K(20)), asBuilt, 6);
        Assert.True(five < asBuilt / 4);
        // Once warm, a stronger cable takes no more than holding it does.
        Assert.Equal(HeatedLineRule.Takes(Line, K(150), K(20), 60), HeatedLineRule.Takes(Line, K(150), K(20), 300), 6);
    }

    /// <summary>
    /// Card tf9-room-heat (Framework 0.771.0): what a length and the tank lose through their lagging is the heat the room gets. The balance (heat put in less heat
    /// kept) must agree with the lagging's own loss added up in small steps, held, cooling and warming.
    /// </summary>
    [Fact]
    public void What_a_length_and_the_tank_lose_is_what_their_room_gets()
    {
        // Held at 150 °C in 20 °C air: about 45 W a length, all to the room.
        double held = HeatedLineRule.Step(Line, K(150), K(20), 60, 3600, out double mean);
        Assert.Equal(45.5, HeatedLineRule.Lost(Line, K(150), held, mean, 3600) / 3600, 1);
        // Without power it cools, and the heat it had goes to the room; by small steps of the lagging's own loss it is the same.
        foreach ((double heat, double from) in new[] { (0.0, 150.0), (60.0, 20.0), (30.0, 140.0) })
        {
            double after = HeatedLineRule.Step(Line, K(from), K(20), heat, 8 * 3600, out double took);
            double balance = HeatedLineRule.Lost(Line, K(from), after, took, 8 * 3600), summed = 0, kelvin = K(from);
            for (int i = 0; i < 8 * 3600; i++)
            {
                double next = HeatedLineRule.Step(Line, kelvin, K(20), heat, 1, out _);
                summed += Line.lossWattsPerKelvin * ((kelvin + next) / 2 - K(20));
                kelvin = next;
            }
            output.WriteLine($"from {from} C with {heat} W: {balance / 1000:F1} kJ to the room by the balance, {summed / 1000:F1} kJ by steps");
            Assert.Equal(summed, balance, summed * 1e-3 + 1);
        }
        // The full tank held hot: about 1.6 kW to its room, from its heater.
        double tankHeld = 18_800_000, tank = HeatedStoreRule.Step(K(150), K(20), tankHeld, 2000, 12, K(150), 3600, out double heater);
        Assert.Equal(1560, HeatedStoreRule.Lost(K(150), tank, tankHeld, heater, 3600) / 3600, 0);
        // A store in hotter air takes heat from the room: the sum is negative.
        Assert.True(HeatedStoreRule.Lost(K(20), HeatedStoreRule.Step(K(20), K(40), tankHeld, 0, 12, K(150), 3600, out _), tankHeld, 0, 3600) < 0);
    }

    /// <summary>
    /// Card tf9-line-holds (Framework 0.774.0): a length holds 2 kg, a line fills length by length before anything reaches its far end, a tank gives no more
    /// than what lies above its floor, and a length that goes gives back a puddle or blocks.
    /// </summary>
    [Fact]
    public void A_line_holds_its_asphalt_fills_first_and_gives_it_back()
    {
        Assert.Equal(2, HeatedLineRule.Room(Line, 0), 6);
        Assert.Equal(0, HeatedLineRule.Room(Line, 2.5), 6);
        // Three lengths, one half full: 3.5 kg fills the empty one, then the half one, and leaves nothing over for the far end.
        var taken = new double[3];
        double left = HeatedLineRule.Spread(new[] { 2.0, 1.0, 2.0 }, 3.5, taken);
        Assert.Equal(new[] { 2.0, 1.0, 0.5 }, taken);
        Assert.Equal(0, left, 6);
        Assert.False(HeatedLineRule.Full(Line, new[] { 2.0, 2.0, 0.5 }));
        Assert.True(HeatedLineRule.Full(Line, new[] { 2.0, 2.0, 2.0 }));
        Assert.True(HeatedLineRule.Full(Line, Array.Empty<double>()));
        Assert.Equal(5, HeatedLineRule.Spread(new[] { 2.0 }, 7, new double[1]), 6);
        // A tank keeps its floor; a store that gives has none.
        Assert.Equal(300, HeatedLineRule.Givable(1000, 700), 6);
        Assert.Equal(0, HeatedLineRule.Givable(500, 700), 6);
        // Broken while it runs: one puddle, no blocks. Set solid, or taken up: whole blocks of 1 kg.
        Assert.Equal(0, HeatedLineRule.GivesBack(2, 1, broken: true, runs: true, out bool spills));
        Assert.True(spills);
        Assert.Equal(2, HeatedLineRule.GivesBack(2, 1, broken: true, runs: false, out spills));
        Assert.False(spills);
        Assert.Equal(2, HeatedLineRule.GivesBack(2, 1, broken: false, runs: true, out spills));
        Assert.Equal(1, HeatedLineRule.GivesBack(1.6, 1, broken: false, runs: true, out _));
        Assert.Equal(0, HeatedLineRule.GivesBack(0, 1, broken: true, runs: true, out spills));
        Assert.False(spills);
        // Thirty lengths hold 60 kg: about ten hours of the column at full firing (139 kg a day).
        Assert.Equal(10.4, 30 * Line.kilogramsPerCell / (139.0 / 24), 1);
    }

    /// <summary>A line wrapped with a steam pipe (Framework 0.1027.0; works-heat.md, HM111): low steam at 130 °C holds it at 110 °C, warm enough to run.</summary>
    [Fact]
    public void A_main_holds_a_length_at_less_than_its_thermostat_does()
    {
        double held = HeatMainRule.Holds(K(130), double.PositiveInfinity);
        Assert.Equal(K(110), held);
        double after = HeatedLineRule.Step(Line, K(20), K(20), 60, 48 * 3600, out _, held);
        Assert.Equal(K(110), after, 6);
        Assert.True(HeatedLineRule.Runs(Line, new[] { after }));
        // Kept there, it takes what its lagging loses over 90 K; hotter, it cools to it and takes nothing until then.
        HeatedLineRule.Step(Line, K(110), K(20), 60, 3600, out double mean, held);
        Assert.Equal(0.35 * 90, mean, 6);
        Assert.InRange(HeatedLineRule.Step(Line, K(150), K(20), 60, 3600, out mean, held), K(110), K(150));
        Assert.Equal(0, mean);
        // A main hotter than its thermostat's setting holds it no hotter than that.
        Assert.Equal(HeatedLineRule.Step(Line, K(120), K(20), 60, 48 * 3600, out _), HeatedLineRule.Step(Line, K(120), K(20), 60, 48 * 3600, out _, K(230)), 6);
    }

    [Fact]
    public void A_length_asks_a_main_only_for_what_its_spare_heat_does_not_give()
    {
        double held = K(110);
        Assert.Equal(60, HeatedLineRule.AsksMain(Line, K(20), K(20), 60, 0, held), 6);
        Assert.Equal(40, HeatedLineRule.AsksMain(Line, K(20), K(20), 60, 20, held), 6);
        Assert.Equal(0, HeatedLineRule.AsksMain(Line, K(20), K(20), 60, 100, held), 6);
        Assert.Equal(0.35 * 90, HeatedLineRule.AsksMain(Line, held, K(20), 60, 0, held), 6);
        // Hotter than the main can hold it, it asks for nothing: its cable holds it.
        Assert.Equal(0, HeatedLineRule.AsksMain(Line, K(150), K(20), 60, 0, held));
        // On high steam its own setting is the limit.
        Assert.Equal(0.35 * 130, HeatedLineRule.AsksMain(Line, K(150), K(20), 60, 0, K(230)), 6);
        Assert.Equal(0, HeatedLineRule.AsksMain(Line, K(20), K(20), -5, 0, held));
    }

    [Fact]
    public void Figures_that_could_not_work_are_named()
    {
        Assert.Null(HeatedLineRule.Problem(Line));
        Assert.NotNull(HeatedLineRule.Problem(new HeatedLineSpec { kilogramsPerCell = -1 }));
        Assert.NotNull(HeatedLineRule.Problem(new HeatedLineSpec { wattsPerCell = 0 }));
        Assert.NotNull(HeatedLineRule.Problem(new HeatedLineSpec { lossWattsPerKelvin = 0 }));
        Assert.NotNull(HeatedLineRule.Problem(new HeatedLineSpec { kjPerKelvin = 0 }));
        Assert.NotNull(HeatedLineRule.Problem(new HeatedLineSpec { flowsCelsius = 160 }));
        Assert.NotNull(HeatedLineRule.Problem(new HeatedLineSpec { spareHeatShare = 1.5 }));
    }
}
