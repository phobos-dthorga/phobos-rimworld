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

/// <summary>Whom a reply goes to (Radio 0.267.0): whoever wrote the letter, or each neighbour its news names.</summary>
public enum RadioReplyTo
{
    Writer,
    Neighbour,
}

/// <summary>Which writers a reply fits (Radio 0.267.0): any, a town only, or one of the colony's own homes only.</summary>
public enum RadioReplyWriter
{
    Any,
    Town,
    Home,
}

/// <summary>
/// A reply that sends a piece of the mail (Radio 0.267.0; docs/development/radio-mail-answers.md, MA8 and MA16), in XML: which kind of piece it sends, to whom, and which writers it
/// fits. With <see cref="RadioReplySends"/> as its worker, another mod adds a reply to any kind of letter with a Def alone.
/// </summary>
public class RadioReplyExtension : DefModExtension
{
    public SatelliteMailDef? sends;
    public RadioReplyTo to = RadioReplyTo.Writer;
    public RadioReplyWriter writer = RadioReplyWriter.Any;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (sends == null) yield return "a reply that sends needs <sends>";
    }
}

/// <summary>
/// Offers the reply its Def's <see cref="RadioReplyExtension"/> describes (Radio 0.267.0): the piece it sends, to the letter's writer or to each neighbour the news named, carrying the
/// letter's number. Its label and words are the Def's; to a neighbour, the label names them.
/// </summary>
public class RadioReplySends : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (Def.GetModExtension<RadioReplyExtension>() is not { sends: { } sends } extension || RadioMailReplies.HomeOf(message) is not { } home) yield break;
        if (extension.to == RadioReplyTo.Writer)
        {
            if (RadioMailReplies.WriterOf(message, home) is not { } writer || !RadioMailReplies.Fits(extension.writer, writer)) yield break;
            yield return RadioMailReplies.Sending(Def.LabelCap, Def.description, sends, home, writer, message);
            yield break;
        }
        foreach (Settlement town in RadioMailReplies.Named(message))
            yield return RadioMailReplies.Sending("PhobosRadioReply_AskAfter".Translate(town.LabelCap.Named("TOWN")).Resolve(),
                "PhobosRadioReply_AskAfterSays".Translate(town.LabelCap.Named("TOWN"), message.from.Named("FROM")).Resolve(), sends, home, town, message);
    }
}

/// <summary>
/// How the Radio's replies are made (Radio 0.267.0; MA8 to MA10): the home that answers, the writer, the neighbours a letter names, and a reply that sends a piece, with its size, how
/// long its answer would take, its cost, and what may come of it, all from the piece's own Def and the rules that give the result.
/// </summary>
public static class RadioMailReplies
{
    /// <summary>The home a letter came to, while the colony holds it with a station: the one that answers.</summary>
    public static Map? HomeOf(PhobosMessage message) => message.home is { HasMap: true } home && SatelliteMail.OwnHome(home) ? home.Map : null;

    /// <summary>Whoever wrote a letter, while they stand and are not the home that answers.</summary>
    public static MapParent? WriterOf(PhobosMessage message, Map home) => message.place is MapParent { Destroyed: false } writer && writer != home.Parent ? writer : null;

    public static bool Fits(RadioReplyWriter fits, MapParent writer) => fits switch
    {
        RadioReplyWriter.Town => writer is Settlement && !SatelliteMail.OwnHome(writer),
        RadioReplyWriter.Home => SatelliteMail.OwnHome(writer),
        _ => true,
    };

    /// <summary>The towns a news letter names, neighbours first and then a weakened one, while they stand, each once (MA9).</summary>
    public static IEnumerable<Settlement> Named(PhobosMessage message)
    {
        var seen = new HashSet<int>();
        foreach (int id in MailFactsRule.Numbers(message.data, TownNews.FactNear).Concat(MailFactsRule.Numbers(message.data, TownNews.FactWeak)))
            if (seen.Add(id) && Find.WorldObjects.Settlements.Find(each => each.ID == id) is { Destroyed: false } town) yield return town;
    }

    /// <summary>A reply that sends a piece of <paramref name="def"/> to <paramref name="far"/>, carrying the letter's number, as urgent as the letter was.</summary>
    public static MailReply Sending(string label, string says, SatelliteMailDef def, Map home, MapParent far, PhobosMessage message, string data = "")
    {
        var reply = new MailReply(label, says, () => SatelliteMail.Send(def, home, far, grade: message.grade, answers: message.id, data: data)) { Refusal = SatelliteMail.Refusal(def, home, far) };
        Figures(reply, def, home, far);
        MayBring(reply, def, far);
        return reply;
    }

    /// <summary>
    /// A reply that answers by letter, as <see cref="Sending"/>, and then does <paramref name="then"/> once the letter has gone (Radio 0.317.0, from MA28's own): the effect is the
    /// service's to decide. A refusal of the caller's own takes the place of the letter's.
    /// </summary>
    public static MailReply SendingThen(string label, string says, Map home, MapParent far, PhobosMessage message, System.Action then, string? refusal)
    {
        MailReply reply = Sending(label, says, RadioReplyDefOf.PhobosRadio_MailLetter, home, far, message);
        System.Action send = reply.Send;
        reply.Send = () =>
        {
            int before = SatelliteMail.Items.Count;
            send();
            if (SatelliteMail.Items.Count > before) then();
        };
        if (refusal != null) reply.Refusal = refusal;
        return reply;
    }

    /// <summary>Its size there and back, how soon an answer would be home, and what it costs in goodwill, as the Write page shows them.</summary>
    public static void Figures(MailReply reply, SatelliteMailDef def, Map home, MapParent far)
    {
        reply.Figures.Add((def.oneWay ? RadioData.Size(def.RequestBits)
            : "PhobosRadioMail_PillSize".Translate(RadioData.Size(def.RequestBits).Named("THERE"), RadioData.Size(def.ReplyBits).Named("BACK")).Resolve(), SkyArc.DownColour));
        reply.Figures.Add((SatelliteMail.Estimate(def, home, far) is { } ticks
            ? "PhobosRadioMail_Takes".Translate(ticks.ToStringTicksToPeriod().Named("TIME")).Resolve() : "PhobosRadioMail_TakesNever".Translate().Resolve(), KitColours.Quiet));
        if (def.goodwillCost > 0)
            reply.Figures.Add(("PhobosRadioMail_PillGoodwill".Translate((-def.goodwillCost).ToStringWithSign().Named("GOODWILL")).Resolve(), KitColours.Caution));
    }

    /// <summary>
    /// What may come of it: the goodwill its answer gives (<see cref="SatelliteMail.Answered"/> gives the Def's <c>goodwillGain</c>), and for a letter between homes the mood it gives
    /// there, from the stages of the thought <see cref="RadioMail.HomeLetter"/> uses.
    /// </summary>
    static void MayBring(MailReply reply, SatelliteMailDef def, MapParent far)
    {
        if (def.goodwillGain > 0 && far is Settlement { Faction: { } faction } && FactionDoctors.Talks(faction))
            reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Goodwill, def.goodwillGain, def.goodwillGain));
        if (def.betweenHomes && HomeDataDefOf.PhobosRadio_NewsFromHome is { stages.Count: > 1 } thought)
            reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Mood, thought.stages[0].baseMoodEffect, thought.stages[1].baseMoodEffect, thought.durationDays));
    }
}
