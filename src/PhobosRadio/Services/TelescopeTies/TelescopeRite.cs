using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Vanilla Ideology Expanded - Memes and Structures: its rite to read the stars (Radio 0.195.0; docs/development/radio-huge-telescopes.md, "The ties"). It is held at a ritual spot under a clear
/// night sky. With one of the colony's huge telescopes at work near that spot, cloud, fog and rain no longer stop it, as radio comes through all three. Two postfixes, found by name, since the worker
/// that decides is that mod's own class. Only with that mod.
/// <para>Not at the telescope itself: the game counts who is at a rite by who can reach its middle, and nobody can stand in the middle of one.</para>
/// </summary>
internal static class TelescopeRite
{
    const string PackageId = "vanillaexpanded.vmemese", TypeName = "VanillaMemesExpanded.RitualObligationTargetWorker_DivineStars";

    static System.Type? Worker => OptionalMods.IsActive(PackageId) ? AccessTools.TypeByName(TypeName) : null;

    internal static MethodBase? MayUse => Worker is { } type ? AccessTools.Method(type, "CanUseTargetInternal") : null;
    internal static MethodBase? Told => Worker is { } type ? AccessTools.Method(type, "GetTargetInfos") : null;

    /// <summary>Whether a telescope makes up for the weather at a spot. Everything else that mod asks for is asked again here, as it asks for clear weather before the rest.</summary>
    internal static bool SeesThrough(Thing spot, RitualObligationTargetFilterDef rite)
    {
        if (spot is not { Spawned: true } || spot.def != ThingDefOf.RitualSpot || rite.colonistThingsOnly && spot.Faction is not { IsPlayer: true } || GenCelestial.CurCelestialSunGlow(spot.Map) > 0.5f) return false;
        Map map = spot.Map;
        if (map.weatherManager.curWeather is not { } weather || weather.rainRate <= 0f && weather.defName != "Fog") return false;
        float near = TelescopeRulesDef.Current.riteCells;
        bool hears = false;
        foreach (ITelescope telescope in Telescopes.All)
            hears |= telescope is CompTelescope { Stopped: null, parent: { Spawned: true } building } && building.Map == map && building.OccupiedRect().ClosestCellTo(spot.Position).InHorDistOf(spot.Position, near);
        if (!hears) return false;
        Room? room = spot.GetRoom();
        int open = 0;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(spot.Position, rite.unroofedCellSearchRadius, useCenter: false))
            if (cell.InBounds(map) && !cell.Roofed(map) && cell.GetRoom(map) == room && ++open >= rite.minUnroofedCells) break;
        if (open < rite.minUnroofedCells) return false;
        if (Seen.Wants("radio.telescope-rite", spot)) Seen.Note("radio.telescope-rite", spot, weather.label);
        return true;
    }
}

/// <summary>Whether a spot will do now (<see cref="TelescopeRite"/>).</summary>
[HarmonyPatch]
internal static class Patch_VanillaMemes_DivineStars_CanUse
{
    static bool Prepare() => TelescopeRite.MayUse != null;
    static MethodBase? TargetMethod() => TelescopeRite.MayUse;

    static void Postfix(object __instance, TargetInfo target, ref RitualTargetUseReport __result)
    {
        if (!__result.canUse && Telescopes.All.Count > 0 && __instance is RitualObligationTargetFilter { def: { } rite } && target.Thing is { } spot && TelescopeRite.SeesThrough(spot, rite)) __result = true;
    }
}

/// <summary>The rite's own description says so (<see cref="TelescopeRite"/>).</summary>
[HarmonyPatch]
internal static class Patch_VanillaMemes_DivineStars_Infos
{
    static bool Prepare() => TelescopeRite.Told != null;
    static MethodBase? TargetMethod() => TelescopeRite.Told;

    static IEnumerable<string> Postfix(IEnumerable<string> __result)
    {
        foreach (string line in __result) yield return line;
        yield return "PhobosRadioTelescope_RitePlace".Translate(TelescopeRulesDef.Current.riteCells.ToString("0").Named("CELLS")).Resolve();
    }
}
