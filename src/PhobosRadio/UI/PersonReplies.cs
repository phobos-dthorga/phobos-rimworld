using System.Collections.Generic;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>Send our doctor (Radio 0.303.0; docs/development/radio-mail-answers.md, MA46): on another home's request for a person. <see cref="PersonRequests"/> decides.</summary>
public sealed class RadioReplySendPerson : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) is not { } here) yield break;
        MapParent? asks = PersonRequests.AskingHome(message);
        string? refused = MailAnswers.Done(message, "person") ? "PhobosRadioReply_AlreadySent".Translate().Resolve() : PersonRequests.SendRefusal(here, asks);
        string says;
        if (PersonRequests.Who(here) is { } who && asks?.Map is { } there)
        {
            (GoingFeeling feeling, Pawn? about) = PersonRequests.Feeling(who, here, there);
            NamedArgument name = who.LabelShortCap.Named("WHO"), place = asks.LabelCap.Named("HOME"), other = (about?.LabelShort ?? "").Named("OTHER");
            says = (feeling switch
            {
                GoingFeeling.Glad => "PhobosRadioPerson_SaysGlad",
                GoingFeeling.Reluctant => "PhobosRadioPerson_SaysReluctant",
                _ => "PhobosRadioPerson_SaysWilling",
            }).Translate(name, place, other).Resolve();
        }
        else says = "PhobosRadioPerson_SaysNobody".Translate().Resolve();
        yield return new MailReply(Def.LabelCap, says, () => PersonRequests.Send(here, asks!, message)) { Refusal = refused, Order = Def.order };
    }
}
