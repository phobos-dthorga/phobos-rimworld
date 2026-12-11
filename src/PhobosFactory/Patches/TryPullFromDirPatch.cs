using HarmonyLib;
using VanillaFurnitureExpandedFactory;
using Verse;

namespace Phobos.Factory;

/// <summary>
/// A VFE Factory belt pulls from one side at a time (behind, then either side) through this private method,
/// which accepts only factory hoppers and takes the first item it finds there.
/// <list type="bullet">
/// <item>The prefix refuses for a hopper the player has switched off with "Belts may take from here". It skips the
/// original there because VFE Factory decides what to take inside this method, and its other route to this choice,
/// the once-a-second hasAdjacentHopper flag, covers all three sides at once, not one hopper.</item>
/// <item>It also takes over for hopper-flagged storage whose Def carries <see cref="BeltFilterExtension"/>
/// (the corpse fridge), taking only what its filter allows (<see cref="BeltAccess.TakeFirstAllowed"/>). It skips
/// the original for that storage alone: VFE Factory chooses the item inside this method, so the only other way
/// would be to put a wrong item back after it was taken. Hoppers left on and other storage run the original unchanged.</item>
/// <item>The postfix, when nothing was taken, takes a stack from switched-on storage directly behind the belt
/// instead (<see cref="BeltAccess.TryTakeFrom"/>); storage at the belt's sides is left alone, so belts can run
/// past it. VFE Factory's order of sides is kept, so storage behind a belt goes before a hopper at its side.</item>
/// </list>
/// Since 0.17.1 both return at once while <see cref="BeltGate"/> counts nothing for them to do, which is most belts in most colonies;
/// since 0.19.1 the prefix also returns at once, after one set lookup, beside anything but the storage it acts on.
/// </summary>
[HarmonyPatch(typeof(Building_Conveyor), "TryPullFromDir")]
public static class TryPullFromDirPatch
{
    public static bool Prefix(Building_Conveyor __instance, Rot4 dir, ref bool __result)
    {
        if (!BeltGate.PrefixMatters) return true;
        // 0.19.1: one set lookup for the cell beside, so a belt beside another belt or a hopper left on goes no further.
        if (__instance.Map is not { } map || !BeltGate.PrefixActsAt(map, __instance.Position + dir.FacingCell)) return true;
        var storage = BeltAccess.StorageBeside(__instance, dir);
        if (storage == null) return true;
        if (BeltAccess.RefusesBelts(storage))
        {
            __result = false;
            return false;
        }
        if (!BeltAccess.ObeysFilter(storage)) return true;
        __result = BeltAccess.TakeFirstAllowed(__instance, storage);
        return false;
    }

    public static void Postfix(Building_Conveyor __instance, Rot4 dir, ref bool __result)
    {
        if (!__result) __result = BeltAccess.TryTakeFrom(__instance, dir);
    }
}
