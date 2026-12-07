using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The answers to a town drowned out by our jamming (Radio 0.312.0; docs/development/radio-mail-answers.md, MA28). Each sends a letter back; what it does is
/// <see cref="JammedFriends"/>' to decide, when it is sent.
/// </summary>
public static class JammedFriendsReplies
{
    /// <summary>The letter's home and town, where both still stand.</summary>
    internal static bool Ends(PhobosMessage message, out Map home, out Settlement town)
    {
        home = null!;
        town = null!;
        if (RadioMailReplies.HomeOf(message) is not { } map || JammedFriends.TownOf(message) is not { } found) return false;
        home = map;
        town = found;
        return true;
    }

    /// <summary>A reply that answers the town by letter and then does <paramref name="then"/>, once the letter has gone.</summary>
    internal static MailReply Answering(string label, string says, Map home, Settlement town, PhobosMessage message, System.Action then, string? refusal)
    {
        MailReply reply = RadioMailReplies.Sending(label, says, RadioReplyDefOf.PhobosRadio_MailLetter, home, town, message);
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
}

/// <summary>We will stop: a promise of quiet on the faction's radios, checked every hour.</summary>
public sealed class RadioReplyWeWillStop : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (!JammedFriendsReplies.Ends(message, out Map home, out Settlement town)) yield break;
        string what = JammedFriends.StopWhat(town.Faction);
        string says = "PhobosRadioJammedFriends_StopSays".Translate(town.Faction.Name.Named("FACTION"), ((int)JammedFriends.StopDays).Named("DAYS"),
            JammedFriends.KeptGoodwill.Named("KEPT"), JammedFriends.BrokenGoodwill.Named("BROKEN")).Resolve();
        MailReply reply = RadioMailReplies.Sending(Def.LabelCap, says, RadioReplyDefOf.PhobosRadio_MailLetter, home, town, message);
        RadioPromiseReplies.Promising(reply, JammedFriendsDefOf.PhobosRadio_PromiseQuiet, home, town, what, JammedFriends.StopDays, "", message);
        if (JammedFriends.StopRefusal(town.Faction) is { } why) reply.Refusal = why;
        reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Goodwill, -JammedFriends.BrokenGoodwill, JammedFriends.KeptGoodwill));
        reply.Order = Def.order;
        yield return reply;
    }
}

/// <summary>This is whom we jam, and why: the home's best talker explains, and the faction may bear the noise.</summary>
public sealed class RadioReplyWhyWeJam : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (!JammedFriendsReplies.Ends(message, out Map home, out Settlement town)) yield break;
        string? refusal = JammedFriends.ExplainRefusal(message, home);
        string says = JammedFriends.Talker(home) is { } talker
            ? "PhobosRadioJammedFriends_WhySays".Translate(talker.LabelShort.Named("TALKER"), ((int)System.Math.Round(JammedFriends.ChanceFor(talker, town.Faction) * 100)).Named("CHANCE"),
                town.Faction.Name.Named("FACTION"), ((int)JammedFriends.BearDays).Named("DAYS")).Resolve()
            : refusal ?? "";
        MailReply reply = JammedFriendsReplies.Answering(Def.LabelCap, says, home, town, message, () => JammedFriends.Explain(message, home, town), refusal);
        reply.Order = Def.order;
        yield return reply;
    }
}

/// <summary>Take this place in the band: where our spot jammers leave part of the band clear, the town is told the nearest clear place.</summary>
public sealed class RadioReplyTakePlace : PhobosMailReplyWorker
{
    public override IEnumerable<MailReply> Offer(PhobosMessage message)
    {
        if (!JammedFriendsReplies.Ends(message, out Map home, out Settlement town)) yield break;
        string? refusal = JammedFriends.MoveRefusal(message, town);
        int step = refusal == null ? JammedFriends.Gap(town) : -1;
        string says = step >= 0
            ? "PhobosRadioJammedFriends_PlaceSays".Translate(town.LabelCap.Named("TOWN"), JammedFriends.PlaceText(town, step).Named("PLACE"), JammedFriends.MovedGoodwill.Named("GOODWILL")).Resolve()
            : refusal ?? "";
        MailReply reply = JammedFriendsReplies.Answering(Def.LabelCap, says, home, town, message, () => JammedFriends.Move(message, town), refusal);
        reply.MayBring.Add(new MailMayBring(PhobosMailResultDefOf.PhobosMailResult_Goodwill, JammedFriends.MovedGoodwill, JammedFriends.MovedGoodwill));
        reply.Order = Def.order;
        yield return reply;
    }
}
