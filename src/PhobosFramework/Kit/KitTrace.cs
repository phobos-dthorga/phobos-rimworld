using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// A reading's recent past at a glance (Framework 0.910.0): a line filled beneath, with a dot at now, on a small dark strip. A stretch that
/// stands still is one stroke (<see cref="TraceRule"/>), so a list of steady readings costs almost nothing to draw. No figures: the row beside it
/// says them. Presentation only. Promised from Framework 0.910.0.
/// </summary>
public static class KitTrace
{
    static readonly Color Back = new(0f, 0f, 0f, 0.28f);
    const float FillShare = 0.20f, DotSize = 5f;
    static readonly List<TraceStretch> stretches = new();

    /// <summary>Draws <paramref name="ring"/>'s samples across <paramref name="rect"/>, scaled to <paramref name="min"/>..<paramref name="max"/>.</summary>
    public static void Draw(Rect rect, HistoryRing ring, float min, float max, Color colour)
    {
        if (Event.current.type != EventType.Repaint) return;
        Widgets.DrawBoxSolid(rect, Back);
        TraceRule.Stretches(ring, min, max, stretches);
        if (stretches.Count == 0) return;
        var fill = new Color(colour.r, colour.g, colour.b, FillShare);
        // Kept clear of the edges, so a line at nought or full, and the dot, show whole.
        Rect inside = new(rect.x, rect.y + 3f, rect.width - DotSize / 2f - 1f, rect.height - 6f);
        Vector2 end = default;
        foreach (TraceStretch stretch in stretches)
        {
            var from = new Vector2(inside.x + inside.width * stretch.FromX, inside.yMax - inside.height * stretch.FromShare);
            end = new Vector2(inside.x + inside.width * stretch.ToX, inside.yMax - inside.height * stretch.ToShare);
            float top = (from.y + end.y) / 2f;
            Widgets.DrawBoxSolid(new Rect(from.x, top, end.x - from.x, rect.yMax - top), fill);
            if (stretch.Level) Widgets.DrawBoxSolid(new Rect(from.x, from.y - 0.5f, end.x - from.x, 1f), colour);
            else Widgets.DrawLine(from, end, colour, 1f);
        }
        Widgets.DrawBoxSolid(new Rect(end.x - DotSize / 2f, end.y - DotSize / 2f, DotSize, DotSize), colour);
    }
}
