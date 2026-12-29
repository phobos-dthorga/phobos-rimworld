using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Hard Burn leaves vehicles to us (Framework 0.993.0; docs/development/secured-aboard.md, SA7). It throws people about in a burn or a collision and lets a sealing
/// bulkhead crush what stands in it, and it takes a vehicle for one more of them, by its middle cell only: a long truck would end up inside a wall, or be ground down
/// by a door. So a vehicle counts as strapped in, nothing of it moves one, and a bulkhead never closes on one. Our own slide (<see cref="DeckSlides"/>) moves a loose one by
/// its whole footprint; with that setting off it stays where it stands. By name only: it names no licence, and nothing of it is copied.
/// </summary>
[StaticConstructorOnStartup]
public static class HardBurnVehicles
{
    internal static bool Active => OptionalMods.IsActive(OptionalMods.HardBurn);

    static HardBurnVehicles()
    {
        if (!Active || HardBurnStrappedPatch.Target() != null && HardBurnMovePatch.Target() != null && HardBurnBulkheadPatch.Target() != null) return;
        // A warning, not a note: this is the one place where a change of its makes something worse, and quietly.
        VehicleSystemsMod.Logger.Warn(OptionalMods.NameOf(OptionalMods.HardBurn) + " has changed, and what keeps it from moving vehicles is no longer all found in it."
            + " A burn, a collision or rushing air may move a vehicle aboard a ship into a wall, and a bulkhead may crush one, until this is mended.");
    }
}

/// <summary>A vehicle is strapped in as far as its throw is concerned. A postfix that turns a no into a yes, for vehicles alone.</summary>
[HarmonyPatch]
public static class HardBurnStrappedPatch
{
    static bool Prepare() => TargetMethod() != null;

    static MethodBase? TargetMethod() => HardBurnVehicles.Active ? Target() : null;

    internal static MethodBase? Target() => AccessTools.Method("HardBurn.GForceEffects:IsStrapped");

    public static void Postfix(Pawn p, ref bool __result) => __result |= p is VehiclePawn;
}

/// <summary>
/// Its one routine that sets somebody down on another cell does nothing to a vehicle: rushing air asks it too, without asking who is strapped in. A prefix that skips the
/// original, recorded as AGENTS.md asks: only for a vehicle, which it would move by its middle cell into whatever stands beside it.
/// </summary>
[HarmonyPatch]
public static class HardBurnMovePatch
{
    static bool Prepare() => TargetMethod() != null;

    static MethodBase? TargetMethod() => HardBurnVehicles.Active ? Target() : null;

    internal static MethodBase? Target() => AccessTools.Method("HardBurn.GForceEffects:Move", new[] { typeof(Pawn), typeof(IntVec3) });

    public static bool Prefix(Pawn p)
    {
        if (p is not VehiclePawn vehicle) return true;
        Seen.Note("vehicles.deck.not-thrown", vehicle);
        return false;
    }
}

/// <summary>
/// A bulkhead that would crush what stands in its doorway spares a vehicle, and so stays open, as it does with its own setting for that off. A prefix that skips the
/// original, recorded as AGENTS.md asks: only while part of a vehicle stands in the door, where it would be struck about six times a second until nothing is left.
/// </summary>
[HarmonyPatch]
public static class HardBurnBulkheadPatch
{
    static bool Prepare() => TargetMethod() != null;

    static MethodBase? TargetMethod() => HardBurnVehicles.Active ? Target() : null;

    internal static MethodBase? Target() => AccessTools.Method("HardBurn.Building_HBBulkhead:CrushOccupants");

    public static bool Prefix(Building __instance)
    {
        if (!__instance.Spawned) return true;
        foreach (IntVec3 cell in __instance.OccupiedRect())
        {
            var things = cell.GetThingList(__instance.Map);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is not VehiclePawn vehicle) continue;
                Seen.Note("vehicles.deck.bulkhead-open", vehicle);
                return false;
            }
        }
        return true;
    }
}
