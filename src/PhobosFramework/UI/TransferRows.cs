using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Interface;

/// <summary>
/// Rows of goods with the game's own count box and arrows, as the trade window has them: shared by the depot window, the townsfolk's cargo
/// window (Framework 0.404.0; the depot window's own before) and the window for ordering goods from a town (Framework 0.551.0, moved here from
/// the vehicles for it; docs/development/mail-and-data-connections.md, MD17). Drawing only.
/// </summary>
public static class TransferRows
{
    public const float RowHeight = 30f;
    public const float HeaderHeight = 28f;
    const float CountWidth = 240f;
    /// <summary>The width of the optional column between the count held and the count box (a price).</summary>
    const float ExtraWidth = 90f;

    /// <summary>The game's grouping: like goods on one row.</summary>
    public static void Add(List<TransferableOneWay> list, Thing thing)
    {
        TransferableOneWay? same = TransferableUtility.TransferableMatching(thing, list, TransferAsOneMode.Normal);
        if (same == null)
        {
            same = new TransferableOneWay();
            list.Add(same);
        }
        same.things.Add(thing);
    }

    /// <summary>A heading with its line; returns where what is below it starts.</summary>
    public static float Section(float y, float width, string label)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.LowerLeft)) Widgets.Label(new Rect(0f, y, width, HeaderHeight), label);
        Widgets.DrawLineHorizontal(0f, y + HeaderHeight, width);
        return y + HeaderHeight + 4f;
    }

    /// <summary>
    /// The goods by name, or the line that says there are none; returns where what is below them starts. <paramref name="extra"/>, where given,
    /// fills a column before the count box (a price for one).
    /// </summary>
    public static float Draw(float y, float width, List<TransferableOneWay> items, string empty, Func<TransferableOneWay, string>? extra = null)
    {
        if (items.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, ColoredText.SubtleGrayColor)) Widgets.Label(new Rect(4f, y, width, RowHeight), empty);
            return y + RowHeight;
        }
        float extraWidth = extra == null ? 0f : ExtraWidth;
        float nameWidth = width - CountWidth - 100f - extraWidth;
        int index = 0;
        foreach (TransferableOneWay item in items.OrderBy(t => t.Label))
        {
            var row = new Rect(0f, y, width, RowHeight);
            if (index % 2 == 1) Widgets.DrawLightHighlight(row);
            Widgets.ThingIcon(new Rect(row.x + 2f, row.y + 3f, 24f, 24f), item.AnyThing);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            {
                var name = new Rect(row.x + 32f, row.y, nameWidth, row.height);
                Widgets.Label(name, item.LabelCap.Truncate(name.width));
                Widgets.Label(new Rect(row.xMax - CountWidth - extraWidth - 64f, row.y, 60f, row.height), item.MaxCount.ToStringCached());
                if (extra != null) Widgets.Label(new Rect(row.xMax - CountWidth - extraWidth, row.y, extraWidth - 6f, row.height), extra(item));
            }
            TransferableUIUtility.DoCountAdjustInterface(new Rect(row.xMax - CountWidth, row.y, CountWidth, row.height), item, index, 0, item.MaxCount);
            y += RowHeight;
            index++;
        }
        return y;
    }
}
