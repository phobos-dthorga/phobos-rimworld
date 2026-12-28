using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>
/// A joint paper, open: with real measurements and a line, with bars, with measurements that show nothing, and with a sketch. The measurements are the scene's own; what they show, the axes and
/// the captions are worked out by the mod (<see cref="PaperSheet"/>), never written here.
/// </summary>
public sealed class PaperScenes : IScenes
{
    static readonly Color Rust = new(.62f, .25f, .15f), Pine = new(.18f, .42f, .30f);

    public void Add(SceneList scenes)
    {
        scenes.Window("paper-line", "A results paper with a line through real measurements", () => Page(PaperSheet.Measured(Skill(rises: true)), Rust, TechLevel.Industrial,
            "PhobosRadioPapers_StillOpen".Translate("PhobosRadioPapers_QuestionColder".Translate("-14C".Named("LIMIT")).Named("WHERE"), "growing".Named("FIELD")),
            "PhobosRadioPapers_OtherCopy".Translate("Karst".Named("TOWN"))));
        scenes.Window("paper-none", "Real measurements with no rule in them", () => Page(PaperSheet.Measured(Skill(rises: false)), Pine, TechLevel.Industrial,
            "PhobosRadioPapers_IsReprint".Translate("Karst".Named("TOWN"))));
        scenes.Window("paper-bars", "The warmth of a year, part of it below nought", () => Page(PaperSheet.Measured(Year()), Pine, TechLevel.Medieval, "PhobosRadioPapers_OnlyCopy".Translate("Karst".Named("TOWN"))));
        scenes.Window("paper-sketch", "A sketch, which gives no figures", () => Page(PaperSheet.Sketch(JointFigure.Scatter, "miss distance", "range", 11), Rust, TechLevel.Spacer));
    }

    static Dialog_JointPaper Page(PaperFigureView figure, Color colour, TechLevel tech, params TaggedString[] foot) => new(() => new PaperSheetView(
        "PhobosRadioPapers_Head".Translate("results".Named("STAGE"), "growing".Named("FIELD"), "4 Septober 5502".Named("DATE")), "Hydroponics, as Worked Out at Amber Eyrie and Karst",
        "PhobosRadioPapers_Authors".Translate("Twik Amberclaw".Named("HOMEAUTHOR"), "Amber Eyrie".Named("HOME"), "Ode Marrow".Named("TOWNAUTHOR"), "Karst".Named("TOWN"), "the Union of Low Valleys".Named("FACTION")).Resolve(),
        "This closes our work on hydroponics. Of the questions we began with, two are answered, and the third was the wrong question. The full tables are kept at Amber Eyrie and at Karst, in case something should happen to either.\n\n"
        + "Figure 1 is described here, in a line or two.\n\nWe thank by name: " + "PhobosRadioPapers_DidCarry".Translate("Ana".Named("PAWN")) + "; " + "PhobosRadioPapers_DidBench".Translate("Bo".Named("PAWN"), "Karst".Named("TOWN")) + ".",
        "Twik Amberclaw", "Ode Marrow", tech, colour, false, figure,
        foot.Select(static line => line.Resolve()).Append("PhobosRadioPapers_Start".Translate("2%".Named("PART"), "growing".Named("FIELD"), "hydroponics".Named("PROJECT")).Resolve()).ToList()));

    static PaperFigure Skill(bool rises)
    {
        float[] skill = { 1, 2, 4, 4, 5, 7, 8, 9, 11, 13, 14, 17 }, stray = { 4, -3, 2, -5, 6, -2, 3, -4, 1, 5, -3, 2 };
        return new PaperFigure(JointFigure.Scatter, "plants brought in for each hour in the fields", "skill with plants", "the work of 12 people at Amber Eyrie",
            skill.Select((each, i) => (each, rises ? 20f + 2.4f * each + stray[i] : 40f + 3f * stray[i])).ToList());
    }

    static PaperFigure Year() => new(JointFigure.Bars, "warmth outside, in °C", "twelfth of the year", "the weather of a whole year at Amber Eyrie",
        Enumerable.Range(0, 12).Select(i => (i + 1f, 6f - 17f * Mathf.Cos((i + 0.5f) / 12f * 2f * Mathf.PI))).ToList());
}
