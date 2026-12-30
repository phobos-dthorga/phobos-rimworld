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
/// The turnaround's place in a plant's window (Framework 0.1027.0; docs/development/machines-and-chemistry/running-a-works.md, HM347 and HM351): how fouled it is and
/// what that costs, when it is due and what fails when it is put off, and the order. The figures are <see cref="FoulingRule"/>'s; the order is <see cref="PlantTurnaround"/>'s.
/// </summary>
public static class PlantTurnarounds
{
    const float Indent = 8f, ButtonHeight = 24f;
    /// <summary>The days ahead the window offers: today, a few days, a quadrum.</summary>
    static readonly int[] Ahead = { 0, 5, GenDate.DaysPerQuadrum };

    /// <summary>What the section shows, worked out before it is drawn.</summary>
    public sealed class View
    {
        /// <summary>A label, a figure and the figure's colour.</summary>
        public readonly List<(string label, string figure, Color colour)> Lines = new();
        /// <summary>What its dirt costs it, over those lines.</summary>
        public string Tip = "";
        /// <summary>Where a turnaround stands, and its bar while hands work at it; null with none under way.</summary>
        public string? Stage;
        public float? Progress;
        /// <summary>What one would take.</summary>
        public string Takes = "";
        /// <summary>The days until the harvest is in, or why nobody can say.</summary>
        public int Harvest;
        public string? WhyNoHarvest;
    }

    /// <summary>The lines of its state, and what its dirt costs it now.</summary>
    public static View StateOf(FoulingSpec fouling, string fails, double runs, int failures, double runsPerDay)
    {
        var view = new View();
        double dirt = FoulingRule.Dirt(runs), due = FoulingRule.DaysTo(runs, FoulingRule.Due, runsPerDay), fail = FoulingRule.DaysTo(runs, FoulingRule.FailsAt(failures), runsPerDay);
        bool isDue = runs >= FoulingRule.Due;
        view.Lines.Add((fouling.label.CapitalizeFirst(), "PhobosTurnaround_Fouled".Translate(Share(dirt).Named("SHARE")).Resolve(), isDue ? PhobosWidgets.Caution : PhobosWidgets.Good));
        view.Lines.Add(("PhobosTurnaround_Due".Translate(), isDue ? "PhobosTurnaround_Overdue".Translate().Resolve()
            : double.IsInfinity(due) || runsPerDay < 0 ? "PhobosTurnaround_StandsStill".Translate().Resolve() : "PhobosTurnaround_In".Translate(PlantTurnaround.DaysWords(due).Named("TIME")).Resolve(),
            isDue ? PhobosWidgets.Caution : Color.white));
        if (isDue && !double.IsInfinity(fail))
            view.Lines.Add(("PhobosTurnaround_Fails".Translate(fails.CapitalizeFirst().Named("PART")).Resolve(), "PhobosTurnaround_In".Translate(PlantTurnaround.DaysWords(fail).Named("TIME")).Resolve(),
                fail <= PlantTurnaround.WarnDays ? PhobosWidgets.Bad : PhobosWidgets.Caution));
        var costs = new List<string>();
        if (fouling.makesLess > 0) costs.Add("PhobosTurnaround_MakesLess".Translate(Share(fouling.makesLess * dirt).Named("NOW"), Share(fouling.makesLess).Named("FULL")).Resolve());
        if (fouling.burnsMore > 0) costs.Add("PhobosTurnaround_BurnsMore".Translate(Share(fouling.burnsMore * dirt).Named("NOW"), Share(fouling.burnsMore).Named("FULL")).Resolve());
        view.Tip = "PhobosTurnaround_CostTip".Translate(fouling.label.CapitalizeFirst().Named("DIRT"), string.Join("\n", costs).Named("COSTS"), fails.Named("PART")).Resolve();
        return view;
    }

    public static void Draw(ref float y, float width, CompPhobosPlant comp, ref bool whole)
    {
        PlantTurnaround turnaround = comp.Turnaround;
        if (turnaround.Spec == null || comp.Run is not { Spec.fouling: { } fouling } run) return;
        View view = StateOf(fouling, PlantTurnaround.FailsLabel(run), run.Runs, run.Failures, run.RunsPerDay);
        view.Stage = turnaround.StageLine();
        if (view.Stage == null)
        {
            (view.Harvest, view.WhyNoHarvest) = turnaround.HarvestIn();
            view.Takes = TakesWords(turnaround.DaysItTakes(), turnaround.Spec.hands, turnaround.Takes().goods);
        }
        else if (turnaround.Open) view.Progress = turnaround.Progress;
        bool all = whole;
        DrawView(ref y, width, view, ref whole, () => CallOff(comp), (days, harvest) => Ask(comp, days, harvest, all));
    }

    public static string TakesWords(float days, int hands, Dictionary<ThingDef, int> goods) =>
        "PhobosTurnaround_Takes".Translate(PlantTurnaround.DaysWords(days).Named("TIME"), hands.Named("HANDS"), PlantTurnaround.Listed(goods).Named("GOODS")).Resolve();

    static void CallOff(CompPhobosPlant comp)
    {
        if (!comp.Turnaround.Holds) comp.Turnaround.CallOff();
        else Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosTurnaround_CallOffSure".Translate(comp.parent.LabelNoParenthesis.Named("BUILD")), comp.Turnaround.CallOff, destructive: true));
    }

