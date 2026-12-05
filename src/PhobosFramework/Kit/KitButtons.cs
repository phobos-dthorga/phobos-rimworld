using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// A button that may be refused, with its reason in words beside it (Framework 0.475.0; the owner's card of 6 Dec 2026, "words beside the
/// button"): a refused button is greyed, its reason shows beside it in the caution colour, and the tooltip says it again. A screen that truly
/// has no room (a cramped row of small buttons) may use <see cref="Act"/> with the reason in the tooltip only; each such screen is named in
/// docs/development/ui-kit-2026-12-06.md with its reason.
/// </summary>
public static class KitButtons
{
    /// <summary>The gap between a button and its reason.</summary>
    public const float ReasonGap = 8f;

    /// <summary>
    /// A button at the left of <paramref name="row"/>, <paramref name="buttonWidth"/> wide, and, when <paramref name="refused"/> is given, the
    /// reason in the rest of the row. True when the player presses a button that is not refused.
    /// </summary>
    public static bool ActInRow(Rect row, float buttonWidth, string label, string? refused, string? tip = null)
    {
        var button = new Rect(row.x, row.y, Mathf.Min(buttonWidth, row.width), row.height);
        bool pressed = Act(button, label, refused, tip);
        if (refused != null && row.width > buttonWidth + ReasonGap)
            Reason(new Rect(button.xMax + ReasonGap, row.y, row.width - buttonWidth - ReasonGap, row.height), refused);
        return pressed;
    }

    /// <summary>
    /// A button alone: greyed when <paramref name="refused"/> is given, with the reason in its tooltip. For a refusal shown beside it, use
    /// <see cref="ActInRow"/>, or draw <see cref="Reason"/> where there is room.
    /// </summary>
    public static bool Act(Rect button, string label, string? refused, string? tip = null)
    {
        if (refused != null || tip != null) TooltipHandler.TipRegion(button, refused == null ? tip! : tip == null ? refused : tip + "\n\n" + refused);
        if (refused != null)
        {
            Widgets.ButtonText(button, label, active: false);
            return false;
        }
        return Widgets.ButtonText(button, label);
    }

    /// <summary>A refusal's reason in the caution colour and the tiny font, cut to its rect with the whole in the tooltip.</summary>
    public static void Reason(Rect rect, string refused)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Caution))
            Widgets.Label(rect, refused.Truncate(rect.width));
        TooltipHandler.TipRegion(rect, refused);
    }
}
