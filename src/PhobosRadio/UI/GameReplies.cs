using System.Collections.Generic;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>Play a game by mail (Radio 0.302.0; docs/development/radio-mail-answers.md, MA45): on a friend's letter, ours sends a first move with the next one. <see cref="GamesByMail"/> decides.</summary>
public sealed class RadioReplyGameByMail : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) is null || RadioCarrier.PairOf(message) is not { } pair) yield break;
        string? refused = MailAnswers.Done(message, "game") ? "PhobosRadioReply_AlreadySent".Translate().Resolve() : GamesByMail.StartRefusal(pair);
        string says = "PhobosRadioGame_StartSays".Translate((pair.ours?.LabelShort ?? "?").Named("OURS"), (pair.other?.LabelShort ?? pair.otherName).Named("WHO"),
            Phobos.Framework.Rules.GameByMailRule.Moves.Named("MOVES")).Resolve();
        yield return new MailReply(Def.LabelCap, says, () => GamesByMail.Start(pair, message)) { Refusal = refused, Order = Def.order };
    }
}
