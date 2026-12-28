using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Guide;

/// <summary>
/// The D'thorga Guide (Framework 0.718.0; docs/development/in-game-guide.md): the pages at the left, grouped by the mod that ships them, with a
/// search and two marks (something of this colony's is covered here; changed since you last read it); the page at the right, opened at a
/// section when asked. A panel, so the colony can be watched while reading. A page counts as read once it is on screen.
/// </summary>
public sealed class Window_PhobosGuide : KitPanel
{
    const float ListWidth = 270f;
    const float RowHeight = 24f;
    const float Gap = 8f;
    const float Indent = 18f;
    const float MostPictureWidth = 640f;
    const float LinkHeight = 22f;
    const float CellPad = 4f;
    const float LeastColumn = 60f;
    const float RowPicture = 44f;

    /// <summary>A table as measured at a width: its picture column's width (0 for none), its columns', and its header's and rows' heights.</summary>
    sealed record TableLayout(float Width, float Picture, float[] Columns, float Header, float[] Rows);

    readonly KitScroll listScroll = new();
    readonly KitScroll pageScroll = new();
    readonly QuickSearchWidget search = new();
    readonly HashSet<string> inColony;
    readonly Dictionary<PhobosGuideBlock, (float width, float height)> heights = new();
    readonly Dictionary<PhobosGuideBlock, TableLayout> tables = new();
    readonly Dictionary<string, Texture2D?> pictures = new();
    PhobosGuideDef? page;
    string? goToSection;
    string? notice;
    bool changedWhenOpened;

    public Window_PhobosGuide(PhobosGuideDef? page, string? section, string? notice)
    {
        inColony = ModGuide.InColony();
        this.notice = notice;
        Show(page, section);
    }

    protected override string Title => "PhobosGuide_Title".Translate();
    protected override Vector2 WantedSize => new(1180f, 900f);

    void Show(PhobosGuideDef? shown, string? section)
    {
        page = shown;
        goToSection = section.NullOrEmpty() ? null : section;
        pageScroll.ToTop();
        heights.Clear();
        tables.Clear();
        if (page == null) return;
        changedWhenOpened = ModGuide.ChangedSinceRead(page);
        ModGuide.MarkRead(page);
        NotePictures(page);
    }

    /// <summary>Notes how many of the page's rows name a picture, and how many of those a loaded mod has.</summary>
    void NotePictures(PhobosGuideDef shown)
    {
        if (!Seen.Wants("framework.guide-pictures", variant: shown.page)) return;
        List<string> named = shown.sections.SelectMany(s => s.blocks).SelectMany(b => b.rows).Select(r => r.picture).Where(p => !p.NullOrEmpty()).ToList();
        if (named.Count == 0) return;
        Seen.Note("framework.guide-pictures", null, shown.LabelCap, shown.page, new[]
        {
            new KeyValuePair<string, double>("named", named.Count),
            new KeyValuePair<string, double>("shown", named.Count(p => Shown(p) != null)),
        });
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        List<PhobosGuideDef> all = ModGuide.Pages;
        if (all.Count == 0)
        {
            KitText.Empty(body, "PhobosGuide_NoPages".Translate());
            return;
        }
        var list = new Rect(body.x, body.y, ListWidth, body.height);
        DrawList(list, all);
        var right = new Rect(list.xMax + Gap * 2f, body.y, body.width - ListWidth - Gap * 2f, body.height);
        Widgets.DrawLineVertical(list.xMax + Gap, body.y, body.height);
        if (notice != null)
        {
            float used = KitText.Quiet(new Rect(right.x, right.y, right.width, 0f), notice);
            right.yMin += used + Gap;
        }
        if (page == null)
        {
            KitText.Empty(right, "PhobosGuide_ChooseAPage".Translate());
            return;
        }
        DrawPage(right, page);
    }

    // ---- The list ----

