using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The flow sheet of a whole works (docs/development/machines-and-chemistry/running-a-works.md, HM334 to HM339).</summary>
public class WorksSheetTests
{
    static readonly SheetSizes Sizes = new(170, 54, 90, 56, 12);

    static SheetUnit Unit(double east, double north, PlantCause cause = PlantCause.Working, double hours = 1, int waits = -1) =>
        new() { East = east, North = north, Cause = cause, Hours = hours, WaitsFor = waits };

    static SheetStream Stream(string good, params (int unit, PortRole role)[] ends)
    {
        var stream = new SheetStream { Good = good };
        stream.Ends.AddRange(ends);
        return stream;
    }

    /// <summary>The fertiliser works of the player's guide: a cell and a separator feed a converter, which with a kiln feeds a urea works; a holder is on the hydrogen.</summary>
    static (List<SheetUnit> units, List<SheetStream> streams) Fertiliser() => (
        new List<SheetUnit> { Unit(10, 40), Unit(10, 30), Unit(24, 36), Unit(24, 22), Unit(40, 30), Unit(12, 48, PlantCause.None) },
        new List<SheetStream>
        {
            Stream("hydrogen", (0, PortRole.Gives), (2, PortRole.Takes), (5, PortRole.Holds)),
            Stream("nitrogen", (1, PortRole.Gives), (2, PortRole.Takes)),
            Stream("ammonia", (2, PortRole.Gives), (4, PortRole.Takes)),
            Stream("carbon dioxide", (3, PortRole.Gives), (4, PortRole.Takes)),
        });

    [Fact]
    public void A_works_is_all_that_its_streams_join_however_many_lie_between()
    {
        (List<SheetUnit> units, List<SheetStream> streams) = Fertiliser();
        units.Add(Unit(80, 80));
        units.Add(Unit(90, 80));
        streams.Add(Stream("kerosene", (6, PortRole.Gives), (7, PortRole.Holds)));
        Assert.Equal(Enumerable.Range(0, 6), WorksSheetRule.Whole(3, units.Count, streams));
        Assert.Equal(new[] { 6, 7 }, WorksSheetRule.Whole(7, units.Count, streams));
        Assert.Equal(new[] { 2 }, WorksSheetRule.Whole(2, 3, Array.Empty<SheetStream>()));
    }

    [Fact]
    public void Goods_people_carry_join_a_maker_and_a_user_but_never_two_tanks()
    {
        Assert.True(WorksSheetRule.Joins(Stream("charcoal", (0, PortRole.Gives), (1, PortRole.Takes))));
        Assert.True(WorksSheetRule.Joins(Stream("chemfuel", (0, PortRole.Gives), (1, PortRole.Holds))));
        Assert.True(WorksSheetRule.Joins(Stream("chemfuel", (0, PortRole.Holds), (1, PortRole.Takes))));
        Assert.False(WorksSheetRule.Joins(Stream("chemfuel", (0, PortRole.Holds), (1, PortRole.Holds))));
        Assert.False(WorksSheetRule.Joins(Stream("wood", (0, PortRole.Takes), (1, PortRole.Takes))));
        Assert.False(WorksSheetRule.Joins(Stream("urea", (0, PortRole.Gives), (1, PortRole.Gives))));
        // One plant that makes a good and uses it is no stream to another.
        var own = new SheetStream();
        own.Join(0, PortRole.Gives);
        own.Join(0, PortRole.Takes);
        Assert.Equal(new[] { (0, PortRole.Holds) }, own.Ends);
        Assert.False(WorksSheetRule.Joins(own));
    }

    [Fact]
    public void A_pipe_brings_all_it_is_given_and_people_no_more_than_was_both_given_and_taken()
    {
        Assert.Equal(12, WorksSheetRule.Passed(12, 11, carried: false));
        Assert.Equal(12, WorksSheetRule.Passed(0, 12, carried: false));
        Assert.Equal(11, WorksSheetRule.Passed(300, 11, carried: true));
        Assert.Equal(0, WorksSheetRule.Passed(0, 40, carried: true));
    }

    [Fact]
    public void Units_stand_as_they_stand_in_the_yard_with_north_up()
    {
        (List<SheetUnit> units, _) = Fertiliser();
        WorksSheetRule.Place(units);
        Assert.Equal(new[] { (0, 1), (0, 2), (1, 1), (1, 3), (2, 2), (0, 0) }, units.Select(unit => (unit.Column, unit.Row)));
    }

