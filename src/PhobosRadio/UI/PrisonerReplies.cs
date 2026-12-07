using System.Collections.Generic;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The answers to a town that asks for its people back (Radio 0.321.0; docs/development/radio-mail-answers.md, MA50). The town is at war with the colony, so none sends a letter:
/// each is done at once, and what it does is <see cref="Prisoners"/>' to decide.
/// </summary>
public static class PrisonerReplies
{
    internal static MailReply Doing(PhobosMailReplyDef def, string says, System.Action then, string? refusal) =>
        new(def.LabelCap, says, then) { Refusal = refusal, Order = def.order };
}

/// <summary>For silver: theirs go free, and they pay half their worth.</summary>
public sealed class RadioReplyPrisonersSilver : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (Prisoners.TownOf(message) is not { } town) yield break;
        int silver = Prisoners.Silver(message);
        MailReply reply = PrisonerReplies.Doing(Def, "PhobosRadioPrisoners_SilverSays".Translate(town.LabelCap.Named("TOWN"), silver.Named("SILVER")).Resolve(),
            () => Prisoners.ForSilver(message), Prisoners.Refusal(message));
        reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Silver, silver, silver));
        yield return reply;
    }
}

/// <summary>For goodwill: theirs go free, freely.</summary>
public sealed class RadioReplyPrisonersGoodwill : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (Prisoners.TownOf(message) is not { } town) yield break;
        int goodwill = Prisoners.Goodwill(Prisoners.Theirs(message).Count);
        MailReply reply = PrisonerReplies.Doing(Def, "PhobosRadioPrisoners_GoodwillSays".Translate(town.Faction.Name.Named("FACTION"), goodwill.Named("GOODWILL")).Resolve(),
            () => Prisoners.ForGoodwill(message), Prisoners.GoodwillRefusal(message));
        reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Goodwill, goodwill, goodwill));
        yield return reply;
    }
}

/// <summary>One for one: theirs for one of ours they hold. Offered only where they hold one.</summary>
public sealed class RadioReplyPrisonersExchange : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (Prisoners.TownOf(message) is not { } town || Prisoners.OursHeld(message) is not { } ours) yield break;
        yield return PrisonerReplies.Doing(Def, "PhobosRadioPrisoners_ExchangeSays".Translate(ours.LabelShort.Named("OURS"), town.LabelCap.Named("TOWN")).Resolve(),
            () => Prisoners.Exchange(message), Prisoners.ExchangeRefusal(message));
    }
}
