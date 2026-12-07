using System.Collections.Generic;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>Send a fix on to a friend near it (Radio 0.310.0; docs/development/radio-mail-answers.md, MA30): on a note of a fix, where a friendly town that knows the colony is near the place.</summary>
public sealed class RadioReplySendFixOn : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (FixNotes.FriendNear(message) is not Settlement town) yield break;
        string says = "PhobosRadioFix_SendOnSays".Translate(town.LabelCap.Named("TOWN"), FixNotes.SendOnGoodwill.Named("GOODWILL")).Resolve();
        yield return new MailReply(Def.LabelCap, says, () => FixNotes.SendOn(message, town)) { Refusal = FixNotes.SendOnRefusal(message), Order = Def.order };
    }
}
