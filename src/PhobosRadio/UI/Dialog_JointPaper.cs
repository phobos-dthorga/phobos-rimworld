using System;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A joint paper, open (Radio 0.161.0; docs/development/radio-data-links.md, DL68): its title, both its authors, its summary, its figure and their signatures, on the
/// stock of the town it was written with; and under them, since Radio 0.586.0, who else has a copy and what became of its question. Presentation only: <see cref="PaperSheet"/> works it out.
/// </summary>
public class Dialog_JointPaper : KitPanel
{
    const float PlotHeight = 160f, AxisWidth = 44f;
    /// <summary>How often what is under the paper is worked out again while it is open, in frames.</summary>
    const int LookFrames = 60;

    readonly Func<PaperSheetView?> read;
    PaperSheetView? view;
    int looked;
    Vector2 scroll;

    /// <summary>Shows whatever is read, and closes when there is nothing to read any more.</summary>
    public Dialog_JointPaper(Func<PaperSheetView?> read)
    {
        this.read = read;
        doCloseButton = true;
    }

    protected override Vector2 WantedSize => new(620f, 800f);

    public static void Open(JointPaper paper)
    {
        KitWindow.Open(new Dialog_JointPaper(() => paper.Destroyed ? null : PaperSheet.Of(paper)));
    }

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        if (view == null || --looked < 0)
        {
            view = read();
            looked = LookFrames;
        }
        if (view == null) { Close(); return; }
        Draw(new Rect(inRect.x, inRect.y + 24f, inRect.width, inRect.height - 24f - CloseButSize.y - 8f), view);
    }

    void Draw(Rect sheet, PaperSheetView paper)
    {
        (Color stock, Color ink, Color edge, int edgeWidth) = PaperStock.Of(paper.Tech, paper.Colour, paper.Gilt);
        Color soft = Color.Lerp(ink, stock, 0.35f);
        Widgets.DrawBoxSolid(sheet, stock);
        GUI.color = edge;
        Widgets.DrawBox(sheet, edgeWidth);
        GUI.color = Color.white;
        Rect inside = sheet.ContractedBy(24f, 18f);
        float width = inside.width - 18f, y = 0f;
        float titleHigh, authorsHigh, wordsHigh, captionHigh = 0f;
        float[] footHigh;
        using (new TextBlock(GameFont.Medium)) titleHigh = Text.CalcHeight(paper.Title, width);
        using (new TextBlock(GameFont.Small))
        {
            authorsHigh = Text.CalcHeight(paper.Authors, width);
            wordsHigh = Text.CalcHeight(paper.Words, width);
        }
        using (new TextBlock(GameFont.Tiny))
        {
            if (paper.Figure is { } drawn) captionHigh = Text.CalcHeight(drawn.Caption, width);
            footHigh = paper.Foot.ConvertAll(line => Text.CalcHeight(line, width)).ToArray();
        }
        float figureHigh = paper.Figure == null ? 0f : 20f + PlotHeight + 22f + captionHigh + 12f;
        float high = 22f + titleHigh + 8f + authorsHigh + 14f + wordsHigh + 14f + figureHigh + 56f;
        foreach (float each in footHigh) high += each + 4f;
        Widgets.BeginScrollView(inside, ref scroll, new Rect(0f, 0f, width, high));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, soft)) Widgets.Label(new Rect(0f, y, width, 20f), paper.Head);
        y += 22f;
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft, ink)) Widgets.Label(new Rect(0f, y, width, titleHigh), paper.Title);
        y += titleHigh + 8f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, soft)) Widgets.Label(new Rect(0f, y, width, authorsHigh), paper.Authors);
        y += authorsHigh + 6f;
        Widgets.DrawBoxSolid(new Rect(0f, y, width, 1f), soft);
        y += 8f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, ink)) Widgets.Label(new Rect(0f, y, width, wordsHigh), paper.Words);
        y += wordsHigh + 14f;
        if (paper.Figure is { } figure)
        {
            // The edge's colour is the town's own; where it would not show on its stock, the ink stands in.
            Figure(new Rect(0f, y, width, figureHigh - 12f), figure, captionHigh, ink, soft, Mathf.Abs(edge.grayscale - stock.grayscale) > 0.2f ? edge : ink);
            y += figureHigh;
        }
        Signature(new Rect(0f, y, width / 2f - 10f, 50f), paper.HomeAuthor, ink, soft);
        Signature(new Rect(width / 2f + 10f, y, width / 2f - 10f, 50f), paper.TownAuthor, ink, soft);
        y += 56f;
        for (int i = 0; i < paper.Foot.Count; i++)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, soft)) Widgets.Label(new Rect(0f, y, width, footHigh[i]), paper.Foot[i]);
            y += footHigh[i] + 4f;
        }
        Widgets.EndScrollView();
    }

    static void Signature(Rect rect, string name, Color ink, Color soft)
    {
        PenSignature.Draw(new Rect(rect.x + 4f, rect.y, 120f, 28f), name, ink);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + 30f, rect.width, 1f), soft);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, soft)) Widgets.Label(new Rect(rect.x, rect.y + 32f, rect.width, 18f), name.Truncate(rect.width));
    }

    /// <summary>The figure: what was measured up its side, against what along its foot. One with real measurements has numbers at the ends of both; a sketch has none, as it stands for nothing.</summary>
    static void Figure(Rect rect, PaperFigureView figure, float captionHigh, Color ink, Color soft, Color mark)
    {
        bool numbers = figure.SideHigh.Length > 0;
        float axis = numbers ? AxisWidth : 6f;
        var plot = new Rect(rect.x + axis, rect.y + 20f, rect.width - axis - 6f, PlotHeight);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, soft)) Widgets.Label(new Rect(rect.x, rect.y, rect.width, 18f), figure.Measure.CapitalizeFirst());
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, soft)) Widgets.Label(new Rect(plot.x + 50f, plot.yMax + 2f, plot.width - 100f, 18f), figure.Against.CapitalizeFirst().Truncate(plot.width - 100f));
        if (numbers)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, soft))
            {
                Widgets.Label(new Rect(rect.x, plot.y - 4f, axis - 5f, 18f), figure.SideHigh);
                Widgets.Label(new Rect(rect.x, plot.yMax - 14f, axis - 5f, 18f), figure.SideLow);
                Widgets.Label(new Rect(plot.xMax - 50f, plot.yMax + 2f, 50f, 18f), figure.FootHigh);
            }
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, soft)) Widgets.Label(new Rect(plot.x, plot.yMax + 2f, 50f, 18f), figure.FootLow);
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, ink)) Widgets.Label(new Rect(rect.x, rect.yMax - captionHigh, rect.width, captionHigh), figure.Caption);
        for (int i = 1; i <= 4; i++) Widgets.DrawBoxSolid(new Rect(plot.x, plot.yMax - plot.height * i / 4f, plot.width, 1f), new Color(soft.r, soft.g, soft.b, 0.18f));
        Widgets.DrawBoxSolid(new Rect(plot.x, plot.y, 1f, plot.height), ink);
        Widgets.DrawBoxSolid(new Rect(plot.x, plot.yMax, plot.width, 1f), ink);
        Vector2 At(Vector2 place) => new(plot.x + place.x * plot.width, plot.yMax - place.y * plot.height);
        for (int i = 1; i < figure.Line.Count; i++) Widgets.DrawLine(At(figure.Line[i - 1]), At(figure.Line[i]), mark, 1.6f);
        float bar = plot.width / Math.Max(1, figure.Points.Count), nought = plot.yMax - figure.Nought * plot.height;
        // Bars stand on nought, which is part-way up where some of them go below it.
        if (figure.Drawn == JointFigure.Bars && figure.Nought > 0f) Widgets.DrawBoxSolid(new Rect(plot.x, nought, plot.width, 1f), soft);
        foreach (Vector2 place in figure.Points)
        {
            Vector2 at = At(place);
            if (figure.Drawn == JointFigure.Bars) Widgets.DrawBoxSolid(new Rect(at.x - bar * 0.32f, Math.Min(at.y, nought), bar * 0.64f, Math.Max(1f, Math.Abs(nought - at.y))), mark);
            else Widgets.DrawBoxSolid(new Rect(at.x - 2.5f, at.y - 2.5f, 5f, 5f), ink);
        }
    }
}