    void DrawList(Rect rect, List<PhobosGuideDef> all)
    {
        search.OnGUI(new Rect(rect.x, rect.y, rect.width, QuickSearchWidget.WidgetHeight), listScroll.ToTop);
        float top = rect.y + QuickSearchWidget.WidgetHeight + 4f;
        string wanted = search.filter.Text ?? "";
        List<PhobosGuideDef> shown = wanted.Trim().Length == 0 ? all : all.Where(p => GuideRule.Answers(wanted, ModGuide.WordsOf(p))).ToList();
        Rect view = listScroll.Begin(new Rect(rect.x, top, rect.width, rect.yMax - top));
        float y = 0f;
        if (shown.Count == 0) y = KitText.Quiet(new Rect(0f, y, view.width, 0f), "PhobosGuide_NothingFound".Translate()) + 4f;
        string? lastMod = null;
        foreach (PhobosGuideDef p in shown.OrderBy(p => p.modContentPack?.loadOrder ?? int.MaxValue).ThenBy(p => p.order))
        {
            string mod = ModGuide.ModName(p);
            if (mod != lastMod)
            {
                lastMod = mod;
                y += lastMod == null ? 0f : 4f;
                using (new TextBlock(GameFont.Tiny, TextAnchor.LowerLeft, KitColours.Quiet))
                    Widgets.Label(new Rect(0f, y, view.width, 20f), mod);
                y += 20f;
            }
            if (listScroll.InView(y, RowHeight)) DrawListRow(new Rect(0f, y, view.width, RowHeight), p);
            y += RowHeight;
        }
        listScroll.End(y);
    }

    void DrawListRow(Rect row, PhobosGuideDef p)
    {
        if (p == page) Widgets.DrawHighlightSelected(row);
        else Widgets.DrawHighlightIfMouseover(row);
        float marks = 0f;
        if (ModGuide.ChangedSinceRead(p) && p != page) marks += Mark(row, marks, KitColours.Caution, "PhobosGuide_MarkChanged".Translate());
        if (inColony.Contains(p.page)) marks += Mark(row, marks, KitColours.Good, "PhobosGuide_MarkInColony".Translate());
        var label = new Rect(row.x + 4f, row.y, row.width - 8f - marks, row.height);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            Widgets.Label(label, p.LabelCap.Truncate(label.width));
        TooltipHandler.TipRegion(row, p.description ?? "");
        if (Widgets.ButtonInvisible(row)) Show(p, null);
    }

    static float Mark(Rect row, float used, Color colour, string tip)
    {
        var at = new Rect(row.xMax - used - 16f, row.y + (row.height - 10f) / 2f, 10f, 10f);
        Widgets.DrawBoxSolid(at, colour);
        TooltipHandler.TipRegion(new Rect(at.x - 3f, row.y, 16f, row.height), tip);
        return 16f;
    }

    // ---- The page ----

