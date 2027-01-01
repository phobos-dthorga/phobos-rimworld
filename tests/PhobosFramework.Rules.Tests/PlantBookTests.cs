using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A plant's book, and what a plant is said to be doing (docs/development/machines-and-chemistry/running-a-works.md, HM330 to HM333).</summary>
public class PlantBookTests
{
    const double Look = 0.1;
    const string Kiln = "PhobosPlant_LimeKiln", Converter = "PhobosPlant_AmmoniaConverter", Separator = "PhobosPlant_AirSeparator", Silo = "PhobosPlant_BulkSilo",
        Leaching = "PhobosPlant_LeachingTank";

    static PlantRun Make(string plant)
    {
        PlantRun run = ShippedPlants.Make(plant);
        run.Book.Turn(0, 0, 0);
        return run;
    }

    static void Fill(PlantRun run, string vessel, string substance, double share)
    {
        ProcessVessel store = run.VesselOf(vessel);
        Array.Clear(store.Moles);
        store.Moles[run.SubstanceOf(substance)] = share * store.Room;
        run.Touch();
    }

    static string FirstOf(PlantRun run, string vessel) => ShippedPlants.Hatches[run.Spec == ShippedPlants.Plants[Kiln] ? Kiln : Leaching].First(hatch => hatch.vessel == vessel).substance;

    static PlantStanding After(PlantRun run, double hours, bool power = true, bool light = true)
    {
        var standing = new PlantStanding(PlantCause.None);
        for (int i = 0; i < Math.Round(hours / Look); i++)
        {
            if (light) run.Light();
            run.Advance(Look, PlantSpec.Kelvin(15), power);
            standing = PlantStandingRule.Of(run, Look, power, false);
        }
        return standing;
    }

    [Fact]
    public void What_goes_in_and_out_is_written_by_substance_and_by_way()
    {
        PlantRun run = Make(Silo);
        string stone = run.Spec.substances[0];
        double into = run.Put(0, 0, 120, new Passage(StreamRoute.Hands, "BlocksLimestone"));
        double out_ = run.Shovel(0, 0, 45, new Passage(StreamRoute.Hands, "BlocksLimestone"));
        run.Drain(0, 5);
        BookPage page = run.Book.Pages[^1];
        Assert.Equal(into, page.In[stone], 6);
        Assert.Equal(out_, page.Out[stone], 6);
        Assert.Equal(5, page.Lost, 6);
        Assert.Equal(run.Held(0), page.In[stone] - page.Out[stone] - page.Lost, 6);
        Assert.Equal(new[] { true, false }, run.Book.Streams.Select(stream => stream.In));
        Assert.All(run.Book.Streams, stream => Assert.Equal((StreamRoute.Hands, "BlocksLimestone", run.Spec.vessels[0].key), (stream.Route, stream.Good, stream.Vessel)));
    }

    [Fact]
    public void Nothing_is_written_before_the_first_look_and_nothing_of_nothing()
    {
        PlantRun run = ShippedPlants.Make(Silo);
        run.Put(0, 0, 10);
        Assert.Empty(run.Book.Pages);
        Assert.Empty(run.Book.Write());
        run.Book.Turn(7, 3, 1);
        Assert.Equal(new[] { "since 7", "page 3" }, run.Book.Write());
    }

    [Fact]
    public void What_the_pipes_share_out_is_written_for_every_store_they_joined()
    {
        PlantRun giver = Make(Separator), taker = Make(Converter);
        Fill(giver, "gas", giver.Spec.substances[0], 0.8);
        (PlantRun run, string vessel)[] stores = { (giver, "gas"), (taker, "nitrogen") };
        double[][] before = stores.Select(store => (double[])store.run.VesselOf(store.vessel).Moles.Clone()).ToArray();
        PipeRunRule.Share(new[] { (giver.VesselOf("gas"), PortRole.Gives), (taker.VesselOf("nitrogen"), PortRole.Takes) });
        double given = giver.Passed(giver.Spec.Vessel("gas"), before[0], new Passage(StreamRoute.Pipe, "PhobosGas_Nitrogen"));
        double taken = taker.Passed(taker.Spec.Vessel("nitrogen"), before[1], new Passage(StreamRoute.Pipe, "PhobosGas_Nitrogen"));
        Assert.True(taken > 0.1);
        Assert.Equal(-given, taken, 6);
        Assert.Equal(taken, taker.Book.Pages[^1].In.Values.Sum(), 6);
        Assert.Equal(taken, giver.Book.Pages[^1].Out.Values.Sum(), 6);
    }

