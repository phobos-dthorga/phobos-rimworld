using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>One bar on a tile: a short label, how full it is from 0 to 1, and its colour. On trial, as <see cref="KitPadTile"/> is.</summary>
public readonly record struct KitTileMeter(string Label, float Share, Color Colour, string? Tip = null);

/// <summary>One short label on a tile ("crew 2", "pulled by"), outlined in its colour. On trial, as <see cref="KitPadTile"/> is.</summary>
public readonly record struct KitTilePill(string Text, Color Colour);

/// <summary>
/// One machine as a tile (LC32 in docs/development/launch-control.md, Framework 0.843.0): its name and picture, short labels, up to two bars,
/// its lamps and a line at its foot. Every tile is <see cref="Height"/> tall, whatever it shows, so a board of them lines up. A tile too
/// narrow for its lamps and their reason shows the worst of them and the reason only. Make it when what it shows changes, not each frame.
/// Presentation only. On trial until launch control uses it.
/// </summary>
/// <param name="Title">The machine's name.</param>
/// <param name="Picture">Its picture; none shows the kit's mark for a missing one.</param>
/// <param name="Lamps">Its checks, in the order they are asked.</param>
/// <param name="Meters">Its bars; the first two are drawn.</param>
/// <param name="Pills">Its short labels; those that do not fit are counted, and named in a tooltip.</param>
/// <param name="Foot">What it is doing or does next.</param>
/// <param name="Tip">The whole tile's tooltip.</param>
public sealed record KitPadTile(string Title, Texture2D? Picture = null, IReadOnlyList<KitLamp>? Lamps = null, IReadOnlyList<KitTileMeter>? Meters = null,
    IReadOnlyList<KitTilePill>? Pills = null, string? Foot = null, string? Tip = null)
{
    /// <summary>How tall a tile is.</summary>
    public const float Height = 142f;
    /// <summary>How many bars a tile has room for.</summary>
    public const int MostMeters = 2;

    const float Pad = 6f, PictureSize = 40f, TitleHeight = 22f, MeterPitch = 14f, MeterHeight = 6f, MeterLabelShare = 0.4f;
    const float MetersTop = Pad + PictureSize + 4f, LampsTop = MetersTop + MostMeters * MeterPitch + 2f, FootTop = Height - 4f - KitCountdown.LineHeight;

    static readonly Color Fill = new(1f, 1f, 1f, 0.05f), Edge = new(1f, 1f, 1f, 0.18f), Veil = new(0.08f, 0.09f, 0.10f, 0.55f);

    /// <summary>A moment its foot counts to, after <see cref="Foot"/>'s words.</summary>
    public KitCountdown? Countdown { get; init; }

    /// <summary>Draws its picture itself, in the rect given, for one that is more than a texture (a vehicle with its turrets); used in place of
    /// <see cref="Picture"/> (Framework 0.845.0).</summary>
    public Action<Rect>? DrawPicture { get; init; }

    /// <summary>Greyed over: out of reach, lost, or not the player's yet.</summary>
    public bool Dimmed { get; init; }

    /// <summary>It belongs to the tile before it (a trailer to what pulls it): a board draws it a little narrower, with a short link to that tile.</summary>
    public bool Companion { get; init; }

    /// <summary>Draws <paramref name="tile"/> across <paramref name="rect"/>, lit when selected. Returns true when the player clicks it.</summary>
    public static bool Draw(Rect rect, KitPadTile tile, bool selected = false)
    {
        Widgets.DrawBoxSolid(rect, Fill);
        KitRows.Row(rect, 0, selected);
        Color before = GUI.color;
        GUI.color = Edge;
        Widgets.DrawBox(rect);
        GUI.color = before;

        float inner = rect.width - 2f * Pad, x = rect.x + Pad;
        var picture = new Rect(x, rect.y + Pad, PictureSize, PictureSize);
        if (tile.DrawPicture is { } draw) draw(picture);
        else GUI.DrawTexture(picture, KitIcons.Or(tile.Picture), ScaleMode.ScaleToFit);
        var title = new Rect(x + PictureSize + Pad, rect.y + Pad - 1f, inner - PictureSize - Pad, TitleHeight);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            string shown = tile.Title.Truncate(title.width);
            Widgets.Label(title, shown);
            if (shown != tile.Title) TooltipHandler.TipRegion(title, tile.Title);
        }
        if (tile.Pills is { Count: > 0 } pills) DrawPills(new Rect(title.x, title.yMax + 1f, title.width, KitRows.PillHeight), pills);
        if (tile.Meters is { } meters)
            for (int i = 0; i < meters.Count && i < MostMeters; i++)
                DrawMeter(new Rect(x, rect.y + MetersTop + i * MeterPitch, inner, MeterPitch), meters[i]);
        if (tile.Lamps is { Count: > 0 } lamps)
        {
            var row = new Rect(x, rect.y + LampsTop, inner, FootTop - LampsTop);
            if (KitLamps.HeightOf(lamps, inner) <= row.height) KitLamps.Row(row, lamps);
            else KitLamps.Summary(new Rect(row.x, row.y, row.width, KitLamps.LineHeight), lamps);
        }
        DrawFoot(new Rect(x, rect.y + FootTop, inner, KitCountdown.LineHeight), tile);

        if (tile.Dimmed) Widgets.DrawBoxSolid(rect.ContractedBy(1f), Veil);
        if (tile.Tip != null) TooltipHandler.TipRegion(rect, tile.Tip);
        return Widgets.ButtonInvisible(rect);
    }

    static void DrawPills(Rect rect, IReadOnlyList<KitTilePill> pills)
    {
        const float gap = 4f;
        float x = rect.x;
        using (new TextBlock(GameFont.Tiny))
            for (int i = 0; i < pills.Count; i++)
            {
                string more = "+" + (pills.Count - i);
                float width = Text.CalcSize(pills[i].Text).x + 10f;
                // Room is kept for the count of the rest, unless this is the last.
                float keep = i == pills.Count - 1 ? 0f : gap + Text.CalcSize(more).x + 10f;
                if (x + width + keep <= rect.xMax)
                {
                    KitRows.Pill(new Rect(x, rect.y, width, rect.height), pills[i].Text, pills[i].Colour);
                    x += width + gap;
                    continue;
                }
                var rest = new Rect(x, rect.y, KitRows.Pill(x, rect.y, more, KitColours.Quiet), rect.height);
                if (Mouse.IsOver(rest))
                {
                    var names = new List<string>();
                    for (int j = i; j < pills.Count; j++) names.Add(pills[j].Text);
                    TooltipHandler.TipRegion(rest, string.Join("\n", names));
                }
                return;
            }
    }

    static void DrawMeter(Rect rect, KitTileMeter meter)
    {
        float label = rect.width * MeterLabelShare;
        // The tiny font's line is taller than the pitch, so the label's rect stands a little over the bar's both ways.
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
            Widgets.Label(new Rect(rect.x, rect.y - 2f, label, rect.height + 4f), meter.Label.Truncate(label - 4f));
        KitRows.ThinBar(new Rect(rect.x + label, rect.y + (rect.height - MeterHeight) / 2f, rect.width - label, MeterHeight), meter.Share, meter.Colour);
        if (Mouse.IsOver(rect))
            TooltipHandler.TipRegion(rect, meter.Tip ?? (string)"PhobosKit_MeterTip".Translate(meter.Label.Named("LABEL"), meter.Share.ToStringPercent().Named("SHARE")));
    }

    static void DrawFoot(Rect rect, KitPadTile tile)
    {
        float x = rect.x;
        if (tile.Foot is { Length: > 0 } foot)
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
            {
                float width = Text.CalcSize(foot).x + 1f;
                // With a countdown after it, the words take at most half the line, so the time always shows.
                float most = Mathf.Min(width, tile.Countdown == null ? rect.width : rect.width / 2f);
                var at = new Rect(x, rect.y, most, rect.height);
                Widgets.Label(at, foot.Truncate(most));
                if (width > most) TooltipHandler.TipRegion(at, foot);
                x += most + Pad;
            }
        if (tile.Countdown is { } countdown) KitCountdown.Draw(new Rect(x, rect.y, rect.xMax - x, rect.height), countdown);
    }
}
