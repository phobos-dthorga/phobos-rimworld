using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A plant's book on the screen (Framework 0.1025.0; docs/development/machines-and-chemistry/running-a-works.md, HM330 to HM333): its lines in the player's words, and
/// their place in the plant's window. The figures are <see cref="PlantBook"/>'s.
/// </summary>
public static class PlantBooks
{
    const float RowHeight = 21f, Indent = 8f;
    /// <summary>Less than this passed and it is not worth a line, kilograms.</summary>
    const double LeastShown = 0.05;

    /// <summary>One line: what it is and its figure; a heading has no figure.</summary>
    public readonly record struct Line(string Label, string Figure, Color Colour, string? Tip = null)
    {
        public bool Heading => Figure.Length == 0;
    }

    /// <summary>The spans the window offers: how many quadrums back the last one is, and how many there are.</summary>
    static readonly (int back, int count)[] Spans = { (0, 1), (1, 1), (1, PlantBook.Year) };

    /// <summary>Tells a book the time where its plant stands.</summary>
    public static void Turn(PlantBook book, Map map)
    {
        long local = Find.TickManager.TicksAbs + (map.Tile.Valid ? GenDate.LocalTicksOffsetFromLongitude(Find.WorldGrid.LongLatOf(map.Tile).x) : 0);
        book.Turn(Find.TickManager.TicksAbs, (int)(local / GenDate.TicksPerQuadrum), Find.TickManager.TicksGame / (double)GenDate.TicksPerHour);
    }

    /// <summary>A job at a plant has ended: the hours it took go in the plant's book, fetching and walking counted in (Framework 0.1063.0, HM442).</summary>
    public static void HandsLeft(CompPhobosPlant? comp, int startTick)
    {
        if (comp?.Run is not { } run || startTick < 0) return;
        double hours = (Find.TickManager.TicksGame - startTick) / (double)GenDate.TicksPerHour;
        run.Book.Worked(hours, mending: false);
        See(comp, "hands", hours);
    }

    /// <summary>Somebody did this much work of mending on a plant: the time it took them, at their own speed.</summary>
    public static void Mended(CompPhobosPlant comp, Pawn pawn, float amount)
    {
        float aTick = pawn.GetStatValue(StatDefOf.ConstructionSpeed) * StagedBuildRule.WorkPerTickAtSpeedOne;
        if (comp.Run is not { } run || !(aTick > 0f)) return;
        double hours = amount / aTick / GenDate.TicksPerHour;
        run.Book.Worked(hours, mending: true);
        See(comp, "mending", hours);
    }

    static void See(CompPhobosPlant comp, string what, double hours)
    {
        if (hours > 0 && Seen.Wants("framework.plant-book-people", comp.parent, what))
            Seen.Note("framework.plant-book-people", comp.parent, comp.parent.def.defName, what, new[] { new KeyValuePair<string, double>("hours", hours) });
    }

    /// <summary>The book's section of a plant's window: which span, since when, and its lines.</summary>
    public static void Draw(ref float y, float width, CompPhobosPlant comp, ref int span)
    {
        if (comp.Run is not { } run) return;
        PlantBook book = run.Book;
        PhobosWidgets.Section(ref y, 0f, width, "PhobosPlant_Book".Translate());
        string[] names = { "PhobosPlant_BookNow".Translate(), "PhobosPlant_BookLast".Translate(), "PhobosPlant_BookYear".Translate() };
        float each = (width - Indent - 6f) / Spans.Length - 4f;
        for (int i = 0; i < Spans.Length; i++)
        {
            if (KitRows.Toggle(new Rect(Indent + i * (each + 4f), y, each, 22f), names[i], span == i, "PhobosPlant_BookTip".Translate())) span = i;
        }
        y += 26f;
        BookPage page = book.Sum(Spans[span].back, Spans[span].count);
        Vector2 where = comp.parent.Map.Tile.Valid ? Find.WorldGrid.LongLatOf(comp.parent.Map.Tile) : Vector2.zero;
        string since = book.Since < 0 ? "" : "PhobosPlant_BookSince".Translate(GenDate.DateFullStringAt(book.Since, where).Named("DATE")).Resolve();
        DrawLines(ref y, width, Lines(page, SubstanceLabel, run.Plant.Devices.Count > 0), since);
        if (!page.Empty && Seen.Wants("framework.plant-book-shown", comp.parent, span.ToString()))
            Seen.Note("framework.plant-book-shown", comp.parent, comp.parent.def.defName, span.ToString());
    }

    public static string SubstanceLabel(string substance) => DefDatabase<PhobosSubstanceDef>.GetNamedSilentFail(substance)?.label ?? substance;

