using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Framework.Notices;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>Who writes (Radio 0.184.0; the record's ML5, and the owner's "How it tells you"): for each sender, how all they send makes itself known, and whether it is kept at all.</summary>
public sealed partial class Window_RadioMail
{
    const float SenderHigh = 34f;

    /// <summary>The list of who writes' name, as saves and other mods know it (<see cref="PhobosLists"/>); its rows are <see cref="SenderRow"/>.</summary>
    public const string SendersList = "PhobosRadio.Mail.Senders";

    /// <summary>One who writes, with how many of their letters are kept and when the newest came (0 with none).</summary>
    public sealed record SenderRow(MailSender Sender, int Letters, long LastAt);

    static readonly MailTelling?[] Tellings = { null, MailTelling.PopUp, MailTelling.Letter, MailTelling.Lamp, MailTelling.Message, MailTelling.InboxOnly, MailTelling.Off };

    readonly List<SenderRow> senders = new();
    PhobosListBar<SenderRow>? sendersBar;
    int sendersVersion;
    Vector2 sendersScroll;

    PhobosListBar<SenderRow> SendersBar
    {
        get
        {
            if (sendersBar != null) return sendersBar;
            sendersBar = new PhobosListBar<SenderRow>(SendersList, new[]
            {
                // As it always was: the colony's own first, then by name, and those blocked last.
                ListOrder<SenderRow>.Given("usual", "PhobosRadioList_Usual".Translate()),
                new("name", "PhobosRadioList_ByName".Translate(), static (a, b) => string.Compare(a.Sender.name, b.Sender.name, StringComparison.CurrentCultureIgnoreCase)),
                new("letters", "PhobosRadioList_ByLetters".Translate(), static (a, b) => a.Letters.CompareTo(b.Letters), reversedFirst: true),
                new("last", "PhobosRadioList_ByLastWrote".Translate(), static (a, b) => a.LastAt.CompareTo(b.LastAt), reversedFirst: true),
            }, static (row, looked) => ListViewRule.Matches(looked, row.Sender.name), changed: () => sendersScroll = Vector2.zero);
            var filters = new List<ListFilter<SenderRow>>();
            string group = "PhobosRadioList_GroupWho".Translate();
            filters.Add(new("who", group, "ours", "PhobosRadioList_Ours".Translate(), static row => row.Sender is { ours: true, blocked: false }));
            filters.Add(new("who", group, "known", "PhobosRadioPost_IsKnown".Translate().CapitalizeFirst(), static row => row.Sender is { ours: false, known: true, blocked: false }));
            filters.Add(new("who", group, "stranger", "PhobosRadioPost_Stranger".Translate().CapitalizeFirst(), static row => row.Sender is { ours: false, known: false, blocked: false }));
            filters.Add(new("who", group, "blocked", "PhobosRadioPost_IsBlocked".Translate().CapitalizeFirst(), static row => row.Sender.blocked));
            // Radio 0.432.0 (docs/development/notices.md, NT4): the colony's own notices, by the system each belongs to.
            group = "PhobosRadioList_GroupSystem".Translate();
            foreach (string system in DefDatabase<PhobosNoticeKindDef>.AllDefsListForReading.Select(static kind => kind.groupLabel).Distinct().OrderBy(static label => label))
            {
                string each = system;
                filters.Add(new("system", group, each, each.CapitalizeFirst(), row => MailNotices.KindOf(row.Sender)?.groupLabel == each));
            }
            group = "PhobosRadioList_GroupTelling".Translate();
            foreach (MailTelling? each in Tellings)
            {
                MailTelling? telling = each;
                filters.Add(new("telling", group, telling?.ToString() ?? "Grade", TellingText(telling), row => !row.Sender.blocked && row.Sender.Telling == telling));
            }
            sendersBar.SetFilters(filters);
            return sendersBar;
        }
    }

    void ReadSenders()
    {
        senders.Clear();
        sendersVersion++;
        var counts = new Dictionary<string, (int Letters, long LastAt)>();
        foreach (PhobosMessage message in PhobosMail.Messages)
        {
            (int letters, long lastAt) = counts.GetValueOrDefault(message.sender);
            counts[message.sender] = (letters + 1, Math.Max(lastAt, message.arrivedAt));
        }
        // Radio 0.591.0: a kind of notice that is no more has no row, though its reports stay in their folder.
        senders.AddRange(PhobosMail.Senders.Where(static sender => !MailNotices.Retired(sender)).OrderBy(sender => sender.blocked).ThenByDescending(sender => sender.ours).ThenBy(sender => sender.name)
            .Select(sender => new SenderRow(sender, counts.GetValueOrDefault(sender.key).Letters, counts.GetValueOrDefault(sender.key).LastAt)));
    }

    static string TellingText(MailTelling? telling) => telling switch
    {
        MailTelling.PopUp => "PhobosRadioPost_TellPopUp".Translate().Resolve(),
        MailTelling.Letter => "PhobosRadioPost_TellLetter".Translate().Resolve(),
        MailTelling.Lamp => "PhobosRadioPost_TellLamp".Translate().Resolve(),
        MailTelling.Message => "PhobosRadioPost_TellMessage".Translate().Resolve(),
        MailTelling.InboxOnly => "PhobosRadioPost_TellInbox".Translate().Resolve(),
        MailTelling.Off => "PhobosRadioPost_TellOff".Translate().Resolve(),
        _ => "PhobosRadioPost_TellGrade".Translate().Resolve(),
    };

