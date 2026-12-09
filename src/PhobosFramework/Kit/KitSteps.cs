using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The steps of a window that is worked through in order, down its left side (Framework round two of the setup wizard, 10 Dec 2026; it had
/// its own copy, named in docs/development/ui-kit-2026-12-06.md): each step numbered, those done in the good colour, the one here lit, those
/// ahead quiet. Any step can be clicked to go to it. Presentation only: the caller moves to the step returned.
/// </summary>
public static class KitSteps
{
    public const float RowHeight = 30f;
    const float RowGap = 2f;
    const float NumberWidth = 22f;

    /// <summary>
    /// Draws <paramref name="labels"/> down <paramref name="rect"/>, <paramref name="current"/> lit, in <paramref name="scroll"/> when they do
    /// not fit. Returns the step clicked, or -1.
    /// </summary>
    public static int List(Rect rect, IReadOnlyList<string> labels, int current, KitScroll scroll)
    {
        int clicked = -1;
        Rect view = scroll.Begin(rect);
        float y = 0f;
        for (int i = 0; i < labels.Count; i++)
        {
            var row = new Rect(0f, y, view.width, RowHeight);
            y += RowHeight + RowGap;
            if (!scroll.InView(row.y, RowHeight)) continue;
            KitRows.Row(row, i, selected: i == current);
            Color ink = i < current ? KitColours.Good : i == current ? Color.white : KitColours.Quiet;
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, ink))
                Widgets.Label(new Rect(row.x + 4f, row.y, NumberWidth, row.height), (i + 1).ToString());
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, ink))
            {
                float x = row.x + 8f + NumberWidth;
                string label = i == current ? "<b>" + labels[i] + "</b>" : labels[i];
                Widgets.Label(new Rect(x, row.y, row.xMax - x - 4f, row.height), label.Truncate(row.xMax - x - 4f));
            }
            if (i != current && Widgets.ButtonInvisible(row)) clicked = i;
        }
        scroll.End(y);
        return clicked;
    }
}
