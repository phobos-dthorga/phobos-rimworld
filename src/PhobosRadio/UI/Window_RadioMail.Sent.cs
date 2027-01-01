using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Sent (Radio 0.266.0; docs/development/radio-mail-answers.md, MA40 and MA41): every piece this home sent that is done, the newest first, with how it ended, the way it took,
/// the answer it got and what came of it. Under way stays the live view of what is still going.
/// <para>Cost: its rows are written again only when the mail changes, and only while the pane is open; the frame draws the rows in view.</para>
/// </summary>
public sealed partial class Window_RadioMail
{
    const float SentRowBase = 52f;

    sealed record SentRow(MailSent Record, Texture2D Icon, string Title, string When, string State, Color StateColour, List<(MailResult Result, string Line)> Lines)
    {
        public float High => SentRowBase + Lines.Count * MailResultsView.LineHigh + (Lines.Count > 0 ? 4f : 0f);
    }

    readonly List<SentRow> sentRows = new();
    int sentVersion = -1;
    Map? sentHome;
    Vector2 sentScroll;

    void ReadSent()
    {
        if (sentVersion == PhobosMail.Version && sentHome == home) return;
        (sentVersion, sentHome) = (PhobosMail.Version, home);
        sentRows.Clear();
        IReadOnlyList<MailSent> all = PhobosMail.Sent;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            MailSent record = all[i];
            if (record.home != home.Parent) continue;
            Texture2D icon = DefDatabase<SatelliteMailDef>.GetNamedSilentFail(record.kindName)?.Icon ?? SatelliteTextures.Mail;
            PlanetTile tile = home.Tile;
            string when = "PhobosRadioSent_When".Translate(MailPaper.DateAt(record.sentAt, tile).Named("SENT"), record.way.Named("WAY"), MailPaper.DateAt(record.endedAt, tile).Named("ENDED")).Resolve();
            if (SizeOf(record) is { Length: > 0 } size) when += " " + "PhobosRadioSent_Size".Translate(size.Named("SIZE")).Resolve();
            (string state, Color colour) = record.state switch
            {
                MailSentState.Answered => ("PhobosRadioSent_Answered".Translate().Resolve(), PhobosWidgets.Good),
                MailSentState.Lost => ("PhobosRadioSent_Lost".Translate().Resolve(), PhobosWidgets.Bad),
                MailSentState.CalledBack => ("PhobosRadioSent_CalledBack".Translate().Resolve(), Soft),
                _ => ("PhobosRadioSent_Arrived".Translate().Resolve(), PhobosWidgets.Good),
            };
            // Radio 0.267.0 (MA8): a reply says which letter it answered, while that letter is kept.
            string title = record.answers > 0 && PhobosMail.WithId(record.answers) is { } answered
                ? "PhobosRadioSent_TitleAnswering".Translate(record.what.Named("WHAT"), record.to.Named("TO"), answered.subject.Named("SUBJECT")).Resolve()
                : "PhobosRadioSent_Title".Translate(record.what.Named("WHAT"), record.to.Named("TO")).Resolve();
            sentRows.Add(new SentRow(record, icon, title, when, state, colour, MailResultsView.Lines(record.results)));
        }
    }

    /// <summary>How big what was sent was, and its answer where one came; "" where that was not kept.</summary>
    static string SizeOf(MailSent record) => record.kilobytesThere <= 0f ? "" : SatelliteMail.SizesText(record.kilobytesThere * 8000.0, record.kilobytesBack * 8000.0);

    void Sent(Rect rect)
    {
        ReadSent();
        if (sentRows.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Soft)) Widgets.Label(rect.ContractedBy(40f), "PhobosRadioSent_None".Translate());
            return;
        }
        // Radio 0.281.0 (MA65): what all of it did, as a picture.
        var head = new Rect(rect.x, rect.y, rect.width, 24f);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(head.x, head.y, head.width - 190f, head.height), "PhobosRadioDid_SentHead".Translate());
        var did = new Rect(head.xMax - 180f, head.y, 180f, head.height);
        TooltipHandler.TipRegion(did, "PhobosRadioDid_OpenTip".Translate());
        if (Widgets.ButtonText(did, "PhobosRadioDid_Open".Translate())) Window_MailDid.Open(home);
        rect.yMin = head.yMax + 4f;
        float high = 0f;
        foreach (SentRow row in sentRows) high += row.High + 4f;
        var view = new Rect(0f, 0f, rect.width - 16f, high);
        Widgets.BeginScrollView(rect, ref sentScroll, view);
        try
        {
            float y = 0f;
            foreach (SentRow row in sentRows)
            {
                var box = new Rect(0f, y, view.width, row.High);
                y += row.High + 4f;
                if (box.yMax < sentScroll.y || box.y > sentScroll.y + rect.height) continue;
                SentLine(box, row);
            }
        }
        finally
        {
            Widgets.EndScrollView();
        }
    }

    void SentLine(Rect box, SentRow row)
    {
        Widgets.DrawBoxSolid(box, new Color(1f, 1f, 1f, 0.035f));
        KitRows.Edge(box, row.StateColour);
        GUI.DrawTexture(new Rect(box.x + 10f, box.y + 10f, 28f, 28f), row.Icon, ScaleMode.ScaleToFit);
        float pill;
        using (new TextBlock(GameFont.Tiny)) pill = Text.CalcSize(row.State).x + 16f;
        KitRows.Pill(new Rect(box.xMax - pill - 8f, box.y + 6f, pill, KitRows.PillHeight), row.State, row.StateColour);
        float right = box.xMax - pill - 16f;
        // MA41: the letter that answered it, while it is kept.
        if (PhobosMail.AnswerTo(row.Record) is { } answer)
        {
            var show = new Rect(box.xMax - 130f, box.y + 26f, 122f, 22f);
            if (Widgets.ButtonText(show, "PhobosRadioSent_ShowAnswer".Translate()))
            {
                pane = Pane.Inbox;
                Select(answer);
            }
            right = Mathf.Min(right, show.x - 8f);
        }
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(box.x + 48f, box.y + 5f, right - box.x - 48f, 24f), row.Title.Truncate(right - box.x - 48f));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(box.x + 48f, box.y + 28f, right - box.x - 48f, 20f), row.When.Truncate(right - box.x - 48f));
        if (row.Lines.Count > 0) MailResultsView.DrawLines(new Rect(box.x + 48f, box.y + SentRowBase, box.width - 56f, row.Lines.Count * MailResultsView.LineHigh), row.Lines);
    }
}
