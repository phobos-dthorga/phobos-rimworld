using System.Collections.Generic;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>Send our advice, to a town's doctor (Radio 0.322.0; docs/development/radio-mail-answers.md, MA49): our doctor learns, and the patient's fate comes back by letter.</summary>
public sealed class RadioReplyReferralAdvise : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) is not { } home || Referrals.TownOf(message) is not { } town) yield break;
        string says = MailedAdvice.DoctorAt(home) is { } doctor
            ? "PhobosRadioReferral_AdviseSays".Translate(doctor.LabelShort.Named("DOCTOR"), ((int)System.Math.Round(Referrals.Chance(message, home) * 100)).Named("CHANCE"),
                Referrals.LivedGoodwill.Named("GOODWILL")).Resolve()
            : Referrals.Refusal(message, home) ?? "";
        MailReply reply = RadioMailReplies.SendingThen(Def.LabelCap, says, home, town, message, () => Referrals.Advise(message, home), Referrals.Refusal(message, home));
        reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Goodwill, 0, Referrals.LivedGoodwill));
        reply.Order = Def.order;
        yield return reply;
    }
}
