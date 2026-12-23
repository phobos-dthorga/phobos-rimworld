using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>A stretch of time on a lane, in the game's ticks.</summary>
public readonly record struct KitTimeStretch(int FromTick, int ToTick, Color Colour, string? Tip = null);

/// <summary>A moment on a lane, in the game's ticks, with an optional tail to a later one (how long it may be put off).</summary>
public readonly record struct KitTimeMark(int AtTick, Color Colour, string? Tip = null, int TailToTick = -1)
{
    /// <summary>A word drawn beside the mark, in its colour (Framework 0.869.0): "new" for one that is not settled yet.</summary>
    public string? Label { get; init; }
}

/// <summary>A stretch in which something is held back, in the game's ticks, and why.</summary>
public readonly record struct KitTimeHold(int FromTick, int ToTick, string Reason);

/// <summary>One lane: its label, and what it shows.</summary>
public readonly record struct KitLane(string Label, IReadOnlyList<KitTimeStretch>? Spans = null, IReadOnlyList<KitTimeMark>? Marks = null, IReadOnlyList<KitTimeHold>? Holds = null)
{
    /// <summary>Whether its label is drawn faint (Framework 0.851.0): there, but not what is looked at now.</summary>
    public bool Faint { get; init; }

    /// <summary>The mark of the kind of thing it is about, at the lane's head before its label (Framework 0.873.0, LC76), and the colour it is drawn in.</summary>
    public KindMarkFace? Face { get; init; }
    public Color FaceColour { get; init; }
}

/// <summary>
/// Several lanes over one stretch of time (LC34 in docs/development/launch-control.md, Framework 0.843.0): spans in their colours, holds hatched
/// in the caution colour with their reasons, moments with their tails, and one line for now down every lane. Everything is given in the game's
/// ticks, and the piece finds its place on the strip; each lane is drawn on a <see cref="KitTimeStrip"/>. The sums are
/// <see cref="TimeLaneRule"/>'s. Presentation only. Promised from Framework 0.847.0.
/// </summary>
[StaticConstructorOnStartup]
public static class KitTimeLanes
{
    /// <summary>How tall one lane is.</summary>
    public const float LaneHeight = 20f;
    /// <summary>How tall the line of times over the lanes is.</summary>
    public const float HeadHeight = 18f;
    /// <summary>How wide the lanes' labels are.</summary>
    public const float LabelWidth = 120f;

    const float MarkWidth = 3f, MarkReach = 9f, TailHeight = 4f, HatchTile = 8f;
    const int HatchPixels = 16;

    /// <summary>The spans of time offered, in days.</summary>
    public static readonly IReadOnlyList<int> Spans = new[] { 1, 3, 10, 60 };

    static readonly Color Division = new(1f, 1f, 1f, 0.18f), Plate = new(0f, 0f, 0f, 0.6f);
    static readonly Color FaintLabel = new(KitColours.Quiet.r, KitColours.Quiet.g, KitColours.Quiet.b, 0.4f);
    static readonly Color HoldFill = new(KitColours.Caution.r, KitColours.Caution.g, KitColours.Caution.b, 0.18f);
    static readonly Texture2D Hatch = MakeHatch();

    // Used again for every lane drawn: the game draws its interface on one thread, one lane at a time.
    static readonly List<KitSpan> shares = new();
    static readonly List<int> divisions = new();

    /// <summary>How tall <paramref name="lanes"/> lanes are with their line of times, with nothing to scroll.</summary>
    public static float HeightOf(int lanes) => HeadHeight + lanes * LaneHeight;

    /// <summary>
    /// Draws the lanes in <paramref name="rect"/>, from <paramref name="fromTick"/> for <paramref name="spanTicks"/>: the times across the top,
    /// counted from the strip's start, and the lanes under them, scrolled where there are more than fit.
    /// </summary>
    public static void Draw(Rect rect, IReadOnlyList<KitLane> lanes, int fromTick, int spanTicks, KitScroll scroll) =>
        Draw(rect, lanes, fromTick, spanTicks, scroll, times: true);

