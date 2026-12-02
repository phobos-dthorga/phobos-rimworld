using System;
using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A joint paper, open (Radio 0.161.0; docs/development/radio-data-links.md, DL68): its title, both its authors, its summary, its figure and their signatures, on the
/// stock of the town it was written with. Presentation only.
/// </summary>
public class Dialog_JointPaper : Window
{
    const string Key = "A joint paper";
    const float FigureHeight = 220f;

    readonly JointPaper paper;
    Vector2 scroll;

    Dialog_JointPaper(JointPaper paper)
    {
        this.paper = paper;
        doCloseX = true;
        doCloseButton = true;
        draggable = true;
        closeOnClickedOutside = true;
        absorbInputAroundWindow = false;
        forcePause = false;
    }

    public override Vector2 InitialSize => new(620f, 800f);

    public static void Open(JointPaper paper)
    {
        Find.WindowStack.TryRemove(typeof(Dialog_JointPaper), doCloseSound: false);
        Find.WindowStack.Add(new Dialog_JointPaper(paper));
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (paper.Destroyed) { Close(); return; }
        if (UiGuard.Resting(Key)) { UiGuard.Fallback(inRect); return; }
        try { Draw(new Rect(inRect.x, inRect.y + 24f, inRect.width, inRect.height - 24f - CloseButSize.y - 8f)); } catch (Exception e) { UiGuard.Report(Key, e); }
    }

    void Draw(Rect sheet)
    {
        (Color stock, Color ink, Color edge, int edgeWidth) = PaperStock.Of(paper.Tech, paper.Colour, paper.Gilt);
        Color soft = Color.Lerp(ink, stock, 0.35f);
        Widgets.DrawBoxSolid(sheet, stock);
        GUI.color = edge;
        Widgets.DrawBox(sheet, edgeWidth);
        GUI.color = Color.white;
        Rect inside = sheet.ContractedBy(24f, 18f);
        float width = inside.width - 18f, y = 0f;
        float titleHigh, authorsHigh, wordsHigh;
        string authors = "PhobosRadioPapers_Authors".Translate(paper.HomeAuthor.Named("HOMEAUTHOR"), paper.Home.Named("HOME"), paper.TownAuthor.Named("TOWNAUTHOR"), paper.Town.Named("TOWN"),
            paper.FactionName.Named("FACTION")).Resolve();
        using (new TextBlock(GameFont.Medium)) titleHigh = Text.CalcHeight(paper.Title, width);
        using (new TextBlock(GameFont.Small))
        {
            authorsHigh = Text.CalcHeight(authors, width);
            wordsHigh = Text.CalcHeight(paper.FlavorUI, width);
        }
        bool figure = paper.Measure.Length > 0;
        float high = 22f + titleHigh + 8f + authorsHigh + 14f + wordsHigh + 14f + (figure ? FigureHeight + 12f : 0f) + 78f;
        Widgets.BeginScrollView(inside, ref scroll, new Rect(0f, 0f, width, high));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, soft))
            Widgets.Label(new Rect(0f, y, width, 20f), "PhobosRadioPapers_Head".Translate(JointPapers.StageText(paper.Stage).Named("STAGE"), (paper.Field?.label ?? "PhobosRadioPapers_General".Translate().Resolve()).Named("FIELD"),
                GenDate.DateShortStringAt(paper.At, Vector2.zero).Named("DATE")));
        y += 22f;
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft, ink)) Widgets.Label(new Rect(0f, y, width, titleHigh), paper.Title);
        y += titleHigh + 8f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, soft)) Widgets.Label(new Rect(0f, y, width, authorsHigh), authors);
        y += authorsHigh + 6f;
        Widgets.DrawBoxSolid(new Rect(0f, y, width, 1f), soft);
        y += 8f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, ink)) Widgets.Label(new Rect(0f, y, width, wordsHigh), paper.FlavorUI);
        y += wordsHigh + 14f;
        if (figure)
        {
            Figure(new Rect(0f, y, width, FigureHeight), ink, soft, edge);
            y += FigureHeight + 12f;
        }
        Signature(new Rect(0f, y, width / 2f - 10f, 50f), paper.HomeAuthor, ink, soft);
        Signature(new Rect(width / 2f + 10f, y, width / 2f - 10f, 50f), paper.TownAuthor, ink, soft);
        y += 56f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, soft)) Widgets.Label(new Rect(0f, y, width, 22f), JointPapers.StartText(paper));
        Widgets.EndScrollView();
    }

    static void Signature(Rect rect, string name, Color ink, Color soft)
    {
        PenSignature.Draw(new Rect(rect.x + 4f, rect.y, 120f, 28f), name, ink);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + 30f, rect.width, 1f), soft);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, soft)) Widgets.Label(new Rect(rect.x, rect.y + 32f, rect.width, 18f), name.Truncate(rect.width));
    }

    /// <summary>The figure: what was measured up its side, against what along its foot, with no figures on either, as they stand for nothing.</summary>
    void Figure(Rect rect, Color ink, Color soft, Color edge)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, soft)) Widgets.Label(new Rect(rect.x, rect.y, rect.width, 18f), paper.Measure.CapitalizeFirst());
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, soft)) Widgets.Label(new Rect(rect.x, rect.yMax - 36f, rect.width, 18f), paper.Against.CapitalizeFirst());
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, ink))
            Widgets.Label(new Rect(rect.x, rect.yMax - 18f, rect.width, 18f), "PhobosRadioPapers_Figure".Translate(paper.Measure.CapitalizeFirst().Named("MEASURE"), paper.Against.Named("AGAINST")));
        var plot = new Rect(rect.x + 6f, rect.y + 20f, rect.width - 12f, rect.height - 60f);
        for (int i = 1; i <= 4; i++) Widgets.DrawBoxSolid(new Rect(plot.x, plot.yMax - plot.height * i / 4f, plot.width, 1f), new Color(soft.r, soft.g, soft.b, 0.18f));
        Widgets.DrawBoxSolid(new Rect(plot.x, plot.y, 1f, plot.height), ink);
        Widgets.DrawBoxSolid(new Rect(plot.x, plot.yMax, plot.width, 1f), ink);
        // The edge's colour is the town's own; where it would not show on its stock, the ink stands in.
        Color mark = Mathf.Abs(edge.grayscale - PaperStock.Of(paper.Tech, paper.Colour, paper.Gilt).Paper.grayscale) > 0.2f ? edge : ink;
        Vector2 At(float along, float height) => new(plot.x + along * plot.width, plot.yMax - height * plot.height);
        (float Along, float Height)[] points = JointFigureRule.Points(paper.Figure, paper.Seed);
        if (paper.Figure != JointFigure.Bars)
        {
            JointShape shape = JointFigureRule.Shape(paper.Seed);
            const int Steps = 32;
            for (int i = 0; i < Steps; i++)
                Widgets.DrawLine(At(i / (float)Steps, JointFigureRule.Line(shape, paper.Seed, i / (float)Steps)), At((i + 1f) / Steps, JointFigureRule.Line(shape, paper.Seed, (i + 1f) / Steps)), mark, 1.6f);
        }
        foreach ((float along, float height) in points)
        {
            Vector2 at = At(along, height);
            if (paper.Figure == JointFigure.Bars) Widgets.DrawBoxSolid(new Rect(at.x - plot.width / points.Length * 0.32f, at.y, plot.width / points.Length * 0.64f, plot.yMax - at.y), mark);
            else Widgets.DrawBoxSolid(new Rect(at.x - 2.5f, at.y - 2.5f, 5f, 5f), ink);
        }
    }
}
