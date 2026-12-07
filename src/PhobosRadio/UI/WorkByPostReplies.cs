using System.Collections.Generic;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>Yes, to work offered by post (Radio 0.320.0; docs/development/radio-mail-answers.md, MA57): the contract is accepted.</summary>
public sealed class RadioReplyWorkYes : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) is not { } home || WorkByPost.TownOf(message) is not { } town) yield break;
        string says = "PhobosRadioWork_YesSays".Translate(town.LabelCap.Named("TOWN")).Resolve();
        MailReply reply = RadioMailReplies.SendingThen(Def.LabelCap, says, home, town, message, () => WorkByPost.Accept(message), WorkByPost.YesRefusal(message));
        reply.Order = Def.order;
        yield return reply;
    }
}

/// <summary>No, to work offered by post: the offer is turned down.</summary>
public sealed class RadioReplyWorkNo : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) is not { } home || WorkByPost.TownOf(message) is not { } town) yield break;
        string says = "PhobosRadioWork_NoSays".Translate(town.LabelCap.Named("TOWN")).Resolve();
        MailReply reply = RadioMailReplies.SendingThen(Def.LabelCap, says, home, town, message, () => WorkByPost.Decline(message), WorkByPost.Refusal(message));
        reply.Order = Def.order;
        yield return reply;
    }
}
