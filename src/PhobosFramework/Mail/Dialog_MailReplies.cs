using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>
/// The reply sheet (Framework 0.506.0; docs/development/radio-mail-answers.md, MA8 and MA10): opened by a letter's Answer, it says which letter is answered and lists the replies
/// that fit, each with its size, how long it takes, what it costs, what may come of it and what it promises. One press sends one, and the sheet closes. Any mail window may open it.
/// <para>Cost: the replies are asked for once, when it opens; their lines are written then. A few labels a frame while it is open.</para>
/// </summary>
public sealed class Dialog_MailReplies : KitDialog
{
    const float RowHigh = 96f, ButtonWide = 100f, Gap = 6f;

    readonly PhobosMessage message;
    readonly List<MailReply> replies;
    readonly List<string> bring = new();
    readonly Action? writeInstead;
    Vector2 scroll;

    /// <param name="writeInstead">What Answer did before there were replies (a page to write on), offered at the foot; null for none.</param>
    public Dialog_MailReplies(PhobosMessage message, List<MailReply> replies, Action? writeInstead)
    {
        this.message = message;
        this.replies = replies;
        this.writeInstead = writeInstead;
        foreach (MailReply reply in replies) bring.Add(string.Join("; ", reply.MayBring.Select(static each => each.Text)));
    }

    protected override Vector2 WantedSize => new(640f, Mathf.Min(150f + replies.Count * (RowHigh + Gap) + 60f, 700f));

    protected override string? Title => "PhobosMail_ReplyTitle".Translate(message.subject.Named("SUBJECT"), message.from.Named("FROM")).Resolve();

    protected override void DrawBody(Rect body, Rect whole)
    {
        float foot = writeInstead != null ? 38f : 0f;
        var outer = new Rect(body.x, body.y, body.width, body.height - foot);
        var view = new Rect(0f, 0f, outer.width - 16f, replies.Count * (RowHigh + Gap));
        MailReply? chosen = null;
        Widgets.BeginScrollView(outer, ref scroll, view);
        for (int i = 0; i < replies.Count; i++)
            if (Row(new Rect(0f, i * (RowHigh + Gap), view.width, RowHigh), replies[i], bring[i])) chosen = replies[i];
        Widgets.EndScrollView();
        if (writeInstead != null)
        {
            var write = new Rect(body.x, body.yMax - 32f, 220f, 30f);
            if (Widgets.ButtonText(write, "PhobosMail_ReplyWrite".Translate()))
            {
                Close();
                writeInstead();
            }
            TooltipHandler.TipRegion(write, "PhobosMail_ReplyWriteTip".Translate());
        }
        if (chosen == null) return;
        Close();
        MailReplies.Send(message, chosen);
    }

    /// <summary>One reply: its name and words at the left, its figures under them, what it may bring and promise below, and its button. True when pressed.</summary>
    static bool Row(Rect row, MailReply reply, string bring)
    {
        Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.035f));
        KitRows.Edge(row, reply.Promises != null ? PhobosWidgets.Caution : PhobosWidgets.Good);
        float wide = row.width - ButtonWide - 22f, y = row.y + 4f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(row.x + 10f, y, wide, 24f), "<b>" + reply.Label + "</b>");
        y += 22f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet)) Widgets.Label(new Rect(row.x + 10f, y, wide, 30f), reply.Says);
        y += 30f;
        float x = row.x + 10f;
        foreach ((string text, Color colour) in reply.Figures) x += KitRows.Pill(x, y, text, colour) + 5f;
        y += KitRows.PillHeight + 3f;
        string under = reply.Promises == null ? bring : bring.Length > 0 ? bring + ". " + reply.Promises : reply.Promises;
        if (under.Length > 0)
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, reply.Promises != null ? PhobosWidgets.Caution : PhobosWidgets.Good))
                Widgets.Label(new Rect(row.x + 10f, y, wide, row.yMax - y), under.Truncate(wide));
        var button = new Rect(row.xMax - ButtonWide - 8f, row.y + 8f, ButtonWide, 30f);
        bool pressed = Widgets.ButtonText(button, "PhobosMail_ReplySend".Translate(), active: reply.Refusal == null) && reply.Refusal == null;
        TooltipHandler.TipRegion(reply.Refusal == null ? row : button, reply.Refusal ?? reply.Says);
        return pressed;
    }
}
