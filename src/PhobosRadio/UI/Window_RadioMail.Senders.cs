using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>Who writes (Radio 0.184.0; the record's ML5, and the owner's "How it tells you"): for each sender, how all they send makes itself known, and whether it is kept at all.</summary>
public sealed partial class Window_RadioMail
{
    const float SenderHigh = 34f;

    sealed record SenderRow(MailSender Sender, int Letters);

    static readonly MailTelling?[] Tellings = { null, MailTelling.PopUp, MailTelling.Letter, MailTelling.Lamp, MailTelling.InboxOnly, MailTelling.Off };

    readonly List<SenderRow> senders = new();
    Vector2 sendersScroll;

    void ReadSenders()
    {
        senders.Clear();
        Dictionary<string, int> counts = PhobosMail.Messages.GroupBy(message => message.sender).ToDictionary(group => group.Key, group => group.Count());
        senders.AddRange(PhobosMail.Senders.OrderBy(sender => sender.blocked).ThenByDescending(sender => sender.ours).ThenBy(sender => sender.name).Select(sender => new SenderRow(sender, counts.GetValueOrDefault(sender.key))));
    }

    static string TellingText(MailTelling? telling) => telling switch
    {
        MailTelling.PopUp => "PhobosRadioPost_TellPopUp".Translate().Resolve(),
        MailTelling.Letter => "PhobosRadioPost_TellLetter".Translate().Resolve(),
        MailTelling.Lamp => "PhobosRadioPost_TellLamp".Translate().Resolve(),
        MailTelling.InboxOnly => "PhobosRadioPost_TellInbox".Translate().Resolve(),
        MailTelling.Off => "PhobosRadioPost_TellOff".Translate().Resolve(),
        _ => "PhobosRadioPost_TellGrade".Translate().Resolve(),
    };

    static string TellingTip(MailTelling? telling) => telling switch
    {
        MailTelling.PopUp => "PhobosRadioPost_TellPopUpTip".Translate().Resolve(),
        MailTelling.Letter => "PhobosRadioPost_TellLetterTip".Translate().Resolve(),
        MailTelling.Lamp => "PhobosRadioPost_TellLampTip".Translate().Resolve(),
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
        var outer = new Rect(rect.x, y, rect.width, rect.yMax - y);
        var view = new Rect(0f, 0f, rect.width - 16f, senders.Count * SenderHigh);
        Widgets.BeginScrollView(outer, ref sendersScroll, view);
        int first = Mathf.Max(0, (int)(sendersScroll.y / SenderHigh)), last = Mathf.Min(senders.Count - 1, (int)((sendersScroll.y + outer.height) / SenderHigh));
        for (int i = first; i <= last; i++) Sender(new Rect(0f, i * SenderHigh, view.width, SenderHigh - 4f), senders[i]);
        Widgets.EndScrollView();
    }

    void Sender(Rect row, SenderRow each)
    {
        MailSender sender = each.Sender;
        Widgets.DrawBoxSolid(row, RowFill);
        PhobosRows.Edge(row, sender.blocked ? PhobosWidgets.Bad : sender.known ? PhobosWidgets.Good : PhobosWidgets.Caution);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, sender.blocked ? Soft : Color.white)) Widgets.Label(new Rect(row.x + 10f, row.y, 250f, row.height), sender.name.Truncate(248f));
        if (sender is { ours: true, blocked: false }) Often(new Rect(row.x + 262f, row.y + 3f, 80f, row.height - 6f), sender);
        else PhobosRows.Pill(row.x + 264f, row.y + 7f, (sender.blocked ? "PhobosRadioPost_IsBlocked" : sender.known ? "PhobosRadioPost_IsKnown" : "PhobosRadioPost_Stranger").Translate().Resolve(),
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
            if (PhobosRows.Toggle(new Rect(x, row.y + 4f, wide - 3f, row.height - 8f), TellingText(telling), sender.Telling == telling, TellingTip(telling))) PhobosMail.SetTelling(sender, telling);
            x += wide;
        }
    }
}
