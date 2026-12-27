using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The pieces a list in a Phobos tab is drawn from (Framework 0.393.0, first for the radio station's Log tab): a section bar with an icon and
/// a count, an outlined pill and a filled tag for short words, a coloured edge marking a row's kind, a segmented meter, a thin progress bar,
/// and a framed plaque; since 0.394.0 a set of toggles and a figure tile. The UI kit's since Framework 0.475.0 (first as PhobosRows), with
/// the one row look: faint alternate shading, the selection over it, the mouse's hover over that. Presentation only, on the game's own
/// widgets and fonts; callers pass what to show and handle any click themselves.
/// </summary>
public static class KitRows
{
    public const float SectionHeight = 26f;
    public const float IconSize = 18f;
    public const float EdgeWidth = 3f;
    public const float PillHeight = 16f;

    static readonly Color SectionFill = new(1f, 1f, 1f, 0.05f);
    static readonly Color SectionRule = new(0.36f, 0.39f, 0.42f);
    static readonly Color BadgeFill = new(0.23f, 0.26f, 0.30f);
    static readonly Color TagFill = new(0.18f, 0.21f, 0.24f);
    static readonly Color TagInk = new(0.81f, 0.84f, 0.86f);
    static readonly Color BarBack = new(0.17f, 0.19f, 0.21f);

    /// <summary>A section's heading across the width at <paramref name="y"/>: its icon, its label and, at the right, a count in a badge. Returns
    /// the y below it. Room is left at the right of the bar for <paramref name="rightReserve"/> pixels of the caller's own (a button).</summary>
    public static float SectionBar(float y, float width, Texture2D? icon, string label, string? count = null, float rightReserve = 0f) =>
        SectionBar(new Rect(0f, y, width, SectionHeight), icon, label, count, rightReserve);

    /// <summary>The same anywhere on the screen, for headings side by side (Framework 0.910.0): the bar fills the top of <paramref name="at"/>, at its
    /// own height. Promised from Framework 0.910.0.</summary>
    public static float SectionBar(Rect at, Texture2D? icon, string label, string? count = null, float rightReserve = 0f)
    {
        float y = at.y, width = at.width;
        var rect = new Rect(at.x, y, width, SectionHeight);
        Widgets.DrawBoxSolid(rect, SectionFill);
        Widgets.DrawBoxSolid(new Rect(at.x, rect.yMax - 1f, width, 1f), SectionRule);
        float x = at.x + 6f;
        if (icon != null)
        {
            GUI.DrawTexture(new Rect(x, y + (SectionHeight - IconSize) / 2f, IconSize, IconSize), icon, ScaleMode.ScaleToFit);
            x += IconSize + 6f;
        }
        float badge = 0f;
        if (count != null)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter))
            {
                badge = Text.CalcSize(count).x + 12f;
                var box = new Rect(rect.xMax - badge - 4f, y + (SectionHeight - PillHeight) / 2f, badge, PillHeight);
                Widgets.DrawBoxSolid(box, BadgeFill);
                Widgets.Label(box, count);
            }
        }
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            // Framework 0.689.1: a label too long for the bar is cut to fit, its whole text a tooltip; it used to wrap onto a second line
            // the bar has no room for, and lose its first.
            var words = new Rect(x, y, rect.xMax - x - badge - rightReserve - 10f, SectionHeight);
            string shown = Bold(label, words.width, out bool cut);
            Widgets.Label(words, shown);
            if (cut) TooltipHandler.TipRegion(words, label);
        }
        return rect.yMax + 4f;
    }

    /// <summary><paramref name="label"/> in bold, cut short with an ellipsis where it is wider than <paramref name="room"/> in the font set
    /// now. Measured bold, as bold text is wider than the game's own cutting allows for.</summary>
    internal static string Bold(string label, float room, out bool cut)
    {
        // Measured once per label, width and font, not every frame; a cache, never saved, emptied when it grows past BoldCacheMost.
        var key = (label, Mathf.Round(room), Text.Font);
        if (BoldCache.TryGetValue(key, out (string Shown, bool Cut) known))
        {
            cut = known.Cut;
            return known.Shown;
        }
        if (BoldCache.Count >= BoldCacheMost) BoldCache.Clear();
        string shown = BoldUncached(label, room, out cut);
        BoldCache[key] = (shown, cut);
        return shown;
    }

    const int BoldCacheMost = 1000;
    static readonly System.Collections.Generic.Dictionary<(string, float, GameFont), (string Shown, bool Cut)> BoldCache = new();

    static string BoldUncached(string label, float room, out bool cut)
    {
        string whole = "<b>" + label + "</b>";
        cut = room > 0f && Text.CalcSize(whole).x > room;
        if (!cut) return whole;
        // A label with markup of its own is left to the game's own cutting, without the bold, so this never splits one of its tags.
        if (label.IndexOf('<') >= 0) return label.Truncate(room);
        // The longest start that fits with its ellipsis, found by halving.
        int fits = 0, over = label.Length;
        while (over - fits > 1)
        {
            int mid = (fits + over) / 2;
            if (Text.CalcSize("<b>" + label.Substring(0, mid).TrimEnd() + "...</b>").x <= room) fits = mid;
            else over = mid;
        }
        return "<b>" + label.Substring(0, fits).TrimEnd() + "...</b>";
    }

    static readonly Color AlternateFill = new(1f, 1f, 1f, 0.035f);

    /// <summary>
    /// The one row look (the owner's card of 6 Dec 2026, "one look"): every other row faintly shaded, a selected row lit over that, and the
    /// row under the mouse lit over that. Draw it first, then the row's contents.
    /// </summary>
    public static void Row(Rect row, int index, bool selected = false)
    {
        if (index % 2 == 1) Widgets.DrawBoxSolid(row, AlternateFill);
        if (selected) Widgets.DrawHighlightSelected(row);
        Widgets.DrawHighlightIfMouseover(row);
    }

    /// <summary>Whether a row at <paramref name="y"/> in a scroll view shows at all: rows out of view are skipped, not drawn.</summary>
    public static bool InView(float y, float height, Vector2 scroll, float viewHeight) => y + height >= scroll.y && y <= scroll.y + viewHeight;

    /// <summary>An outlined pill of tiny text in a colour at (x, y). Returns its width.</summary>
    public static float Pill(float x, float y, string text, Color colour)
    {
        float width;
        using (new TextBlock(GameFont.Tiny)) width = Text.CalcSize(text).x + 10f;
        Pill(new Rect(x, y, width, PillHeight), text, colour);
        return width;
    }

    /// <summary>The same in a box the caller has measured already (Framework 0.464.0): a list that keeps its rows' widths asks the text's size once, not every frame.</summary>
    public static void Pill(Rect rect, string text, Color colour)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, colour))
        {
            GUI.color = colour;
            Widgets.DrawBox(rect);
            Widgets.Label(rect, text);
        }
    }

    /// <summary>A small filled tag of tiny text at (x, y). Returns its width.</summary>
    public static float Tag(float x, float y, string text)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, TagInk))
        {
            float width = Text.CalcSize(text).x + 8f;
            var rect = new Rect(x, y, width, PillHeight);
            Widgets.DrawBoxSolid(rect, TagFill);
            Widgets.Label(rect, text);
            return width;
        }
    }

    /// <summary>A row's kind as a coloured edge down its left side.</summary>
    public static void Edge(Rect row, Color colour) => Widgets.DrawBoxSolid(new Rect(row.x, row.y, EdgeWidth, row.height), colour);

    /// <summary>
    /// A segmented meter, bars rising left to right as a signal meter's do: <paramref name="lit"/> of <paramref name="segments"/> lit, those
    /// from <paramref name="warnFrom"/> on in the warning colour.
    /// </summary>
    public static void SegmentMeter(Rect rect, int lit, int segments, int warnFrom, Color on, Color warn, Color off)
    {
        if (segments <= 0) return;
        float gap = 1f;
        float barWidth = Mathf.Max(1f, (rect.width - gap * (segments - 1)) / segments);
        for (int i = 0; i < segments; i++)
        {
            float height = rect.height * (0.35f + 0.65f * (i + 1) / segments);
            var bar = new Rect(rect.x + i * (barWidth + gap), rect.yMax - height, barWidth, height);
            Widgets.DrawBoxSolid(bar, i >= lit ? off : i >= warnFrom ? warn : on);
        }
    }

    /// <summary>A thin progress bar filled to a share.</summary>
    public static void ThinBar(Rect rect, float share, Color colour)
    {
        Widgets.DrawBoxSolid(rect, BarBack);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(share), rect.height), colour);
    }

    static readonly Color ToggleLitFill = new(1f, 1f, 1f, 0.12f);
    static readonly Color ToggleEdge = new(1f, 1f, 1f, 0.25f);
    static readonly Color ToggleLitEdge = new(0.85f, 0.68f, 0.23f);
    static readonly Color TileFill = new(0f, 0f, 0f, 0.25f);
    static readonly Color TileLabel = new(0.62f, 0.64f, 0.66f);

    /// <summary>
    /// One button of a set of toggles, lit while its choice is the one shown (Framework 0.394.0; first the radio Log tab's view and the link
    /// sheet's depth). True when the player picks it; a lit one does nothing when pressed again.
    /// </summary>
    public static bool Toggle(Rect rect, string label, bool lit, string? tip = null)
    {
        if (lit) Widgets.DrawBoxSolid(rect, ToggleLitFill);
        Widgets.DrawHighlightIfMouseover(rect);
        GUI.color = lit ? ToggleLitEdge : ToggleEdge;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, lit ? Color.white : TileLabel))
            Widgets.Label(rect, label);
        if (tip != null) TooltipHandler.TipRegion(rect, tip);
        return !lit && Widgets.ButtonInvisible(rect);
    }

    /// <summary>A button of a set of toggles that cannot be chosen yet (Framework 0.677.0): drawn faint, pressing does nothing, and its tip says why.</summary>
    public static void Unusable(Rect rect, string label, string why)
    {
        GUI.color = UnusableEdge;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, UnusableLabel)) Widgets.Label(rect, label);
        TooltipHandler.TipRegion(rect, why);
    }

    static readonly Color UnusableEdge = new(1f, 1f, 1f, 0.1f);
    static readonly Color UnusableLabel = new(0.62f, 0.64f, 0.66f, 0.45f);

    /// <summary>One button that is on or off by itself, lit while on (Framework 0.426.0). True when the player presses it, either way.</summary>
    public static bool Switch(Rect rect, string label, bool on, string? tip = null) => Toggle(rect, label, on, tip) || (on && Widgets.ButtonInvisible(rect));

    /// <summary>A figure in a small dark tile, its label in tiny capitals above it (Framework 0.394.0): the link sheet's margin, distance and
    /// the like. Each is one line (Framework 0.910.0: a long one used to wrap over the other): one too long for the tile is cut, and the tile's
    /// tooltip then starts with both in full.</summary>
    public static void Tile(Rect rect, string label, string value, Color valueColour, string? tip = null)
    {
        Widgets.DrawBoxSolid(rect, TileFill);
        float room = rect.width - 10f;
        bool cut;
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, TileLabel))
        {
            string capitals = label.ToUpperInvariant(), shown = capitals.Truncate(room);
            cut = shown.Length != capitals.Length;
            Widgets.Label(new Rect(rect.x + 6f, rect.y + 2f, room, 16f), shown);
        }
        if (value.Length > 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.LowerLeft, valueColour))
            {
                string shown = Bold(value, room, out bool valueCut);
                Widgets.Label(new Rect(rect.x + 6f, rect.y, room, rect.height - 2f), shown);
                cut |= valueCut;
            }
        }
        if (cut) TooltipHandler.TipRegion(rect, label + ": " + value + (tip == null ? "" : "\n\n" + tip));
        else if (tip != null) TooltipHandler.TipRegion(rect, tip);
    }

    /// <summary>
    /// A figure tile that shows what its figure would become (Framework 0.910.0): "250 → 500" in the planned colour where both fit, else the new
    /// one alone. The tooltip says both. Promised from Framework 0.910.0.
    /// </summary>
    public static void Tile(Rect rect, string label, string value, string next, Color valueColour, string? tip = null)
    {
        if (next == value)
        {
            Tile(rect, label, value, valueColour, tip);
            return;
        }
        string both = "PhobosKit_TileNext".Translate(value.Named("NOW"), next.Named("NEXT")).Resolve();
        bool fits;
        using (new TextBlock(GameFont.Small)) fits = Text.CalcSize("<b>" + both + "</b>").x <= rect.width - 10f;
        Tile(rect, label, fits ? both : "PhobosKit_TileNextAlone".Translate(next.Named("NEXT")).Resolve(), KitColours.Planned, both + (tip == null ? "" : "\n\n" + tip));
        Edge(rect, KitColours.Planned);
    }

    /// <summary>A framed plaque, as a certificate hangs: a double frame in <paramref name="frame"/>, an icon and a label in <paramref name="ink"/>.</summary>
    public static void Plaque(Rect rect, Texture2D? icon, string label, Color frame, Color fill, Color ink)
    {
        Widgets.DrawBoxSolid(rect, fill);
        GUI.color = frame;
        Widgets.DrawBox(rect, 2);
        Widgets.DrawBox(rect.ContractedBy(4f));
        GUI.color = Color.white;
        float x = rect.x + 8f;
        if (icon != null)
        {
            GUI.DrawTexture(new Rect(x, rect.y + (rect.height - 22f) / 2f, 22f, 22f), icon, ScaleMode.ScaleToFit);
            x += 28f;
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, ink))
        {
            Widgets.Label(new Rect(x, rect.y + 4f, rect.xMax - x - 8f, rect.height - 8f), label);
        }
    }
}
