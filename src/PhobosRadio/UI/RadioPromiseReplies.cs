using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Replies that promise (Radio 0.268.0; docs/development/radio-mail-answers.md, MA9 and MA13): each sends a letter that carries the letter's number and the promise's, and writes the
/// promise in the ledger. Send what is short, to a town's news; It is coming, to another home's report; A visit, to a letter from another home.
/// </summary>
public static class RadioPromiseReplies
{
    /// <summary>Goodwill a town gives when goods promised to it come [A].</summary>
    public const int GoodsGoodwill = 3;
    /// <summary>Days a town is promised goods in, by caravan, drop or gift [A].</summary>
    public const float GoodsDays = 15f;
    /// <summary>How many of the goods a news letter names are offered, at most.</summary>
    internal const int MostGoods = 2;

    internal static string DateIn(float days, PlanetTile tile) => GenDate.DateFullStringAt(GenDate.TickGameToAbs(Find.TickManager.TicksGame + (int)(days * GenDate.TicksPerDay)), Find.WorldGrid.LongLatOf(tile));

    /// <summary>The reply's send writes the promise too, and the piece carries its number to be read out there.</summary>
    internal static void Promising(MailReply reply, PhobosMailPromiseDef def, Map home, WorldObject to, string what, float days, string data, PhobosMessage message)
    {
        System.Action send = reply.Send;
        reply.Send = () => Carry(send, new List<int> { MailPromises.Make(def, home.Parent, to, what, days, data, message.id).id });
        reply.Promises = "PhobosRadioPromise_By".Translate(what.Named("WHAT"), DateIn(days, to.Tile).Named("DATE")).Resolve();
    }

    /// <summary>Sends the piece, then marks it with the promises it carries, which <see cref="RadioMail.HomeLetter"/> reads out when it comes.</summary>
    internal static void Carry(System.Action send, List<int> ids)
    {
        int before = SatelliteMail.Items.Count;
        send();
        if (SatelliteMail.Items.Count > before && SatelliteMail.Items.LastOrDefault(static item => item.answers > 0) is { } item)
            item.data = MailFactsRule.Set(item.data, RadioPromises.FactPromises, ids.Select(static id => id.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    /// <summary>What a promise between homes may bring: the hope while it is open, and the mood when it is kept or broken, from the Framework's thoughts.</summary>
    internal static void AddPromiseMood(MailReply reply)
    {
        ThoughtDef kept = MailPromiseDefOf.PhobosMail_PromiseKept, broken = MailPromiseDefOf.PhobosMail_PromiseBroken;
        if (kept.stages.Count > 0 && broken.stages.Count > 0)
            reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Mood, broken.stages[0].baseMoodEffect, kept.stages[0].baseMoodEffect, kept.durationDays));
    }
}

/// <summary>Send what is short, to a town's news: for each of the goods it names, a letter promising so many within <see cref="RadioPromiseReplies.GoodsDays"/>.</summary>
public sealed class RadioReplySendShort : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) is not { } home || RadioMailReplies.WriterOf(message, home) is not Settlement { Faction: { } faction } town || SatelliteMail.OwnHome(town)) yield break;
        foreach (ThingDef thing in MailFactsRule.Get(message.data, TownNews.FactShort).Select(static name => DefDatabase<ThingDef>.GetNamedSilentFail(name)).Where(static thing => thing != null).Take(RadioPromiseReplies.MostGoods))
        {
            int count = RadioPromises.CountFor(thing);
            string what = "PhobosRadioPromise_Goods".Translate(count.Named("COUNT"), thing.label.Named("THING")).Resolve();
            MailReply reply = RadioMailReplies.Sending("PhobosRadioReply_SendShort".Translate(thing.LabelCap.Named("THING")).Resolve(),
                "PhobosRadioReply_SendShortSays".Translate(what.Named("WHAT"), town.LabelCap.Named("TOWN"), ((int)RadioPromiseReplies.GoodsDays).Named("DAYS")).Resolve(),
                RadioReplyDefOf.PhobosRadio_MailLetter, home, town, message);
            RadioPromiseReplies.Promising(reply, RadioPromiseDefOf.PhobosRadio_PromiseGoodsToTown, home, town, what, RadioPromiseReplies.GoodsDays, RadioPromises.GoodsData(thing, count), message);
            reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Goodwill, RadioPromiseReplies.GoodsGoodwill, RadioPromiseReplies.GoodsGoodwill));
            yield return reply;
        }
    }
}

