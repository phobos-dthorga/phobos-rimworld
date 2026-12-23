using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>How a key's entry is drawn: as the thing it stands for is drawn in the picture.</summary>
public enum KitKeyShape
{
    /// <summary>A short bar, for a stretch of time or a filled area.</summary>
    Bar,
    /// <summary>A thin line, for a track or a ring.</summary>
    Line,
    /// <summary>A small square, for a mark at a place.</summary>
    Mark,
}

/// <summary>One entry of a key: the colour and shape as drawn in the picture, and the words for what it is.</summary>
public readonly record struct KitKeyEntry(Color Colour, string Label, KitKeyShape Shape = KitKeyShape.Bar)
{
    /// <summary>The mark of a kind, drawn in place of the sample (Framework 0.873.0, LC76): the same one as in the picture.</summary>
    public KindMarkFace? Face { get; init; }
}

/// <summary>
/// The key of a coloured picture (Framework 0.869.0; LC68 and LC69 in docs/development/launch-control.md): for each colour, a small sample of
/// how it is drawn and the words for what it means, in the small print, so no picture of ours is left for the player to guess at. Two forms:
/// <see cref="Draw"/> wraps on to as many lines as the entries need (<see cref="HeightOf"/> says how many), and <see cref="Line"/> keeps to one
/// line, for a strip with no room to grow, saying how many more there are with the rest in its tip. Presentation only; no game in it.
/// </summary>
public static class KitKey
{
    /// <summary>How tall one line of a key is; one with a kind's mark in it is <see cref="FaceLineHeight"/>.</summary>
    public const float LineHeight = 16f;

    /// <summary>How tall a line is in a key that holds a kind's mark (Framework 0.873.0).</summary>
    public const float FaceLineHeight = KitFaces.Size + 2f;

    const float SampleWidth = 12f, SampleGap = 4f, EntryGap = 12f;

    /// <summary>How tall the entries are across <paramref name="width"/>, wrapped.</summary>
    public static float HeightOf(float width, IReadOnlyList<KitKeyEntry> entries)
    {
        if (entries.Count == 0) return 0f;
        int lines = 1;
        float x = 0f;
        using (new TextBlock(GameFont.Tiny))
            for (int i = 0; i < entries.Count; i++)
            {
                float wide = WidthOf(entries[i]);
                if (x > 0f && x + wide > width)
                {
                    lines++;
                    x = 0f;
                }
                x += wide + EntryGap;
            }
        return lines * LineOf(entries);
    }

    /// <summary>Draws the entries from the top left of <paramref name="rect"/>, on to further lines where one is full. Returns the height used.</summary>
    public static float Draw(Rect rect, IReadOnlyList<KitKeyEntry> entries)
    {
        if (entries.Count == 0) return 0f;
        float x = rect.x, y = rect.y, high = LineOf(entries);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
            for (int i = 0; i < entries.Count; i++)
            {
                float wide = WidthOf(entries[i]);
                if (x > rect.x && x + wide > rect.xMax)
                {
                    x = rect.x;
                    y += high;
                }
                Entry(new Rect(x, y, wide, high), entries[i]);
                x += wide + EntryGap;
            }
        return y + high - rect.y;
    }

    /// <summary>Draws the entries on the one line of <paramref name="rect"/>. Those that do not fit are counted at its end ("+2"), and the
    /// whole key is in the line's tip.</summary>
    public static void Line(Rect rect, IReadOnlyList<KitKeyEntry> entries)
    {
        if (entries.Count == 0) return;
        float x = rect.x;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
        {
            const float moreRoom = 28f;
            for (int i = 0; i < entries.Count; i++)
            {
                float wide = WidthOf(entries[i]);
                bool last = i == entries.Count - 1;
                if (x + wide > rect.xMax - (last ? 0f : moreRoom))
                {
                    Widgets.Label(new Rect(x, rect.y, moreRoom, rect.height), "PhobosKit_KeyMore".Translate((entries.Count - i).Named("COUNT")));
                    break;
                }
                Entry(new Rect(x, rect.y, wide, rect.height), entries[i]);
                x += wide + EntryGap;
            }
        }
        if (Mouse.IsOver(rect))
        {
            var all = new System.Text.StringBuilder();
            for (int i = 0; i < entries.Count; i++)
                all.AppendLine(((entries[i].Face is { Letter.Length: > 0 } face ? face.Letter + "  " : "") + entries[i].Label).Colorize(entries[i].Colour));
            TooltipHandler.TipRegion(rect, all.ToString().TrimEnd());
        }
    }

    static float LineOf(IReadOnlyList<KitKeyEntry> entries)
    {
        for (int i = 0; i < entries.Count; i++)
            if (entries[i].Face != null) return FaceLineHeight;
        return LineHeight;
    }

    static float SampleOf(KitKeyEntry entry) => entry.Face != null ? KitFaces.Size : SampleWidth;

    static float WidthOf(KitKeyEntry entry) => SampleOf(entry) + SampleGap + Text.CalcSize(entry.Label).x;

    static void Entry(Rect at, KitKeyEntry entry)
    {
        float middle = at.center.y;
        float wide = SampleOf(entry);
        var words = new Rect(at.x + wide + SampleGap, at.y, at.width - wide - SampleGap, at.height);
        if (entry.Face is { } face)
        {
            KitFaces.Draw(new Rect(at.x, middle - KitFaces.Size / 2f, KitFaces.Size, KitFaces.Size), face, entry.Colour);
            Widgets.Label(words, entry.Label);
            return;
        }
        Rect sample = entry.Shape switch
        {
            KitKeyShape.Line => new Rect(at.x, middle - 1f, SampleWidth, 2f),
            KitKeyShape.Mark => new Rect(at.x + 2f, middle - 4f, 8f, 8f),
            _ => new Rect(at.x, middle - 3f, SampleWidth, 6f),
        };
        Widgets.DrawBoxSolid(sample, entry.Colour);
        Widgets.Label(words, entry.Label);
    }
}
