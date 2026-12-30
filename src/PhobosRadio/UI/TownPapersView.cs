using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>One paper in the list, in words.</summary>
public sealed class TownPaperRow
{
    public string Name = "", Detail = "";
    /// <summary>A word at its end: new, or that only its front page has come; empty for neither.</summary>
    public string Mark = "";
    public bool New, Enemy;
}

/// <summary>One paper's page, in words.</summary>
public sealed class TownPaperSheet
{
    public string Paper = "", DateLine = "";
    /// <summary>The stories as printed, the front page first, and which of them is the small notice at the foot, or -1.</summary>
    public IReadOnlyList<string> Stories = new List<string>();
    public int Small = -1;
    /// <summary>That there is more than has come; what our reader misses in it; who thinks better or worse of the colony for it; and how it came. Empty for nothing to say.</summary>
    public string Only = "", Note = "", Thinks = "", Came = "";
}

/// <summary>All the papers' screen shows, in words, so that it can be drawn without a game.</summary>
public sealed class TownPapersPicture
{
    public List<TownPaperRow> Rows = new();
    public int Chosen = -1;
    public TownPaperSheet? Sheet;
}

/// <summary>What was clicked: a paper in the list, or a story of the one that is open; -1 for neither.</summary>
public readonly record struct TownPapersClick(int Row, int Story)
{
    public static readonly TownPapersClick None = new(-1, -1);
}

/// <summary>
/// Draws the towns' papers (Radio 0.617.0; docs/development/colony-gazette.md, GZ29 and GZ30): those that have come on the left, the newest first, and the chosen one's page on the right, with the
/// colony's own reader's note beneath it on the screen's dark, never on the paper. Presentation only; no game in it.
/// </summary>
public sealed class TownPapersView
{
    const float ListWidth = 280f, RowHeight = 46f, Gap = 12f, Margin = 16f;

    static Color Paper => PaperStock.ToColour(PaperRule.Typing.Paper);
    static Color Ink => PaperStock.ToColour(PaperRule.Typing.Ink);
    static Color Rule => PaperStock.ToColour(PaperRule.Typing.Edge);

    readonly KitScroll list = new(), page = new();

    public void PageToTop() => page.ToTop();

    public TownPapersClick Draw(Rect rect, TownPapersPicture papers)
    {
        if (papers.Rows.Count == 0)
        {
            KitText.Empty(rect, "PhobosPaper_None".Translate());
            return TownPapersClick.None;
        }
        int row = List(new Rect(rect.x, rect.y, ListWidth, rect.height), papers), story = -1;
        if (papers.Sheet is { } sheet)
        {
            var side = new Rect(rect.x + ListWidth + Gap, rect.y, rect.width - ListWidth - Gap, rect.height);
            float foot = Foot(side, sheet);
            story = Page(new Rect(side.x, side.y, side.width, side.height - foot), sheet);
        }
        return new TownPapersClick(row, story);
    }

    int List(Rect rect, TownPapersPicture papers)
    {
        int clicked = -1;
        Rect view = list.Begin(rect);
        float y = 0f, wide = rect.width - GenUI.ScrollBarWidth;
        for (int i = 0; i < papers.Rows.Count; i++, y += RowHeight)
        {
            if (!list.InView(y, RowHeight)) continue;
            TownPaperRow each = papers.Rows[i];
            var row = new Rect(view.x, y, wide, RowHeight - 2f);
            KitRows.Row(row, i, i == papers.Chosen);
            // An enemy's paper has a red edge, and its tooltip says so: colour never speaks alone.
            if (each.Enemy)
            {
                KitRows.Edge(row, KitColours.Bad);
                TooltipHandler.TipRegion(row, "PhobosPaper_EnemyTip".Translate());
            }
            float mark = 0f;
            if (each.Mark.Length > 0)
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, each.New ? KitColours.Planned : KitColours.Quiet))
                {
                    mark = Text.CalcSize(each.Mark).x + 8f;
                    Widgets.Label(new Rect(row.xMax - mark - 4f, y + 4f, mark, 20f), each.Mark);
                }
            KitText.Cut(new Rect(row.x + 8f, y + 1f, row.width - 14f - mark, 24f), each.Name);
            KitText.Cut(new Rect(row.x + 8f, y + 23f, row.width - 14f, 18f), each.Detail, GameFont.Tiny, KitColours.Quiet);
            if (Widgets.ButtonInvisible(row)) clicked = i;
        }
        list.End(y);
        return clicked;
    }

    int Page(Rect rect, TownPaperSheet sheet)
    {
        int clicked = -1;
        Widgets.DrawBoxSolid(rect, Paper);
        Rect inner = rect.ContractedBy(Margin);
        Rect view = page.Begin(inner);
        float y = 0f, wide = inner.width - GenUI.ScrollBarWidth;
        using (new TextBlock(Ink))
        {
            y += Text_(sheet.Paper, y, wide, GameFont.Medium, TextAnchor.UpperCenter) + 2f;
            y += Text_(sheet.DateLine, y, wide, GameFont.Tiny, TextAnchor.UpperCenter) + 6f;
            Widgets.DrawBoxSolid(new Rect(0f, y, wide, 2f), Rule);
            y += 10f;
            for (int i = 0; i < sheet.Stories.Count; i++)
            {
                if (i == sheet.Small || i == 1)
                {
                    Widgets.DrawBoxSolid(new Rect(0f, y, wide, 1f), Rule);
                    y += 8f;
                }
                float high = Text_(sheet.Stories[i], y, wide, i == 0 ? GameFont.Medium : i == sheet.Small ? GameFont.Tiny : GameFont.Small, TextAnchor.UpperLeft);
                if (Widgets.ButtonInvisible(new Rect(0f, y, wide, high), doMouseoverSound: false)) clicked = i;
                y += high + (i == 0 ? 12f : 8f);
            }
            if (sheet.Only.Length > 0)
            {
                Widgets.DrawBoxSolid(new Rect(0f, y, wide, 1f), Rule);
                y += 8f;
                y += Text_(sheet.Only, y, wide, GameFont.Tiny, TextAnchor.UpperLeft) + 6f;
            }
        }
        page.End(y);
        return clicked;
    }

    static float Text_(string words, float y, float wide, GameFont font, TextAnchor anchor)
    {
        using (new TextBlock(font, anchor))
        {
            float high = Text.CalcHeight(words, wide);
            Widgets.Label(new Rect(0f, y, wide, high), words);
            return high;
        }
    }

    /// <summary>Under the page, in our own hand: what is missing, who thinks what of it, and how it came. Returns its height.</summary>
    static float Foot(Rect side, TownPaperSheet sheet)
    {
        var lines = new List<(string Words, Color Colour)>();
        if (sheet.Note.Length > 0) lines.Add((sheet.Note, KitColours.Caution));
        if (sheet.Thinks.Length > 0) lines.Add((sheet.Thinks, Color.white));
        if (sheet.Came.Length > 0) lines.Add((sheet.Came, KitColours.Quiet));
        float high = 8f;
        foreach ((string words, Color _) in lines) high += HeightOf(words, side.width) + 2f;
        float y = side.yMax - high + 8f;
        foreach ((string words, Color colour) in lines)
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, colour))
            {
                float each = HeightOf(words, side.width);
                Widgets.Label(new Rect(side.x, y, side.width, each), words);
                y += each + 2f;
            }
        return high;
    }

    static float HeightOf(string words, float wide)
    {
        using (new TextBlock(GameFont.Small)) return Text.CalcHeight(words, wide);
    }
}
