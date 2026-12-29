using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// One order that has every loose vehicle aboard chained down (Framework 0.1005.0; docs/development/secured-aboard.md, SA19; the owner's card sa-secure-all). It gives each
/// vehicle the order its own button gives and nothing more: a colonist still goes to every one. What cannot be chained is left out and said. The ship's pilot
/// console and the loose-vehicles alert both call it.
/// </summary>
public static class DeckChainAll
{
    /// <summary>The player's vehicles on this ship that a jolt would slide.</summary>
    public static List<CompPhobosDeckChains> LooseOn(Building_GravEngine engine) => engine.Map == null
        ? new List<CompPhobosDeckChains>()
        : Loose(engine.Map).Where(c => engine.ValidSubstructureAt(c.Vehicle.Position)).ToList();

    /// <summary>The player's vehicles on this map that stand on a ship's deck with nothing holding them.</summary>
    public static IEnumerable<CompPhobosDeckChains> Loose(Map map)
    {
        foreach (VehiclePawn vehicle in MapVehicles.Players(map))
        {
            if (vehicle.GetComp<CompPhobosDeckChains>() is { Loose: true } chains) yield return chains;
        }
    }

    /// <summary>Whether any of these still waits for the order itself.</summary>
    public static bool AnyToOrder(IEnumerable<CompPhobosDeckChains> loose) => loose.Any(c => c.Order != DeckChainOrder.Chain && c.ChainRefusal() == null);

    /// <summary>Orders all of these chained down and says which, with whatever is left out and why. False when there was none to order.</summary>
    public static bool Give(IReadOnlyCollection<CompPhobosDeckChains> loose)
    {
        var ordered = new List<VehiclePawn>();
        var left = new List<string>();
        foreach (CompPhobosDeckChains chains in loose)
        {
            if (chains.Order == DeckChainOrder.Chain) continue;
            if (chains.ChainRefusal() is { } refusal)
            {
                left.Add(refusal);
                continue;
            }
            chains.Give(DeckChainOrder.Chain);
            ordered.Add(chains.Vehicle);
        }
        if (ordered.Count == 0) return false;
        string text = "PhobosDeckChains_AllOrdered".Translate(ordered.Select(v => v.LabelShort).ToCommaList(useAnd: true).Named("VEHICLES")).Resolve();
        if (left.Count > 0) text += " " + "PhobosDeckChains_AllLeftOut".Translate(string.Join(" ", left).Named("REASONS")).Resolve();
        Messages.Message(text, new LookTargets(ordered), MessageTypeDefOf.TaskCompletion, historical: false);
        Seen.Note("vehicles.deck.chain-all", ordered[0], variant: left.Count > 0 ? "some-left-out" : "all",
            values: new Dictionary<string, double> { ["ordered"] = ordered.Count, ["leftOut"] = left.Count }.ToList());
        return true;
    }

    /// <summary>The ship's own button, or null while nothing aboard is loose. Greyed, it says why: all of them wait already, or none can be chained.</summary>
    public static Command_Action? Button(Building_GravEngine engine)
    {
        List<CompPhobosDeckChains> loose = LooseOn(engine);
        if (loose.Count == 0) return null;
        var button = new Command_Action
        {
            defaultLabel = "PhobosDeckChains_ChainAll".Translate(),
            defaultDesc = "PhobosDeckChains_ChainAllDesc".Translate(string.Join("\n", loose.Select(c => "  - " + c.Vehicle.LabelShortCap)).Named("VEHICLES")).Resolve(),
            icon = SystemIcons.For("Phobos/VehicleSystems/ChainToDeck"),
            action = () => Give(LooseOn(engine)),
        };
        if (!AnyToOrder(loose))
        {
            List<string> refusals = loose.Where(c => c.Order != DeckChainOrder.Chain).Select(c => c.ChainRefusal()).OfType<string>().ToList();
            button.Disable(refusals.Count == 0 ? "PhobosDeckChains_AllWaiting".Translate().Resolve() : string.Join("\n", refusals));
        }
        return button;
    }
}

/// <summary>
/// "Chain down everything loose" beside the pilot console's own buttons. A console is the game's building with a comp of its own, so a postfix adds the button after the
/// game's; it passes them through unchanged. Only for the player's console, linked to its engine as the game's own button asks.
/// </summary>
[HarmonyPatch(typeof(CompPilotConsole), nameof(CompPilotConsole.CompGetGizmosExtra))]
public static class ChainAllOnPilotConsole
{
    public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, CompPilotConsole __instance)
    {
        foreach (Gizmo gizmo in __result) yield return gizmo;
        if (__instance.parent is not { Spawned: true } console || console.Faction != Faction.OfPlayer) yield break;
        if (__instance.engine is { Spawned: true } engine && DeckChainAll.Button(engine) is { } button) yield return button;
    }
}