    public static void DrawView(ref float y, float width, View view, ref bool whole, Action callOff, Action<int, bool> ask)
    {
        PhobosWidgets.Section(ref y, 0f, width, "PhobosTurnaround_Section".Translate());
        foreach ((string label, string figure, Color colour) in view.Lines)
        {
            var row = new Rect(Indent, y, width - Indent - 6f, 22f);
            float wide;
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleRight, colour))
            {
                wide = Text.CalcSize(figure).x + 2f;
                Widgets.Label(new Rect(row.xMax - wide, row.y, wide, row.height), figure);
            }
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(row.x, row.y, row.width - wide - 6f, row.height), label.Truncate(row.width - wide - 6f));
            TooltipHandler.TipRegion(row, view.Tip);
            y += 22f;
        }
        if (view.Stage is { } line)
        {
            Words(ref y, width, line, Color.white);
            if (view.Progress is { } done)
            {
                KitRows.ThinBar(new Rect(Indent, y, width - Indent - 6f, 3f), done, PhobosWidgets.Good);
                y += 8f;
            }
            if (KitRows.Toggle(new Rect(Indent, y, width - Indent - 6f, ButtonHeight), "PhobosTurnaround_CallOff".Translate(), false, "PhobosTurnaround_CallOffTip".Translate())) callOff();
            y += ButtonHeight + 10f;
            return;
        }
        Words(ref y, width, view.Takes, KitColours.Quiet);
        float each = (width - Indent - 6f) / 2f - 4f;
        for (int i = 0; i <= Ahead.Length; i++)
        {
            var button = new Rect(Indent + i % 2 * (each + 4f), y + i / 2 * (ButtonHeight + 4f), each, ButtonHeight);
            bool last = i == Ahead.Length;
            int days = last ? view.Harvest : Ahead[i];
            string words = (last ? "PhobosTurnaround_AfterHarvest".Translate() : days == 0 ? "PhobosTurnaround_Now".Translate() : "PhobosTurnaround_In".Translate(PlantTurnaround.DaysWords(days).Named("TIME"))).Resolve().CapitalizeFirst();
            if (last && view.WhyNoHarvest is { } why) KitRows.Unusable(button, words, why);
            else if (KitRows.Toggle(button, words, false, last ? "PhobosTurnaround_AfterHarvestTip".Translate(PlantTurnaround.DaysWords(days).Named("TIME")) : "PhobosTurnaround_PlanTip".Translate())) ask(days, last);
        }
        y += 2 * (ButtonHeight + 4f);
        if (KitRows.Switch(new Rect(Indent, y, width - Indent - 6f, ButtonHeight), "PhobosTurnaround_Whole".Translate(), whole, "PhobosTurnaround_WholeTip".Translate())) whole = !whole;
        y += ButtonHeight + 10f;
    }

    static string Share(double share) => ((float)share).ToStringPercent();

    static void Words(ref float y, float width, string text, Color colour)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, colour))
        {
            float height = Text.CalcHeight(text, width - Indent - 6f);
            Widgets.Label(new Rect(Indent, y + 2f, width - Indent - 6f, height), text);
            y += height + 6f;
        }
    }

    /// <summary>Asks once, with what it takes, how long the plants stand and what is not made meanwhile.</summary>
    static void Ask(CompPhobosPlant comp, int days, bool harvest, bool whole)
    {
        List<CompPhobosPlant> plants = whole ? comp.Turnaround.Others() : new List<CompPhobosPlant>();
        plants.Insert(0, comp);
        var goods = new Dictionary<ThingDef, int>();
        float stands = 0f;
        double lost = 0;
        foreach (CompPhobosPlant plant in plants)
        {
            foreach (KeyValuePair<ThingDef, int> line in plant.Turnaround.Takes().goods) goods[line.Key] = goods.TryGetValue(line.Key, out int before) ? before + line.Value : line.Value;
            float takes = plant.Turnaround.DaysItTakes();
            stands = Mathf.Max(stands, takes);
            lost += MadePerDay(plant.Run!) * takes;
        }
        string when = (days == 0 ? "PhobosTurnaround_AskNow".Translate() : "PhobosTurnaround_AskIn".Translate(PlantTurnaround.DaysWords(days).Named("TIME"))).Resolve();
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosTurnaround_Ask".Translate(plants.Select(plant => plant.parent.LabelNoParenthesis).ToCommaList(useAnd: true).Named("BUILDS"), when.Named("WHEN"),
            PlantTurnaround.DaysWords(stands).Named("TIME"), PlantTurnaround.Listed(goods).Named("GOODS"), PlantBooks.Kilograms(lost).Named("LOST")), () =>
        {
            foreach (CompPhobosPlant plant in plants) plant.Turnaround.Plan(days, harvest);
        }));
    }

    /// <summary>The kilograms a day it has made into its stores over the last day, as its book counts them.</summary>
    static double MadePerDay(PlantRun run)
    {
        double made = 0;
        foreach (PlantStream stream in run.Book.Streams)
        {
            if (!stream.In) made += run.Book.PerDay(stream, false);
        }
        return made;
    }
}
