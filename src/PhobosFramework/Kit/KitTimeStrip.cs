using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>One stretch on a time strip, from 0 to 1 of the strip, in a colour.</summary>
public readonly record struct KitSpan(float From, float To, Color Colour);

/// <summary>
/// A time strip (GAT11, the UI kit's picture pieces; slice 15 of the 6 Dec 2026 round, first for the satellite planner's cover over a day):
/// a bar standing for a stretch of time, its spans drawn on it, the stretches no span covers marked, a mark for now and even divisions. The
/// sums are <see cref="SpanRule"/>'s. Presentation only: the caller says what each span is and labels the divisions.
/// </summary>
public static class KitTimeStrip
{
    /// <summary>A strip's usual height.</summary>
    public const float Height = 16f;

    static readonly Color Back = new(1f, 1f, 1f, 0.06f);
    static readonly Color Division = new(1f, 1f, 1f, 0.18f);
    static readonly Color GapMark = new(KitColours.Bad.r, KitColours.Bad.g, KitColours.Bad.b, 0.35f);

    /// <summary>
    /// Draws the strip: its spans, then (with <paramref name="markGaps"/>) what none covers in the bad colour, <paramref name="divisions"/> even
    /// divisions, and a line at <paramref name="now"/> (0 to 1; below 0 for none).
    /// </summary>
    public static void Draw(Rect rect, IReadOnlyList<KitSpan> spans, float now = -1f, int divisions = 4, bool markGaps = false)
    {
        Widgets.DrawBoxSolid(rect, Back);
        if (markGaps)
            foreach ((double from, double to) in SpanRule.Gaps(Pairs(spans)))
                Widgets.DrawBoxSolid(Piece(rect, (float)from, (float)to), GapMark);
        for (int i = 0; i < spans.Count; i++)
        {
            KitSpan span = spans[i];
            if (span.To > span.From) Widgets.DrawBoxSolid(Piece(rect, span.From, span.To), span.Colour);
        }
        for (int i = 1; i < divisions; i++)
            Widgets.DrawBoxSolid(new Rect(rect.x + rect.width * i / divisions, rect.y, 1f, rect.height), Division);
        if (now >= 0f && now <= 1f) Widgets.DrawBoxSolid(new Rect(rect.x + rect.width * now - 1f, rect.y - 2f, 2f, rect.height + 4f), Color.white);
    }

    /// <summary>How much of the strip the spans cover together, from 0 to 1.</summary>
    public static float Covered(IReadOnlyList<KitSpan> spans) => (float)SpanRule.Covered(Pairs(spans));

    /// <summary>The longest stretch no span covers, from 0 to 1, running over the end into the start (the strip repeats).</summary>
    public static float LongestGap(IReadOnlyList<KitSpan> spans) => (float)SpanRule.LongestGap(Pairs(spans));

    /// <summary>The stretches both sets of spans cover at once, in a colour (<see cref="SpanRule.Overlap"/>).</summary>
    public static List<KitSpan> Overlap(IReadOnlyList<KitSpan> one, IReadOnlyList<KitSpan> other, Color colour)
    {
        var both = new List<KitSpan>();
        foreach ((double from, double to) in SpanRule.Overlap(Pairs(one), Pairs(other))) both.Add(new KitSpan((float)from, (float)to, colour));
        return both;
    }

    static Rect Piece(Rect rect, float from, float to) =>
        new(rect.x + rect.width * Mathf.Clamp01(from), rect.y, rect.width * (Mathf.Clamp01(to) - Mathf.Clamp01(from)), rect.height);

    static IEnumerable<(double, double)> Pairs(IReadOnlyList<KitSpan> spans)
    {
        for (int i = 0; i < spans.Count; i++) yield return (spans[i].From, spans[i].To);
    }
}
