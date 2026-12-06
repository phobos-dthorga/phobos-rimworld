using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>
/// What came of a letter or a sent piece, drawn as a list (Framework 0.505.0; docs/development/radio-mail-answers.md, MA11 and MA67): a line a result, each after the small mark
/// of its kind, in its kind's order. Anybody's mail window may use it.
/// <para>Cost: the lines are written when the list changes, not each frame; a few labels and marks a frame while it shows.</para>
/// </summary>
public sealed class MailResultsView
{
    public const float LineHigh = 22f, MarkSize = 11f;

    IReadOnlyList<MailResult>? shown;
    int shownCount = -1;
    readonly List<(MailResult Result, string Line)> lines = new();

    /// <summary>How tall the list of these results is.</summary>
    public static float High(IReadOnlyList<MailResult> results) => results.Count * LineHigh;

    public void Draw(Rect rect, IReadOnlyList<MailResult> results)
    {
        if (!ReferenceEquals(shown, results) || shownCount != results.Count)
        {
            (shown, shownCount) = (results, results.Count);
            lines.Clear();
            lines.AddRange(Lines(results));
        }
        DrawLines(rect, lines);
    }

    /// <summary>Lines written once, in their kinds' order, for a list that keeps its own (<see cref="Lines"/>).</summary>
    public static List<(MailResult Result, string Line)> Lines(IEnumerable<MailResult> results) =>
        results.OrderBy(static result => result.kind?.order ?? 0).Select(static result => (result, result.Line)).ToList();

    /// <summary>Draws lines written before: as many as fit.</summary>
    public static void DrawLines(Rect rect, IReadOnlyList<(MailResult Result, string Line)> lines)
    {
        float y = rect.y;
        foreach ((MailResult result, string line) in lines)
        {
            if (y + LineHigh > rect.yMax + 0.5f) break;
            Mark(new Rect(rect.x + 2f, y + (LineHigh - MarkSize) / 2f, MarkSize, MarkSize), result.kind?.mark ?? MailResultMark.Dot, result.kind?.colour ?? Color.grey);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(rect.x + MarkSize + 8f, y, rect.width - MarkSize - 8f, LineHigh), line.Truncate(rect.width - MarkSize - 10f));
            y += LineHigh;
        }
    }

    /// <summary>A kind's small mark, in its colour.</summary>
    public static void Mark(Rect rect, MailResultMark mark, Color colour)
    {
        if (Event.current.type != EventType.Repaint) return;
        GUI.color = colour;
        GUI.DrawTexture(rect, mark switch
        {
            MailResultMark.Diamond => PhobosMarks.Diamond,
            MailResultMark.Square => PhobosMarks.Square,
            MailResultMark.Ring => PhobosMarks.Ring,
            _ => PhobosMarks.Dot,
        });
        GUI.color = Color.white;
    }
}
