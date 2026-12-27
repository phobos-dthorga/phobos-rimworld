using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using RimWorld.Planet;
using SmashTools.Targeting;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehiclePatches;

/// <summary>
/// Why a sortie clicked on a RimPacts battle does nothing, said out loud. When a client state attacks a town, RimPacts opens that
/// town's map and, until the player joins the battle from the settlement's own button, removes every "land in this map" arrival
/// option (its spectate landing gate, WorldComponent_RimPacts.SpectateLandBlockReason). The Harrier's framework keeps only those
/// options for an open map, so the list is empty and Vehicle Framework rejects the click with no text at all (read in RimPacts,
/// the fixed-wing framework and Vehicle Framework 1.6, 7 Nov 2026; the owner's report). A postfix on the launcher's target check,
/// so the targeter shows the reason instead of silence. RimPacts' own rule still decides, unless the player's setting lifts it
/// (RimPactsSortieExemption): then the choices are there, and there is nothing to say.
/// </summary>
[HarmonyPatch(typeof(CompVehicleLauncher), nameof(CompVehicleLauncher.CanTarget))]
public static class SortieGatePatch
{
    public static void Postfix(CompVehicleLauncher __instance, GlobalTargetInfo target, ref TargetValidation __result)
    {
        if (target.WorldObject is not MapParent parent || RimPactsGate.BlockReason(parent) == null) return;
        List<ArrivalOption> choices = __instance.OptionsAt(target).ToList();
        NoteLifted(__instance.Vehicle, parent, choices);
        if (choices.Count > 0) return;
        __result = TargetValidation.Failed with { Tooltip = "PhobosVehiclePatches_JoinBattleFirst".Translate(parent.Label.Named("PLACE")).Resolve() };
    }

    /// <summary>
    /// Test row 3154: with the setting on, an aircraft keeps the choice RimPacts' rule takes away, one that goes on to pick a spot on the map.
    /// Not judged while the game itself keeps newcomers out of the place, when Vehicle Framework offers no such choice.
    /// </summary>
    static void NoteLifted(VehiclePawn? vehicle, MapParent parent, List<ArrivalOption> choices)
    {
        if (!parent.HasMap || !RimPactsSortieExemption.Exempts(vehicle) || parent.EnterCooldownBlocksEntering()) return;
        bool held = choices.Any(choice => choice.continueWith != null);
        if (Seen.WantsResult("patches.sortie-over-unjoined-battle", held, vehicle))
            Seen.Result("patches.sortie-over-unjoined-battle", held, vehicle, parent.Label);
    }
}

/// <summary>RimPacts' spectate landing gate, reached by name: null when RimPacts is absent or the map is not a battle it holds closed.</summary>
public static class RimPactsGate
{
    public const string PackageId = "wowgag.RimPacts";
    const string ComponentType = "RimPacts.WorldComponent_RimPacts";
    static bool looked;
    static PropertyInfo? instance;
    static MethodInfo? blockReason;

    /// <summary>Whether RimPacts is active and its gate was found, so a refusal can say why.</summary>
    public static bool Found
    {
        get
        {
            if (!OptionalMods.IsActive(PackageId)) return false;
            if (!looked)
            {
                looked = true;
                Type? type = OptionalMods.TypeNamed(ComponentType);
                instance = type?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                blockReason = type?.GetMethod("SpectateLandBlockReason", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(MapParent) }, null);
            }
            return instance != null && blockReason != null;
        }
    }

    public static string? BlockReason(MapParent parent)
    {
        if (!Found) return null;
        object? component = instance!.GetValue(null);
        if (component == null) return null;
        try { return blockReason!.Invoke(component, new object[] { parent }) as string; }
        catch (Exception) { return null; }
    }
}
