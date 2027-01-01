using System;
using Phobos.Framework.WorldMap;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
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
    /// <summary>The inbox's name, as saves and other mods know it (<see cref="PhobosLists"/>); its rows are <see cref="PhobosMessage"/>.</summary>
    public const string InboxList = "PhobosRadio.Mail.Inbox";

    /// <summary>
    /// The name of one folder's list (Radio 0.220.0): the inbox's own for no folder, and for a folder the inbox's with its defName after a dot, as in
    /// "PhobosRadio.Mail.Inbox.PhobosRadio_Care". Each folder keeps its own order and ticks.
    /// </summary>
    public static string InboxListOf(PhobosMailFolderDef? folder) => folder == null ? InboxList : InboxList + "." + folder.defName;

    const float RowHigh = 50f, ListWidth = 372f, ButtonHigh = 28f, TickWide = 22f, ManyHigh = 24f, FolderHigh = 24f;
    /// <summary>How long a letter must be on screen to count as read, in real seconds: longer than it takes to click past it.</summary>
    const float ReadSeconds = 0.6f;
    const int ActionTicks = 120, RowWordsTicks = 250;
    const float WritersWide = 96f;
    string? writersWords, writersTip;

    /// <summary>What a row says, made once and kept until the mail changes: its names cut to fit, how long ago it came, and its marks with their widths.</summary>
    sealed class RowWords
    {
        public string From = "", When = "", Subject = "", Size = "";
        public float SizeWide;
        public readonly List<(string text, Color colour, float wide)> Marks = new();
    }

    readonly List<PhobosMessage> letters = new();
    readonly List<int> shownIds = new();
    readonly ListTicks<int> ticks = new();
    readonly Dictionary<int, RowWords> rowWords = new();
    readonly List<MailAction> actions = new();
    readonly Func<PhobosMessage, bool> isOpen;
    readonly Dictionary<string, PhobosListBar<PhobosMessage>> inboxBars = new();
    /// <summary>The folder shown, or null for the inbox; and the folders there are, in their order, read once.</summary>
    PhobosMailFolderDef? folder;
    bool folderRead;
    static List<PhobosMailFolderDef>? folders;
    readonly List<(PhobosMailFolderDef? folder, string words, float wide, string tip)> folderWords = new();
    int folderWordsVersion = -1;
    (string label, string tip, float wide)[]? manyWords;
    string keptWords = "", manyCountWords = "";
    int manyCount = -1, lettersVersion = -1, homesShown = -1, openShown, keptCount = -1, keptMost = -1, rowWordsTick = -99999, actionsTick = -99999;
    float rowWordsWide;
    PhobosMessage? selected;
    float openedAt;
    Vector2 rowsScroll, paperScroll, noteScroll;

    /// <summary>The letters in the list, in its order.</summary>
    IReadOnlyList<PhobosMessage> Rows => InboxBar.Shown;

    static List<PhobosMailFolderDef> Folders => folders ??= DefDatabase<PhobosMailFolderDef>.AllDefsListForReading.OrderBy(static each => each.order).ThenBy(static each => each.defName).ToList();

    /// <summary>The bar of the folder shown: each folder has its own, made when first looked at.</summary>
    PhobosListBar<PhobosMessage> InboxBar
    {
        get
        {
            string list = InboxListOf(folder);
            if (!inboxBars.TryGetValue(list, out PhobosListBar<PhobosMessage>? bar)) inboxBars[list] = bar = InboxBarFor(list);
            return bar;
        }
    }

    PhobosListBar<PhobosMessage> InboxBarFor(string list) => new(list, new ListOrder<PhobosMessage>[]
        {
            new("date", "PhobosRadioList_ByDate".Translate(), static (a, b) => a.arrivedAt.CompareTo(b.arrivedAt), reversedFirst: true),
            new("sender", "PhobosRadioList_BySender".Translate(), static (a, b) => string.Compare(a.from, b.from, StringComparison.CurrentCultureIgnoreCase)),
            new("urgency", "PhobosRadioList_ByUrgency".Translate(), static (a, b) => a.grade.CompareTo(b.grade), reversedFirst: true),
            new("size", "PhobosRadioList_BySize".Translate(), static (a, b) => a.kilobytes.CompareTo(b.kilobytes), reversedFirst: true),
            new("unread", "PhobosRadioList_ByUnread".Translate(), static (a, b) => a.read.CompareTo(b.read)),
        },
        static (message, looked) => ListViewRule.Matches(looked, message.from, message.fromWhere, message.subject, message.words, message.homeName, message.kind?.label, MailRoutes.Text(message.marks)),
        // Of two the chosen order calls equal: the newest first, and of two that came together the more urgent.
        static (a, b) => b.arrivedAt != a.arrivedAt ? b.arrivedAt.CompareTo(a.arrivedAt) : b.grade.CompareTo(a.grade),
        () => rowsScroll = Vector2.zero);

    int RowOf(int id)
    {
        IReadOnlyList<PhobosMessage> rows = Rows;
        for (int i = 0; i < rows.Count; i++)
            if (rows[i].id == id) return i;
        return -1;
    }

    void Select(PhobosMessage message)
    {
        // One opened from an alert or a letter may lie in another folder than the one shown.
        if (!RadioMail.IsOld(message)) ShowFolder(message.kind?.folder);
        // It may be hidden by what was looked for before: the letter asked for comes first. What is ticked stays as the player set it, and the letter is shown all the same.
        if (RowOf(message.id) < 0) InboxBar.ResetSearch();
        selected = message;
        openedAt = Time.realtimeSinceStartup;
        string way = message.marks.Count == 0 ? "none" : message.marks.Any(mark => mark.way is { high: true }) ? "high" : "ground";
        if (Seen.Wants("radio.mail-read", null, way))
            Seen.Note("radio.mail-read", null, message.from + ": " + string.Join(", ", message.marks.Select(mark => mark.place)), way, new[] { new KeyValuePair<string, double>("marks", message.marks.Count) });
        paperScroll = noteScroll = Vector2.zero;
        actionsTick = readTick = -99999;
        ReadInbox();
        int row = RowOf(message.id);
        if (row >= 0 && (row * RowHigh < rowsScroll.y || (row + 1) * RowHigh > rowsScroll.y + 300f)) rowsScroll.y = Mathf.Max(0f, (row - 2) * RowHigh);
    }

    /// <summary>
    /// The list, worked out again only when the mail, the search, the order or a tick changed (<see cref="PhobosListBar{T}"/>): asked every frame, it costs a few comparisons.
    /// The letter that is open is shown whatever is ticked, so one opened from an alert is there, and one just read does not vanish from under the player.
    /// </summary>
    void ReadInbox()
    {
        PhobosListBar<PhobosMessage> bar = InboxBar;
        int homesNow = 0;
        foreach (Map each in Find.Maps)
            if (WorldPlaces.PlayersPlace(each)) homesNow++;
        if (lettersVersion != PhobosMail.Version || homesShown != homesNow || !folderRead)
        {
            (lettersVersion, homesShown, folderRead) = (PhobosMail.Version, homesNow, true);
            letters.Clear();
            foreach (PhobosMessage message in PhobosMail.Messages)
                if (message.kind?.folder == folder) letters.Add(message);
            // Old letters are made afresh each time: the one that is open is found again by its number. They are the inbox's.
            if (folder == null) letters.AddRange(RadioMail.OldLetters());
            bar.SetFilters(InboxFilters(homesNow), "kind", "sender", "home");
        }
        int open = selected?.id ?? 0;
        if (open != openShown)
        {
            openShown = open;
            bar.Stale();
        }
        if (!bar.Refresh(letters, lettersVersion, selected == null ? null : isOpen)) return;
        rowWords.Clear();
        shownIds.Clear();
        foreach (PhobosMessage message in bar.Shown)
            if (!RadioMail.IsOld(message)) shownIds.Add(message.id);
        // A tick on a letter that is no longer shown goes, so nothing out of sight is ever thrown away.
        ticks.KeepOnly(shownIds);
        if (selected == null) return;
        int row = RowOf(selected.id);
        selected = row >= 0 ? bar.Shown[row] : bar.Looked.Length == 0 && PhobosMail.Messages.Contains(selected) ? selected : null;
    }

    /// <summary>What can be ticked: each heading's ticks widen what is shown, and headings narrow each other. The kinds, senders and homes are those the mail holds now.</summary>
    List<ListFilter<PhobosMessage>> InboxFilters(int homesNow)
    {
        var filters = new List<ListFilter<PhobosMessage>>();
        string group = "PhobosRadioList_GroupRead".Translate();
        filters.Add(new("read", group, "new", "PhobosRadioList_New".Translate(), static message => !message.read));
        filters.Add(new("read", group, "read", "PhobosRadioList_Read".Translate(), static message => message.read));
        group = "PhobosRadioList_GroupPinned".Translate();
        filters.Add(new("pinned", group, "pinned", "PhobosRadioList_Pinned".Translate(), static message => message.pinned));
        filters.Add(new("pinned", group, "loose", "PhobosRadioList_NotPinned".Translate(), static message => !message.pinned));
        group = "PhobosRadioList_GroupUrgency".Translate();
        foreach (MailGrade each in GradeSteps)
        {
            MailGrade grade = each;
            filters.Add(new("urgency", group, grade.ToString(), GradeText(grade), message => message.grade == grade));
        }
        group = "PhobosRadioList_GroupFrom".Translate();
        filters.Add(new("from", group, "known", "PhobosRadioList_Known".Translate(), static message => !Stranger(message)));
        filters.Add(new("from", group, "stranger", "PhobosRadioList_Stranger".Translate(), static message => Stranger(message)));
        group = "PhobosRadioList_GroupCode".Translate();
        filters.Add(new("code", group, "sealed", "PhobosRadioList_Sealed".Translate(), static message => message.isSealed));
        filters.Add(new("code", group, "plain", "PhobosRadioList_Plain".Translate(), static message => !message.isSealed));
        if (homesNow > 1)
        {
            group = "PhobosRadioList_GroupHome".Translate();
            foreach (Map each in Find.Maps)
                if (WorldPlaces.PlayersPlace(each) && each.Parent is { } parent)
                    filters.Add(new("home", group, "Place_" + parent.ID, parent.LabelCap, message => message.home == parent));
        }
        group = "PhobosRadioList_GroupKind".Translate();
        foreach (PhobosMailKindDef kind in letters.Where(static message => message.kind != null).Select(static message => message.kind!).Distinct().OrderBy(static kind => kind.label))
            filters.Add(new("kind", group, kind.defName, kind.LabelCap, message => message.kind == kind));
        group = "PhobosRadioList_GroupSender".Translate();
        foreach (IGrouping<string, PhobosMessage> sender in letters.Where(static message => message.sender.Length > 0).GroupBy(static message => message.sender).OrderBy(static sender => sender.First().from, StringComparer.CurrentCultureIgnoreCase))
        {
            string key = sender.Key;
            filters.Add(new("sender", group, key, sender.First().from, message => message.sender == key));
        }
        return filters;
    }

    /// <summary>Whether a letter is the first from somebody the colony has not said it knows.</summary>
    static bool Stranger(PhobosMessage message) => message.stranger && PhobosMail.SenderOf(message.sender) is { known: false };

    /// <summary>Changes to a folder, or to the inbox with null: its own letters, order and ticks. What was ticked in the other goes, as it is no longer in view.</summary>
    void ShowFolder(PhobosMailFolderDef? to)
    {
        if (to == folder) return;
        folder = to;
        folderRead = false;
        ticks.Clear();
        rowsScroll = Vector2.zero;
        if (selected != null && (RadioMail.IsOld(selected) ? to != null : selected.kind?.folder != to)) selected = null;
        if (to != null && Seen.Wants("radio.mail-folder", null, to.defName))
            Seen.Note("radio.mail-folder", null, to.label + ": " + PhobosMail.UnreadIn(to) + " unread", to.defName, new[] { new KeyValuePair<string, double>("unread", PhobosMail.UnreadIn(to)) });
    }

    /// <summary>
    /// The row of folders (Radio 0.220.0): the inbox, then each folder there is, each with how many of its letters are still to be read. Its words are made again only when
    /// the mail changes. Returns the y below it; with no folder Def at all there is no row.
    /// </summary>
    float FolderRow(Rect rect)
    {
        List<PhobosMailFolderDef> all = Folders;
        if (all.Count == 0) return rect.y;
        if (folderWordsVersion != PhobosMail.Version)
        {
            folderWordsVersion = PhobosMail.Version;
            folderWords.Clear();
            using var block = new TextBlock(GameFont.Tiny);
            void Add(PhobosMailFolderDef? each, string name)
            {
                int unread = PhobosMail.UnreadIn(each);
                string words = unread > 0 ? "PhobosRadioPost_FolderCount".Translate(name.Named("FOLDER"), unread.ToString("N0").Named("COUNT")).Resolve() : name;
                string tip = each == null ? "PhobosRadioPost_FolderInboxTip".Translate().Resolve()
                    : (each.description.NullOrEmpty() ? name : each.description) + (each.quiet ? "\n\n" + "PhobosRadioPost_FolderQuietTip".Translate().Resolve() : "");
                folderWords.Add((each, words, Text.CalcSize(words).x + 18f, tip));
            }
            Add(null, "PhobosRadioPost_FolderInbox".Translate().Resolve());
            foreach (PhobosMailFolderDef each in all) Add(each, each.LabelCap.Resolve());
        }
        float x = rect.x;
        foreach ((PhobosMailFolderDef? each, string words, float wide, string tip) in folderWords)
        {
            if (x + wide > rect.xMax) break;
            if (KitRows.Toggle(new Rect(x, rect.y, wide, FolderHigh - 2f), words, each == folder, tip))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                ShowFolder(each);
                ReadInbox();
                break;
            }
            x += wide + 4f;
        }
        // Radio 0.224.0: who writes by themself, beside the folder their letters come to.
        if (Window_PhobosWriters.Concerns(folder) && x + WritersWide <= rect.xMax)
        {
            var who = new Rect(rect.xMax - WritersWide, rect.y, WritersWide, FolderHigh - 2f);
            TooltipHandler.TipRegion(who, writersTip ??= "PhobosWriters_ButtonTip".Translate());
            using (new TextBlock(GameFont.Tiny))
                if (Widgets.ButtonText(who, writersWords ??= "PhobosWriters_Button".Translate())) Window_PhobosWriters.Open(home);
        }
        return rect.y + FolderHigh + 2f;
    }

    void Inbox(Rect rect)
    {
        ReadInbox();
        List(new Rect(rect.x, rect.y, ListWidth, rect.height));
        var right = new Rect(rect.x + ListWidth + 10f, rect.y, rect.width - ListWidth - 10f, rect.height);
        if (selected == null)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Soft))
                Widgets.Label(right.ContractedBy(40f), letters.Count > 0 ? "PhobosRadioPost_PickOne".Translate()
                    : folder == null ? "PhobosRadioPost_Empty".Translate() : "PhobosRadioPost_FolderEmpty".Translate(folder.LabelCap.Named("FOLDER")));
            return;
        }
        Letter(right, selected);
        // Read only where it can be seen to be: a letter that opened by itself behind something else stays new.
        if (!selected.read && Event.current.type == EventType.Repaint && Time.realtimeSinceStartup - openedAt > ReadSeconds) PhobosMail.SetRead(selected);
    }

    // ---- The list ----

    void List(Rect rect)
    {
        float y = FolderRow(rect);
        PhobosListBar<PhobosMessage> bar = InboxBar;
        y += bar.Draw(new Rect(rect.x, y, rect.width, 0f));
        y = Many(new Rect(rect.x, y, rect.width, ManyHigh));
        IReadOnlyList<PhobosMessage> rows = bar.Shown;
        var foot = new Rect(rect.x, rect.yMax - 18f, rect.width, 18f);
        int most = Phobos.Framework.FrameworkMod.Settings.mostMailKept;
        if (keptCount != PhobosMail.Messages.Count || keptMost != most)
        {
            (keptCount, keptMost) = (PhobosMail.Messages.Count, most);
            keptWords = "PhobosRadioPost_Kept".Translate(keptCount.ToString("N0").Named("COUNT"), most.ToString("N0").Named("MOST"));
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(foot, keptWords);
        if (Mouse.IsOver(foot)) TooltipHandler.TipRegion(foot, "PhobosRadioPost_KeptTip".Translate());
        var outer = new Rect(rect.x, y, rect.width, foot.y - y - 2f);
        var view = new Rect(0f, 0f, rect.width - 16f, rows.Count * RowHigh);
        int now = Find.TickManager.TicksGame;
        // How long ago a letter came goes on changing; its other words only with the mail or the list's width.
        if (now - rowWordsTick >= RowWordsTicks || now < rowWordsTick || rowWordsWide != view.width)
        {
            (rowWordsTick, rowWordsWide) = (now, view.width);
            rowWords.Clear();
        }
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

    /// <summary>
    /// One thing done to many letters (Radio 0.219.0): a box that ticks every letter shown, and for those ticked, read or new, pinned or not, and thrown away. Returns the y below it.
    /// Presentation only: <see cref="PhobosMail"/> does each as one change.
    /// </summary>
    float Many(Rect rect)
    {
        bool all = ticks.AllOf(shownIds), was = all;
        Widgets.Checkbox(rect.x + 5f, rect.y + 3f, ref all, 18f, disabled: shownIds.Count == 0);
        var box = new Rect(rect.x, rect.y, TickWide + 6f, rect.height);
        if (Mouse.IsOver(box)) TooltipHandler.TipRegion(box, "PhobosRadioPost_ManyAllTip".Translate());
        if (all != was) ticks.SetAll(shownIds, all);
        float x = box.xMax + 2f;
        if (ticks.Count == 0)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(x, rect.y, rect.xMax - x, rect.height), "PhobosRadioPost_ManyHint".Translate());
            return rect.yMax + 3f;
        }
        if (manyWords == null)
        {
            manyWords = new (string, string, float)[]
            {
                ("PhobosRadioPost_ManyRead".Translate(), "PhobosRadioPost_ManyReadTip".Translate(), 0f),
                ("PhobosRadioPost_ManyUnread".Translate(), "PhobosRadioPost_ManyUnreadTip".Translate(), 0f),
                ("PhobosRadioPost_Pin".Translate(), "PhobosRadioPost_ManyPinTip".Translate(), 0f),
                ("PhobosRadioPost_Unpin".Translate(), "PhobosRadioPost_ManyUnpinTip".Translate(), 0f),
                ("PhobosRadioPost_Throw".Translate(), "PhobosRadioPost_ManyThrowTip".Translate(), 0f),
            };
            using (new TextBlock(GameFont.Tiny))
                for (int i = 0; i < manyWords.Length; i++) manyWords[i].wide = Text.CalcSize(manyWords[i].label).x + 12f;
        }
        // From the right, so the count takes what room is left.
        float right = rect.xMax;
        int pressed = -1;
        for (int i = manyWords.Length - 1; i >= 0; i--)
        {
            right -= manyWords[i].wide;
            if (KitRows.Toggle(new Rect(right, rect.y + 1f, manyWords[i].wide, rect.height - 2f), manyWords[i].label, false, manyWords[i].tip)) pressed = i;
            right -= 3f;
        }
        if (manyCount != ticks.Count)
        {
            manyCount = ticks.Count;
            manyCountWords = "PhobosRadioPost_ManyCount".Translate(manyCount.ToString("N0").Named("COUNT"));
        }
        if (right - x > 20f)
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(x, rect.y, right - x, rect.height), manyCountWords);
        switch (pressed)
        {
            case 0: PhobosMail.SetRead(ticks.All, true); break;
            case 1:
                // The open one would be read again at once were it left open.
                if (selected != null && ticks.Has(selected.id)) selected = null;
                PhobosMail.SetRead(ticks.All, false);
                break;
            case 2: PhobosMail.SetPinned(ticks.All, true); break;
            case 3: PhobosMail.SetPinned(ticks.All, false); break;
            case 4: ThrowMany(); break;
        }
        if (pressed >= 0 && Seen.Wants("radio.mail-many", null, pressed.ToString())) Seen.Note("radio.mail-many", null, manyWords[pressed].label + ": " + ticks.Count, pressed.ToString());
        return rect.yMax + 3f;
    }

    /// <summary>Asks before many letters go: how many, that pinned ones stay, and how many of them are not yet read.</summary>
    void ThrowMany()
    {
        (int all, int pinned, int unread) = PhobosMail.CountOf(ticks.All);
        int go = all - pinned;
        if (go <= 0)
        {
            Messages.Message("PhobosRadioPost_ManyOnlyPinned".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        string ask = "PhobosRadioPost_ManyThrowAsk".Translate(go.ToString("N0").Named("COUNT"));
        if (unread > 0) ask += "\n\n" + "PhobosRadioPost_ManyThrowUnread".Translate(unread.ToString("N0").Named("COUNT"));
        if (pinned > 0) ask += "\n\n" + "PhobosRadioPost_ManyThrowPinned".Translate(pinned.ToString("N0").Named("COUNT"));
        var chosen = new HashSet<int>(ticks.All);
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(ask, () =>
        {
            int gone = PhobosMail.Discard(chosen);
            ticks.Clear();
            if (selected != null && chosen.Contains(selected.id) && !selected.pinned) selected = null;
            Messages.Message("PhobosRadioPost_ManyThrown".Translate(gone.ToString("N0").Named("COUNT")), MessageTypeDefOf.TaskCompletion, historical: false);
        }, destructive: true));
    }

    RowWords WordsOf(PhobosMessage message, float wide)
    {
        if (rowWords.TryGetValue(message.id, out RowWords? words)) return words;
        words = new RowWords
        {
            When = ((int)Math.Max(0L, Find.TickManager.TicksAbs - message.arrivedAt)).ToStringTicksToPeriod(allowSeconds: false, shortForm: true),
        };
        float marks = 0f;
        using (new TextBlock(GameFont.Tiny))
        {
            void Mark(string text, Color colour)
            {
                float markWide = Text.CalcSize(text).x + 10f;
                words.Marks.Add((text, colour, markWide));
                marks += markWide + 4f;
            }
            // At the right of the second line, in words: how urgent, kept by a pin, from somebody new.
            if (message.grade > MailGrade.Routine) Mark(GradeText(message.grade), GradeColour(message.grade));
            if (message.pinned) Mark("PhobosRadioPost_Pinned".Translate(), PhobosWidgets.Good);
            if (Stranger(message)) Mark("PhobosRadioPost_Stranger".Translate(), PhobosWidgets.Caution);
            // Radio 0.635.0 (files-and-sizes.md, DF1): how big it is, under when it came.
            if (message.kilobytes > 0f) (words.Size, words.SizeWide) = (RadioData.Size(message.kilobytes * 8000.0), Text.CalcSize(RadioData.Size(message.kilobytes * 8000.0)).x + 6f);
            words.Subject = message.subject.Truncate(wide - TickWide - 54f - marks - words.SizeWide);
        }
        using (new TextBlock(GameFont.Small)) words.From = (message.read ? message.from : "<b>" + message.from + "</b>").Truncate(wide - TickWide - 108f);
        rowWords[message.id] = words;
        return words;
    }

    bool Row(Rect row, PhobosMessage message)
    {
        RowWords words = WordsOf(message, row.width);
        Widgets.DrawBoxSolid(row, RowFill);
        if (selected != null && message.id == selected.id) Widgets.DrawHighlightSelected(row);
        Widgets.DrawHighlightIfMouseover(row);
        KitRows.Edge(row, message.read ? new Color(1f, 1f, 1f, 0.08f) : GradeColour(message.grade));
        // Radio 0.219.0: the game's own box, so pressing one and dragging over the others ticks or unticks them all; Shift with a click ticks all between two. An old
        // letter, kept with its researcher, can be neither pinned nor thrown away here, and has none.
        if (!RadioMail.IsOld(message))
        {
            bool on = ticks.Has(message.id), was = on;
            Widgets.Checkbox(row.x + 6f, row.y + (row.height - 18f) / 2f, ref on, 18f, paintable: true);
            if (on != was)
            {
                if (on && Event.current.shift) ticks.Through(shownIds, message.id);
                else ticks.Set(message.id, on);
            }
        }
        float left = row.x + TickWide;
        GUI.color = message.read ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
        GUI.DrawTexture(new Rect(left + 9f, row.y + 9f, 28f, 28f), (message.kind?.Icon) ?? SatelliteTextures.Mail, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
        if (!message.read)
        {
            GUI.color = PhobosWidgets.Caution;
            GUI.DrawTexture(new Rect(left + 31f, row.y + 5f, 9f, 9f), MailPaper.Disc);
            GUI.color = Color.white;
        }
        // Radio 0.266.0 (MA12): something came of it since it was read.
        else if (message.newResults)
        {
            GUI.color = PhobosWidgets.Good;
            GUI.DrawTexture(new Rect(left + 31f, row.y + 32f, 9f, 9f), MailPaper.Disc);
            GUI.color = Color.white;
            TooltipHandler.TipRegion(new Rect(left + 27f, row.y + 28f, 17f, 17f), "PhobosRadioPost_NewResultsTip".Translate());
        }
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, message.read ? Soft : Color.white))
            Widgets.Label(new Rect(left + 46f, row.y + 2f, row.width - TickWide - 106f, 24f), words.From);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, Soft)) Widgets.Label(new Rect(row.xMax - 64f, row.y + 5f, 60f, 18f), words.When);
        float right = row.xMax - 4f - words.SizeWide;
        if (words.Size.Length > 0)
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, Soft)) Widgets.Label(new Rect(right, row.y + 26f, words.SizeWide, 20f), words.Size);
        foreach ((string text, Color colour, float wide) in words.Marks)
        {
            right -= wide;
            KitRows.Pill(new Rect(right, row.y + 27f, wide, KitRows.PillHeight), text, colour);
            right -= 4f;
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(left + 46f, row.y + 26f, right - left - 48f, 20f), words.Subject);
        return Widgets.ButtonInvisible(new Rect(left + 4f, row.y, row.width - TickWide - 4f, row.height));
    }

    // ---- The letter ----

    void Letter(Rect rect, PhobosMessage message)
    {
        ReadActions(message);
        PhobosMail.SeenResults(message);
        float buttons = ActionsHigh(rect.width), noteHigh = 0f;
        if (message.note.Length > 0)
            using (new TextBlock(GameFont.Small)) noteHigh = Mathf.Min(rect.height * 0.30f, Text.CalcHeight(message.note, rect.width - 34f) + 12f);
        float resultsHigh = message.results.Count > 0 ? Mathf.Min(rect.height * 0.25f, MailResultsView.High(message.results) + 10f) : 0f;
        float y = rect.yMax - buttons;
        Buttons(new Rect(rect.x, y, rect.width, buttons), message);
        if (noteHigh > 0f)
        {
            y -= noteHigh + 6f;
            Note(new Rect(rect.x, y, rect.width, noteHigh), message.note);
        }
        // Radio 0.266.0 (MA11): what came of it, as figures, each after its mark.
        if (resultsHigh > 0f)
        {
            y -= resultsHigh + 6f;
            Results(new Rect(rect.x, y, rect.width, resultsHigh), message.results);
        }
        // Radio 0.279.0 (MA63): the way it came, drawn or in words.
        float routeHigh = RouteHigh(message);
        y -= routeHigh + 6f;
        HowItCame(new Rect(rect.x, y, rect.width, routeHigh), message);
        MailPaper.Draw(new Rect(rect.x, rect.y, rect.width - 4f, y - rect.y - 8f), message, ref paperScroll);
    }

    readonly MailResultsView resultsView = new();

    void Results(Rect rect, IReadOnlyList<MailResult> results)
    {
        Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.045f));
        KitRows.Edge(rect, PhobosWidgets.Good);
        resultsView.Draw(new Rect(rect.x + 10f, rect.y + 5f, rect.width - 16f, rect.height - 8f), results);
    }

    void Note(Rect rect, string note)
    {
        Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.045f));
        KitRows.Edge(rect, SkyArc.DownColour);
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
        actions.AddRange(MailButtons.For(message));
        // Radio 0.280.0 (MA64): everything known of the town that wrote, on one sheet.
        if (Window_TownSheet.Has(message.place))
            actions.Add(new MailAction("PhobosRadioSheet_Open".Translate().Resolve(), () => Window_TownSheet.Open((RimWorld.Planet.Settlement)message.place!), null,
                "PhobosRadioSheet_OpenTip".Translate(message.place!.LabelCap.Named("TOWN")).Resolve()));
        // What the world writes is answered in its own ways, or not at all.
        if (message.kind?.Worker is not RadioMailWorld && message.place is MapParent { Destroyed: false } writer && writer != home.Parent && message.kind != RadioMailDefOf.PhobosRadio_Research && message.kind != RadioMailDefOf.PhobosRadio_ResearchOffer)
        {
            // Radio 0.267.0 (MA8): a letter with replies that fit opens the reply sheet; one with none keeps the page to write on. The replies are asked for only when
            // Answer is pressed, since each works out how long its answer would take.
            bool writes = places.Contains(writer);
            void Write() => WriteTo(writer, message.grade);
            void Answer()
            {
                List<MailReply> replies = MailReplies.For(message);
                if (replies.Count == 0 && !writes) Messages.Message("PhobosRadioMail_NoneServesBoth".Translate(writer.LabelCap.Named("TOWN")), MessageTypeDefOf.RejectInput, historical: false);
                else if (replies.Count == 0) Write();
                else Find.WindowStack.Add(new Dialog_MailReplies(message, replies, writes ? Write : null));
            }
            actions.Insert(0, new MailAction("PhobosRadioPost_Answer".Translate().Resolve(), Answer, null,
                (writes ? "PhobosRadioPost_AnswerRepliesTip" : "PhobosRadioPost_AnswerRepliesOnlyTip").Translate(writer.LabelCap.Named("PLACE")).Resolve()));
        }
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
        int row = RowOf(message.id);
        PhobosMail.Discard(message);
        selected = null;
        ReadInbox();
        if (Rows.Count > 0 && row >= 0) Select(Rows[Mathf.Min(row, Rows.Count - 1)]);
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
