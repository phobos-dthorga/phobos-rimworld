using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Dispatches;
using RimWorld;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Where a vehicle chained to a ship's deck is refused, beyond the orders <see cref="MoveRefusals"/> answers for, and where a loose one is named before a launch
/// (Framework 0.993.0; docs/development/secured-aboard.md, SA5, SA8): an aircraft's take-off, and the gravship's launch window.
/// </summary>
[StaticConstructorOnStartup]
public static class DeckChainRefusals
{
    static DeckChainRefusals()
    {
        LaunchChecks.Register(CompPhobosDeckChains.RefusalOn);
        GravshipLaunchNotes.Register(() => "PhobosDeckChains_LaunchNote".Translate(), engine =>
        {
            List<VehiclePawn> loose = LooseOn(engine).ToList();
            if (loose.Count > 0) Seen.Note("vehicles.deck.launch-note", loose[0]);
            return loose.Select(v => v.LabelShortCap.ToString()).ToList();
        });
    }

    /// <summary>The player's vehicles that will ride along with nothing holding them.</summary>
    static IEnumerable<VehiclePawn> LooseOn(Building_GravEngine engine) =>
        MapVehicles.Players(engine.Map).Where(v => engine.ValidSubstructureAt(v.Position) && v.GetComp<CompPhobosDeckChains>() is { Loose: true });
}

/// <summary>
/// A chained vehicle cannot be chosen for a caravan until its chains are off, and its tile says so. Vehicle Framework's own test (private, with no extension point)
/// asks only whether it has a crew, and a caravan moves its vehicles without asking ours; its reason is a text key, so ours is one. A postfix that only turns a yes
/// into a no, in the forming window alone.
/// </summary>
[HarmonyPatch(typeof(TransferableVehicleWidget), "CanCaravan")]
public static class ChainedTileRefusal
{
    public static void Postfix(TransferableOneWay transferable, ref bool __result, ref string disableReason)
    {
        if (!__result || CaravanFormation.formation == null) return;
        if (transferable?.AnyThing is not VehiclePawn { Spawned: true } vehicle || CompPhobosDeckChains.RefusalOn(vehicle) == null) return;
        __result = false;
        disableReason = "PhobosDeckChains_CaravanChained";
    }
}