    [Fact]
    public void Six_quadrums_are_kept_and_a_year_is_the_last_four_whole_ones()
    {
        var book = new PlantBook();
        for (int quadrum = 100; quadrum < 110; quadrum++)
        {
            book.Turn(quadrum, quadrum, (quadrum - 100) * 360);
            book.Used(quadrum);
        }
        Assert.Equal(Enumerable.Range(104, 6), book.Pages.Select(page => page.Quadrum));
        Assert.Equal(109, book.Sum(0, 1).Power);
        Assert.Equal(108, book.Sum(1, 1).Power);
        Assert.Equal(105 + 106 + 107 + 108, book.Sum(1, PlantBook.Year).Power);
        Assert.Equal(100, book.Since);
    }

    [Fact]
    public void A_quadrum_with_nothing_written_leaves_no_page_and_going_west_turns_none_back()
    {
        var book = new PlantBook();
        book.Turn(0, 10, 0);
        book.Turn(1, 11, 360);
        book.Used(1);
        book.Turn(2, 10, 361);
        book.Used(1);
        book.Turn(3, 12, 720);
        Assert.Equal(new[] { 11, 12 }, book.Pages.Select(page => page.Quadrum));
        Assert.Equal(2, book.Pages[0].Power);
    }

    [Fact]
    public void A_book_comes_back_from_a_save_as_it_was_and_passes_over_what_it_cannot_read()
    {
        var book = new PlantBook();
        book.Turn(1234567, 22091, 5);
        book.Passed("stone", "PhobosMatter_Limestone", 120.5, 1204, new Passage(StreamRoute.Hands));
        book.Passed("lime", "PhobosMatter_Quicklime", -60.25, 1074, new Passage(StreamRoute.Hands));
        book.Passed("gas", "PhobosMatter_CarbonDioxide", -3, 70, Passage.Lost);
        book.Used(12.5);
        book.Generated(7.25);
        book.Burnt(300);
        book.Heat(41);
        book.Heat(-2);
        book.Mains(18.5);
        book.Mains(-4);
        book.Stood(PlantCause.Working, 40);
        book.Stood(PlantCause.NoFeed, 2.5);
        book.Worked(6.5, mending: false);
        book.Worked(1.25, mending: true);
        book.Aged(0.03, 0.125);
        List<string> lines = book.Write();
        var back = new PlantBook();
        back.Read(lines.Concat(new[] { "page x", "page 22092 hours.Gone 4 in.A none", "nonsense" }).ToList());
        Assert.Equal(lines, back.Write().Take(2));
        BookPage page = back.Pages[0];
        Assert.Equal((12.5, 300, 41, 2, 3), (page.Power, page.Fuel, page.Given, page.Taken, page.Lost));
        Assert.Equal((18.5, 4), (page.ToMains, page.FromMains));
        Assert.Equal(7.25, page.MadePower);
        Assert.Equal((6.5, 1.25, 0.03, 0.125), (page.HandHours, page.MendHours, page.Dirt, page.Worn));
        Assert.Equal(42.5, page.AllHours());
        Assert.Equal(1234567, back.Since);
        Assert.True(back.Pages[1].Empty);
    }

