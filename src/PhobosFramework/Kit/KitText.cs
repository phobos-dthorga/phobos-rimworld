using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The kit's lines of text (Framework 0.475.0; docs/development/ui-kit-2026-12-06.md): a screen's title, a "nothing here" line and a quiet
/// line, each in one look. Each sets the font, anchor and colour it needs and puts them back, so nothing it draws leaks into what follows.
/// </summary>
public static class KitText
{
    /// <summary>How tall a screen's title line is (the census found 34, 35 and 36).</summary>
    public const float TitleHeight = 35f;
    /// <summary>The space between the title line and what is under it.</summary>
    public const float TitleGap = 6f;
    /// <summary>How much room the title leaves at its right for the window's close X.</summary>
    public const float CloseXRoom = 30f;

    /// <summary>
    /// A screen's title in the medium font across the top of <paramref name="rect"/>, leaving <paramref name="rightReserve"/> at its right
    /// for the caller's own buttons. Returns the rect under it.
    /// </summary>
    public static Rect Title(Rect rect, string title, float rightReserve = 0f)
    {
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleLeft))
            Widgets.Label(new Rect(rect.x, rect.y, rect.width - rightReserve, TitleHeight), title.Truncate(rect.width - rightReserve));
        return new Rect(rect.x, rect.y + TitleHeight + TitleGap, rect.width, rect.height - TitleHeight - TitleGap);
    }

    /// <summary>The line a list or a screen shows when it has nothing to show, in the dimmed grey. Returns its height.</summary>
    public static float Empty(Rect rect, string text)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, KitColours.Dim))
        {
            float height = Text.CalcHeight(text, rect.width - 8f);
            Widgets.Label(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, height), text);
            return height + 8f;
        }
    }

    /// <summary>
    /// How tall a <see cref="Spread"/> line of these three labels is across <paramref name="width"/>: one line when they fit side by side,
    /// two when the middle one goes under the ends (Framework 0.689.1). Call it before laying out what sits above, so the room is kept.
    /// </summary>
    public static float SpreadHeight(float width, string? left, string? middle, string? right, GameFont font = GameFont.Tiny)
    {
        using (new TextBlock(font))
            return SpreadLayout(width, left, middle, right).Lines * Text.LineHeight;
    }

    /// <summary>
    /// Three labels across the top of <paramref name="rect"/>, one at its left, one in its middle and one at its right, which never run
    /// into each other (Framework 0.689.1; Phobos.Framework.Rules.SpreadRule sets them out): one line when they fit, else the middle one on
    /// a second line under the ends. A label cut short for room shows its full text as a tooltip. Returns the height used.
    /// </summary>
    public static float Spread(Rect rect, string? left, string? middle, string? right, Color colour, GameFont font = GameFont.Tiny)
    {
        using (new TextBlock(font, TextAnchor.UpperLeft, colour))
        {
            float line = Text.LineHeight;
            SpreadRule.Layout layout = SpreadLayout(rect.width, left, middle, right);
            SpreadOne(rect, line, layout.Left, left, TextAnchor.UpperLeft);
            SpreadOne(rect, line, layout.Middle, middle, TextAnchor.UpperCenter);
            SpreadOne(rect, line, layout.Right, right, TextAnchor.UpperRight);
            return layout.Lines * line;
        }
    }

    static SpreadRule.Layout SpreadLayout(float width, string? left, string? middle, string? right) =>
        SpreadRule.For(width, SpreadWidth(left), SpreadWidth(middle), SpreadWidth(right));

    // A pixel more than the text measures, as the game's labels wrap a word that fills its rect exactly.
    static float SpreadWidth(string? text) => string.IsNullOrEmpty(text) ? 0f : Text.CalcSize(text).x + 1f;

    static void SpreadOne(Rect rect, float line, SpreadRule.Place place, string? text, TextAnchor anchor)
    {
        if (string.IsNullOrEmpty(text) || place.Width <= 0f) return;
        var at = new Rect(rect.x + place.X, rect.y + place.Line * line, place.Width, line);
        Text.Anchor = anchor;
        Widgets.Label(at, place.Cut ? text!.Truncate(place.Width) : text);
        if (place.Cut) TooltipHandler.TipRegion(at, text);
    }

    /// <summary>
    /// One line in a rect, cut short with an ellipsis where it is too long, and then its whole text a tooltip (Framework 0.910.0), so nothing is
    /// lost to a narrow column. <paramref name="tip"/> false for a caller whose own tooltip says it whole. Promised from Framework 0.910.0.
    /// </summary>
    public static void Cut(Rect rect, string text, GameFont font = GameFont.Small, Color? colour = null, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, bool tip = true)
    {
        using (new TextBlock(font, anchor, colour ?? Color.white))
        {
            bool cut;
            string shown;
            if (bold) shown = KitRows.Bold(text, rect.width, out cut);
            else
            {
                shown = text.Truncate(rect.width);
                cut = shown.Length != text.Length;
            }
            Widgets.Label(rect, shown);
            if (cut && tip) TooltipHandler.TipRegion(rect, text);
        }
    }

    /// <summary>A secondary line in the quiet grey and the small font, wrapped to the width given. Returns its height.</summary>
    public static float Quiet(Rect rect, string text, GameFont font = GameFont.Small)
    {
        using (new TextBlock(font, TextAnchor.UpperLeft, KitColours.Quiet))
        {
            float height = Text.CalcHeight(text, rect.width);
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, height), text);
            return height;
        }
    }
}
