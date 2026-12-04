using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Radio.UI;

/// <summary>
/// What has come (Radio 0.184.0; the record's ML1, ML2 and ML4): the list at the left, the letter on its paper at the right, under that the way it came in words, what it means for the
/// colony, and what can be done about it. A letter is read once it has lain open for a moment.
/// </summary>
public sealed partial class Window_RadioMail
{
    enum Only { All, Unread, Pinned }

    const float RowHigh = 50f, ListWidth = 372f, ButtonHigh = 28f;
    /// <summary>How long a letter must be on screen to count as read, in real seconds: longer than it takes to click past it.</summary>
    const float ReadSeconds = 0.6f;
    const int ActionTicks = 120;

    readonly QuickSearchWidget search = new();
    readonly List<PhobosMessage> rows = new();
    readonly List<MailAction> actions = new();
    string searched = "";
    Only filter;
    bool onlyHere;
    int rowsVersion = -1, actionsTick = -99999;
    PhobosMessage? selected;
    float openedAt;
    Vector2 rowsScroll, paperScroll, noteScroll;

    void Select(PhobosMessage message)
    {
        if (!rows.Contains(message))
        {
            // It may be hidden by what was looked for before: the letter asked for comes first.
            filter = Only.All;
            onlyHere = false;
            search.Reset();
            rowsVersion = -1;
        }
        selected = message;
        openedAt = Time.realtimeSinceStartup;
        string way = message.marks.Count == 0 ? "none" : message.marks.Any(mark => mark.way is { high: true }) ? "high" : "ground";
        if (Seen.Wants("radio.mail-read", null, way))
            Seen.Note("radio.mail-read", null, message.from + ": " + string.Join(", ", message.marks.Select(mark => mark.place)), way, new[] { new KeyValuePair<string, double>("marks", message.marks.Count) });
        paperScroll = noteScroll = Vector2.zero;
        actionsTick = readTick = -99999;
        ReadInbox();
        int row = rows.FindIndex(each => each.id == message.id);
        if (row >= 0 && (row * RowHigh < rowsScroll.y || (row + 1) * RowHigh > rowsScroll.y + 300f)) rowsScroll.y = Mathf.Max(0f, (row - 2) * RowHigh);
    }

    void ReadInbox()
    {
        string looked = search.filter.Text;
        if (rowsVersion == PhobosMail.Version && searched == looked) return;
        rowsVersion = PhobosMail.Version;
        searched = looked;
        rows.Clear();
        foreach (PhobosMessage message in PhobosMail.Messages.Concat(RadioMail.OldLetters()))
        {
            if (filter == Only.Unread && message.read && message != selected || filter == Only.Pinned && !message.pinned || onlyHere && message.home != home.Parent) continue;
            if (looked.Length > 0 && !MailboxRule.Matches(looked, message.from, message.fromWhere, message.subject, message.words, message.homeName, message.kind?.label, MailRoutes.Text(message.marks))) continue;
            rows.Add(message);
        }
        // The newest first; of two that came together, the more urgent.
        rows.SortByDescending(message => message.arrivedAt, message => (int)message.grade);
        search.noResultsMatched = rows.Count == 0 && looked.Length > 0;
        // Old letters are made afresh each time: the one that is open is found again by its number.
        if (selected != null) selected = rows.FirstOrDefault(message => message.id == selected.id) ?? (PhobosMail.Messages.Contains(selected) ? selected : null);
        if (selected != null && looked.Length > 0 && !rows.Contains(selected)) selected = null;
    }

