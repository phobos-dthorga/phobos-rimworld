using System.Collections.Generic;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace DthorgaMailExample;

/// <summary>A town has lost a mule. There is one object of this for the whole game, so what is under way is kept in the <see cref="WorldAffair"/>, which is saved.</summary>
public class LostMule : WorldLetterWorker
{
    // Before it is written: tell its words what they may use. False here means that nobody writes it now.
    public override bool Begin(WorldAffair affair)
    {
        Say(affair, "who", WorldPost.NameFor(affair.town!.Faction));
        return true;
    }

    // The first letter waits for an answer. The second, once there is an outcome, does not.
    public override bool Asks(WorldAffair affair) => base.Asks(affair) && affair.outcome.Length == 0;

    // The buttons under it. Each answer is a letter too, and counts when it gets there.
    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        yield return Choice(affair, home, "DthorgaMailExample_SendItHome".Translate().Resolve(), "home", GoodwillText(affair, Def.goodwill));
        yield return Choice(affair, home, "DthorgaMailExample_NotSeen".Translate().Resolve(), "no", "DthorgaMailExample_NotSeenTip".Translate().Resolve());
    }

    // The answer is there. "home" is the word given above.
    public override void Answered(WorldAffair affair, string answer)
    {
        if (answer != "home") return;
        WorldPost.Goodwill(affair.town?.Faction, Def.goodwill);
        Then(affair);   // something comes of it, after the Def's thenDays
    }

    // It has come to that: they write again. Where nothing takes a letter now, this is asked again an hour later.
    public override void Due(WorldAffair affair)
    {
        affair.outcome = "back";
        WorldPost.WriteAgain(affair, "r_thankssubject", "r_thanks");
    }

    // One of its letters is here, and about to be read.
    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (affair.outcome != "back" || affair.thing is not { } thing) return;
        message.thing = WorldPost.Bring(home, thing, affair.count);
        message.note = "DthorgaMailExample_CameWithIt".Translate(WorldPost.Amount(thing, affair.count).Named("THINGS")).Resolve();
    }
}
