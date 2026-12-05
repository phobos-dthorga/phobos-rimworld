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
