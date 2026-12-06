using System.Collections.Generic;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>Hold this for us (Radio 0.271.0): on a town's prices, the town keeps them a little kinder for the colony for some days. <see cref="MailAnswers.Hold"/> decides.</summary>
public sealed class RadioReplyHoldPrices : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) == null || MailAnswers.PricesTown(message) is not { } town) yield break;
        yield return new MailReply(Def.LabelCap, "PhobosRadioReply_HoldSays".Translate(town.LabelCap.Named("TOWN"), (MailAnswers.HoldFavour * 100f).ToString("0").Named("PERCENT"),
            MailAnswers.HoldDays.Named("DAYS")).Resolve(), () => MailAnswers.Hold(town, message)) { Refusal = MailAnswers.HoldRefusal(town), Order = Def.order };
    }
}

/// <summary>Thank the teacher (Radio 0.271.0): on a lesson that came from another home, its teacher hears of it. <see cref="MailAnswers.Thank"/> decides.</summary>
public sealed class RadioReplyThankTeacher : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) == null || MailAnswers.TeacherOf(message) is not { } teacher) yield break;
        yield return new MailReply(Def.LabelCap, "PhobosRadioReply_ThankSays".Translate(teacher.LabelShort.Named("WHO")).Resolve(), () => MailAnswers.Thank(teacher, message))
        {
            Refusal = MailAnswers.Done(message, "thank") ? "PhobosRadioReply_AlreadySent".Translate().Resolve() : null, Order = Def.order,
        };
    }
}

/// <summary>Tell them how it went (Radio 0.271.0): on a counsellor's answer, the counsellor hears how it went. <see cref="MailAnswers.Told"/> decides.</summary>
public sealed class RadioReplyHowItWent : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) == null || MailAnswers.PairOf(message) is not { } pair) yield break;
        yield return new MailReply(Def.LabelCap, "PhobosRadioReply_ToldSays".Translate((pair.other?.LabelShort ?? pair.otherName).Named("WHO")).Resolve(), () => MailAnswers.Told(pair, message))
        {
            Refusal = MailAnswers.Done(message, "told") ? "PhobosRadioReply_AlreadySent".Translate().Resolve() : null, Order = Def.order,
        };
    }
}

/// <summary>Send something with the next one (Radio 0.271.0): on a friend's letter, a small thing from the stores goes with the next letter. <see cref="MailAnswers.SendGift"/> decides.</summary>
public sealed class RadioReplySendGift : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) is not { } home || RadioCarrier.PairOf(message) is not { other: { } other } pair) yield break;
        string says = MailAnswers.Gift(home) is { } gift
            ? "PhobosRadioReply_GiftSays".Translate(WorldPost.Amount(gift.Thing, gift.Count).Named("GIFT"), other.LabelShort.Named("WHO")).Resolve()
            : "PhobosRadioReply_GiftSaysNone".Translate(other.LabelShort.Named("WHO")).Resolve();
        yield return new MailReply(Def.LabelCap, says, () => MailAnswers.SendGift(pair, home, message)) { Refusal = MailAnswers.GiftRefusal(pair, home), Order = Def.order };
    }
}
