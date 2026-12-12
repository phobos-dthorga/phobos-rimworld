using Phobos.Framework.Notices;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>
/// The mail as the notice layer's keeper (Framework 0.646.0; docs/development/notices.md, NT2): each kind of notice is a sender of the colony's own, so the Senders
/// page sets how loud it is as for anyone who writes, and a kept notice is a message in the Framework's reports folder, its line the subject.
/// </summary>
public sealed class MailNotices : INoticeKeeper
{
    public static readonly MailNotices Instance = new();

    public MailTelling? Chosen(PhobosNoticeKindDef kind) => PhobosMail.SenderOf(kind.SenderKey) switch
    {
        { blocked: true } => MailTelling.Off,
        { } sender => sender.Telling,
        _ => null,
    };

    public bool Keep(Notice notice, MailTelling usual)
    {
        PhobosNoticeKindDef kind = notice.kind;
        PhobosMail.KnowNotice(kind);
        var message = new PhobosMessage
        {
            kind = kind.mailKind.Length > 0 ? DefDatabase<PhobosMailKindDef>.GetNamedSilentFail(kind.mailKind) ?? PhobosMailDefOf.PhobosFramework_Report : PhobosMailDefOf.PhobosFramework_Report,
            grade = notice.grade,
            sender = kind.SenderKey,
            from = kind.LabelCap,
            fromWhere = kind.groupLabel.CapitalizeFirst(),
            subject = notice.line,
            words = notice.words,
            thing = notice.thing,
            place = notice.place,
            home = notice.home,
            homeName = notice.home?.LabelCap ?? "?",
        };
        // Loud: the player's choice for the kind, or its usual way, holds in the reports folder too.
        return PhobosMail.Deliver(message, loud: true, usual: usual);
    }

    /// <summary>The kind of notice a sender stands for, or null for one who writes.</summary>
    public static PhobosNoticeKindDef? KindOf(MailSender sender) =>
        NoticeRule.IsNotice(sender.key, out string kind) ? DefDatabase<PhobosNoticeKindDef>.GetNamedSilentFail(kind) : null;

    /// <summary>The quiet line of a message told by one, for <see cref="MailTelling.Message"/>: a notice's own line, or who wrote and what about.</summary>
    internal static void Line(PhobosMessage message)
    {
        PhobosNoticeKindDef? kind = NoticeRule.IsNotice(message.sender, out string name) ? DefDatabase<PhobosNoticeKindDef>.GetNamedSilentFail(name) : null;
        string text = kind != null ? message.subject : message.from + ": " + message.subject;
        LookTargets target = message.thing is { Destroyed: false } thing ? new LookTargets(thing) : message.place is { Destroyed: false } place ? new LookTargets(place) : LookTargets.Invalid;
        Verse.Messages.Message(text, target, kind is { bad: true } ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.NeutralEvent);
    }
}
