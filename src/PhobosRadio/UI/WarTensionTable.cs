using System.Collections.Generic;
using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>One pair's row in the tensions table, ready to draw: its words, its figures with their colours, its standing, and a line under it where there is one.</summary>
public sealed class WarTensionRow
{
    public string Names = "", Tip = "";
    public readonly List<(string Text, Color Colour)> Cells = new();
    public (string Word, string Tip, Color Colour) Standing;
    /// <summary>A line under the row (Radio 0.584.0, WM12): what holds the other side back from a war with the colony, or no longer does.</summary>
    public (string Words, string Tip, Color Colour)? Line;
}

/// <summary>
/// The table of tensions between neighbours (Radio 0.584.0, split from its window so that it can be drawn without a game): a heading for each part, then a row
/// for each pair and, under some, one line. Presentation only.
/// </summary>
public sealed class WarTensionTable
{
    public const float NameWidth = 270f, StandingWidth = 80f;
    const float Row = 26f, Head = 28f, LineRow = 22f, LineIndent = 18f;

    readonly KitScroll scroll = new();
    readonly IReadOnlyList<(string Label, string Tip)> columns;
    readonly (string Label, string Tip) standing;
    readonly string pairs;

    public WarTensionTable(string pairs, IReadOnlyList<(string Label, string Tip)> columns, (string Label, string Tip) standing) =>
        (this.pairs, this.columns, this.standing) = (pairs, columns, standing);

    public void Draw(Rect rect, IReadOnlyList<WarTensionRow> rows)
    {
        float cell = (rect.width - NameWidth - StandingWidth - 20f) / columns.Count, standingX = NameWidth + columns.Count * cell, y = rect.y;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            Widgets.Label(new Rect(rect.x, y, NameWidth, Head), pairs);
            for (int c = 0; c < columns.Count; c++) Heading(new Rect(rect.x + NameWidth + c * cell, y, cell, Head), columns[c]);
            Heading(new Rect(rect.x + standingX, y, StandingWidth, Head), standing);
        }
        y += Head;
        Widgets.DrawLineHorizontal(rect.x, y, rect.width);
        Rect view = scroll.Begin(new Rect(rect.x, y + 2f, rect.width, rect.yMax - y - 2f));
        float top = 0f;
        for (int i = 0; i < rows.Count; i++)
        {
            WarTensionRow row = rows[i];
            float height = Row + (row.Line == null ? 0f : LineRow);
            if (scroll.InView(top, height)) One(row, new Rect(0f, top, view.width, height), i % 2 == 1, cell, standingX);
            top += height;
        }
        scroll.End(top);
    }

    static void Heading(Rect rect, (string Label, string Tip) column)
    {
        Widgets.Label(rect, column.Label);
        TooltipHandler.TipRegion(rect, column.Tip);
    }

    static void One(WarTensionRow row, Rect rect, bool shaded, float cell, float standingX)
    {
        if (shaded) Widgets.DrawLightHighlight(rect);
        if (Mouse.IsOver(rect)) Widgets.DrawHighlight(rect);
        TooltipHandler.TipRegion(new Rect(rect.x, rect.y, rect.width, Row), row.Tip);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            Widgets.Label(new Rect(4f, rect.y, NameWidth - 8f, Row), row.Names.Truncate(NameWidth - 8f));
            for (int c = 0; c < row.Cells.Count; c++)
                using (new TextBlock(row.Cells[c].Colour)) Widgets.Label(new Rect(NameWidth + c * cell, rect.y, cell, Row), row.Cells[c].Text);
            var standingCell = new Rect(standingX, rect.y, StandingWidth, Row);
            using (new TextBlock(row.Standing.Colour)) Widgets.Label(standingCell, row.Standing.Word);
            TooltipHandler.TipRegion(standingCell, row.Standing.Tip);
            if (row.Line is not { } line) return;
            var lineRect = new Rect(LineIndent, rect.y + Row - 2f, rect.width - LineIndent - 4f, LineRow);
            using (new TextBlock(line.Colour)) Widgets.Label(lineRect, line.Words.Truncate(lineRect.width));
            TooltipHandler.TipRegion(lineRect, line.Tip);
        }
    }
}
