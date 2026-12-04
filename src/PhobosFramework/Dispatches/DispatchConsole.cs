using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>
/// Dispatches on a comms console's call, wherever the console stands (Framework 0.448.0; supply drops alone from 0.306.0). Presentation only: the offers, their prices and their refusals are
/// <see cref="DispatchOffers"/>', and a choice is one call to <see cref="GameComponent_PhobosDispatches.Ask"/>.
/// </summary>
public static class DispatchConsole
{
    /// <summary>A page's line on the call: refused with its reason, or leading to what there is to choose.</summary>
    public static DiaOption Option(DispatchPage page, DiaNode back)
    {
        var option = new DiaOption(page.Option(page.Goodwill));
        if (page.Refusal is { } refused)
        {
            option.Disable(refused);
            return option;
        }
        var choose = new DiaNode(page.Text);
        foreach (DispatchPage next in page.Pages) choose.options.Add(Option(next, choose));
        foreach (DispatchOffer offer in page.Offers)
        {
            choose.options.Add(new DiaOption(offer.Option(offer.Goodwill))
            {
                action = () => GameComponent_PhobosDispatches.Current?.Ask(offer),
                link = new DiaNode(page.Sent(offer)) { options = { new DiaOption("OK".Translate()) { link = back } } },
            });
        }
        choose.options.Add(new DiaOption("GoBack".Translate()) { link = back });
        option.link = choose;
        return option;
    }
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
        foreach (DispatchPage page in DispatchOffers.For(new DispatchAsk(faction, negotiator, map, Faction.OfPlayer)))
            __result.options.Insert(Mathf.Max(0, __result.options.Count - 1), DispatchConsole.Option(page, __result));
    }
}
