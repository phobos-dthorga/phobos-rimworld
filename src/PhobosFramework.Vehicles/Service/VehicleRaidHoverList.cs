using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Incidents;
using Vehicles;

namespace Phobos.VehicleSystems;

/// <summary>
/// Keeps our ground vehicles out of VehicleRaid Framework's Hover Config list (VR9 in docs/development/vehicleraid-tie-in.md; the owner's
/// card of 8 Dec 2026). Its list shows every vehicle in the game, so our tractors, ploughs, chaser bins and trailers filled it, each
/// "No hover". While that one list is drawn, its vehicle list reads as a copy without ours that cannot fly; our aircraft, anything of ours
/// marked fit for raids, and every other author's vehicles stay. Nothing else of its reads the list in its 28 Nov 2026 build, and the
/// filter is on only while the list is drawn, so its raids are untouched. Patched by name (VehicleRaidFramework/VRF_SettingsUI.cs
/// DrawHoverVehicleList; VRF_VehicleKindCache.cs AllVehicleDefs): a soft dependency, and without it nothing is patched.
/// <para>Cost: the copy is made once and kept while its list is the same list; a flag is set and cleared per drawn frame.</para>
/// </summary>
[HarmonyPatch]
internal static class Patch_VehicleRaid_HoverList
{
    [ThreadStatic] static bool drawing;

    static bool Prepare() => OptionalMods.IsActive(OptionalMods.VehicleRaid) && TargetMethod() != null && Patch_VehicleRaid_HoverListDefs.Get() != null;

    static MethodBase? TargetMethod() => AccessTools.Method("VehicleRaidFramework.VRF_SettingsUI:DrawHoverVehicleList");

    static void Prefix() => drawing = true;

    static void Finalizer() => drawing = false;

    internal static bool Drawing => drawing;

    /// <summary>Whether a vehicle belongs in the Hover Config list: anything not ours, and ours only when it flies or may come with raiders.</summary>
    internal static bool Listed(VehicleDef def) =>
        PhobosRaidVehicle.FitForRaids(def)
        || def.type == VehicleType.Air
        || def.comps?.Any(c => c is CompProperties_PhobosFlight) == true;
}

/// <summary>The list its Hover Config tab reads, filtered while that tab is drawn (see <see cref="Patch_VehicleRaid_HoverList"/>).</summary>
[HarmonyPatch]
internal static class Patch_VehicleRaid_HoverListDefs
{
    static List<VehicleDef>? source;
    static List<VehicleDef>? kept;

    internal static MethodBase? Get() => AccessTools.PropertyGetter("VehicleRaidFramework.VRF_VehicleKindCache:AllVehicleDefs");

    static bool Prepare() => OptionalMods.IsActive(OptionalMods.VehicleRaid) && Get() != null;

    static MethodBase? TargetMethod() => Get();

    static void Postfix(ref List<VehicleDef> __result)
    {
        if (!Patch_VehicleRaid_HoverList.Drawing || __result == null) return;
        if (!ReferenceEquals(source, __result))
        {
            source = __result;
            kept = __result.Where(Patch_VehicleRaid_HoverList.Listed).ToList();
        }
        __result = kept!;
    }
}