    [Fact]
    public void No_two_units_share_a_place_and_no_row_or_column_is_empty()
    {
        var random = new Random(7);
        for (int round = 0; round < 200; round++)
        {
            List<SheetUnit> units = Enumerable.Range(0, 1 + random.Next(24)).Select(_ => Unit(random.Next(60), random.Next(60))).ToList();
            WorksSheetRule.Place(units);
            Assert.Equal(units.Count, units.Select(unit => (unit.Column, unit.Row)).Distinct().Count());
            Assert.Equal(Enumerable.Range(0, units.Max(unit => unit.Column) + 1), units.Select(unit => unit.Column).Distinct().Order());
            Assert.Equal(Enumerable.Range(0, units.Max(unit => unit.Row) + 1), units.Select(unit => unit.Row).Distinct().Order());
        }
    }

    [Fact]
    public void Lines_are_square_and_run_through_no_unit()
    {
        var random = new Random(11);
        for (int round = 0; round < 200; round++)
        {
            List<SheetUnit> units = Enumerable.Range(0, 3 + random.Next(16)).Select(_ => Unit(random.Next(60), random.Next(60))).ToList();
            var streams = new List<SheetStream>();
            for (int s = 0; s < 8; s++)
            {
                int[] ends = Enumerable.Range(0, units.Count).OrderBy(_ => random.Next()).Take(2 + random.Next(Math.Min(4, units.Count - 1))).ToArray();
                streams.Add(Stream("g" + s, ends.Select((unit, i) => (unit, i == 0 ? PortRole.Gives : (PortRole)random.Next(3))).ToArray()));
            }
            WorksSheetRule.Place(units);
            List<SheetLine> lines = WorksSheetRule.Lines(units, streams, Sizes);
            (double width, double height) = WorksSheetRule.Size(units, Sizes);
            Assert.Equal(streams.Count, lines.Count);
            foreach (SheetLine line in lines)
            {
                Assert.Equal(streams[line.Stream].Ends.Count == 2 ? 1 : streams[line.Stream].Ends.Count, line.Runs.Count);
                foreach ((_, _, List<(double x, double y)> points) in line.Runs)
                {
                    Assert.All(points, point => Assert.True(point.x >= 0 && point.x <= width && point.y >= 0 && point.y <= height));
                    for (int i = 1; i < points.Count; i++)
                    {
                        ((double x, double y) a, (double x, double y) b) = (points[i - 1], points[i]);
                        Assert.True(Math.Abs(a.x - b.x) < 1e-9 || Math.Abs(a.y - b.y) < 1e-9);
                        Assert.All(units, unit => Assert.False(Crosses(a, b, unit)));
                    }
                }
            }
        }
    }

    static bool Crosses((double x, double y) a, (double x, double y) b, SheetUnit unit)
    {
        double left = Sizes.Left(unit.Column) + 0.01, top = Sizes.Top(unit.Row) + 0.01;
        return Math.Max(a.x, b.x) > left && Math.Min(a.x, b.x) < left + Sizes.BoxWidth - 0.02 && Math.Max(a.y, b.y) > top && Math.Min(a.y, b.y) < top + Sizes.BoxHeight - 0.02;
    }

    [Fact]
    public void A_stream_runs_from_who_gives_to_who_takes()
    {
        List<SheetUnit> units = new() { Unit(0, 0), Unit(20, 0), Unit(40, 0) };
        List<SheetStream> streams = new()
        {
            Stream("a", (1, PortRole.Takes), (0, PortRole.Gives)), Stream("b", (1, PortRole.Takes), (2, PortRole.Holds)), Stream("c", (0, PortRole.Holds), (2, PortRole.Gives)),
        };
        WorksSheetRule.Place(units);
        List<SheetLine> lines = WorksSheetRule.Lines(units, streams, Sizes);
        Assert.Equal(new[] { 0, 2, 2 }, lines.Select(line => line.Runs[0].unit));
        // Neighbours in one row are joined by one straight line, from side to side.
        Assert.Equal(2, lines[0].Runs[0].points.Count);
        Assert.Equal(Sizes.Left(0) + Sizes.BoxWidth, lines[0].Runs[0].points[0].x);
        Assert.Equal(Sizes.Left(1), lines[0].Runs[0].points[1].x);
    }