    void Inbox(Rect rect)
    {
        ReadInbox();
        List(new Rect(rect.x, rect.y, ListWidth, rect.height));
        var right = new Rect(rect.x + ListWidth + 10f, rect.y, rect.width - ListWidth - 10f, rect.height);
        if (selected == null)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Soft))
                Widgets.Label(right.ContractedBy(40f), (PhobosMail.Messages.Count == 0 && rows.Count == 0 ? "PhobosRadioPost_Empty" : "PhobosRadioPost_PickOne").Translate());
            return;
        }
        Letter(right, selected);
        // Read only where it can be seen to be: a letter that opened by itself behind something else stays new.
        if (!selected.read && Event.current.type == EventType.Repaint && Time.realtimeSinceStartup - openedAt > ReadSeconds) PhobosMail.SetRead(selected);
    }

    // ---- The list ----

    void List(Rect rect)
    {
        search.OnGUI(new Rect(rect.x, rect.y, rect.width, QuickSearchWidget.WidgetHeight), () => rowsScroll = Vector2.zero);
        float y = rect.y + QuickSearchWidget.WidgetHeight + 4f, x = rect.x;
        void Filter(Only which, string label)
        {
            if (PhobosRows.Toggle(new Rect(x, y, 76f, 22f), label, filter == which)) { filter = which; rowsVersion = -1; rowsScroll = Vector2.zero; }
            x += 79f;
        }
        Filter(Only.All, "PhobosRadioPost_FilterAll".Translate());
        Filter(Only.Unread, "PhobosRadioPost_FilterUnread".Translate());
        Filter(Only.Pinned, "PhobosRadioPost_FilterPinned".Translate());
        if (Find.Maps.Count(static each => each.IsPlayerHome) > 1
            && PhobosRows.Switch(new Rect(x, y, rect.xMax - x, 22f), "PhobosRadioPost_FilterHere".Translate(), onlyHere, "PhobosRadioPost_FilterHereTip".Translate(home.Parent.LabelCap.Named("HOME"))))
        {
            onlyHere = !onlyHere;
            rowsVersion = -1;
        }
        y += 27f;
        var foot = new Rect(rect.x, rect.yMax - 18f, rect.width, 18f);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft))
            Widgets.Label(foot, "PhobosRadioPost_Kept".Translate(PhobosMail.Messages.Count.ToString("N0").Named("COUNT"), Phobos.Framework.FrameworkMod.Settings.mostMailKept.ToString("N0").Named("MOST")));
        TooltipHandler.TipRegion(foot, "PhobosRadioPost_KeptTip".Translate());
        var outer = new Rect(rect.x, y, rect.width, foot.y - y - 2f);
        var view = new Rect(0f, 0f, rect.width - 16f, rows.Count * RowHigh);
        Widgets.BeginScrollView(outer, ref rowsScroll, view);
        int first = Mathf.Max(0, (int)(rowsScroll.y / RowHigh)), last = Mathf.Min(rows.Count - 1, (int)((rowsScroll.y + outer.height) / RowHigh));
        PhobosMessage? picked = null;
        for (int i = first; i <= last; i++)
            if (Row(new Rect(0f, i * RowHigh, view.width, RowHigh - 3f), rows[i])) picked = rows[i];
        Widgets.EndScrollView();
        if (picked == null || picked == selected) return;
        SoundDefOf.PageChange.PlayOneShotOnCamera();
        Select(picked);
    }

    bool Row(Rect row, PhobosMessage message)
    {
        Widgets.DrawBoxSolid(row, RowFill);
        if (selected != null && message.id == selected.id) Widgets.DrawHighlightSelected(row);
        Widgets.DrawHighlightIfMouseover(row);
        PhobosRows.Edge(row, message.read ? new Color(1f, 1f, 1f, 0.08f) : GradeColour(message.grade));
        GUI.color = message.read ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
        GUI.DrawTexture(new Rect(row.x + 9f, row.y + 9f, 28f, 28f), (message.kind?.Icon) ?? SatelliteTextures.Mail, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
        if (!message.read)
        {
            GUI.color = PhobosWidgets.Caution;
            GUI.DrawTexture(new Rect(row.x + 31f, row.y + 5f, 9f, 9f), MailPaper.Disc);
            GUI.color = Color.white;
        }
        string when = ((int)Math.Max(0L, Find.TickManager.TicksAbs - message.arrivedAt)).ToStringTicksToPeriod(allowSeconds: false, shortForm: true);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, message.read ? Soft : Color.white))
            Widgets.Label(new Rect(row.x + 46f, row.y + 2f, row.width - 106f, 24f), (message.read ? message.from : "<b>" + message.from + "</b>").Truncate(row.width - 108f));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, Soft)) Widgets.Label(new Rect(row.xMax - 64f, row.y + 5f, 60f, 18f), when);
        // At the right of the second line, in words: how urgent, kept by a pin, from somebody new.
        float right = row.xMax - 4f;
        void Mark(string text, Color colour)
        {
            using (new TextBlock(GameFont.Tiny)) right -= Text.CalcSize(text).x + 10f;
            PhobosRows.Pill(right, row.y + 27f, text, colour);
            right -= 4f;
        }
        if (message.grade > MailGrade.Routine) Mark(GradeText(message.grade), GradeColour(message.grade));
        if (message.pinned) Mark("PhobosRadioPost_Pinned".Translate().Resolve(), PhobosWidgets.Good);
        if (message.stranger && PhobosMail.SenderOf(message.sender) is { known: false }) Mark("PhobosRadioPost_Stranger".Translate().Resolve(), PhobosWidgets.Caution);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(row.x + 46f, row.y + 26f, right - row.x - 48f, 20f), message.subject.Truncate(right - row.x - 50f));
        return Widgets.ButtonInvisible(row);
    }

    // ---- The letter ----

    void Letter(Rect rect, PhobosMessage message)
    {
        ReadActions(message);
        float buttons = ActionsHigh(rect.width), noteHigh = 0f;
        if (message.note.Length > 0)
            using (new TextBlock(GameFont.Small)) noteHigh = Mathf.Min(rect.height * 0.30f, Text.CalcHeight(message.note, rect.width - 34f) + 12f);
        float y = rect.yMax - buttons;
        Buttons(new Rect(rect.x, y, rect.width, buttons), message);
        if (noteHigh > 0f)
        {
            y -= noteHigh + 6f;
            Note(new Rect(rect.x, y, rect.width, noteHigh), message.note);
        }
        y -= 26f;
        Route(new Rect(rect.x, y, rect.width, 20f), message);
        MailPaper.Draw(new Rect(rect.x, rect.y, rect.width - 4f, y - rect.y - 8f), message, ref paperScroll);
    }

    void Note(Rect rect, string note)
    {
        Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.045f));
        PhobosRows.Edge(rect, SkyArc.DownColour);
        float wide = rect.width - 34f, high;
        using (new TextBlock(GameFont.Small))
        {
            high = Text.CalcHeight(note, wide);
            var view = new Rect(0f, 0f, rect.width - 16f, high + 8f);
            Widgets.BeginScrollView(rect, ref noteScroll, view);
            Widgets.Label(new Rect(12f, 5f, wide, high), note);
            Widgets.EndScrollView();
        }
    }

    /// <summary>The way it came in words, each way's beside its colour: "Saltmarsh, satellite VOX-1, Amber Eyrie".</summary>
    static void Route(Rect rect, PhobosMessage message)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft))
        {
            float x = rect.x + 2f;
            void Word(string text, Color colour)
            {
                GUI.color = colour;
                float wide = Text.CalcSize(text).x;
                if (x + wide > rect.xMax) text = text.Truncate(Mathf.Max(10f, rect.xMax - x));
                Widgets.Label(new Rect(x, rect.y, wide + 4f, rect.height), text);
                x += wide + 5f;
            }
            Word("PhobosRadioPost_Route".Translate().Resolve(), Soft);
            if (message.marks.Count == 0) Word("PhobosRadioPost_RouteUnknown".Translate().Resolve(), Soft);
            for (int i = 0; i < message.marks.Count && x < rect.xMax; i++)
            {
                MailPostmark mark = message.marks[i];
                if (i > 0) Word(mark.way == null || i > 1 && message.marks[i - 1].way == mark.way ? ">" : "> " + mark.WayLabel + " >", mark.way?.colour ?? Soft);
                Word(mark.place, Color.white);
            }
            GUI.color = Color.white;
        }
        if (message.marks.Count == 0 || !Mouse.IsOver(rect)) return;
        TooltipHandler.TipRegion(rect, message.marks.Select(mark => mark.WayLabel.Length > 0
            ? "PhobosRadioPost_RouteLineBy".Translate(MailPaper.DateAt(mark.at, mark.tile).Named("DATE"), mark.place.Named("PLACE"), mark.WayLabel.Named("WAY")).Resolve()
            : "PhobosRadioPost_RouteLine".Translate(MailPaper.DateAt(mark.at, mark.tile).Named("DATE"), mark.place.Named("PLACE")).Resolve()).ToLineList());
    }

    // ---- What can be done ----

    void ReadActions(PhobosMessage message)
    {
        int now = Find.TickManager.TicksGame;
        if (now - actionsTick < ActionTicks && now >= actionsTick) return;
        actionsTick = now;
        actions.Clear();
        MailSender? sender = PhobosMail.SenderOf(message.sender);
        if (sender is { known: false, blocked: false })
        {
            actions.Add(new MailAction("PhobosRadioPost_Accept".Translate().Resolve(), () => PhobosMail.Know(message.sender, message.from), null, "PhobosRadioPost_AcceptTip".Translate(message.from.Named("FROM")).Resolve()));
            actions.Add(new MailAction("PhobosRadioPost_Block".Translate().Resolve(), () => Block(sender), null, "PhobosRadioPost_BlockTip".Translate(message.from.Named("FROM")).Resolve()));
        }
        if (message.kind != null) actions.AddRange(message.kind.Worker.Actions(message));
        // What the world writes is answered in its own ways, or not at all.
        if (message.kind?.Worker is not RadioMailWorld && message.place is MapParent { Destroyed: false } writer && writer != home.Parent && message.kind != RadioMailDefOf.PhobosRadio_Research && message.kind != RadioMailDefOf.PhobosRadio_ResearchOffer)
            actions.Insert(0, new MailAction("PhobosRadioPost_Answer".Translate().Resolve(), () => WriteTo(writer, message.grade),
                places.Contains(writer) ? null : "PhobosRadioMail_NoneServesBoth".Translate(writer.LabelCap.Named("TOWN")).Resolve(), "PhobosRadioPost_AnswerTip".Translate(writer.LabelCap.Named("PLACE")).Resolve()));
        if (RadioMail.IsOld(message)) return;
        actions.Add(new MailAction((message.pinned ? "PhobosRadioPost_Unpin" : "PhobosRadioPost_Pin").Translate().Resolve(), () => PhobosMail.SetPinned(message, !message.pinned), null, "PhobosRadioPost_PinTip".Translate().Resolve()));
        actions.Add(new MailAction("PhobosRadioPost_MarkUnread".Translate().Resolve(), () =>
        {
            PhobosMail.SetRead(message, read: false);
            // It would be read again at once were it left open.
            selected = null;
        }, null, "PhobosRadioPost_MarkUnreadTip".Translate().Resolve()));
        actions.Add(new MailAction("PhobosRadioPost_Throw".Translate().Resolve(), () => Throw(message), null, "PhobosRadioPost_ThrowTip".Translate().Resolve()));
    }

    void Throw(PhobosMessage message)
    {
        // The next one down the list is opened, so that a full box can be gone through one after another.
        int row = rows.IndexOf(message);
        PhobosMail.Discard(message);
        selected = null;
        ReadInbox();
        if (rows.Count > 0 && row >= 0) Select(rows[Mathf.Min(row, rows.Count - 1)]);
    }

    static void Block(MailSender sender)
    {
        PhobosMail.SetBlocked(sender, true);
        Messages.Message("PhobosRadioPost_Blocked".Translate(sender.name.Named("FROM")), MessageTypeDefOf.TaskCompletion, historical: false);
    }

    static float WidthOf(MailAction action)
    {
        using (new TextBlock(GameFont.Small)) return Mathf.Max(90f, Text.CalcSize(action.Label).x + 22f);
    }

    float ActionsHigh(float width)
    {
        float x = 0f, high = ButtonHigh;
        foreach (MailAction action in actions)
        {
            float wide = WidthOf(action);
            if (x > 0f && x + wide > width) { x = 0f; high += ButtonHigh + 4f; }
            x += wide + 6f;
        }
        return high;
    }

    void Buttons(Rect rect, PhobosMessage message)
    {
        float x = rect.x, y = rect.y;
        MailAction? done = null;
        foreach (MailAction action in actions)
        {
            float wide = WidthOf(action);
            if (x > rect.x && x + wide > rect.xMax) { x = rect.x; y += ButtonHigh + 4f; }
            var box = new Rect(x, y, wide, ButtonHigh);
            if (Widgets.ButtonText(box, action.Label, active: action.Refusal == null) && action.Refusal == null) done = action;
            if ((action.Refusal ?? action.Tip) is { } tip) TooltipHandler.TipRegion(box, tip);
            x += wide + 6f;
        }
        if (done == null) return;
        done.Do();
        actionsTick = readTick = -99999;
        if (Seen.Wants("radio.mail-action", null, message.kind?.defName)) Seen.Note("radio.mail-action", null, done.Label + ": " + message.from, message.kind?.defName);
    }
}