    static string TellingTip(MailTelling? telling) => telling switch
    {
        MailTelling.PopUp => "PhobosRadioPost_TellPopUpTip".Translate().Resolve(),
        MailTelling.Letter => "PhobosRadioPost_TellLetterTip".Translate().Resolve(),
        MailTelling.Lamp => "PhobosRadioPost_TellLampTip".Translate().Resolve(),
        MailTelling.Message => "PhobosRadioPost_TellMessageTip".Translate().Resolve(),
        MailTelling.InboxOnly => "PhobosRadioPost_TellInboxTip".Translate().Resolve(),
        MailTelling.Off => "PhobosRadioPost_TellOffTip".Translate().Resolve(),
        _ => "PhobosRadioPost_TellGradeTip".Translate().Resolve(),
    };

    void Senders(Rect rect)
    {
        string about = "PhobosRadioPost_SendersAbout".Translate().Resolve();
        float y = rect.y;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Soft))
        {
            float high = Text.CalcHeight(about, rect.width - 10f);
            Widgets.Label(new Rect(rect.x + 4f, y, rect.width - 10f, high), about);
            y += high + 8f;
        }
        y = ReportsTo(rect, y);
        if (senders.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(rect.x + 4f, y, rect.width, 30f), "PhobosRadioPost_SendersNone".Translate());
            return;
        }
        PhobosListBar<SenderRow> bar = SendersBar;
        bar.Refresh(senders, sendersVersion);
        IReadOnlyList<SenderRow> shown = bar.Shown;
        y += bar.Draw(new Rect(rect.x, y, Mathf.Min(rect.width, 520f), 0f));
        var outer = new Rect(rect.x, y, rect.width, rect.yMax - y);
        if (shown.Count == 0)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), "PhobosRadioList_NoneShownRows".Translate());
            return;
        }
        var view = new Rect(0f, 0f, rect.width - 16f, shown.Count * SenderHigh);
        Widgets.BeginScrollView(outer, ref sendersScroll, view);
        int first = Mathf.Max(0, (int)(sendersScroll.y / SenderHigh)), last = Mathf.Min(shown.Count - 1, (int)((sendersScroll.y + outer.height) / SenderHigh));
        for (int i = first; i <= last; i++) Sender(new Rect(0f, i * SenderHigh, view.width, SenderHigh - 4f), shown[i]);
        Widgets.EndScrollView();
    }

    void Sender(Rect row, SenderRow each)
    {
        MailSender sender = each.Sender;
        Widgets.DrawBoxSolid(row, RowFill);
        KitRows.Edge(row, sender.blocked ? PhobosWidgets.Bad : sender.known ? PhobosWidgets.Good : PhobosWidgets.Caution);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, sender.blocked ? Soft : Color.white)) Widgets.Label(new Rect(row.x + 10f, row.y, 250f, row.height), sender.name.Truncate(248f));
        if (MailNotices.KindOf(sender) is { } notice)
        {
            KitRows.Pill(row.x + 264f, row.y + 7f, notice.groupLabel.CapitalizeFirst(), PhobosWidgets.Good);
            TooltipHandler.TipRegion(new Rect(row.x + 10f, row.y, 330f, row.height), notice.description);
        }
        else if (sender is { ours: true, blocked: false }) Often(new Rect(row.x + 262f, row.y + 3f, 80f, row.height - 6f), sender);
        else KitRows.Pill(row.x + 264f, row.y + 7f, (sender.blocked ? "PhobosRadioPost_IsBlocked" : sender.known ? "PhobosRadioPost_IsKnown" : "PhobosRadioPost_Stranger").Translate().Resolve(),
            sender.blocked ? PhobosWidgets.Bad : sender.known ? PhobosWidgets.Good : PhobosWidgets.Caution);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(row.x + 346f, row.y, 90f, row.height), "PhobosRadioPost_Letters".Translate(each.Letters.Named("COUNT")));
        var block = new Rect(row.xMax - 96f, row.y + 1f, 92f, row.height - 2f);
        if (Widgets.ButtonText(block, (sender.blocked ? "PhobosRadioPost_Unblock" : "PhobosRadioPost_Block").Translate()))
        {
            if (sender.blocked) PhobosMail.SetBlocked(sender, false);
            else Block(sender);
            readTick = -99999;
        }
        TooltipHandler.TipRegion(block, sender.blocked ? "PhobosRadioPost_UnblockTip".Translate(sender.name.Named("FROM")) : "PhobosRadioPost_BlockTip".Translate(sender.name.Named("FROM")));
        if (sender.blocked) return;
        float x = row.x + 440f, wide = Mathf.Clamp((block.x - x - 10f) / Tellings.Length, 60f, 104f);
        foreach (MailTelling? telling in Tellings)
        {
            if (KitRows.Toggle(new Rect(x, row.y + 4f, wide - 3f, row.height - 8f), TellingText(telling), sender.Telling == telling, TellingTip(telling))) PhobosMail.SetTelling(sender, telling);
            x += wide;
        }
    }
}
