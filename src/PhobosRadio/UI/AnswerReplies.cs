using System.Linq;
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

/// <summary>Not now (Radio 0.272.0): on another home's report that asks for something, or since 0.303.0 its request for a person (MA46), an honest no. <see cref="MailAnswers.NotNow"/> decides.</summary>
public sealed class RadioReplyNotNow : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) is not { } home || RadioMailReplies.WriterOf(message, home) is not { HasMap: true } asks || !SatelliteMail.OwnHome(asks)
            || !HomeReports.Asked(message).Any() && message.kind != PersonDefOf.PhobosRadio_PersonRequest) yield break;
        ThoughtDef thought = HomeDataDefOf.PhobosRadio_ToldNotNow;
        var reply = new MailReply(Def.LabelCap, "PhobosRadioReply_NotNowSays".Translate(asks.LabelCap.Named("HOME")).Resolve(), () => MailAnswers.NotNow(asks.Map, message))
        {
            Refusal = MailAnswers.Done(message, "notnow") ? "PhobosRadioReply_AlreadySent".Translate().Resolve() : null, Order = Def.order,
        };
        reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Mood, thought.stages[0].baseMoodEffect, thought.stages[0].baseMoodEffect, thought.durationDays));
        yield return reply;
    }
}

/// <summary>Make do (Radio 0.272.0): on another home's report, whoever here knows the work best tells them how to do without. <see cref="MailAnswers.MakeDo"/> decides.</summary>
public sealed class RadioReplyMakeDo : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) is not { } home || RadioMailReplies.WriterOf(message, home) is not { HasMap: true } asks || !SatelliteMail.OwnHome(asks)
            || HomeReports.Asked(message).FirstOrDefault() is not { Thing: { } thing }) yield break;
        string? refused = MailAnswers.MakeDoRefusal(home, asks.Map, thing, out Pawn? adviser, out Pawn? learner);
        if (MailAnswers.Done(message, "makedo")) refused = "PhobosRadioReply_AlreadySent".Translate().Resolve();
        string says = "PhobosRadioReply_MakeDoSays".Translate((adviser?.LabelShort ?? "?").Named("ADVISER"), (learner?.LabelShort ?? "?").Named("WHO"), thing.label.Named("THING"),
            MailAnswers.SkillFor(thing).label.Named("SKILL")).Resolve();
        yield return new MailReply(Def.LabelCap, says, () => MailAnswers.MakeDo(home, asks.Map, thing, message)) { Refusal = refused, Order = Def.order };
    }
}
