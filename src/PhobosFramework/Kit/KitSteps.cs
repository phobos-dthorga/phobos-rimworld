using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>One step with the answer given in it (Framework 0.869.0): its name, and what was chosen there, or null while nothing is.</summary>
public readonly record struct KitStep(string Label, string? Answer = null);

/// <summary>
/// The steps of a window that is worked through in order, down its left side (Framework round two of the setup wizard, 10 Dec 2026; it had
/// its own copy, named in docs/development/ui-kit-2026-12-06.md): each step numbered, those done in the good colour, the one here lit, those
/// ahead quiet. Any step can be clicked to go to it. Presentation only: the caller moves to the step returned.
/// <para>Two forms. With labels alone, a step before the one shown is in the good colour. With <see cref="KitStep"/>s (Framework 0.869.0; LC62
/// in docs/development/launch-control.md), each step shows its answer under its name, on as many lines as it needs, and the good colour means
/// answered, wherever the step stands.</para>
/// </summary>
public static class KitSteps
{
    public const float RowHeight = 30f;
    /// <summary>How tall the line of <see cref="BackNext"/> is.</summary>
    public const float FootHeight = 26f;
    const float RowGap = 2f;
    const float NumberWidth = 22f;
    const float ButtonWidth = 90f;

    /// <summary>
    /// Draws <paramref name="labels"/> down <paramref name="rect"/>, <paramref name="current"/> lit, in <paramref name="scroll"/> when they do
    /// not fit. Returns the step clicked, or -1.
    /// </summary>
    public static int List(Rect rect, IReadOnlyList<string> labels, int current, KitScroll scroll)
    {
        int clicked = -1;
        Rect view = scroll.Begin(rect);
        float y = 0f;
        for (int i = 0; i < labels.Count; i++)
        {
            var row = new Rect(0f, y, view.width, RowHeight);
            y += RowHeight + RowGap;
            if (!scroll.InView(row.y, RowHeight)) continue;
            KitRows.Row(row, i, selected: i == current);
            Color ink = i < current ? KitColours.Good : i == current ? Color.white : KitColours.Quiet;
            Name(row, i, labels[i], i == current, ink);
            if (i != current && Widgets.ButtonInvisible(row)) clicked = i;
        }
        scroll.End(y);
        return clicked;
    }

    /// <summary>
    /// Draws <paramref name="steps"/> down <paramref name="rect"/>, each with its answer under its name in the small print, never cut: an
    /// answer too long for the line goes on to the next. A step that has an answer is in the good colour; <paramref name="current"/> is lit.
    /// Returns the step clicked, or -1.
    /// </summary>
    public static int List(Rect rect, IReadOnlyList<KitStep> steps, int current, KitScroll scroll)
    {
        int clicked = -1;
        Rect view = scroll.Begin(rect);
        float y = 0f, answerLeft = 8f + NumberWidth, answerWidth = view.width - answerLeft - 4f;
        for (int i = 0; i < steps.Count; i++)
        {
            KitStep step = steps[i];
            float answerHeight = 0f;
            if (step.Answer != null)
                using (new TextBlock(GameFont.Tiny)) answerHeight = Text.CalcHeight(step.Answer, answerWidth) + 2f;
            var row = new Rect(0f, y, view.width, RowHeight + answerHeight);
            y += row.height + RowGap;
            if (!scroll.InView(row.y, row.height)) continue;
            KitRows.Row(row, i, selected: i == current);
            Color ink = i == current ? Color.white : step.Answer != null ? KitColours.Good : KitColours.Quiet;
            Name(new Rect(row.x, row.y, row.width, RowHeight), i, step.Label, i == current, step.Answer != null ? KitColours.Good : ink, ink);
            if (step.Answer != null)
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, i == current ? Color.white : KitColours.Quiet))
                    Widgets.Label(new Rect(row.x + answerLeft, row.y + RowHeight - 4f, answerWidth, answerHeight), step.Answer);
            if (i != current && Widgets.ButtonInvisible(row)) clicked = i;
        }
        scroll.End(y);
        return clicked;
    }

    /// <summary>
    /// Back and Next at the foot of a step (Framework 0.869.0; LC64): Back at the left of <paramref name="rect"/>, greyed on the first step;
    /// Next at its right, greyed with <paramref name="whyNotNext"/> as its reason where the step is not answered yet, and absent on the last
    /// step, whose own button ends the steps. Returns the step to go to, or -1.
    /// </summary>
    public static int BackNext(Rect rect, int current, int count, string? whyNotNext = null)
    {
        int to = -1;
        var back = new Rect(rect.x, rect.y, ButtonWidth, rect.height);
        if (KitButtons.Act(back, "PhobosKit_StepBack".Translate(), current <= 0 ? "PhobosKit_StepFirst".Translate().Resolve() : null)) to = current - 1;
        if (current >= count - 1) return to;
        var next = new Rect(rect.xMax - ButtonWidth, rect.y, ButtonWidth, rect.height);
        if (KitButtons.Act(next, "PhobosKit_StepNext".Translate(), whyNotNext)) to = current + 1;
        // The reason beside the button too, so it is read without hovering.
        if (whyNotNext != null) KitButtons.Reason(new Rect(back.xMax + 8f, rect.y, next.x - back.xMax - 16f, rect.height), whyNotNext);
        return to;
    }

    static void Name(Rect row, int index, string label, bool current, Color ink) => Name(row, index, label, current, ink, ink);

    static void Name(Rect row, int index, string label, bool current, Color numberInk, Color ink)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, numberInk))
            Widgets.Label(new Rect(row.x + 4f, row.y, NumberWidth, row.height), (index + 1).ToString());
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, ink))
        {
            float x = row.x + 8f + NumberWidth;
            string shown = current ? "<b>" + label + "</b>" : label;
            Widgets.Label(new Rect(x, row.y, row.xMax - x - 4f, row.height), shown.Truncate(row.xMax - x - 4f));
        }
    }
}
