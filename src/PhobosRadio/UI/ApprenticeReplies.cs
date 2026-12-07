using System.Collections.Generic;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>We will send someone, to a city's offer to teach (Radio 0.317.0; docs/development/radio-mail-answers.md, MA48): a promise of a caravan there.</summary>
public sealed class RadioReplySendApprentice : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (!Apprentices.FromCity(message) || RadioMailReplies.HomeOf(message) is not { } home || Apprentices.TownOf(message) is not { } town || Apprentices.TradeOf(message) is not { } skill)
            yield break;
        string says = "PhobosRadioApprentice_SendSays".Translate(town.LabelCap.Named("TOWN"), ((int)Apprentices.ComeDays).Named("COME"), skill.label.Named("TRADE"),
            ((int)Apprentices.SeasonDays).Named("DAYS")).Resolve();
        MailReply reply = RadioMailReplies.SendingThen(Def.LabelCap, says, home, town, message, () => Apprentices.Accepted(town, skill), Apprentices.SendRefusal(town));
        RadioPromiseReplies.Promising(reply, ApprenticeDefOf.PhobosRadio_PromiseApprentice, home, town, Apprentices.PromiseWhat(town, skill), Apprentices.ComeDays, "", message);
        if (Apprentices.SendRefusal(town) is { } why) reply.Refusal = why;
        reply.Order = Def.order;
        yield return reply;
    }
}

/// <summary>Yes, send them, to a village's request: its youngster comes with the game's own visitors.</summary>
public sealed class RadioReplyWelcomeYoungster : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (Apprentices.FromCity(message) || RadioMailReplies.HomeOf(message) is not { } home || Apprentices.TownOf(message) is not { } town) yield break;
        string says = "PhobosRadioApprentice_WelcomeSays".Translate(town.LabelCap.Named("TOWN"), home.Parent.LabelCap.Named("HOME"), Apprentices.VillageGoodwill.Named("GOODWILL")).Resolve();
        string? refusal = MailAnswers.Done(message, "welcome") ? "PhobosRadioReply_AlreadySent".Translate().Resolve() : null;
        MailReply reply = RadioMailReplies.SendingThen(Def.LabelCap, says, home, town, message, () =>
        {
            if (Apprentices.Welcome(town, home, message)) MailAnswers.MarkDone(message, "welcome");
        }, refusal);
        reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Goodwill, Apprentices.VillageGoodwill, Apprentices.VillageGoodwill));
        reply.Order = Def.order;
        yield return reply;
    }
}
