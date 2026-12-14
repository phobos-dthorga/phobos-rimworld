using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>A small coloured word beside a choice's title: "recommended", a risk, "needs a restart".</summary>
public readonly record struct KitMark(string Text, Color Colour);

/// <summary>
/// Choosing one of a few answers (Framework, round two of the setup wizard, 10 Dec 2026): a card per answer, with its title, its marks and a
/// line or two saying what it means, lit while chosen; or, for short answers with nothing to explain, a strip of toggles that wraps onto more
/// lines as it needs. The game's own radio button marks the card chosen. Presentation only: the caller changes what is chosen.
/// </summary>
public static class KitChoice
{
    const float Pad = 8f;
    const float RadioSize = 24f;
    const float TitleHeight = 24f;
    const float MarkGap = 6f;
    const float StripRowHeight = 28f;
    const float StripGap = 6f;
    const float StripMinWidth = 70f;

    static readonly Color CardFill = new(1f, 1f, 1f, 0.03f);
    static readonly Color ChosenFill = new(1f, 1f, 1f, 0.09f);
    static readonly Color CardEdge = new(1f, 1f, 1f, 0.18f);
    static readonly Color ChosenEdge = new(0.85f, 0.68f, 0.23f);

    static float TextWidth(float width) => width - Pad * 3f - RadioSize;

    /// <summary>How tall a card is at <paramref name="width"/> with this text.</summary>
    public static float HeightOf(float width, string? text)
    {
        float textHeight = 0f;
        if (!text.NullOrEmpty())
        {
            using (new TextBlock(GameFont.Small)) textHeight = Text.CalcHeight(text, TextWidth(width)) + 2f;
        }
        return Pad * 2f + TitleHeight + textHeight;
    }

    /// <summary>
    /// One answer as a card in <paramref name="rect"/> (as tall as <see cref="HeightOf"/>): the radio button, the title with its marks at the
    /// right, and the text under it. True when the player picks it; a chosen card does nothing when pressed again. With
    /// <paramref name="refused"/> (Framework 0.682.0) it is greyed and cannot be picked, and the reason is in its tooltip, as a refused
    /// button's is.
    /// </summary>
    public static bool Card(Rect rect, string title, string? text, bool chosen, IReadOnlyList<KitMark>? marks = null, string? tip = null,
        string? refused = null)
    {
        Widgets.DrawBoxSolid(rect, chosen ? ChosenFill : CardFill);
        if (refused == null) Widgets.DrawHighlightIfMouseover(rect);
        GUI.color = chosen ? ChosenEdge : CardEdge;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
        Widgets.RadioButton(new Vector2(rect.x + Pad, rect.y + Pad), chosen);
        float x = rect.x + Pad * 2f + RadioSize;
        float right = rect.xMax - Pad;
        if (marks != null)
        {
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                float width;
                using (new TextBlock(GameFont.Tiny)) width = Text.CalcSize(marks[i].Text).x + 10f;
                right -= width;
                KitRows.Pill(new Rect(right, rect.y + Pad + (TitleHeight - KitRows.PillHeight) / 2f, width, KitRows.PillHeight), marks[i].Text, marks[i].Colour);
                right -= MarkGap;
            }
        }
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            Widgets.Label(new Rect(x, rect.y + Pad, right - x, TitleHeight), ("<b>" + title + "</b>").Truncate(right - x));
        if (!text.NullOrEmpty())
            KitText.Quiet(new Rect(x, rect.y + Pad + TitleHeight, TextWidth(rect.width), rect.height - Pad * 2f - TitleHeight), text!);
        if (refused != null) Widgets.DrawBoxSolid(rect, RefusedVeil);
        if (tip != null || refused != null) TooltipHandler.TipRegion(rect, refused == null ? tip! : tip == null ? refused : tip + "\n\n" + refused);
        return refused == null && !chosen && Widgets.ButtonInvisible(rect);
    }

    /// <summary>What covers a refused card: it reads as greyed, as the game greys a button it will not press.</summary>
    static readonly Color RefusedVeil = new(0.08f, 0.08f, 0.08f, 0.55f);

    static float ToggleWidth(string label)
    {
        using (new TextBlock(GameFont.Tiny)) return Mathf.Max(StripMinWidth, Text.CalcSize(label).x + 24f);
    }

    /// <summary>How tall a strip of these labels is at <paramref name="width"/>.</summary>
    public static float StripHeight(float width, IReadOnlyList<string> labels)
    {
        int lines = 1;
        float x = 0f;
        foreach (string label in labels)
        {
            float wide = ToggleWidth(label);
            if (x > 0f && x + wide > width)
            {
                lines++;
                x = 0f;
            }
            x += wide + StripGap;
        }
        return lines * StripRowHeight + (lines - 1) * StripGap;
    }

    /// <summary>
    /// Short answers as a strip of toggles in <paramref name="rect"/> (as tall as <see cref="StripHeight"/>), <paramref name="chosen"/> lit
    /// (-1 for none). Returns the answer picked, or -1.
    /// </summary>
    public static int Strip(Rect rect, IReadOnlyList<string> labels, int chosen, IReadOnlyList<string?>? tips = null)
    {
        int picked = -1;
        float x = rect.x;
        float y = rect.y;
        for (int i = 0; i < labels.Count; i++)
        {
            float wide = Mathf.Min(ToggleWidth(labels[i]), rect.width);
            if (x > rect.x && x + wide > rect.xMax)
            {
                x = rect.x;
                y += StripRowHeight + StripGap;
            }
            if (KitRows.Toggle(new Rect(x, y, wide, StripRowHeight), labels[i], i == chosen, tips != null && i < tips.Count ? tips[i] : null)) picked = i;
            x += wide + StripGap;
        }
        return picked;
    }
}
