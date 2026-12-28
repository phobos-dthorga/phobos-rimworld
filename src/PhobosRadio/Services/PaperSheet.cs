using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A figure as a page draws it: everything along and up from 0 to 1, with what stands at the ends of its axes ("" for a sketch, which gives no figures).</summary>
public sealed record PaperFigureView(JointFigure Drawn, string Measure, string Against, string Caption, List<Vector2> Points, List<Vector2> Line, float Nought = 0f,
    string SideLow = "", string SideHigh = "", string FootLow = "", string FootHigh = "");

/// <summary>What one paper's page shows, in words and numbers only.</summary>
public sealed record PaperSheetView(string Head, string Title, string Authors, string Words, string HomeAuthor, string TownAuthor, TechLevel Tech, Color Colour, bool Gilt, PaperFigureView? Figure,
    List<string> Foot);

/// <summary>Works out a joint paper's page (Radio 0.586.0), so that the window only draws it.</summary>
public static class PaperSheet
{
    const int LineSteps = 32;

    public static PaperSheetView Of(JointPaper paper) => new(
        "PhobosRadioPapers_Head".Translate(paper.KindLabel.Named("STAGE"), (paper.Field?.label ?? "PhobosRadioPapers_General".Translate().Resolve()).Named("FIELD"),
            GenDate.DateShortStringAt(paper.At, Vector2.zero).Named("DATE")),
        paper.Title,
        "PhobosRadioPapers_Authors".Translate(paper.HomeAuthor.Named("HOMEAUTHOR"), paper.Home.Named("HOME"), paper.TownAuthor.Named("TOWNAUTHOR"), paper.Town.Named("TOWN"), paper.FactionName.Named("FACTION")).Resolve(),
        paper.FlavorUI, paper.HomeAuthor, paper.TownAuthor, paper.Tech, paper.Colour, paper.Gilt,
        paper.Real is { } real ? Measured(real) : paper.Measure.Length > 0 ? Sketch(paper.Figure, paper.Measure, paper.Against, paper.Seed) : null,
        PaperPromises.Standing(paper).Append(JointPapers.StartText(paper)).Where(static line => line.Length > 0).ToList());

    /// <summary>A drawing of the idea, from the paper's seed: its caption says that it is one.</summary>
    public static PaperFigureView Sketch(JointFigure drawn, string measure, string against, int seed)
    {
        JointShape shape = JointFigureRule.Shape(seed);
        return new PaperFigureView(drawn, measure, against, "PhobosRadioPapers_Figure".Translate(measure.CapitalizeFirst().Named("MEASURE"), against.Named("AGAINST")).Resolve(),
            JointFigureRule.Points(drawn, seed).Select(static each => new Vector2(each.Along, each.Height)).ToList(),
            drawn == JointFigure.Bars ? new List<Vector2>() : Enumerable.Range(0, LineSteps + 1).Select(i => i / (float)LineSteps).Select(along => new Vector2(along, JointFigureRule.Line(shape, seed, along))).ToList());
    }

    /// <summary>What was measured, on axes with numbers at their ends, and the line through it where it has one.</summary>
    public static PaperFigureView Measured(PaperFigure figure)
    {
        bool bars = figure.drawn == JointFigure.Bars;
        (float left, float right) = figure.Foot;
        (float least, float most) = figure.Side;
        (double low, double high) = FigureAxisRule.Ends(least, most, fromNought: bars);
        (double start, double end) = bars ? (left, right) : FigureAxisRule.Ends(left, right);
        float Along(double value) => (float)((value - start) / (end - start));
        float Up(double value) => (float)((value - low) / (high - low));
        int count = figure.Count;
        FigureFit fit = figure.Fit;
        bool lined = !bars && fit.Shape != JointShape.NoRule;
        var line = new List<Vector2>();
        for (int i = 0; lined && i <= LineSteps; i++)
        {
            double t = i / (double)LineSteps;
            line.Add(new Vector2(Along(left + t * (right - left)), Mathf.Clamp01(Up(least + fit.At(t) * (most - least)))));
        }
        string caption = (bars ? "PhobosRadioPapers_FigureBars" : lined ? "PhobosRadioPapers_FigureLine" : "PhobosRadioPapers_FigureNoLine")
            .Translate(figure.measure.CapitalizeFirst().Named("MEASURE"), figure.against.Named("AGAINST"), figure.counted.Named("COUNTED")).Resolve();
        return new PaperFigureView(figure.drawn, figure.measure, figure.against, caption,
            Enumerable.Range(0, count).Select(i => new Vector2(bars ? (i + 0.5f) / count : Along(figure[i].Along), Up(figure[i].Height))).ToList(), line, Mathf.Clamp01(Up(0)),
            PaperFigures.Number((float)low), PaperFigures.Number((float)high), PaperFigures.Number((float)start), PaperFigures.Number((float)end));
    }
}