    [Fact]
    public void Words_stand_clear_of_the_units_and_of_each_other()
    {
        (List<SheetUnit> units, List<SheetStream> streams) = Fertiliser();
        WorksSheetRule.Place(units);
        List<(double x, double y)?> places = WorksSheetRule.Words(units, WorksSheetRule.Lines(units, streams, Sizes), Sizes, _ => 88, 16);
        Assert.All(places, place => Assert.NotNull(place));
        for (int i = 0; i < places.Count; i++)
        {
            (double x, double y) at = places[i]!.Value;
            Assert.All(units, unit => Assert.False(at.x < Sizes.Left(unit.Column) + Sizes.BoxWidth && Sizes.Left(unit.Column) < at.x + 88
                && at.y < Sizes.Top(unit.Row) + Sizes.BoxHeight && Sizes.Top(unit.Row) < at.y + 16));
            for (int j = 0; j < i; j++) Assert.True(Math.Abs(places[j]!.Value.x - at.x) >= 88 || Math.Abs(places[j]!.Value.y - at.y) >= 16);
        }
    }

    [Fact]
    public void What_holds_it_back_is_found_by_walking_up_the_lines()
    {
        (List<SheetUnit> units, List<SheetStream> streams) = Fertiliser();
        Assert.Equal(HoldupKind.None, WorksSheetRule.HoldsBack(units, streams).Kind);
        // The cell has no power, so the converter waits for hydrogen, so the urea works waits for ammonia.
        (units[0].Cause, units[0].Hours) = (PlantCause.NoPower, 6);
        (units[2].Cause, units[2].WaitsFor) = (PlantCause.NoFeed, 0);
        Assert.Equal(new Holdup(HoldupKind.Waits, 2, 0, 0), WorksSheetRule.HoldsBack(units, streams));
        (units[4].Cause, units[4].WaitsFor) = (PlantCause.NoFeed, 2);
        Assert.Equal(new Holdup(HoldupKind.Waits, 2, 0, 0), WorksSheetRule.HoldsBack(units, streams));
        // With the cell at work again the converter still has too little, and that is what the urea works waits for.
        units[0].Cause = PlantCause.Working;
        Assert.Equal(new Holdup(HoldupKind.TooLittle, 2, 0, 2), WorksSheetRule.HoldsBack(units, streams));
    }

    [Fact]
    public void A_good_nobody_makes_and_too_little_of_one_are_told_apart()
    {
        (List<SheetUnit> units, List<SheetStream> streams) = Fertiliser();
        (units[2].Cause, units[2].WaitsFor) = (PlantCause.NoFeed, 1);
        Assert.Equal(new Holdup(HoldupKind.TooLittle, 2, 1, 2), WorksSheetRule.HoldsBack(units, streams));
        streams[1].Ends.RemoveAt(0);
        Assert.Equal(new Holdup(HoldupKind.NoMaker, 2, 1, 2), WorksSheetRule.HoldsBack(units, streams));
    }

    [Fact]
    public void With_nothing_waiting_the_one_that_has_stood_longest_is_named_and_one_switched_off_never()
    {
        (List<SheetUnit> units, List<SheetStream> streams) = Fertiliser();
        (units[0].Cause, units[0].Hours) = (PlantCause.Full, 3);
        (units[1].Cause, units[1].Hours) = (PlantCause.Hands, 9);
        (units[3].Cause, units[3].Hours) = (PlantCause.SwitchedOff, 90);
        Assert.Equal(new Holdup(HoldupKind.Alone, Root: 1), WorksSheetRule.HoldsBack(units, streams));
        // Nor a boiler that nobody asks for heat: it is ready, and holds nothing back.
        units[3].Cause = PlantCause.NoTakers;
        Assert.Equal(new Holdup(HoldupKind.Alone, Root: 1), WorksSheetRule.HoldsBack(units, streams));
        // A bare store with nothing on it, as a well run dry, is its own reason.
        (units[4].Cause, units[4].WaitsFor) = (PlantCause.NoFeed, -1);
        Assert.Equal(new Holdup(HoldupKind.Alone, Root: 4), WorksSheetRule.HoldsBack(units, streams));
    }

    [Fact]
    public void Units_that_wait_for_each_other_do_not_send_it_round_for_ever()
    {
        List<SheetUnit> units = new() { Unit(0, 0, PlantCause.NoFeed, 1, 0), Unit(20, 0, PlantCause.NoFeed, 1, 1) };
        List<SheetStream> streams = new() { Stream("a", (1, PortRole.Gives), (0, PortRole.Takes)), Stream("b", (0, PortRole.Gives), (1, PortRole.Takes)) };
        Assert.Equal(HoldupKind.Waits, WorksSheetRule.HoldsBack(units, streams).Kind);
    }
}
