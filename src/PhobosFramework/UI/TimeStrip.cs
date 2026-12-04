using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Interface;

/// <summary>How something that happened is drawn on a strip of time.</summary>
public enum StripShape
{
    /// <summary>An upright stroke: it was there.</summary>
    Stroke,
    /// <summary>A diamond: it stands out.</summary>
    Diamond,
    /// <summary>A question mark: it should have been there.</summary>
    Missing,
    /// <summary>A bar from its tick to <see cref="StripMark.Until"/>: it lasted.</summary>
    Bar,
}

/// <summary>One thing on a strip of time.</summary>
public readonly record struct StripMark(int Tick, Color Colour, StripShape Shape, string Tip, int Until = -1);

/// <summary>One row of a strip: one kind of thing, with what happened to it.</summary>
/// <param name="Key">Names the row for <see cref="WhatIsNew"/>; never a text the player reads.</param>
/// <param name="State">How it stands now, in the player's words: a dot shows when it has changed. Empty for a row that is never marked.</param>
public sealed record StripRow(string Key, string Label, string State, IReadOnlyList<StripMark> Marks);

/// <summary>How much of something there was at a tick; not a number where nobody knew, which breaks the line.</summary>
public readonly record struct StripPoint(int Tick, float Value);

/// <summary>An amount over time, on the same times as a strip's rows (Framework 0.462.0).</summary>
/// <param name="Says">What a point says under the mouse.</param>
public sealed record StripLine(Color Colour, IReadOnlyList<StripPoint> Points, Func<StripPoint, string> Says);

/// <summary>
/// A strip of time (Framework 0.461.0; docs/development/history-views.md): a row for each kind of thing and a mark where each happened, with now at the right. For what happens; an amount is a graph
/// (<see cref="PhobosWidgets.HistoryGraph"/>). It draws what it is given and keeps nothing.
/// </summary>
public static class TimeStrip
{
    public const float RowHeight = 20f, HeadHeight = 18f;
    static readonly Color Ground = new(0.09f, 0.1f, 0.12f, 0.9f), Grid = new(1f, 1f, 1f, 0.1f);

    public static float HeightFor(int rows) => HeadHeight + rows * RowHeight;

