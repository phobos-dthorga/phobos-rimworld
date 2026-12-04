using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>
/// A talk in which dispatches are asked for (Framework 0.453.0): lays an offer's pages out in the game's negotiation window. As it is, it is the comms console's: the plain price, and nothing
/// misheard. Another way of asking overrides what differs (D'thorga Radio Framework's call). Presentation only: the offers, their prices and their refusals are <see cref="DispatchOffers"/>',
/// and a choice is one call to <see cref="GameComponent_PhobosDispatches.Ask"/>.
/// </summary>
public class DispatchTalk
{
    /// <summary>The call's own first page.</summary>
    protected readonly Func<DiaNode> root;

    public DispatchTalk(Func<DiaNode> root) => this.root = root;

    /// <summary>What a price over the comms console is in this talk.</summary>
    protected virtual int Price(int goodwill) => goodwill;

    /// <summary>The lines an offer has on its page.</summary>
    protected virtual IEnumerable<DiaOption> Lines(DispatchPage page, DispatchOffer offer, Func<DiaNode> back)
    {
        yield return new DiaOption(offer.Option(Price(offer.Goodwill))) { linkLateBind = () => ByWay(offer, back, chosen => Ask(page, chosen)) };
    }

    /// <summary>Where somebody on the way may shoot them down, they say so, and the player chooses the way (Framework 0.458.0); else it goes on at once.</summary>
    protected DiaNode ByWay(DispatchOffer offer, Func<DiaNode> back, Func<DispatchOffer, DiaNode> next)
    {
        if (DispatchWays.For(offer) is not { } choice) return next(offer);
        var node = new DiaNode(choice.Text);
        if (choice.Round is { } round) node.options.Add(new DiaOption(choice.RoundLabel) { linkLateBind = () => next(round) });
        node.options.Add(new DiaOption(choice.StraightLabel) { linkLateBind = () => next(choice.Straight) });
        node.options.Add(GoBack(back));
        return node;
    }

    /// <summary>Asks for it, and what they say to that.</summary>
    protected virtual DiaNode Ask(DispatchPage page, DispatchOffer offer) =>
        GameComponent_PhobosDispatches.Current?.Ask(offer) == true ? Reply(page.Sent(offer)) : root();

    /// <summary>What they say, with the call going on.</summary>
    protected DiaNode Reply(string text) => new(text) { options = { new DiaOption("OK".Translate()) { linkLateBind = root } } };

    /// <summary>A page's line on the call: refused with its reason, or leading to what there is to choose.</summary>
    public DiaOption Option(DispatchPage page) => Option(page, root);

    DiaOption Option(DispatchPage page, Func<DiaNode> back)
    {
        var option = new DiaOption(page.Option(Price(page.Goodwill)));
        if (page.Refusal is { } refused) option.Disable(refused);
        else option.linkLateBind = () => Choose(page, back);
        return option;
    }

    DiaNode Choose(DispatchPage page, Func<DiaNode> back)
    {
        var choose = new DiaNode(page.Text);
        foreach (DispatchPage next in page.Pages) choose.options.Add(Option(next, () => Choose(page, back)));
        foreach (DispatchOffer offer in page.Offers) choose.options.AddRange(Lines(page, offer, () => Choose(page, back)));
        choose.options.Add(GoBack(back));
        return choose;
    }

    protected static DiaOption GoBack(Func<DiaNode> back) => new("GoBack".Translate()) { linkLateBind = back };
}

/// <summary>
/// The game's faction dialog has no place for another mod's option, so a postfix adds ours before its last ("Disconnect"). It only adds; the choice is handed to the service.
/// </summary>
[HarmonyPatch(typeof(FactionDialogMaker), nameof(FactionDialogMaker.FactionDialogFor))]
public static class Patch_FactionDialogFor_Dispatches
{
    public static void Postfix(Pawn negotiator, Faction faction, DiaNode __result)
    {
        if (__result?.options == null || faction == null || negotiator?.Map is not { } map || GameComponent_PhobosDispatches.Current == null) return;
        // Back to a fresh page, as the game's own choices go, so that what was just asked for is greyed out on it.
        var talk = new DispatchTalk(() => FactionDialogMaker.FactionDialogFor(negotiator, faction));
        foreach (DispatchPage page in DispatchOffers.For(new DispatchAsk(faction, negotiator, map, Faction.OfPlayer)))
            __result.options.Insert(Mathf.Max(0, __result.options.Count - 1), talk.Option(page));
    }
}