    [Fact]
    public void Heat_given_to_mains_and_taken_from_them_is_kept_apart_from_what_the_room_gets()
    {
        var book = new PlantBook();
        // Before the first look there is no page to write on.
        book.Mains(5);
        for (int quadrum = 0; quadrum < 3; quadrum++)
        {
            book.Turn(quadrum, quadrum, quadrum * 360);
            Assert.True(book.Pages[^1].Empty);
            book.Mains(quadrum == 1 ? -3 : 10);
            // A page with nothing else on it is still a page.
            Assert.False(book.Pages[^1].Empty);
        }
        BookPage all = book.Sum(0, 3);
        Assert.Equal((20, 3, 0, 0), (all.ToMains, all.FromMains, all.Given, all.Taken));
    }

    [Fact]
    public void Peoples_hours_dirt_and_wear_make_a_page_and_add_up_to_a_year()
    {
        var book = new PlantBook();
        // Before the first look there is no page to write on.
        book.Worked(3, mending: false);
        book.Aged(1, 1);
        for (int quadrum = 0; quadrum < 5; quadrum++)
        {
            book.Turn(quadrum, quadrum, quadrum * 360);
            Assert.True(book.Pages[^1].Empty);
            book.Worked(quadrum + 1, mending: quadrum == 0);
            book.Worked(-5, mending: false);
            book.Worked(double.NaN, mending: false);
            book.Aged(0.1, 0.2);
            Assert.False(book.Pages[^1].Empty);
        }
        BookPage year = book.Sum(1, PlantBook.Year);
        Assert.Equal((2 + 3 + 4, 1), (year.HandHours, year.MendHours));
        Assert.Equal(0.4, year.Dirt, 9);
        Assert.Equal(0.8, year.Worn, 9);
    }

    [Fact]
    public void A_plant_writes_its_own_wear_and_it_is_what_its_parts_lost()
    {
        PlantRun run = Make(Kiln);
        Fill(run, "stone", FirstOf(run, "stone"), 0.9);
        Fill(run, "wood", FirstOf(run, "wood"), 0.9);
        double[] health = Enumerable.Range(0, run.Spec.parts.Count).Select(run.HealthOf).ToArray();
        After(run, 48);
        double lost = Enumerable.Range(0, run.Spec.parts.Count).Sum(part => health[part] - run.HealthOf(part));
        Assert.True(lost > 0);
        Assert.Equal(lost, run.Book.Pages[^1].Worn, 9);
    }

    [Fact]
    public void Waste_heat_that_a_main_takes_is_written_as_given_to_it()
    {
        PlantRun run = Make(Kiln);
        run.GaveWaste(2.5);
        run.GaveWaste(-1);
        BookPage page = run.Book.Pages[^1];
        Assert.Equal((2.5, 0), (page.ToMains, page.FromMains));
        // Its walls have cooled it already, so its own heat is not taken twice.
        Assert.Equal(0, run.Plant.MainJoules);
    }

    [Fact]
    public void A_stream_forgets_what_is_more_than_a_day_old()
    {
        var book = new PlantBook();
        for (int hour = 0; hour < 48; hour++)
        {
            book.Turn(0, 0, hour);
            book.Passed("gas", "A", hour < 24 ? 10 : 2, 1, new Passage(StreamRoute.Pipe, "Gas"));
        }
        PlantStream stream = Assert.Single(book.Streams);
        Assert.Equal(24 * 2, stream.Kilograms(47));
        Assert.Equal(24, stream.Moles(47));
        // Two quiet days later there is nothing, though the page still has it all.
        Assert.Equal(0, stream.Kilograms(47 + 48));
        Assert.Equal(24 * 12, book.Pages[^1].In["A"]);
    }

    [Fact]
    public void A_streams_daily_figure_is_worked_out_over_the_hours_counted()
    {
        var book = new PlantBook();
        book.Turn(0, 0, 1000);
        PlantStream? stream = null;
        for (int look = 1; look <= 60; look++)
        {
            book.Turn(0, 0, 1000 + look * Look);
            book.Passed("gas", "A", 1, 2, new Passage(StreamRoute.Pipe, "Gas"));
            stream = book.Streams[0];
        }
        Assert.Equal(6, book.Counted, 6);
        Assert.Equal(240, book.PerDay(stream!, inMoles: false), 6);
        Assert.Equal(480, book.PerDay(stream!, inMoles: true), 6);
    }