    void DrawPage(Rect rect, PhobosGuideDef shown)
    {
        Rect view = pageScroll.Begin(rect);
        float width = view.width;
        float y = 0f;
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft))
            y = Label(0f, y, width, shown.LabelCap);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet))
            y = Label(0f, y, width, "PhobosGuide_ComesWith".Translate(ModGuide.ModName(shown).Named("MOD"))) + 2f;
        if (changedWhenOpened)
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, KitColours.Caution))
                y = Label(0f, y, width, "PhobosGuide_ChangedSince".Translate()) + 2f;
        Widgets.DrawLineHorizontal(0f, y + 2f, width);
        y += Gap;
        foreach (PhobosGuideSection section in shown.sections)
        {
            if (goToSection != null && (section.anchor == goToSection || section.aliases.Contains(goToSection)))
            {
                pageScroll.Position.y = y;
                goToSection = null;
            }
            if (!section.heading.NullOrEmpty())
            {
                y += Gap;
                using (new TextBlock(section.level <= 2 ? GameFont.Medium : GameFont.Small, TextAnchor.UpperLeft))
                    y = Label(0f, y, width, section.level <= 2 ? section.heading : "<b>" + section.heading + "</b>");
                if (section.level <= 2) Widgets.DrawLineHorizontal(0f, y + 1f, width);
                y += 4f;
            }
            foreach (PhobosGuideBlock block in section.blocks)
            {
                float height = Height(block, width);
                if (pageScroll.InView(y, height)) Block(block, new Rect(0f, y, width, height), draw: true);
                y += height + 6f;
            }
        }
        goToSection = null;   // a section the page no longer has: stay at the top
        pageScroll.End(y + Gap);
    }

    float Height(PhobosGuideBlock block, float width)
    {
        if (heights.TryGetValue(block, out (float width, float height) known) && Mathf.Approximately(known.width, width)) return known.height;
        float height = Block(block, new Rect(0f, 0f, width, 0f), draw: false);
        heights[block] = (width, height);
        return height;
    }

    /// <summary>Draws a block in <paramref name="rect"/> (or, with <paramref name="draw"/> false, only measures it); returns its height.</summary>
    float Block(PhobosGuideBlock block, Rect rect, bool draw)
    {
        float y = rect.y;
        switch (block.kind)
        {
            case PhobosGuideBlockKind.Text:
                y = Text(rect.x, y, rect.width, block.text, draw);
                break;
            case PhobosGuideBlockKind.Bullets:
            case PhobosGuideBlockKind.Numbered:
                y = List(rect.x, y, rect.width, block, draw);
                break;
            case PhobosGuideBlockKind.Table:
                y = Table(rect.x, y, rect.width, block, draw);
                break;
            case PhobosGuideBlockKind.Picture:
                y = Picture(rect.x, y, rect.width, block, draw);
                break;
            case PhobosGuideBlockKind.Code:
                using (new TextBlock(GameFont.Tiny))
                {
                    float height = Verse.Text.CalcHeight(block.text, rect.width - 8f) + 6f;
                    if (draw)
                    {
                        Widgets.DrawBoxSolid(new Rect(rect.x, y, rect.width, height), new Color(0f, 0f, 0f, 0.25f));
                        Widgets.Label(new Rect(rect.x + 4f, y + 3f, rect.width - 8f, height - 6f), block.text);
                    }
                    y += height;
                }
                break;
        }
        if (block.links.Count > 0) y = Links(rect.x, y + 4f, rect.width, block.links, draw);
        return y - rect.y;
    }

    static float Text(float x, float y, float width, string text, bool draw)
    {
        float height = Verse.Text.CalcHeight(text, width);
        if (draw) Widgets.Label(new Rect(x, y, width, height), text);
        return y + height;
    }

    static float List(float x, float y, float width, PhobosGuideBlock block, bool draw)
    {
        var counters = new int[4];
        foreach (PhobosGuideItem item in block.items)
        {
            int depth = Mathf.Clamp(item.depth, 0, 3);
            for (int deeper = depth + 1; deeper < counters.Length; deeper++) counters[deeper] = 0;
            counters[depth]++;
            string mark = block.kind == PhobosGuideBlockKind.Numbered && depth == 0 ? counters[depth] + "." : depth == 0 ? "•" : "◦";
            float left = x + depth * Indent;
            if (draw) Widgets.Label(new Rect(left + 2f, y, Indent + 6f, 24f), mark);
            y = Text(left + Indent + 6f, y, width - (left - x) - Indent - 6f, item.text, draw) + 2f;
        }
        return y;
    }

    float Table(float x, float y, float width, PhobosGuideBlock block, bool draw)
    {
        TableLayout layout = LayoutOf(block, width);
        if (!draw) return y + layout.Header + layout.Rows.Sum();
        if (layout.Columns.Length == 0) return y;
        Row(new Rect(x, y, width, layout.Header), layout, block.header, null, header: true, shade: false);
        y += layout.Header;
        for (int r = 0; r < block.rows.Count; r++)
        {
            var row = new Rect(x, y, width, layout.Rows[r]);
            if (pageScroll.InView(row.y, row.height)) Row(row, layout, block.rows[r].cells, Shown(block.rows[r].picture), header: false, shade: r % 2 == 1);
            y += row.height;
        }
        return y;
    }

    /// <summary>The table's widths and heights at this width, worked out once: a long table is only drawn, never measured, on the frames after.</summary>
    TableLayout LayoutOf(PhobosGuideBlock block, float width)
    {
        if (tables.TryGetValue(block, out TableLayout? known) && Mathf.Approximately(known.Width, width)) return known;
        int columns = Mathf.Max(block.header.Count, block.rows.Count == 0 ? 0 : block.rows.Max(r => r.cells.Count));
        if (columns == 0) return tables[block] = new TableLayout(width, 0f, System.Array.Empty<float>(), 0f, System.Array.Empty<float>());
        // The rows' pictures have a narrow column of their own before the words, or none where no loaded mod has a single one of them.
        float picture = block.rows.Any(r => Shown(r.picture) != null) ? RowPicture + CellPad * 2f : 0f;
        float forWords = width - picture;
        // Each column takes a share of the width by the longest words it holds, never less than LeastColumn.
        var want = new float[columns];
        IEnumerable<List<string>> lines = new[] { block.header }.Concat(block.rows.Select(r => r.cells));
        foreach (List<string> cells in lines)
            for (int c = 0; c < cells.Count && c < columns; c++)
                want[c] = Mathf.Max(want[c], Mathf.Min(320f, cells[c].Length * 7f));
        float total = want.Sum();
        var widths = want.Select(w => Mathf.Max(LeastColumn, total <= 0f ? forWords / columns : forWords * w / total)).ToArray();
        float scale = forWords / widths.Sum();
        for (int c = 0; c < columns; c++) widths[c] *= scale;
        return tables[block] = new TableLayout(width, picture, widths, RowHeightOf(widths, block.header, header: true, 0f),
            block.rows.Select(r => RowHeightOf(widths, r.cells, header: false, Shown(r.picture) == null ? 0f : RowPicture)).ToArray());
    }

    static float RowHeightOf(float[] widths, List<string> cells, bool header, float least)
    {
        float height = least;
        using (new TextBlock(GameFont.Small))
            for (int c = 0; c < widths.Length; c++)
                height = Mathf.Max(height, Verse.Text.CalcHeight(Cell(cells, c, header), widths[c] - CellPad * 2f));
        return height + CellPad;
    }

    static void Row(Rect row, TableLayout layout, List<string> cells, Texture2D? picture, bool header, bool shade)
    {
        if (header) Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.08f));
        else if (shade) Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.03f));
        if (picture != null) GUI.DrawTexture(new Rect(row.x + CellPad, row.y + (row.height - RowPicture) / 2f, RowPicture, RowPicture), picture, ScaleMode.ScaleToFit);
        float left = row.x + layout.Picture;
        // In a table with pictures, a row's words sit level with the picture's middle.
        using (new TextBlock(GameFont.Small, layout.Picture > 0f ? TextAnchor.MiddleLeft : TextAnchor.UpperLeft))
            for (int c = 0; c < layout.Columns.Length; c++)
            {
                Widgets.Label(new Rect(left + CellPad, row.y + CellPad / 2f, layout.Columns[c] - CellPad * 2f, row.height - CellPad), Cell(cells, c, header));
                left += layout.Columns[c];
            }
        if (header) Widgets.DrawLineHorizontal(row.x, row.yMax, row.width);
    }

    static string Cell(List<string> cells, int c, bool header)
    {
        string text = c < cells.Count ? cells[c] : "";
        return header && text.Length > 0 ? "<b>" + text + "</b>" : text;
    }

    /// <summary>The texture at this path, looked up once; null for no path, or one no loaded mod has.</summary>
    Texture2D? Shown(string path)
    {
        if (path.NullOrEmpty()) return null;
        if (!pictures.TryGetValue(path, out Texture2D? texture))
            pictures[path] = texture = ContentFinder<Texture2D>.Get(path, reportFailure: false);
        return texture;
    }

    float Picture(float x, float y, float width, PhobosGuideBlock block, bool draw)
    {
        if (Shown(block.picture) is not { } texture) return y;
        float shownWidth = Mathf.Min(width, MostPictureWidth, texture.width);
        float height = shownWidth * texture.height / Mathf.Max(1f, texture.width);
        if (draw)
        {
            var at = new Rect(x, y, shownWidth, height);
            GUI.DrawTexture(at, texture, ScaleMode.ScaleToFit);
            if (!block.text.NullOrEmpty()) TooltipHandler.TipRegion(at, block.text);
        }
        return y + height;
    }

    float Links(float x, float y, float width, List<PhobosGuideLink> links, bool draw)
    {
        float left = x;
        using (new TextBlock(GameFont.Tiny))
            foreach (PhobosGuideLink link in links)
            {
                string label = "PhobosGuide_LinkLabel".Translate(link.label.Named("LABEL"));
                float buttonWidth = Mathf.Min(width, Verse.Text.CalcSize(label).x + 16f);
                if (left + buttonWidth > x + width && left > x)
                {
                    left = x;
                    y += LinkHeight + 3f;
                }
                if (draw) DrawLink(new Rect(left, y, buttonWidth, LinkHeight), label, link);
                left += buttonWidth + 4f;
            }
        return y + LinkHeight;
    }

    void DrawLink(Rect rect, string label, PhobosGuideLink link)
    {
        if (!link.url.NullOrEmpty())
        {
            if (KitButtons.Act(rect, label, null, "PhobosGuide_LinkWeb".Translate(link.url.Named("URL")))) Application.OpenURL(link.url);
            return;
        }
        PhobosGuideDef? target = link.page.NullOrEmpty() ? page : ModGuide.Page(link.page);
        string? refused = target == null ? "PhobosGuide_LinkNotLoaded".Translate(link.mod.Named("MOD")).ToString() : null;
        string tip = target == null ? "" : "PhobosGuide_LinkPage".Translate(target.LabelCap.Named("PAGE")).ToString();
        if (KitButtons.Act(rect, label, refused, tip) && target != null)
        {
            if (target == page)
            {
                goToSection = link.section.NullOrEmpty() ? null : link.section;
                if (goToSection == null) pageScroll.ToTop();
            }
            else Show(target, link.section);
        }
    }

    /// <summary>A wrapped label; returns the line under it.</summary>
    static float Label(float x, float y, float width, string text)
    {
        float height = Verse.Text.CalcHeight(text, width);
        Widgets.Label(new Rect(x, y, width, height), text);
        return y + height;
    }
}
