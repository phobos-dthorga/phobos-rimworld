using System;
using System.Collections.Generic;
using HarmonyLib;
using IRBM;
using Phobos.Framework;
using RimWorld;
using Verse;

namespace Phobos.MissilePatches.Patches;

/// <summary>
/// IRBM's close-in weapon systems shoot at enemy parachute loads again under its 1.7 fork (Patches 0.66.1;
/// docs/development/mods-without-1.7-2026-12-22.md, "The fork, checked"; the owner's card mw-irbm-move, 22 Dec 2026). The fork's
/// IRBM17.Interception refuses every skyfaller but drop pods, meteorites and debris, so that shuttles carrying prisoners are spared, and
/// D'thorga Framework's parachute loads were refused with them. These two postfixes put IRBM's own rule for a skyfaller back for our loads
/// alone. What a hit does to a load stays the Framework's, as before (<see cref="SkyfallerInterception"/>).
/// Temporary (docs/development/temporary-patches.md, row 33): it can go when the fork lets other mods' falling loads through. Harmless
/// where nothing refuses them: the first only adds a target, the second marks a load once.
/// </summary>
internal static class CiwsParachutes
{
    static readonly AccessTools.FieldRef<Building_CIWS, bool> InterceptSkyfallers =
        AccessTools.FieldRefAccess<Building_CIWS, bool>("interceptSkyfallers");

    static bool looked;
    static Type? loadType;
    static readonly List<Pawn> aboard = new();

    /// <summary>The Framework's parachute load, by name: its vehicle part is loaded only with Vehicle Framework.</summary>
    static Type? LoadType
    {
        get
        {
            if (looked) return loadType;
            looked = true;
            return loadType = OptionalMods.TypeNamed("Phobos.VehicleSystems.PhobosParachuteFaller");
        }
    }

    public static bool IsLoad(object? target) => target is Skyfaller && LoadType is { } type && type.IsInstanceOfType(target);

    /// <summary>IRBM's own test for a skyfaller (Building_CIWS.IsTargetValid): in the air here, not hit yet, not a friend's, and carrying an
    /// enemy. A load of cargo alone is never shot at.</summary>
    public static bool Valid(Building_CIWS ciws, Skyfaller load)
    {
        if (load.Destroyed || !load.Spawned || load.Map != ciws.Map || !InterceptSkyfallers(ciws)) return false;
        if (SkyfallerInterceptionUtility.IsIntercepted(load)) return false;
        if (load.Faction != null && !load.Faction.HostileTo(Faction.OfPlayer)) return false;
        aboard.Clear();
        SkyfallerInterceptionUtility.FindPawnsRecursive(load.innerContainer, aboard);
        bool enemy = false;
        for (int i = 0; i < aboard.Count && !enemy; i++) enemy = aboard[i].Faction?.HostileTo(Faction.OfPlayer) == true;
        aboard.Clear();
        return enemy;
    }
}

/// <summary>An enemy parachute load is a valid target. A postfix; only turns false to true for a load of ours.</summary>
[HarmonyPatch(typeof(Building_CIWS), "IsTargetValid")]
public static class CiwsParachuteValidPatch
{
    public static void Postfix(Building_CIWS __instance, ILoadReferenceable target, ref bool __result)
    {
        if (!__result && CiwsParachutes.IsLoad(target)) __result = CiwsParachutes.Valid(__instance, (Skyfaller)target);
    }
}

/// <summary>A hit marks the load as intercepted, which the fork's prefix skips. A postfix, since that runs whichever prefix skipped IRBM's
/// method; IRBM's own mark does nothing the second time.</summary>
[HarmonyPatch(typeof(Building_CIWS), "InterceptionSuccess")]
public static class CiwsParachuteHitPatch
{
    public static void Postfix(ILoadReferenceable target)
    {
        if (!CiwsParachutes.IsLoad(target) || target is not Skyfaller { Spawned: true } load) return;
        // Seen in play (Patches 0.66.1): one of IRBM's guns hit a parachute load.
        Seen.Note("patches.ciws-parachute", load, load.def.defName);
        SkyfallerInterceptionUtility.NotifyInterceptedByCIWS(load);
    }
}
