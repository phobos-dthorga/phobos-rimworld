using System.Collections.Generic;
using Phobos.Framework.Dispatches;
using Phobos.Radio.Physics;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Asking a faction to send something over the radio (Radio 0.204.0; docs/development/faction-dispatches.md, FD9): every kind of dispatch D'thorga Framework knows, as the comms console offers
/// it, at the line's price. They set out from the town that is on the line. On a weak voice line they read back what they heard, which may be wrong; a favour they owe pays part of the price.
/// <para>Cost: worked out as a call's page opens; nothing is kept.</para>
/// </summary>
public static class RadioDispatches
{
    /// <summary>What this faction would send, asked over this line. A caller away from home has the nearest colony's supplies sent; help for something stuck goes to the thing itself.</summary>
    public static IEnumerable<DispatchPage> Pages(Pawn negotiator, Faction faction, FactionDoctorLink link) =>
        DispatchOffers.For(new DispatchAsk(faction, negotiator, RadioDiplomacy.HomeFor(negotiator), Faction.OfPlayer, link.Settlement.Tile));

    /// <summary>The goodwill it costs over this line: a share of the console's on the clearest, and never more than that.</summary>
    public static int Price(FactionDoctorLink link, int console) => SpeechLines.Goodwill(link, console * RadioRulesDef.Current.radioDispatchCleanShare, console);

    /// <summary>The same with one favour they owe paying what it can.</summary>
    public static int PriceWithFavour(FactionDoctorLink link, int console) => FavourRule.LeftToPay(Price(link, console));

    /// <summary>Whether words may go astray on this line, so that they read back what they took down.</summary>
    public static bool ReadsBack(FactionDoctorLink link) => SpeechLines.MishearChance(link) >= SpeechLines.WorthSaying;

    /// <summary>What they took down: as it was asked, or with something in it wrong.</summary>
    public static DispatchOffer Heard(DispatchOffer offer, FactionDoctorLink link)
    {
        double chance = SpeechLines.MishearChance(link);
        if (chance <= 0.0 || !Rand.Chance((float)chance)) return offer;
        DispatchOffer heard = offer.Def.Worker.Misheard(offer);
        if (!ReferenceEquals(heard, offer) && Seen.Wants("radio.dispatch-misheard"))
            Seen.Note("radio.dispatch-misheard", null, offer.Says + " became " + heard.Says, null, RadioDiplomacy.Figures(link, chance));
        return heard;
    }

    /// <summary>Asks for it at this line's price, and whether they will send it.</summary>
    public static bool Ask(Pawn negotiator, Faction faction, FactionDoctorLink link, DispatchOffer offer, bool asFavour)
    {
        int price = Price(link, offer.Goodwill);
        int left = asFavour ? FavourRule.LeftToPay(price) : price;
        if (GameComponent_PhobosDispatches.Current?.Ask(offer, left, price - left) != true) return false;
        if (asFavour)
        {
            RadioFavours.Spend(faction);
            if (Seen.Wants("radio.dispatch-favour", negotiator)) Seen.Note("radio.dispatch-favour", negotiator, faction.Name + ": " + (price - left) + " of " + price);
        }
        RadioDiplomacy.Called(negotiator, faction, link, "dispatch");
        return true;
    }
}
