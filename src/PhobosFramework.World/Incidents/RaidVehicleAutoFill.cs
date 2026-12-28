using HarmonyLib;
using System;
using System.Reflection;
using Verse;

namespace Phobos.Framework.Incidents;

/// <summary>
/// Marks a vehicle of ours as fit to come with raiders (Framework 0.535.0; VR5 in docs/development/vehicleraid-tie-in.md). Our vehicles
/// without it are kept out of VehicleRaid Framework's Auto-fill (<see cref="Patch_VehicleRaid_CanAutoFillVehicle"/>).
/// </summary>
public class PhobosRaidVehicle : DefModExtension
{
    /// <summary>Every mod of ours has a package ID that begins so (mods/AGENTS.md).</summary>
    const string OurPackages = "PhobosDthorga.";

    /// <summary>Whether a vehicle may come with raiders: anything not ours, and ours only where marked. Read by the Auto-fill guard and
    /// the Hover Config list (VR9).</summary>
    public static bool FitForRaids(ThingDef race)
    {
        string? package = race.modContentPack?.PackageId;
        return package == null || !package.StartsWith(OurPackages, StringComparison.OrdinalIgnoreCase) || race.HasModExtension<PhobosRaidVehicle>();
    }
}

/// <summary>
/// Keeps our work vehicles out of VehicleRaid Framework's Auto-fill (Framework 0.535.0; VR5 in docs/development/vehicleraid-tie-in.md; the
/// owner's card of 8 Dec 2026, "Keep ours out + tiny preset"). Its Auto-fill puts every vehicle in the game into every faction's raids,
/// tribes included, so a tractor, a plough, a trailer or the rear half of an articulated tractor came with raiders. A vehicle from one of
/// our mods now goes in only when its Def carries <see cref="PhobosRaidVehicle"/>; everyone else's vehicles are untouched, and a player
/// can still add any of ours by hand in its window. Patched by name (its 28 Nov 2026 build, VehicleRaidFramework/VRF_SettingsUI.cs
/// CanAutoFillVehicle): nothing of ours references its assembly, and without it nothing is patched.
/// <para>Cost: one look at a Def per vehicle when the player presses Auto-fill; nothing in play.</para>
/// </summary>
[HarmonyPatch]
internal static class Patch_VehicleRaid_CanAutoFillVehicle
{
    static bool Prepare() => OptionalMods.IsActive(OptionalMods.VehicleRaid) && TargetMethod() != null;

    static MethodBase? TargetMethod() => AccessTools.Method("VehicleRaidFramework.VRF_SettingsUI:CanAutoFillVehicle", new[] { typeof(PawnKindDef) });

    static void Postfix(PawnKindDef kind, ref bool __result)
    {
        if (!__result || kind?.race is not { } race || PhobosRaidVehicle.FitForRaids(race)) return;
        __result = false;
        if (Seen.Wants("framework.vehicleraid.autofill-kept-out")) Seen.Note("framework.vehicleraid.autofill-kept-out", null, race.defName);
    }
}