    [Fact]
    public void Every_works_we_ship_has_stores_it_makes_into_and_a_store_has_none()
    {
        foreach (KeyValuePair<string, PlantSpec> plant in ShippedPlants.Plants)
        {
            (int[] products, _) = PlantStandingRule.StoresOf(plant.Value);
            // What makes only heat has a main in place of such a store (the works boiler, HM115), and so has what only sheds it (the cooling tower, HM123). A turbine makes electricity, and what waits to be called (the fusor, FC58) makes neutrons.
            PlantRun run = Make(plant.Key);
            Assert.True((products.Length > 0 || run.HeatProduct >= 0 || run.Sheds >= 0 || run.Turbine >= 0 || plant.Value.devices.Exists(device => device.onCall)) == plant.Value.devices.Count > 0, plant.Key);
        }
        Assert.Equal(PlantCause.None, After(Make(Silo), 1).Cause);
    }

    [Fact]
    public void A_kiln_says_what_it_lacks()
    {
        PlantRun run = Make(Kiln);
        string stone = FirstOf(run, "stone"), wood = FirstOf(run, "wood"), lime = FirstOf(run, "lime");
        Fill(run, "stone", stone, 0.8);
        Fill(run, "wood", wood, 0.8);
        Assert.Equal(PlantCause.Hands, After(run, 1, light: false).Cause);
        Assert.Equal(PlantCause.Warming, After(run, 1).Cause);
        for (int day = 0; day < 6; day++)
        {
            Fill(run, "stone", stone, 0.8);
            Fill(run, "wood", wood, 0.8);
            Fill(run, "lime", lime, 0);
            After(run, 24);
        }
        Assert.Equal(PlantCause.Working, After(run, 1).Cause);
        Assert.True(run.Made > 0);
        Fill(run, "lime", lime, 1);
        for (int i = 0; i < run.VesselOf("gas").Moles.Length; i++) run.VesselOf("gas").Moles[i] *= run.VesselOf("gas").Room / Math.Max(1e-9, run.VesselOf("gas").AllMoles());
        Assert.Equal(PlantCause.Full, After(run, 3).Cause);
        Assert.True(run.Book.Pages[^1].Fuel > 100);
        Assert.True(run.Book.Pages[^1].Given > 10);
    }

    [Fact]
    public void A_converter_kept_hot_with_nothing_to_feed_it_does_no_work()
    {
        PlantRun run = Make(Converter);
        PlantStanding standing = After(run, 12);
        Assert.Equal(new PlantStanding(PlantCause.NoFeed, run.Spec.Vessel("hydrogen")), standing);
        Assert.Equal(PlantCause.NoPower, After(run, 1, power: false).Cause);
        Assert.Equal(PlantCause.Broken, PlantStandingRule.Of(run, Look, false, stopped: true).Cause);
    }

    [Fact]
    public void An_air_separator_works_and_then_is_full()
    {
        PlantRun run = Make(Separator);
        Assert.Equal(PlantCause.Working, After(run, 1).Cause);
        Fill(run, "gas", run.Spec.substances[0], 1);
        Assert.Equal(new PlantStanding(PlantCause.Full, run.Spec.Vessel("gas")), After(run, 1));
    }

    [Fact]
    public void A_batch_says_which_store_it_waits_for()
    {
        PlantRun run = Make(Leaching);
        PlantStanding standing = After(run, 1);
        Assert.Equal(PlantCause.NoFeed, standing.Cause);
        Assert.Equal(run.Spec.Vessel(run.Spec.readings[run.Spec.Reading(run.Batch!.Waiting!.reading)].vessel), standing.Vessel);
    }
}
