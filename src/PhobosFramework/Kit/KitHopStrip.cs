using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// One hop along a strip: where it ended, how long it took (any unit, for its width), the share of that spent waiting before it left, its colour, the words inside it (its
/// hours), and what the mouse says over it.
/// </summary>
public readonly record struct KitHop(string To, double Length, float WaitShare, Color Colour, string Inside, string Tip, bool Jammed = false);

/// <summary>
/// A strip of hops (Framework 0.512.0; docs/development/radio-mail-answers.md, MA63 and MA66, a piece of the UI kit): a journey from left to right, each hop as wide as it was
/// long (<see cref="HopLayoutRule"/>), in its own colour, its wait drawn pale before it, its length inside it, and the place it ended under its end. Presentation only.
/// <para>Cost: while it is drawn, a box or two a hop; nothing is kept.</para>
/// </summary>
public static class KitHopStrip
{
    /// <summary>The height it needs: the strip and the names under it.</summary>
    public const float Height = 36f;
    const float BarHigh = 16f, Least = 26f, Tick = 2f, JamMark = 4f;

    static readonly Color Back = new(1f, 1f, 1f, 0.05f), Ink = new(0.90f, 0.92f, 0.93f), JamColour = new(0.95f, 0.30f, 0.25f);

    /// <summary>Draws the strip in <paramref name="rect"/>, from <paramref name="from"/> along <paramref name="hops"/>.</summary>
    public static void Draw(Rect rect, string from, IReadOnlyList<KitHop> hops)
    {
        var bar = new Rect(rect.x, rect.y, rect.width, BarHigh);
        Widgets.DrawBoxSolid(bar, Back);
        var lengths = new double[hops.Count];
        for (int i = 0; i < hops.Count; i++) lengths[i] = hops[i].Length;
        double[] widths = HopLayoutRule.Widths(lengths, bar.width, Least);
        float x = bar.x, named = rect.x - 1f;
        Name(from, x, rect, TextAnchor.UpperLeft, ref named);
        for (int i = 0; i < hops.Count; i++)
        {
            KitHop hop = hops[i];
            var box = new Rect(x, bar.y, (float)widths[i], bar.height);
            float wait = box.width * Mathf.Clamp01(hop.WaitShare);
            if (wait > 0f) Widgets.DrawBoxSolid(new Rect(box.x, box.y + 4f, wait, box.height - 8f), new Color(hop.Colour.r, hop.Colour.g, hop.Colour.b, 0.35f));
            Widgets.DrawBoxSolid(new Rect(box.x + wait, box.y, box.width - wait, box.height), new Color(hop.Colour.r, hop.Colour.g, hop.Colour.b, 0.85f));
            Widgets.DrawBoxSolid(new Rect(box.xMax - Tick / 2f, rect.y - 1f, Tick, BarHigh + 4f), Ink);
            // Framework 0.529.0 (MA26): a hop that jamming slowed carries a mark along its top.
            if (hop.Jammed) Widgets.DrawBoxSolid(new Rect(box.x + wait, box.y, box.width - wait, JamMark), JamColour);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, Color.black))
                if (Text.CalcSize(hop.Inside).x < box.width - 4f) Widgets.Label(new Rect(box.x + wait, box.y, box.width - wait, box.height), hop.Inside);
            Name(hop.To, box.xMax, rect, i == hops.Count - 1 ? TextAnchor.UpperRight : TextAnchor.UpperCenter, ref named);
            TooltipHandler.TipRegion(box, hop.Tip);
            x = box.xMax;
        }
    }

    /// <summary>A place's name under the strip at <paramref name="at"/>, kept inside it; left out where it would run into the name before (<paramref name="named"/>, its right edge). The last is always shown.</summary>
    static void Name(string name, float at, Rect rect, TextAnchor anchor, ref float named)
    {
        using (new TextBlock(GameFont.Tiny, anchor, Ink))
        {
            float wide = Mathf.Min(120f, Text.CalcSize(name).x + 4f);
            float left = anchor == TextAnchor.UpperLeft ? at : anchor == TextAnchor.UpperRight ? at - wide : at - wide / 2f;
            left = Mathf.Clamp(left, rect.x, rect.xMax - wide);
            if (left < named && anchor != TextAnchor.UpperRight) return;
            Widgets.Label(new Rect(left, rect.y + BarHigh + 2f, wide, 18f), name.Truncate(wide));
            named = left + wide + 4f;
        }
    }
}
