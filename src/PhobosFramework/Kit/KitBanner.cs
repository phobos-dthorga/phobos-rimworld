using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// How a thing stands, in one sentence across a screen (Framework 0.910.0): a lamp's mark (<see cref="KitLamps"/>, so it is told by its shape
/// too), the words, and its colour behind them. The words are never cut: ask <see cref="HeightOf"/> for the room. Presentation only. Promised
/// from Framework 0.910.0.
/// </summary>
public static class KitBanner
{
    /// <summary>The least height a banner takes.</summary>
    public const float LeastHeight = 30f;
    const float MarkSize = 14f, Inset = 10f;
    const float FillShare = 0.13f;

    static float WordsWidth(float width) => width - Inset * 2f - MarkSize - 8f;

    /// <summary>How tall the banner is across <paramref name="width"/>.</summary>
    public static float HeightOf(string words, float width)
    {
        using (new TextBlock(GameFont.Small)) return Mathf.Max(LeastHeight, Text.CalcHeight(words, WordsWidth(width)) + 8f);
    }

    /// <summary>Draws the banner filling <paramref name="rect"/>.</summary>
    public static void Draw(Rect rect, KitLampState state, string words)
    {
        Color colour = KitLamps.ColourOf(state);
        Widgets.DrawBoxSolid(rect, new Color(colour.r, colour.g, colour.b, FillShare));
        KitRows.Edge(rect, colour);
        KitLamps.Mark(new Rect(rect.x + Inset, rect.y + (rect.height - MarkSize) / 2f, MarkSize, MarkSize), state);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            Widgets.Label(new Rect(rect.x + Inset + MarkSize + 8f, rect.y, WordsWidth(rect.width), rect.height), words);
    }
}
