using System.Collections.Generic;
using Phobos.Framework.Plants;
using Phobos.Framework.Rules;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>A works' batch in its window (Framework 0.1022.0): the row of steps above the controls. The steps are the leaching tank's; where each stands is made up.</summary>
public sealed class PlantScenes : IScenes
{
    // As wide as the window's left side, and as wide as a narrow window leaves it.
    static readonly Vector2 Wide = new(860f, 60f), Narrow = new(560f, 60f);

    public void Add(SceneList scenes)
    {
        scenes.Part("plant-steps-running", "A batch at its second step", Wide, rect => Draw(rect, 2.62, null));
        scenes.Part("plant-steps-waiting", "A batch that waits in the middle", Wide, rect => Draw(rect, 2.31, "It waits for carbon dioxide."));
        scenes.Part("plant-steps-none", "No batch, and what the next one waits for", Wide, rect => Draw(rect, 0, "It waits for borate ore."));
        scenes.Part("plant-steps-idle", "No batch asked for", Narrow, rect => Draw(rect, 0, null));
        scenes.Part("plant-book-year", "A kiln's book, last year", new Vector2(330f, 420f), rect => Book(rect, Year(), true));
        scenes.Part("plant-book-new", "A book with nothing in it yet", new Vector2(330f, 90f), rect => Book(rect, new BookPage(), true));
        scenes.Part("plant-turnaround-clean", "A turnaround not due for a year yet", new Vector2(330f, 220f), rect => Side(rect, (ref float y, float width) => Turnaround(ref y, width, 0.35, null, null, null)));
        scenes.Part("plant-turnaround-overdue", "A turnaround put off, and a colony that has not seen its first year out", new Vector2(330f, 250f),
            rect => Side(rect, (ref float y, float width) => Turnaround(ref y, width, 1.93, null, null, "PhobosTurnaround_SeasonsUnknown".Translate().Resolve())));
        scenes.Part("plant-turnaround-planned", "A turnaround planned, some of its goods still to come", new Vector2(330f, 170f), rect => Side(rect, (ref float y, float width) => Turnaround(ref y, width, 1.1,
            "PhobosTurnaround_PlannedHarvest".Translate("11 days".Named("TIME")).Resolve() + " " + "PhobosTurnaround_Wants".Translate("steel x34 and component x2".Named("GOODS")).Resolve(), null, null)));
        scenes.Part("plant-turnaround-working", "A turnaround under way", new Vector2(330f, 180f), rect => Side(rect, (ref float y, float width) => Turnaround(ref y, width, 1.1,
            "PhobosTurnaround_Working".Translate(PlantTurnaround.StageLabel(TurnaroundStage.Cleaning).Named("STAGE"), "42%".Named("SHARE"), 6.Named("HANDS")).Resolve(), 0.42f, null)));
        scenes.Part("plant-heat-ports", "What a plant gives heat mains and takes from them", new Vector2(330f, 200f), rect => Side(rect, HeatPorts));
        scenes.Part("plant-control-eased", "A setting the machine has turned itself down from, and one with no such switch", new Vector2(860f, 72f), rect => Controls(rect));
        scenes.Part("plant-control-narrow", "The same with five settings, in a narrow window", new Vector2(560f, 72f), rect => Controls(rect));
        scenes.Part("plant-steps-last", "A batch at its last step, in a narrow window", Narrow, rect => Draw(rect, 5.4, null));
    }

    /// <summary>The crude column's firing, turned down to half from full, and a row with nothing to turn down (Framework 0.1029.0).</summary>
    static void Controls(Rect rect)
    {
        rect = rect.ContractedBy(6f);
        ControlSpec Of(string label, params string[] options)
        {
            var control = new ControlSpec { key = label, label = label };
            foreach (string option in options) control.options.Add(new ControlOption { key = option, label = option });
            return control;
        }
        PlantControls.DrawRow(new Rect(rect.x, rect.y, rect.width, 26f), Of("firing", "off", "half", "full", "double", "triple"), 2, 1,
            option => option.key == "triple" ? "taller column" : null, _ => { }, true, () => { });
        PlantControls.DrawRow(new Rect(rect.x, rect.y + 30f, rect.width, 26f), Of("purge", "shut", "a little", "wide"), 1, 1, _ => null, _ => { }, null, () => { });
    }