    /// <summary>
    /// The same, with or without the line of times across the top (Framework 0.869.0; LC68 in docs/development/launch-control.md): a screen
    /// that keeps some lanes in view above others that scroll draws the first set with the times and the second without, over the same stretch.
    /// Without the times the lanes fill the whole of <paramref name="rect"/>. Give both sets the same width, less the scroll bar's where the
    /// scrolled set has one (<see cref="KitScroll.Scrolls"/>), so their strips line up.
    /// </summary>
    public static void Draw(Rect rect, IReadOnlyList<KitLane> lanes, int fromTick, int spanTicks, KitScroll scroll, bool times)
    {
        TimeLaneRule.Divisions(spanTicks, divisions);
        float head = times ? HeadHeight : 0f;
        Rect view = scroll.Begin(new Rect(rect.x, rect.y + head, rect.width, rect.height - head));
        for (int i = 0; i < lanes.Count; i++)
        {
            float y = i * LaneHeight;
            if (scroll.InView(y, LaneHeight)) DrawLane(new Rect(0f, y, view.width, LaneHeight), lanes[i], fromTick, spanTicks);
        }
        scroll.End(lanes.Count * LaneHeight);

        if (!times) return;
        // After the lanes, so the scrollbar's room is known and each time stands over its line.
        float width = view.width - LabelWidth, room = width / (divisions.Count + 1);
        // Where the strip starts is now, when it starts there: said in a word, at its left edge.
        if (Mathf.Abs(fromTick - KitCountdown.NowTick) <= GenDate.TicksPerHour)
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
                Widgets.Label(new Rect(rect.x + LabelWidth, rect.y, room / 2f, HeadHeight), "PhobosKit_LanesNow".Translate());
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, KitColours.Quiet))
            foreach (int at in divisions)
                Widgets.Label(new Rect(rect.x + LabelWidth + width * (float)TimeLaneRule.Share(at, 0, spanTicks) - room / 2f, rect.y, room, HeadHeight),
                    at.ToStringTicksToPeriod(allowSeconds: false, shortForm: true, canUseDecimals: false, allowYears: false));
    }

    /// <summary>
    /// Buttons for how much time the lanes show (<see cref="Spans"/>), from the left of <paramref name="rect"/>. Changes <paramref name="days"/>
    /// and returns true when the player picks another.
    /// </summary>
    public static bool SpanChoice(Rect rect, ref int days)
    {
        bool changed = false;
        float x = rect.x;
        foreach (int span in Spans)
        {
            float width = SpanWidth(span, out string label);
            if (KitRows.Toggle(new Rect(x, rect.y, width, Mathf.Min(rect.height, KitViews.Height)), label, days == span))
            {
                days = span;
                changed = true;
            }
            x += width + KitViews.Gap;
        }
        return changed;
    }

    /// <summary>How wide the buttons of <see cref="SpanChoice"/> are together, for a caller with more to put on their line (Framework 0.851.0).</summary>
    public static float SpanChoiceWidth()
    {
        float width = -KitViews.Gap;
        foreach (int span in Spans) width += SpanWidth(span, out _) + KitViews.Gap;
        return width;
    }

    static float SpanWidth(int span, out string label)
    {
        label = (span * GenDate.TicksPerDay).ToStringTicksToPeriod(allowYears: false);
        using (new TextBlock(GameFont.Tiny)) return Text.CalcSize(label).x + 20f;
    }

    static void DrawLane(Rect row, KitLane lane, int from, int span)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, lane.Faint ? FaintLabel : KitColours.Quiet))
        {
            float left = 0f;
            if (lane.Face is { } face)
            {
                Color colour = lane.FaceColour;
                if (lane.Faint) colour.a *= FaintLabel.a;
                KitFaces.Draw(new Rect(row.x, row.y + (row.height - KitFaces.Size) / 2f, KitFaces.Size, KitFaces.Size), face, colour);
                left = KitFaces.Size + 4f;
            }
            var label = new Rect(row.x + left, row.y, LabelWidth - 6f - left, row.height);
            string shown = lane.Label.Truncate(label.width);
            Widgets.Label(label, shown);
            if (shown != lane.Label) TooltipHandler.TipRegion(label, lane.Label);
        }
        var strip = new Rect(row.x + LabelWidth, row.y + (LaneHeight - KitTimeStrip.Height) / 2f, row.width - LabelWidth, KitTimeStrip.Height);

        shares.Clear();
        if (lane.Spans is { } spans)
            for (int i = 0; i < spans.Count; i++)
                if (TimeLaneRule.Clip(spans[i].FromTick, spans[i].ToTick, from, span, out double a, out double b))
                {
                    shares.Add(new KitSpan((float)a, (float)b, spans[i].Colour));
                    if (spans[i].Tip is { } tip) TooltipHandler.TipRegion(Piece(strip, a, b), tip);
                }
        // The strip draws the spans and now. Its own divisions are even ones, and a stretch of time need not divide evenly, so these are ours.
        int now = KitCountdown.NowTick;
        KitTimeStrip.Draw(strip, shares, TimeLaneRule.InView(now, from, span) ? (float)TimeLaneRule.Share(now, from, span) : -1f, divisions: 1);
        foreach (int at in divisions)
            Widgets.DrawBoxSolid(new Rect(strip.x + strip.width * (float)TimeLaneRule.Share(at, 0, span), strip.y, 1f, strip.height), Division);

        if (lane.Holds is { } holds)
            for (int i = 0; i < holds.Count; i++)
                if (TimeLaneRule.Clip(holds[i].FromTick, holds[i].ToTick, from, span, out double a, out double b))
                    DrawHold(Piece(strip, a, b), holds[i].Reason);
        if (lane.Marks is { } marks)
            for (int i = 0; i < marks.Count; i++)
                DrawMark(strip, marks[i], from, span);
    }

    static void DrawHold(Rect at, string reason)
    {
        Widgets.DrawBoxSolid(at, HoldFill);
        Color before = GUI.color;
        GUI.color = KitColours.Caution;
        GUI.DrawTextureWithTexCoords(at, Hatch, new Rect(0f, 0f, at.width / HatchTile, at.height / HatchTile));
        GUI.color = before;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter))
        {
            float wide = Text.CalcSize(reason).x + 6f;
            if (wide <= at.width)
            {
                // A dark plate under the words, so the hatching never runs through them.
                Widgets.DrawBoxSolid(new Rect(at.center.x - wide / 2f, at.y + 1f, wide, at.height - 2f), Plate);
                Widgets.Label(new Rect(at.x, at.y - 2f, at.width, at.height + 4f), reason);
            }
        }
        TooltipHandler.TipRegion(at, reason);
    }

    static void DrawMark(Rect strip, KitTimeMark mark, int from, int span)
    {
        if (mark.TailToTick > mark.AtTick && TimeLaneRule.Clip(mark.AtTick, mark.TailToTick, from, span, out double a, out double b))
        {
            Rect whole = Piece(strip, a, b);
            Widgets.DrawBoxSolid(new Rect(whole.x, whole.center.y - TailHeight / 2f, whole.width, TailHeight), new Color(mark.Colour.r, mark.Colour.g, mark.Colour.b, 0.5f));
            if (mark.Tip != null) TooltipHandler.TipRegion(whole, mark.Tip);
        }
        if (!TimeLaneRule.InView(mark.AtTick, from, span)) return;
        float x = strip.x + strip.width * (float)TimeLaneRule.Share(mark.AtTick, from, span);
        Widgets.DrawBoxSolid(new Rect(x - MarkWidth / 2f, strip.y - 1f, MarkWidth, strip.height + 2f), mark.Colour);
        if (mark.Label is { } label)
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, mark.Colour))
            {
                // To the right of the mark, or to its left where the strip ends first.
                float wide = Text.CalcSize(label).x;
                bool fits = x + MarkWidth + 2f + wide <= strip.xMax;
                Widgets.Label(new Rect(fits ? x + MarkWidth + 1f : x - MarkWidth - 1f - wide, strip.y - 3f, wide + 2f, strip.height + 6f), label);
            }
        if (mark.Tip != null) TooltipHandler.TipRegion(new Rect(x - MarkReach / 2f, strip.y, MarkReach, strip.height), mark.Tip);
    }

    static Rect Piece(Rect strip, double a, double b) => new(strip.x + strip.width * (float)a, strip.y, strip.width * (float)(b - a), strip.height);

    /// <summary>One tile of slanted lines that repeats without a seam.</summary>
    static Texture2D MakeHatch()
    {
        var texture = new Texture2D(HatchPixels, HatchPixels, TextureFormat.RGBA32, mipChain: false) { name = "PhobosKit_Hatch", wrapMode = TextureWrapMode.Repeat };
        var pixels = new Color[HatchPixels * HatchPixels];
        for (int y = 0; y < HatchPixels; y++)
            for (int x = 0; x < HatchPixels; x++)
                pixels[y * HatchPixels + x] = new Color(1f, 1f, 1f, (x + y) % HatchPixels < HatchPixels / 4 ? 0.7f : 0f);
        texture.SetPixels(pixels);
        texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return texture;
    }
}
