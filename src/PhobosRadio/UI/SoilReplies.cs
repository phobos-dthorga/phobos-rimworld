using System.Collections.Generic;
using Phobos.Framework.Mail;
using Phobos.Framework.Soil;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Send our soil readings (Radio 0.282.0; docs/development/radio-mail-answers.md, MA21): on a town's news, only where something keeps soil readings. The colony's best grower writes
/// up the fields' readings and advice; for a season the town's good harvest is likelier (<see cref="SoilByPost"/>).
/// </summary>
public sealed class RadioReplySoilReadings : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (!SoilByPost.Offered || RadioMailReplies.HomeOf(message) is not { } home || SoilByPost.TownOf(message) is not { } town) yield break;
        string? refused = SoilByPost.SendRefusal(town, home, out Pawn? grower);
        if (MailAnswers.Done(message, "soil")) refused = "PhobosRadioReply_AlreadySent".Translate().Resolve();
        string who = grower?.LabelShort ?? "PhobosRadioSoil_OurBestGrower".Translate().Resolve();
        string says = "PhobosRadioSoil_SendSays".Translate(who.Named("WHO"), town.LabelCap.Named("TOWN"), SoilByPost.SeasonDays.Named("DAYS"),
            (SoilByPost.OddsFor(grower) * 100f).ToString("0").Named("PERCENT")).Resolve();
        yield return new MailReply(Def.LabelCap, says, () => SoilByPost.Send(town, home, message)) { Refusal = refused, Order = Def.order };
    }
}

/// <summary>Ask for their growers' advice (Radio 0.282.0; MA21): on the news of a town on rich land that knows the colony; for a season the colony's cared-for fields give a little more.</summary>
public sealed class RadioReplyAskGrowers : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (!SoilByPost.Offered || RadioMailReplies.HomeOf(message) is not { } home || SoilByPost.TownOf(message) is not Settlement town || !SoilByPost.RichLand(town)) yield break;
        string? refused = MailAnswers.Done(message, "advice") ? "PhobosRadioReply_AlreadySent".Translate().Resolve() : SoilByPost.AdviceRefusal(town, home);
        string says = "PhobosRadioSoil_AskSays".Translate(town.LabelCap.Named("TOWN"), home.Parent.LabelCap.Named("HOME"), SoilByPost.SeasonDays.Named("DAYS"),
            (SoilByPost.AdviceShare * 100f).ToString("0").Named("PERCENT")).Resolve();
        yield return new MailReply(Def.LabelCap, says, () => SoilByPost.Ask(town, home, message)) { Refusal = refused, Order = Def.order };
    }
}
