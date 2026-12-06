using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A tie's story (Radio 0.277.0; docs/development/radio-mail-answers.md, MA61): under the Ties list, for the tie whose row was clicked, a strip of time from the first letter kept
/// to now, a mark for each letter that came from them above it and each that went to them below, the stage they have reached as a meter with what the next would give, and what
/// came of the latest letters. Drawn with the kit's time strip and segment meter.
/// <para>Cost: its letters are gathered only when another tie is clicked or the mail changes, while the tab is open.</para>
/// </summary>
public sealed partial class Window_RadioMail
{
    const float StoryHigh = 150f;
    /// <summary>The latest letters whose results are listed under the strip.</summary>
    const int StoryLatest = 3;

    List<TieEvent> story = new();
    TieLine? storyOf;
    int storyVersion = -1;

    void ReadStory()
    {
        if (tieShown == null || storyOf == tieShown && storyVersion == PhobosMail.Version) return;
        (storyOf, storyVersion) = (tieShown, PhobosMail.Version);
        story = MailTieList.Story(tieShown);
        if (Seen.Wants("radio.mail-ties", null, "story")) Seen.Note("radio.mail-ties", null, tieShown.Who + ": " + story.Count + " letters", "story");
    }

    /// <summary>The story of the tie shown, in <paramref name="rect"/>.</summary>
    void Story(Rect rect, TieLine line)
    {
        ReadStory();
        Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.04f));
        Color colour = TieColours[line.Kind];
        KitRows.Edge(rect, colour);
        var inner = rect.ContractedBy(8f);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Color.white))
            Widgets.Label(new Rect(inner.x + 4f, inner.y, inner.width - 330f, 24f), "PhobosRadioTies_StoryTitle".Translate(line.Who.Named("WHO")).Resolve().Truncate(inner.width - 330f));
        // Where they stand, and what the next stage would give.
        // Radio 0.280.0 (MA64): a tie with a town opens its sheet.
        if (Window_TownSheet.Has(line.Far))
        {
            if (Widgets.ButtonText(new Rect(inner.xMax - 320f, inner.y, 110f, 22f), "PhobosRadioSheet_Open".Translate())) Window_TownSheet.Open((RimWorld.Planet.Settlement)line.Far!);
        }
        var meter = new Rect(inner.xMax - 200f, inner.y + 6f, 120f, 8f);
        if (line.Stages > 0) KitRows.SegmentMeter(meter, line.Stage, line.Stages, line.Stages + 1, colour, colour, new Color(1f, 1f, 1f, 0.12f));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft))
        {
            Widgets.Label(new Rect(meter.xMax + 8f, inner.y, 80f, 18f), line.StageLabel.Length > 0 ? line.StageLabel.CapitalizeFirst() : "PhobosRadioTies_NoStage".Translate().Resolve());
            string next = line.Next.Length > 0 ? "PhobosRadioTies_StoryNext".Translate(line.Next.Named("NEXT")).Resolve() : "PhobosRadioTies_StoryLast".Translate().Resolve();
            Widgets.Label(new Rect(inner.x + 4f, inner.y + 22f, inner.width - 8f, 18f), next.Truncate(inner.width - 8f));
        }
        if (story.Count == 0)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(inner.x + 4f, inner.y + 46f, inner.width - 8f, 22f), "PhobosRadioTies_StoryNone".Translate());
            return;
        }
        // The strip, from the first letter kept to now: theirs above, ours below.
        long first = story[0].At, now = Find.TickManager.TicksAbs, span = System.Math.Max(GenDate.TicksPerDay, now - first);
        float Share(long at) => Mathf.Clamp01((at - first) / (float)span);
        const float Mark = 0.004f;
        var theirs = new List<KitSpan>();
        var ours = new List<KitSpan>();
        foreach (TieEvent each in story)
            (each.FromThem ? theirs : ours).Add(new KitSpan(Share(each.At), Mathf.Min(1f, Share(each.At) + Mark), each.FromThem ? colour : Color.white));
        float stripX = inner.x + 70f, stripW = inner.width - 74f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft))
        {
            Widgets.Label(new Rect(inner.x + 4f, inner.y + 44f, 66f, KitTimeStrip.Height), "PhobosRadioTies_StoryTheirs".Translate());
            Widgets.Label(new Rect(inner.x + 4f, inner.y + 44f + KitTimeStrip.Height + 2f, 66f, KitTimeStrip.Height), "PhobosRadioTies_StoryOurs".Translate());
        }
        KitTimeStrip.Draw(new Rect(stripX, inner.y + 44f, stripW, KitTimeStrip.Height), theirs, now: 1f);
        KitTimeStrip.Draw(new Rect(stripX, inner.y + 44f + KitTimeStrip.Height + 2f, stripW, KitTimeStrip.Height), ours, now: 1f);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft))
        {
            var tile = home.Tile;
            Widgets.Label(new Rect(stripX, inner.y + 44f + 2f * KitTimeStrip.Height + 2f, 200f, 16f), MailPaper.DateAt(first, tile));
            using (new TextBlock(TextAnchor.UpperRight)) Widgets.Label(new Rect(stripX + stripW - 200f, inner.y + 44f + 2f * KitTimeStrip.Height + 2f, 200f, 16f), "PhobosRadioTies_StoryNow".Translate());
        }
        // What came of the latest, a line each.
        float y = inner.y + 44f + 2f * KitTimeStrip.Height + 20f;
        foreach (TieEvent each in story.AsEnumerable().Reverse().Where(static each => each.Results.Count > 0).Take(StoryLatest))
        {
            if (y + MailResultsView.LineHigh > inner.yMax) break;
            List<(MailResult Result, string Line)> lines = MailResultsView.Lines(each.Results.Take(2));
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(inner.x + 4f, y, 180f, MailResultsView.LineHigh), each.What.Truncate(176f));
            MailResultsView.DrawLines(new Rect(inner.x + 188f, y, inner.width - 192f, lines.Count * MailResultsView.LineHigh), lines);
            y += lines.Count * MailResultsView.LineHigh + 2f;
        }
    }
}
