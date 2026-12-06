using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>
/// What a reply may bring, as a range (Framework 0.506.0; docs/development/radio-mail-answers.md, MA10): "+2 to +4 goodwill", "+2 mood for 5 days". Its figures are the ones the
/// rule that gives the result uses, handed over by whoever offers the reply, so the words and the result cannot drift apart.
/// </summary>
public sealed record MailMayBring(PhobosMailResultDef Kind, float Low, float High, float Days = 0f)
{
    public string Text
    {
        get
        {
            (float low, float high) = MailRangeRule.Ordered(Low, High);
            string range = MailRangeRule.Single(low, high) ? MailRangeRule.Signed(low)
                : "PhobosMail_Range".Translate(MailRangeRule.Signed(low).Named("LOW"), MailRangeRule.Signed(high).Named("HIGH")).Resolve();
            return Days > 0f
                ? "PhobosMail_MayBringDays".Translate(range.Named("RANGE"), Kind.label.Named("KIND"), Days.ToString("0.#").Named("DAYS")).Resolve()
                : "PhobosMail_MayBring".Translate(range.Named("RANGE"), Kind.label.Named("KIND")).Resolve();
        }
    }
}

/// <summary>
/// One reply to a letter (Framework 0.506.0; MA8 to MA10): what it is called, what it says, what it would take (its size, how long, its cost, as small labelled figures), what
/// may come of it, and, where it promises something, the promise. One press sends it. Made when the sheet is opened, so nothing here searches the map.
/// </summary>
public sealed class MailReply
{
    public string Label = "";
    /// <summary>What the reply says or does, in a line or two.</summary>
    public string Says = "";
    /// <summary>Why it cannot be sent now, in the player's words, or null.</summary>
    public string? Refusal;
    /// <summary>Its size, how long it takes and what it costs, each in a few words with a colour.</summary>
    public readonly List<(string Text, Color Colour)> Figures = new();
    public readonly List<MailMayBring> MayBring = new();
    /// <summary>What it promises, in words ("A visit by 5 Aprimay"), or null for a reply that promises nothing.</summary>
    public string? Promises;
    /// <summary>Where it stands among the others, lowest first.</summary>
    public int Order;
    public Action Send = static () => { };

    public MailReply(string label, string says, Action send)
    {
        Label = label;
        Says = says;
        Send = send;
    }
}

/// <summary>
/// A reply another mod offers to letters of some kinds (Framework 0.506.0; MA16), in XML with a worker: the label and description are its words unless the worker writes its
/// own. A kind's own worker offers its replies through <see cref="PhobosMailWorker.Replies"/>.
/// </summary>
public class PhobosMailReplyDef : Def
{
    public Type workerClass = typeof(PhobosMailReplyWorker);
    /// <summary>The kinds of letter it answers; none for every letter.</summary>
    public List<PhobosMailKindDef> kinds = new();
    public int order;

    [Unsaved] PhobosMailReplyWorker? worker;

    public PhobosMailReplyWorker Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = DefWorkers.Make<PhobosMailReplyWorker>(workerClass, typeof(PhobosMailReplyWorker));
            worker.Def = this;
            return worker;
        }
    }

    public bool Fits(PhobosMessage message) => kinds.Count == 0 || message.kind != null && kinds.Contains(message.kind);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<PhobosMailReplyWorker>(workerClass) is { } workerProblem) yield return workerProblem;
        if (label.NullOrEmpty()) yield return "a reply needs a label";
    }
}

/// <summary>Offers a reply of a <see cref="PhobosMailReplyDef"/> to one letter. Asked when the sheet opens.</summary>
public class PhobosMailReplyWorker
{
    public PhobosMailReplyDef Def { get; internal set; } = null!;

    /// <summary>The replies it offers this letter; none where it does not fit.</summary>
    public virtual IEnumerable<MailReply> Offer(PhobosMessage message) => Enumerable.Empty<MailReply>();
}

/// <summary>Every reply a letter has: its own kind's, then those other mods add, in order (Framework 0.506.0; MA8, MA16).</summary>
public static class MailReplies
{
    static List<PhobosMailReplyDef>? ordered;

    public static List<MailReply> For(PhobosMessage message)
    {
        var all = new List<MailReply>();
        if (message.kind is { } kind) all.AddRange(OthersCode.Ask(kind, () => kind.Worker.Replies(message).ToList(), new List<MailReply>()));
        foreach (PhobosMailReplyDef def in ordered ??= DefDatabase<PhobosMailReplyDef>.AllDefsListForReading.OrderBy(static def => def.order).ToList())
        {
            if (!def.Fits(message)) continue;
            foreach (MailReply reply in OthersCode.Ask(def, () => def.Worker.Offer(message).ToList(), new List<MailReply>()))
            {
                if (reply.Order == 0) reply.Order = def.order;
                all.Add(reply);
            }
        }
        return all.OrderBy(static reply => reply.Order).ToList();
    }

    /// <summary>Sends a reply chosen on the sheet, and notes it for the test list.</summary>
    public static void Send(PhobosMessage message, MailReply reply)
    {
        if (reply.Refusal != null)
        {
            Messages.Message(reply.Refusal, RimWorld.MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        reply.Send();
        string kind = message.kind?.defName ?? "";
        if (Seen.Wants("framework.mail-reply", null, kind)) Seen.Note("framework.mail-reply", null, reply.Label + ": " + message.subject, kind);
    }
}
