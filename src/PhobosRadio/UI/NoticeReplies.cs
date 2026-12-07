using System.Collections.Generic;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>We will look, to a town's notice (Radio 0.318.0; docs/development/radio-mail-answers.md, MA55): it becomes one of the game's own quests.</summary>
public sealed class RadioReplyNoticeLook : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) is not { } home || Notices.TownOf(message) is not { } town) yield break;
        string says = "PhobosRadioNotice_LookSays".Translate(town.LabelCap.Named("TOWN"), Notices.ThanksGoodwill.Named("GOODWILL")).Resolve();
        MailReply reply = RadioMailReplies.SendingThen(Def.LabelCap, says, home, town, message, () => Notices.Look(message, home, town), Notices.LookRefusal(message));
        reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Goodwill, Notices.ThanksGoodwill, Notices.ThanksGoodwill));
        reply.Order = Def.order;
        yield return reply;
    }
}