    /// <param name="from">The tick at the left edge; <paramref name="to"/> is the one at the right.</param>
    /// <param name="labels">The width of the rows' names.</param>
    /// <param name="every">How many ticks apart the upright lines are, counted back from now.</param>
    /// <param name="when">What an upright line is called.</param>
    /// <param name="view">What it is, for <see cref="WhatIsNew"/>; null for a strip whose rows are never marked.</param>
    /// <returns>The mark that was clicked, or null.</returns>
    public static StripMark? Draw(Rect rect, IReadOnlyList<StripRow> rows, int from, int to, float labels, int every, Func<int, string> when, ref Vector2 scroll, string? view = null)
    {
        StripMark? clicked = null;
        bool scrolls = HeightFor(rows.Count) > rect.height;
        float width = rect.width - (scrolls ? GenUI.ScrollBarWidth : 0f);
        var plot = new Rect(rect.x + labels, rect.y + HeadHeight, width - labels - 4f, rect.height - HeadHeight);
        Widgets.DrawBoxSolid(plot, Ground);
        float At(int tick, Rect of) => of.x + of.width * Mathf.InverseLerp(from, to, tick);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter))
        {
            for (int tick = to; tick >= from; tick -= every)
            {
                float x = At(tick, plot);
                Widgets.DrawBoxSolid(new Rect(x, plot.y, 1f, plot.height), Grid);
                GUI.color = ColoredText.SubtleGrayColor;
                string text = when(tick);
                float wide = Text.CalcSize(text).x;
                Widgets.Label(new Rect(Mathf.Clamp(x - wide / 2f, plot.x, plot.xMax - wide), rect.y, wide + 2f, HeadHeight), text);
                GUI.color = Color.white;
            }
        }
        var inner = new Rect(0f, 0f, width, rows.Count * RowHeight);
        Widgets.BeginScrollView(new Rect(rect.x, plot.y, rect.width, plot.height), ref scroll, inner);
        for (int i = 0; i < rows.Count; i++)
        {
            StripRow row = rows[i];
            var line = new Rect(0f, i * RowHeight, width, RowHeight);
            if (i % 2 == 1) Widgets.DrawLightHighlight(line);
            var name = new Rect(WhatIsNew.Size + 4f, line.y, labels - WhatIsNew.Size - 8f, RowHeight);
            if (view != null && row.State.Length > 0) WhatIsNew.Mark(new Vector2(WhatIsNew.Size / 2f + 1f, line.center.y), name, view, row.Key, row.State);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft)) Widgets.Label(name, row.Label.Truncate(name.width));
            if (Mouse.IsOver(name)) TooltipHandler.TipRegion(name, row.State.Length > 0 ? row.Label + "\n" + row.State : row.Label);
            var of = new Rect(labels, line.y, plot.width, RowHeight);
            StripMark? over = null;
            float nearest = 6f;
            foreach (StripMark mark in row.Marks)
            {
                float x = At(mark.Tick, of), end = mark.Shape == StripShape.Bar ? At(mark.Until, of) : x;
                if (end < of.x || mark.Tick > to) continue;
                Draw(mark, x, end, of);
                if (!Mouse.IsOver(of)) continue;
                float mouse = Event.current.mousePosition.x, off = mouse < x ? x - mouse : mouse > end ? mouse - end : 0f;
                if (off > nearest) continue;
                nearest = off;
                over = mark;
            }
            if (over is not { } hit) continue;
            TooltipHandler.TipRegion(of, hit.Tip);
            if (Widgets.ButtonInvisible(of)) clicked = hit;
        }
        Widgets.EndScrollView();
        return clicked;
    }

    /// <summary>
    /// One or more amounts over the same time as a strip (Framework 0.462.0): drawn under it with the same <paramref name="from"/>, <paramref name="to"/> and <paramref name="labels"/>, a line's rise
    /// stands right below what caused it. Unlike <see cref="PhobosWidgets.HistoryGraph"/> its figures may be any time apart. It draws what it is given and keeps nothing.
    /// </summary>
    /// <param name="labels">The width of its name at the left; 0 for a line with none.</param>
    /// <param name="every">As for the strip's upright lines; 0 for none.</param>
    /// <param name="least">What stands at the bottom; <paramref name="most"/> is at the top.</param>
    public static void Line(Rect rect, string label, string tip, IReadOnlyList<StripLine> lines, int from, int to, float labels, int every, float least, float most)
    {
        var plot = new Rect(rect.x + labels, rect.y, rect.width - labels - (labels > 0f ? 4f : 0f), rect.height);
        if (labels > 0f)
        {
            var name = new Rect(rect.x + WhatIsNew.Size + 4f, rect.y, labels - WhatIsNew.Size - 8f, rect.height);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft)) Widgets.Label(name, label);
            if (tip.Length > 0) TooltipHandler.TipRegion(name, tip);
        }
        bool over = Mouse.IsOver(plot);
        (StripLine Line, StripPoint Point, Vector2 At)? under = null;
        float nearest = 14f;
        Widgets.DrawBoxSolid(plot, Ground);
        if (every > 0)
            for (int tick = to; tick >= from; tick -= every) Widgets.DrawBoxSolid(new Rect(plot.x + plot.width * Mathf.InverseLerp(from, to, tick), plot.y, 1f, plot.height), Grid);
        foreach (StripLine line in lines)
        {
            Vector2? before = null;
            foreach (StripPoint point in line.Points)
            {
                if (float.IsNaN(point.Value) || point.Tick < from || point.Tick > to)
                {
                    before = null;
                    continue;
                }
                var at = new Vector2(plot.x + plot.width * Mathf.InverseLerp(from, to, point.Tick), plot.yMax - 3f - (plot.height - 6f) * Mathf.InverseLerp(least, most, point.Value));
                if (Event.current.type == EventType.Repaint)
                {
                    if (before is { } last) Widgets.DrawLine(last, at, line.Colour, 1.5f);
                    // So that one figure alone is seen too.
                    else Widgets.DrawBoxSolid(new Rect(at.x - 1f, at.y - 1f, 3f, 3f), line.Colour);
                }
                before = at;
                // Of two lines at one time, the one nearer to the mouse.
                float off = !over ? nearest : Mathf.Abs(Event.current.mousePosition.x - at.x) + Mathf.Abs(Event.current.mousePosition.y - at.y) * 0.1f;
                if (off >= nearest) continue;
                nearest = off;
                under = (line, point, at);
            }
        }
        if (under is not { } hit) return;
        Widgets.DrawBoxSolid(new Rect(hit.At.x - 2f, hit.At.y - 2f, 5f, 5f), Color.white);
        TooltipHandler.TipRegion(plot, hit.Line.Says(hit.Point));
    }

    static void Draw(StripMark mark, float x, float end, Rect of)
    {
        switch (mark.Shape)
        {
            case StripShape.Bar:
                Widgets.DrawBoxSolid(new Rect(x, of.y + 6f, Mathf.Max(2f, end - x), of.height - 12f), mark.Colour);
                break;
            case StripShape.Missing:
                GUI.color = mark.Colour;
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter)) Widgets.Label(new Rect(x - 6f, of.y, 12f, of.height), "?");
                GUI.color = Color.white;
                break;
            case StripShape.Diamond:
                GUI.color = mark.Colour;
                Widgets.DrawTextureRotated(new Rect(x - 4f, of.center.y - 4f, 8f, 8f), BaseContent.WhiteTex, 45f);
                GUI.color = Color.white;
                break;
            default:
                Widgets.DrawBoxSolid(new Rect(x - 1f, of.y + 3f, 2f, of.height - 6f), mark.Colour);
                break;
        }
    }
}
