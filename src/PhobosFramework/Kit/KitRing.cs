using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Kit;

/// <summary>One who stands round a ring: their group (a home, a town), name, picture (a portrait, or none for their initial), colour and what the mouse says over them.</summary>
public readonly record struct KitRingNode(int Group, string Label, Texture? Picture, Color Colour, string Tip);

/// <summary>A line across the ring between two of its nodes, by their places in the list: its colour, its width, and whether it is faint.</summary>
public readonly record struct KitRingLink(int A, int B, Color Colour, float Width, bool Faint);

/// <summary>
/// A ring (Framework 0.509.0; docs/development/radio-mail-answers.md, MA60 and MA66, a piece of the UI kit): people or places round a circle, grouped, with lines across it
/// between those that are tied. With the mouse over one, its lines stay and the rest fade; the caller may light some itself. Where they stand is <see cref="RingLayoutRule"/>'s.
/// Presentation only: it says which was clicked, and the caller decides what that does.
/// <para>Cost: while it is drawn, one pass over its nodes, 16 strokes a line and 64 for the rim; nothing is kept.</para>
/// </summary>
public static class KitRing
{
    /// <summary>A node's size.</summary>
    public const float NodeSize = 34f;
    const int Strokes = 16;
    const int RimStrokes = 64;

    static readonly Color Back = new(0.035f, 0.047f, 0.063f), Rim = new(1f, 1f, 1f, 0.08f), Ink = new(0.90f, 0.92f, 0.93f);

    /// <summary>
    /// Draws the ring in <paramref name="rect"/>. <paramref name="groupNames"/> names each group outside it; <paramref name="lit"/> are nodes whose lines stand out when the mouse is
    /// over none. The node clicked, or -1.
    /// </summary>
    public static int Draw(Rect rect, IReadOnlyList<KitRingNode> nodes, IReadOnlyList<KitRingLink> links, IReadOnlyDictionary<int, string> groupNames, ICollection<int>? lit = null)
    {
        Widgets.DrawBoxSolid(rect, Back);
        if (nodes.Count == 0) return -1;
        var groups = new List<int>(nodes.Count);
        for (int i = 0; i < nodes.Count; i++) groups.Add(nodes[i].Group);
        double[] angles = RingLayoutRule.Angles(groups);
        Vector2 centre = rect.center;
        float radius = Mathf.Max(40f, Mathf.Min(rect.width, rect.height) / 2f - NodeSize - 18f);
        var at = new Vector2[nodes.Count];
        int over = -1;
        for (int i = 0; i < nodes.Count; i++)
        {
            at[i] = centre + new Vector2(Mathf.Sin((float)angles[i]), -Mathf.Cos((float)angles[i])) * radius;
            if (Mouse.IsOver(Box(at[i]))) over = i;
        }

        if (Event.current.type == EventType.Repaint)
        {
            Circle(centre, radius, Rim);
            bool anyLit = over >= 0 || lit is { Count: > 0 };
            for (int pass = 0; pass < 2; pass++)
                foreach (KitRingLink link in links)
                {
                    if (link.A < 0 || link.B < 0 || link.A >= at.Length || link.B >= at.Length) continue;
                    bool on = over >= 0 ? link.A == over || link.B == over : lit != null && (lit.Contains(link.A) || lit.Contains(link.B));
                    // The faded first, then those that stand out, over them.
                    if (anyLit && on != (pass == 1) || !anyLit && pass == 1) continue;
                    float alpha = anyLit && !on ? 0.12f : link.Faint ? 0.4f : 0.85f;
                    Curve(at[link.A], at[link.B], centre, new Color(link.Colour.r, link.Colour.g, link.Colour.b, alpha * link.Colour.a), link.Width);
                }
        }

        int clicked = -1;
        for (int i = 0; i < nodes.Count; i++)
        {
            KitRingNode node = nodes[i];
            Rect box = Box(at[i]);
            bool on = i == over || lit != null && lit.Contains(i);
            Widgets.DrawBoxSolid(box.ExpandedBy(2f), on ? node.Colour : new Color(node.Colour.r, node.Colour.g, node.Colour.b, 0.55f));
            Widgets.DrawBoxSolid(box, new Color(0.07f, 0.09f, 0.11f));
            if (node.Picture != null) GUI.DrawTexture(box, node.Picture, ScaleMode.ScaleToFit);
            else
                using (new TextBlock(GameFont.Medium, TextAnchor.MiddleCenter, node.Colour)) Widgets.Label(box, node.Label.Length > 0 ? node.Label.Substring(0, 1) : "?");
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, on ? Color.white : Ink))
                Widgets.Label(new Rect(at[i].x - 50f, box.yMax + 1f, 100f, 18f), node.Label.Truncate(100f));
            TooltipHandler.TipRegion(box, node.Tip);
            MouseoverSounds.DoRegion(box);
            if (Widgets.ButtonInvisible(box)) clicked = i;
        }

        // Each group's name outside the ring, at its middle.
        for (int i = 0; i < nodes.Count; i++)
        {
            if (i > 0 && nodes[i].Group == nodes[i - 1].Group) continue;
            int last = i;
            while (last + 1 < nodes.Count && nodes[last + 1].Group == nodes[i].Group) last++;
            if (!groupNames.TryGetValue(nodes[i].Group, out string? name)) continue;
            float middle = (float)RingLayoutRule.Middle(angles[i], angles[last]);
            Vector2 label = centre + new Vector2(Mathf.Sin(middle), -Mathf.Cos(middle)) * (radius + NodeSize + 8f);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, KitColours.Quiet))
            {
                float wide = Mathf.Min(160f, Text.CalcSize(name).x + 8f);
                var box = new Rect(label.x - wide / 2f, label.y - 9f, wide, 18f);
                box.x = Mathf.Clamp(box.x, rect.x + 2f, rect.xMax - wide - 2f);
                box.y = Mathf.Clamp(box.y, rect.y + 2f, rect.yMax - 20f);
                Widgets.Label(box, name.Truncate(wide));
            }
        }
        return clicked;
    }

    static Rect Box(Vector2 at) => new(at.x - NodeSize / 2f, at.y - NodeSize / 2f, NodeSize, NodeSize);

    /// <summary>The ring's rim, a circle of <see cref="RimStrokes"/> short lines (Framework 0.513.1: it was a square box).</summary>
    static void Circle(Vector2 centre, float radius, Color colour)
    {
        Vector2 last = centre + new Vector2(0f, -radius);
        for (int i = 1; i <= RimStrokes; i++)
        {
            float angle = 2f * Mathf.PI * i / RimStrokes;
            Vector2 next = centre + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * radius;
            Widgets.DrawLine(last, next, colour, 1f);
            last = next;
        }
    }

    /// <summary>A line bowed towards the middle, so lines across the ring part rather than lie on one another.</summary>
    static void Curve(Vector2 from, Vector2 to, Vector2 centre, Color colour, float width)
    {
        Vector2 bend = Vector2.Lerp(centre, (from + to) / 2f, 0.35f), last = from;
        for (int i = 1; i <= Strokes; i++)
        {
            float t = i / (float)Strokes, u = 1f - t;
            Vector2 next = u * u * from + 2f * u * t * bend + t * t * to;
            Widgets.DrawLine(last, next, colour, width);
            last = next;
        }
    }
}