    /// <summary>A page's lines, with only what is not nothing.</summary>
    public static List<Line> Lines(BookPage page, Func<string, string> label, bool works)
    {
        var lines = new List<Line>();
        Goods(lines, "PhobosPlant_BookIn".Translate(), page.In, label);
        Goods(lines, "PhobosPlant_BookOut".Translate(), page.Out, label);
        if (page.Lost >= LeastShown) lines.Add(new Line("PhobosPlant_BookLost".Translate(), Kilograms(page.Lost), Color.white, "PhobosPlant_BookLostTip".Translate()));
        int before = lines.Count;
        Energy(lines, "PhobosPlant_BookPower".Translate(), page.Power, null);
        Energy(lines, "PhobosPlant_BookMadePower".Translate(), page.MadePower, null);
        Energy(lines, "PhobosPlant_BookFuel".Translate(), page.Fuel, null);
        Energy(lines, "PhobosPlant_BookGiven".Translate(), page.Given, "PhobosPlant_BookGivenTip".Translate());
        Energy(lines, "PhobosPlant_BookTaken".Translate(), page.Taken, null);
        Energy(lines, "PhobosPlant_BookToMains".Translate(), page.ToMains, null);
        Energy(lines, "PhobosPlant_BookFromMains".Translate(), page.FromMains, null);
        if (lines.Count > before) lines.Insert(before, new Line("PhobosPlant_BookEnergy".Translate(), "", KitColours.Quiet));
        before = lines.Count;
        People(lines, "PhobosPlant_BookHandHours".Translate(), page.HandHours, "PhobosPlant_BookHandHoursTip".Translate());
        People(lines, "PhobosPlant_BookMendHours".Translate(), page.MendHours, "PhobosPlant_BookMendHoursTip".Translate());
        Share(lines, "PhobosPlant_BookDirt".Translate(), page.Dirt, "PhobosPlant_BookDirtTip".Translate());
        Share(lines, "PhobosPlant_BookWorn".Translate(), page.Worn, "PhobosPlant_BookWornTip".Translate());
        if (lines.Count > before) lines.Insert(before, new Line("PhobosPlant_BookUpkeep".Translate(), "", KitColours.Quiet));
        double hours = page.AllHours();
        if (!works || hours <= 0) return lines;
        lines.Add(new Line("PhobosPlant_BookHours".Translate(), "", KitColours.Quiet));
        foreach (PlantCause cause in Enum.GetValues<PlantCause>())
        {
            double stood = page.HoursOf(cause);
            if (stood < 0.05) continue;
            lines.Add(new Line(PlantWords.Cause(cause).CapitalizeFirst(), "PhobosPlant_BookShare".Translate(Time(stood).Named("TIME"), ((float)(stood / hours)).ToStringPercent().Named("SHARE")).Resolve(),
                PlantWords.CauseColour(cause)));
        }
        return lines;
    }

    static void Goods(List<Line> lines, string heading, Dictionary<string, double> goods, Func<string, string> label)
    {
        if (!goods.Values.Any(kilograms => kilograms >= LeastShown)) return;
        lines.Add(new Line(heading, "", KitColours.Quiet));
        foreach (KeyValuePair<string, double> good in goods.OrderByDescending(good => good.Value))
        {
            if (good.Value >= LeastShown) lines.Add(new Line(label(good.Key).CapitalizeFirst(), Kilograms(good.Value), Color.white));
        }
    }

    static void Energy(List<Line> lines, string label, double kilowattHours, string? tip)
    {
        if (kilowattHours >= 0.05) lines.Add(new Line(label, "PhobosPlant_BookKilowattHours".Translate(Figure(kilowattHours).Named("VALUE")).Resolve(), Color.white, tip));
    }

    static void People(List<Line> lines, string label, double hours, string tip)
    {
        if (hours >= 0.05) lines.Add(new Line(label, Time(hours), Color.white, tip));
    }

    static void Share(List<Line> lines, string label, double share, string tip)
    {
        if (share >= 0.005) lines.Add(new Line(label, ((float)share).ToStringPercent(), Color.white, tip));
    }

    public static string Kilograms(double kilograms) => "PhobosPlant_Kilograms".Translate(Figure(kilograms).Named("VALUE")).Resolve();

    /// <summary>A figure with a decimal while it is small.</summary>
    public static string Figure(double value) => value.ToString(value < 10 ? "0.0" : "N0");

    /// <summary>Hours in the game's own words: "3.4 days".</summary>
    static string Time(double hours) => ((int)(hours * GenDate.TicksPerHour)).ToStringTicksToPeriod(allowSeconds: false);

    /// <summary>Draws a page's lines, and under them when the book was begun; a page with nothing says so.</summary>
    public static void DrawLines(ref float y, float width, List<Line> lines, string since)
    {
        if (lines.Count == 0) y += KitText.Empty(new Rect(4f, y - 2f, width - 4f, 40f), "PhobosPlant_BookEmpty".Translate());
        foreach (Line line in lines)
        {
            var row = new Rect(Indent, y, width - Indent - 6f, RowHeight);
            if (line.Heading)
            {
                using (new TextBlock(GameFont.Tiny, TextAnchor.LowerLeft, line.Colour)) Widgets.Label(row, line.Label);
                y += RowHeight;
                continue;
            }
            float figure;
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleRight, line.Colour))
            {
                figure = Text.CalcSize(line.Figure).x + 2f;
                Widgets.Label(new Rect(row.xMax - figure, row.y, figure, row.height), line.Figure);
            }
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(row.x + 6f, row.y, row.width - figure - 14f, row.height), line.Label.Truncate(row.width - figure - 14f));
            if (line.Tip != null) TooltipHandler.TipRegion(row, line.Tip);
            y += RowHeight;
        }
        if (since.Length == 0) return;
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet))
        {
            float height = Text.CalcHeight(since, width - Indent - 6f);
            Widgets.Label(new Rect(Indent, y + 2f, width - Indent - 6f, height), since);
            y += height + 4f;
        }
    }
}