    delegate void SideDrawing(ref float y, float width);

    /// <summary>Something in the scrolled side of a plant's window.</summary>
    static void Side(Rect rect, SideDrawing draw)
    {
        rect = rect.ContractedBy(6f);
        Vector2 scroll = Vector2.zero;
        Widgets.BeginScrollView(rect, ref scroll, new Rect(0f, 0f, rect.width, rect.height));
        float y = 0f;
        draw(ref y, rect.width);
        Widgets.EndScrollView();
    }

    /// <summary>The turnaround's section (Framework 0.1027.0). Its figures are the crude column's, its state made up.</summary>
    static void Turnaround(ref float y, float width, double runs, string? stage, float? progress, string? whyNoHarvest)
    {
        PlantTurnarounds.View view = PlantTurnarounds.StateOf(new FoulingSpec { label = "coke", makesLess = 0.3, burnsMore = 0.2 }, "furnace tubes", runs, 0, 1 / 120.0);
        (view.Stage, view.Progress, view.WhyNoHarvest, view.Harvest) = (stage, progress, whyNoHarvest, 23);
        view.Takes = "PhobosTurnaround_Takes".Translate("1.8 days".Named("TIME"), 6.Named("HANDS"), "steel x58 and component x3".Named("GOODS")).Resolve();
        bool whole = false;
        PlantTurnarounds.DrawView(ref y, width, view, ref whole, () => { }, (_, _) => { });
    }

    static void HeatPorts(ref float y, float width)
    {
        static PlantPort Of(string label, double celsius, Color colour) => new() { heat = new PhobosHeatGradeDef { label = label, celsius = celsius, colour = colour } };
        PlantPort high = Of("high steam", 250, new Color(0.84f, 0.2f, 0.33f)), low = Of("low steam", 130, new Color(0.93f, 0.54f, 0.63f));
        PlantHeatWords.DrawPorts(ref y, width, new List<HeatPort>
        {
            new(high) { Joined = true, Offers = 14.2, Gave = 3.62 }, new(low) { Joined = true, Asks = 1.9, Got = 1.9 }, new(low) { Joined = true, Asks = 1.9, Got = 0.4 }, new(low) { Joined = true, Asks = 1.9 },
            new(low) { Joined = true, Ready = true }, new(low) { Joined = true }, new(low),
        });
    }

    /// <summary>A plant's book in its window (Framework 0.1025.0), as wide as the window's side. Every figure is made up.</summary>
    static void Book(Rect rect, BookPage page, bool works)
    {
        rect = rect.ContractedBy(6f);
        Vector2 scroll = Vector2.zero;
        Widgets.BeginScrollView(rect, ref scroll, new Rect(0f, 0f, rect.width, rect.height));
        float y = 0f;
        PlantBooks.DrawLines(ref y, rect.width, PlantBooks.Lines(page, name => name, works), "PhobosPlant_BookSince".Translate("5th of Jugust, 5501".Named("DATE")).Resolve());
        Widgets.EndScrollView();
    }

    static BookPage Year()
    {
        var page = new BookPage { Power = 212, Fuel = 14210, Given = 5120, Lost = 3.2, HandHours = 88, MendHours = 21, Dirt = 0.47, Worn = 0.62 };
        page.In["limestone"] = 7320;
        page.In["wood"] = 3105;
        page.Out["quicklime"] = 4102;
        page.Out["carbon dioxide"] = 2790;
        foreach ((PlantCause cause, double hours) in new[] { (PlantCause.Working, 1002d), (PlantCause.Hands, 61), (PlantCause.Full, 204), (PlantCause.NoFeed, 140), (PlantCause.Warming, 33) })
            page.Hours[(int)cause] = hours;
        return page;
    }

    static void Draw(Rect rect, double at, string? waits) => PlantSteps.Draw(rect.ContractedBy(10f), Steps(), at, waits, 120f);

    static List<PlantStepSpec> Steps() => new() { Step("charge"), Step("leach"), Step("filter"), Step("let down"), Step("empty") };

    static PlantStepSpec Step(string label) => new() { key = label, label = label };
}