/// <summary>It is coming, to another home's report: promises everything it asked for within the kind's days, and opens a caravan with the first of it loaded.</summary>
public sealed class RadioReplyComing : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) is not { } home || RadioMailReplies.WriterOf(message, home) is not { HasMap: true } asks || !SatelliteMail.OwnHome(asks)) yield break;
        List<(ThingDef Thing, int Count)> asked = HomeReports.Asked(message).ToList();
        if (asked.Count == 0) yield break;
        string what = asked.Select(static each => "PhobosRadioPromise_Goods".Translate(each.Count.Named("COUNT"), each.Thing.label.Named("THING")).Resolve()).ToCommaList(useAnd: true);
        PhobosMailPromiseDef def = RadioPromiseDefOf.PhobosRadio_PromiseGoodsHome;
        MailReply reply = RadioMailReplies.Sending(Def.LabelCap, "PhobosRadioReply_ComingSays".Translate(what.Named("WHAT"), asks.LabelCap.Named("HOME"), ((int)def.days).Named("DAYS")).Resolve(),
            RadioReplyDefOf.PhobosRadio_HomeLetter, home, asks, message);
        System.Action send = reply.Send;
        reply.Send = () =>
        {
            var ids = new List<int>();
            foreach ((ThingDef thing, int count) in asked)
                ids.Add(MailPromises.Make(def, home.Parent, asks, "PhobosRadioPromise_Goods".Translate(count.Named("COUNT"), thing.label.Named("THING")).Resolve(), -1f, RadioPromises.GoodsData(thing, count), message.id).id);
            RadioPromiseReplies.Carry(send, ids);
            HomeReports.Load(home, asks, asked[0].Thing, asked[0].Count);
        };
        reply.Promises = "PhobosRadioPromise_By".Translate(what.Named("WHAT"), RadioPromiseReplies.DateIn(def.days, asks.Tile).Named("DATE")).Resolve();
        RadioPromiseReplies.AddPromiseMood(reply);
        yield return reply;
    }
}

/// <summary>A visit, to a letter from another home: promises that somebody from here will be there within the kind's days.</summary>
public sealed class RadioReplyVisit : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (RadioMailReplies.HomeOf(message) is not { } home || RadioMailReplies.WriterOf(message, home) is not { HasMap: true } other || !SatelliteMail.OwnHome(other)) yield break;
        PhobosMailPromiseDef def = RadioPromiseDefOf.PhobosRadio_PromiseVisit;
        string what = "PhobosRadioPromise_Visit".Translate(home.Parent.LabelCap.Named("HOME")).Resolve();
        MailReply reply = RadioMailReplies.Sending(Def.LabelCap, "PhobosRadioReply_VisitSays".Translate(other.LabelCap.Named("OTHER"), ((int)def.days).Named("DAYS")).Resolve(),
            RadioReplyDefOf.PhobosRadio_HomeLetter, home, other, message);
        RadioPromiseReplies.Promising(reply, def, home, other, what, def.days, RadioPromises.VisitData(home), message);
        RadioPromiseReplies.AddPromiseMood(reply);
        yield return reply;
    }
}

[DefOf]
public static class RadioReplyDefOf
{
    public static SatelliteMailDef PhobosRadio_MailLetter = null!;
    public static SatelliteMailDef PhobosRadio_HomeLetter = null!;

    static RadioReplyDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioReplyDefOf));
}
