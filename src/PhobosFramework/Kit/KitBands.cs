using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>A box in a column of the banded picture: its name, the words under it (a total), its colour, and what the mouse says over it.</summary>
public readonly record struct KitBandBox(string Label, string Detail, Color Colour, string Tip);

/// <summary>A band from a box on the left to one on the right, by their places in their lists, and how much it carries (any unit).</summary>
public readonly record struct KitBand(int Left, int Right, double Size, string Tip);

/// <summary>
/// A picture of two columns joined by bands (Framework 0.513.0; docs/development/radio-mail-answers.md, MA65 and MA66, a piece of the UI kit): what went in on the left, what
/// came of it on the right, each band as thick as how much it carries, in the colour of the box it leaves. With the mouse over a box, its bands stand out. Where everything stands
/// is <see cref="BandLayoutRule"/>'s. Presentation only.
/// <para>Cost: while it is drawn, the layout once and <see cref="Slices"/> boxes a band.</para>
/// </summary>
public static class KitBands
{
    const float BoxWide = 14f, LabelWide = 170f, Gap = 8f;
    /// <summary>How many upright slices draw a band's curve.</summary>
    public const int Slices = 24;

    static readonly Color Back = new(0.035f, 0.047f, 0.063f), Ink = new(0.90f, 0.92f, 0.93f);

    public static void Draw(Rect rect, IReadOnlyList<KitBandBox> left, IReadOnlyList<KitBandBox> right, IReadOnlyList<KitBand> bands)
    {
        Widgets.DrawBoxSolid(rect, Back);
        var inner = rect.ContractedBy(10f);
        var sized = new List<(int, int, double)>(bands.Count);
        foreach (KitBand band in bands) sized.Add((band.Left, band.Right, band.Size));
        BandLayout lay = BandLayoutRule.Lay(left.Count, right.Count, sized, inner.height, Gap);
        float leftX = inner.x + LabelWide, rightX = inner.xMax - LabelWide - BoxWide;
        int overLeft = Over(left.Count, lay.LeftTop, lay.LeftHigh, leftX, inner.y), overRight = Over(right.Count, lay.RightTop, lay.RightHigh, rightX, inner.y);

        if (Event.current.type == EventType.Repaint)
            for (int i = 0; i < bands.Count; i++)
            {
                BandPlace place = lay.Bands[i];
                if (place.Thick <= 0) continue;
                bool on = overLeft < 0 && overRight < 0 || bands[i].Left == overLeft || bands[i].Right == overRight;
                Color colour = left[bands[i].Left].Colour;
                Ribbon(leftX + BoxWide, rightX, inner.y + (float)place.LeftY, inner.y + (float)place.RightY, (float)place.Thick, new Color(colour.r, colour.g, colour.b, on ? 0.45f : 0.10f));
            }
        for (int i = 0; i < bands.Count; i++)
        {
            BandPlace place = lay.Bands[i];
            if (place.Thick <= 0) continue;
            float middle = (leftX + BoxWide + rightX) / 2f, y = inner.y + (float)((place.LeftY + place.RightY) / 2);
            TooltipHandler.TipRegion(new Rect(middle - 20f, y, 40f, Mathf.Max(4f, (float)place.Thick)), bands[i].Tip);
        }
        Column(left, lay.LeftTop, lay.LeftHigh, leftX, inner.y, inner.x, TextAnchor.MiddleRight);
        Column(right, lay.RightTop, lay.RightHigh, rightX, inner.y, rightX + BoxWide + 6f, TextAnchor.MiddleLeft);
    }

    static int Over(int count, double[] top, double[] high, float x, float y)
    {
        for (int i = 0; i < count; i++)
            if (Mouse.IsOver(new Rect(x - LabelWide, y + (float)top[i], LabelWide * 2f + BoxWide, Mathf.Max(18f, (float)high[i])))) return i;
        return -1;
    }

    static void Column(IReadOnlyList<KitBandBox> boxes, double[] top, double[] high, float x, float y, float labelX, TextAnchor anchor)
    {
        for (int i = 0; i < boxes.Count; i++)
        {
            KitBandBox box = boxes[i];
            var bar = new Rect(x, y + (float)top[i], BoxWide, Mathf.Max(2f, (float)high[i]));
            Widgets.DrawBoxSolid(bar, box.Colour);
            var label = new Rect(labelX, bar.center.y - 17f, LabelWide - 8f, 34f);
            using (new TextBlock(GameFont.Tiny, anchor == TextAnchor.MiddleRight ? TextAnchor.LowerRight : TextAnchor.LowerLeft, Ink))
                Widgets.Label(new Rect(label.x, label.y, label.width, 17f), box.Label.Truncate(label.width));
            using (new TextBlock(GameFont.Tiny, anchor == TextAnchor.MiddleRight ? TextAnchor.UpperRight : TextAnchor.UpperLeft, KitColours.Quiet))
                Widgets.Label(new Rect(label.x, label.y + 17f, label.width, 17f), box.Detail.Truncate(label.width));
            TooltipHandler.TipRegion(new Rect(Mathf.Min(bar.x, label.x), label.y, LabelWide + BoxWide, Mathf.Max(34f, bar.height)), box.Tip);
        }
    }

    /// <summary>A band from (<paramref name="x0"/>, <paramref name="y0"/>) to (<paramref name="x1"/>, <paramref name="y1"/>), <paramref name="thick"/> high, eased at both ends.</summary>
    static void Ribbon(float x0, float x1, float y0, float y1, float thick, Color colour)
    {
        float step = (x1 - x0) / Slices;
        for (int i = 0; i < Slices; i++)
        {
            float t = (i + 0.5f) / Slices, eased = t * t * (3f - 2f * t);
            Widgets.DrawBoxSolid(new Rect(x0 + i * step, Mathf.Lerp(y0, y1, eased), step + 0.5f, thick), colour);
        }
    }
}
