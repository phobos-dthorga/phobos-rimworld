using System;
using System.Collections.Generic;
using Phobos.Framework.Dispatches;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Dispatches in a radio call's window (Radio 0.204.0; docs/development/faction-dispatches.md, FD9): the pages the comms console shows, with the line's prices, a second line where a favour
/// they owe would pay, and on a weak voice line the reading back. Presentation only: the figures and the asking are <see cref="RadioDispatches"/>'.
/// </summary>
public sealed class RadioDispatchTalk : DispatchTalk
{
    readonly Pawn negotiator;
    readonly Faction faction;
    readonly FactionDoctorLink link;

    public RadioDispatchTalk(Pawn negotiator, Faction faction, FactionDoctorLink link, Func<DiaNode> root) : base(root)
    {
        this.negotiator = negotiator;
        this.faction = faction;
        this.link = link;
    }

    protected override int Price(int goodwill) => RadioDispatches.Price(link, goodwill);

    protected override IEnumerable<DiaOption> Lines(DispatchPage page, DispatchOffer offer, Func<DiaNode> back)
    {
        yield return new DiaOption(offer.Option(Price(offer.Goodwill))) { linkLateBind = () => ByWay(offer, back, chosen => Answer(page, chosen, false, back)) };
        if (RadioFavours.Owed(faction) is > 0 and var owed)
            yield return new DiaOption("PhobosRadioDispatch_AsFavour".Translate(offer.Says.Named("WHAT"),
                RadioDispatches.PriceWithFavour(link, offer.Goodwill).Named("GOODWILL"), owed.Named("OWED")).Resolve())
            { linkLateBind = () => ByWay(offer, back, chosen => Answer(page, chosen, true, back)) };
    }

    /// <summary>On a good line, by Morse and by digital they have it as it was asked; on a weak voice line they read it back first.</summary>
    DiaNode Answer(DispatchPage page, DispatchOffer offer, bool asFavour, Func<DiaNode> back)
    {
        if (!RadioDispatches.ReadsBack(link)) return Send(page, offer, asFavour);
        DispatchOffer heard = RadioDispatches.Heard(offer, link);
        int price = asFavour ? RadioDispatches.PriceWithFavour(link, heard.Goodwill) : Price(heard.Goodwill);
        var node = new DiaNode("PhobosRadioDispatch_ReadBack".Translate(faction.Name.Named("FACTION"), heard.Says.Named("WHAT")).Resolve());
        node.options.Add(new DiaOption("PhobosRadioDispatch_Right".Translate(price.Named("GOODWILL")).Resolve()) { linkLateBind = () => Send(page, heard, asFavour) });
        node.options.Add(new DiaOption("PhobosRadioDispatch_SayAgain".Translate()) { linkLateBind = () => Answer(page, offer, asFavour, back) });
        node.options.Add(GoBack(back));
        return node;
    }

    DiaNode Send(DispatchPage page, DispatchOffer offer, bool asFavour) =>
        RadioDispatches.Ask(negotiator, faction, link, offer, asFavour) ? RadioCallDialog.ReplyNode(page.Sent(offer)) : root();
}
