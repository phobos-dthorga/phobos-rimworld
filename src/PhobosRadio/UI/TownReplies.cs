using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Answers that change a town (Radio 0.269.0; docs/development/radio-mail-answers.md, MA18), offered on a town's letter that something there broke, while it is still silent: talk
/// them through the repair by radio, or send silver toward it. Each works through what the town's card already offers, so the card, the map's line to it and its years show the same.
/// </summary>
public static class TownReplies
{
    /// <summary>Silver sent toward a town's repair, as a draft its traders honour [A].</summary>
    public const int TowardSilver = 100;

    /// <summary>The town a letter tells of something broken that is still silent, and that the colony may help; null otherwise.</summary>
    internal static Settlement? BrokenTown(PhobosMessage message, out Map? home)
    {
        home = RadioMailReplies.HomeOf(message);
        if (home == null || MailFactsRule.Get(message.data, TownLetters.FactBroke).Count == 0) return null;
        return RadioMailReplies.WriterOf(message, home) is Settlement { Faction: { IsPlayer: false } faction } town && !faction.HostileTo(Faction.OfPlayer)
            && TownRadios.HeldOf(town) is { down.Count: > 0 } ? town : null;
    }

    /// <summary>The first set that would put back what is silent at a town, or null (Radio 0.273.0).</summary>
    internal static ThingDef? SetFor(Settlement town) => TownRadios.HeldOf(town)?.down.Select(static each => each.part?.sets.FirstOrDefault()).FirstOrDefault(static set => set != null);

    /// <summary>Silver in a home's stores.</summary>
    internal static IEnumerable<Thing> Silver(Map home) => home.listerThings.ThingsOfDef(ThingDefOf.Silver).Where(static thing => thing.IsInAnyStorage());
}

/// <summary>Talk them through the repair: the colony's best builder whose station reaches them goes to the radio for an hour, and what is silent is back within the day.</summary>
public sealed class RadioReplyTalkThrough : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (TownReplies.BrokenTown(message, out _) is not { } town) yield break;
        (Pawn? helper, string? refused) = RadioRunners.ByRadio(town.Faction, SkillDefOf.Construction, RadioRulesDef.Current.neighbourMinSkill);
        string says = "PhobosRadioReply_TalkThroughSays".Translate((helper?.LabelShort ?? "PhobosRadioReply_OurBestBuilder".Translate().Resolve()).Named("WHO"), town.LabelCap.Named("TOWN")).Resolve();
        yield return new MailReply(Def.LabelCap, says, () =>
        {
            if (TownHappenings.TalkThrough(town, null) is { } why) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            else if (Seen.Wants("radio.town-reply", null, "talk")) Seen.Note("radio.town-reply", null, town.LabelCap, "talk");
        }) { Refusal = refused, Order = Def.order };
    }
}

/// <summary>Send silver toward it: so much from a home's stores goes to the town as a gift does, to its repair first and then to what it saves for.</summary>
public sealed class RadioReplySilverToward : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (TownReplies.BrokenTown(message, out Map? home) is not { } town || home == null) yield break;
        int have = Stacks.Count(TownReplies.Silver(home));
        string? refused = have < TownReplies.TowardSilver
            ? "PhobosRadioReply_SilverShort".Translate(home.Parent.LabelCap.Named("HOME"), TownReplies.TowardSilver.Named("COUNT"), have.Named("HAVE")).Resolve() : null;
        yield return new MailReply(Def.LabelCap, "PhobosRadioReply_SilverTowardSays".Translate(TownReplies.TowardSilver.Named("COUNT"), town.LabelCap.Named("TOWN")).Resolve(), () =>
        {
            if (Stacks.Count(TownReplies.Silver(home)) < TownReplies.TowardSilver)
            {
                Messages.Message("PhobosRadioReply_SilverShort".Translate(home.Parent.LabelCap.Named("HOME"), TownReplies.TowardSilver.Named("COUNT"),
                    Stacks.Count(TownReplies.Silver(home)).Named("HAVE")), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
            Stacks.Spend(TownReplies.Silver(home).ToList(), TownReplies.TowardSilver);
            TownSavings.Given(town, TownReplies.TowardSilver);
            if (Seen.Wants("radio.town-reply", null, "silver")) Seen.Note("radio.town-reply", null, town.LabelCap, "silver");
        }) { Refusal = refused, Order = Def.order };
    }
}

/// <summary>
/// Send a set (Radio 0.273.0; MA18): promises the town a set of the kind that broke, within the days goods to a town take. It goes as any set does, by caravan, drop pod or gift, and
/// when it comes the town puts it up at once (<see cref="TownSavings"/>) and the promise is kept.
/// </summary>
public sealed class RadioReplySendSet : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (TownReplies.BrokenTown(message, out Map? home) is not { } town || home == null || TownReplies.SetFor(town) is not { } set) yield break;
        string what = "PhobosRadioPromise_Goods".Translate(1.Named("COUNT"), set.label.Named("THING")).Resolve();
        MailReply reply = RadioMailReplies.Sending(Def.LabelCap,
            "PhobosRadioReply_SendSetSays".Translate(set.label.Named("SET"), town.LabelCap.Named("TOWN"), ((int)RadioPromiseReplies.GoodsDays).Named("DAYS")).Resolve(),
            RadioReplyDefOf.PhobosRadio_MailLetter, home, town, message);
        RadioPromiseReplies.Promising(reply, RadioPromiseDefOf.PhobosRadio_PromiseGoodsToTown, home, town, what, RadioPromiseReplies.GoodsDays, RadioPromises.GoodsData(set, 1), message);
        System.Action send = reply.Send;
        reply.Send = () =>
        {
            send();
            if (Seen.Wants("radio.town-reply", null, "set")) Seen.Note("radio.town-reply", null, town.LabelCap + ": " + set.defName, "set");
        };
        reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Goodwill, RadioPromiseReplies.GoodsGoodwill, RadioPromiseReplies.GoodsGoodwill));
        reply.Order = Def.order;
        yield return reply;
    }
}
