using System;
using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>One notice as it is drawn: its section and that section's colour, the town that put it up, how old it is, and its words. <paramref name="Tip"/> says more under the mouse.</summary>
public readonly record struct BoardCard(string Section, Color Colour, string Town, string Age, string Words, string Tip = "");

/// <summary>
/// The towns' notice boards as cards side by side (Radio 0.590.0; docs/development/research-letters-and-payback.md, RW29). Presentation only: what is on each card is asked for as it comes into view, so
/// the words of a notice nobody scrolls to are never put together.
/// <para>Cost: the cards on the screen, some twelve to twenty of them, each a box, four labels and a button.</para>
/// </summary>
public static class BoardView
{
    /// <summary>The least a card is wide; as many as fit stand side by side.</summary>
    const float CardLeast = 340f;
    public const float CardHigh = 142f;
    const float Gap = 8f, Pad = 10f, Head = 20f, Foot = 24f;

    static readonly Color Fill = new(1f, 1f, 1f, 0.045f), Hover = new(1f, 1f, 1f, 0.03f);

    /// <summary>
    /// Draws the cards, scrolling when they do not all fit. The number of the card whose <paramref name="button"/> was pressed, or -1. Since a card's town may be one nobody here can write to,
    /// <paramref name="may"/> says which have the button.
    /// </summary>
    public static int Draw(Rect rect, int count, Func<int, BoardCard> card, string button, Func<int, bool> may, ref Vector2 scroll, string buttonTip = "")
    {
        int columns = Mathf.Max(1, Mathf.FloorToInt((rect.width - 16f + Gap) / (CardLeast + Gap))), pressed = -1;
        float wide = (rect.width - 16f - (columns - 1) * Gap) / columns;
        int rows = (count + columns - 1) / columns;
        var view = new Rect(0f, 0f, rect.width - 16f, Mathf.Max(0f, rows * (CardHigh + Gap) - Gap));
        Widgets.BeginScrollView(rect, ref scroll, view);
        int first = Mathf.Max(0, (int)(scroll.y / (CardHigh + Gap))), last = Mathf.Min(rows - 1, (int)((scroll.y + rect.height) / (CardHigh + Gap)));
        for (int i = first * columns; i < Mathf.Min(count, (last + 1) * columns); i++)
        {
            var at = new Rect(i % columns * (wide + Gap), i / columns * (CardHigh + Gap), wide, CardHigh);
            if (Card(at, card(i), button, may(i), buttonTip)) pressed = i;
        }
        Widgets.EndScrollView();
        return pressed;
    }

    static bool Card(Rect at, BoardCard card, string button, bool may, string buttonTip)
    {
        Widgets.DrawBoxSolid(at, Fill);
        if (Mouse.IsOver(at)) Widgets.DrawBoxSolid(at, Hover);
        KitRows.Edge(at, card.Colour);
        var inner = new Rect(at.x + Pad, at.y + 7f, at.width - 2f * Pad + 2f, at.height - 14f);
        KitRows.Pill(inner.x, inner.y, card.Section, card.Colour);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, KitColours.Quiet)) Widgets.Label(new Rect(inner.x + inner.width / 2f, inner.y, inner.width / 2f, Head), card.Age);
        var words = new Rect(inner.x, inner.y + Head + 3f, inner.width, inner.height - Head - Foot - 5f);
        string tip = card.Tip;
        // Most fit in Small. One with long names in it, another mod's or another language's may not: it takes the smaller letters, and what still finds no room is read under the mouse.
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
        {
            string shown = card.Words;
            if (Text.CalcHeight(shown, words.width) > words.height + 1f)
            {
                Text.Font = GameFont.Tiny;
                shown = Cut(shown, words.width, words.height + 1f);
                if (shown.Length < card.Words.Length) tip = tip.Length > 0 ? card.Words + "\n\n" + tip : card.Words;
            }
            Widgets.Label(words, shown);
        }
        var foot = new Rect(inner.x, inner.yMax - Foot + 2f, inner.width, Foot);
        float press = may ? 92f : 0f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.LowerLeft, KitColours.Quiet)) Widgets.Label(new Rect(foot.x, foot.y, foot.width - press - 6f, foot.height), card.Town.Truncate(foot.width - press - 8f));
        if (tip.Length > 0) TooltipHandler.TipRegion(new Rect(at.x, at.y, at.width, foot.y - at.y), tip);
        if (!may) return false;
        var pressAt = new Rect(foot.xMax - press, foot.y, press, foot.height);
        if (buttonTip.Length > 0) TooltipHandler.TipRegion(pressAt, buttonTip);
        return Widgets.ButtonText(pressAt, button);
    }

    /// <summary>As much of a text as fits, in whole words, with three dots where the rest was; the text itself if all of it does. Some eight measurements, and only for a text too long for its card.</summary>
    static string Cut(string text, float width, float height)
    {
        if (Text.CalcHeight(text, width) <= height) return text;
        int fits = 0, over = text.Length;
        while (over - fits > 1)
        {
            int middle = (fits + over) / 2;
            if (Text.CalcHeight(text.Substring(0, middle) + "...", width) <= height) fits = middle;
            else over = middle;
        }
        int space = text.LastIndexOf(' ', fits);
        return text.Substring(0, space > 0 ? space : fits).TrimEnd(',', ';', ':', '.') + "...";
    }
}
