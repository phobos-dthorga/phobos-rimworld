using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

// Vehicle Framework has no depth and no hook for any of these (docs/development/submarine-framework.md lists what was read). Each patch asks one
// question of Submersibles, and each costs one empty check while no boat is under.

/// <summary>Nobody picks a hull that is under as a target until it is spotted, and then only someone whose weapon can reach it. Vehicle Framework's own postfix counts any crewed vehicle as a threat, and its comp hook can only add to that, so this has to be a patch. A postfix.</summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.ThreatDisabled))]
public static class SubmersibleNotAThreat
{
    public static void Postfix(Pawn __instance, IAttackTargetSearcher disabledFor, ref bool __result)
    {
        if (!__result && Submersibles.AnyHidden && __instance is VehiclePawn vehicle && Submersibles.IsHidden(vehicle) && Submersibles.OutOfReach(vehicle, disabledFor)) __result = true;
    }
}

/// <summary>
/// Draws a hull that is under as a shadow instead of itself. A prefix that skips the original, and needs to: Vehicle Framework draws the body, its turrets, its overlays and any crew on show
/// from this one method and offers no way to leave them out. It skips only for a hull that is under.
/// </summary>
[HarmonyPatch(typeof(VehiclePawn), nameof(VehiclePawn.DynamicDrawPhaseAt))]
public static class SubmersibleDrawnAsShadow
{
    public static bool Prefix(VehiclePawn __instance, DrawPhase phase)
    {
        if (!Submersibles.AnyHidden || !Submersibles.IsHidden(__instance)) return true;
        if (phase == DrawPhase.Draw) SubmersibleDraw.Draw(__instance);
        return false;
    }
}

/// <summary>
/// Keeps what cannot reach a hull that is under from hurting it, and shrinks what can. A prefix that skips the original, and needs to: every hit on a vehicle, from any weapon framework, ends in
/// this one method, and a vehicle offers no way to refuse one. It skips only for a hull that is under, and only for a hit that does not carry through water.
/// <para>
/// It runs before every other prefix on this method (Framework 0.140.1). Another mod's prefix here may apply the damage itself and skip the original, as Combat
/// Extended's does; at the usual priority that one ran first, being loaded earlier, and a hull that was under took the whole hit. Running first, this one shrinks
/// or refuses the hit before anyone reads it. A refused hit is also set to nothing, in case a later prefix still looks at it.
/// </para>
/// <para>Since Framework 0.946.0 it also hands a hit on a hull still being built to the stage under way (<see cref="CompPhobosHullYard.TakesHit"/>), for the
/// same reason and at the same place. Cost: one comp looked up for each hit on a vehicle.</para>
/// </summary>
[HarmonyPatch(typeof(VehicleStatHandler), nameof(VehicleStatHandler.ApplyDamage))]
public static class SubmersibleDamageBelow
{
    /// <summary>Above Harmony's own highest named priority, which several mods' prefixes on this method already use.</summary>
    public const int BeforeEveryOtherPrefix = Priority.First + 100;

    [HarmonyPriority(BeforeEveryOtherPrefix)]
    public static bool Prefix(VehiclePawn ___vehicle, ref DamageInfo dinfo)
    {
        // Framework 0.147.0: an aircraft of ours in the air is out of reach of blows and of fire on the ground, as a hull under water is of most
        // things; shots and blasts still hit it, by its own parts and hit boxes. The same one rule (VehicleAccess).
        if (FlightRegistry.Any && FlightRegistry.InAir(___vehicle) && !VehicleAccess.ReachesInAir(dinfo))
        {
            dinfo.SetAmount(0f);
            return false;
        }
        if (HullYards.Of(___vehicle)?.TakesHit(dinfo) == true)
        {
            dinfo.SetAmount(0f);
            return false;
        }
        if (!Submersibles.AnyHidden || !Submersibles.IsHidden(___vehicle)) return true;
        if (!Submersibles.AbsorbHit(___vehicle, ref dinfo)) return true;
        dinfo.SetAmount(0f);
        return false;
    }
}

/// <summary>A turret holds fire while its boat is under, unless the design names it as one that fires from below. A postfix; it only ever turns a turret off.</summary>
[HarmonyPatch(typeof(VehicleTurret), nameof(VehicleTurret.TurretDisabled), MethodType.Getter)]
public static class SubmersibleTurretsHeld
{
    public static void Postfix(VehicleTurret __instance, ref bool __result)
    {
        if (!__result && Submersibles.AnyHidden && Submersibles.TurretHeld(__instance)) __result = true;
    }
}

/// <summary>
/// Nobody steps out of a hull that is under, or of an aircraft of ours in the air (Framework 0.147.0). A prefix that skips the original, and needs
/// to: it would put the person in the water beside the boat, or on the ground beneath the aircraft, and disembarking has no check to add to.
/// A vehicle being destroyed lets its people out (Framework 0.147.0, row CR8: before, a submarine destroyed while under took its crew with it).
/// So does a boat's lockout chamber (Framework 0.766.0, TB19), the one exception while she is under: its own code names her for its call.
/// </summary>
[HarmonyPatch(typeof(VehiclePawn), nameof(VehiclePawn.DisembarkPawn))]
public static class SubmersibleNoLandingBelow
{
    public static bool Prefix(VehiclePawn __instance)
    {
        if (VehicleAccess.Destroying.Count > 0 && VehicleAccess.Destroying.Contains(__instance)) return true;
        if (VehicleAccess.Lockout != null && VehicleAccess.Lockout == __instance) return true;
        if (FlightRegistry.Any && FlightRegistry.InAir(__instance))
        {
            VehicleAccess.RefuseInAir(__instance, "PhobosFlight_RefuseStepOut");
            return false;
        }
        if (!Submersibles.AnyHidden || !Submersibles.IsHidden(__instance)) return true;
        Submersibles.RefuseLanding(__instance);
        return false;
    }
}

/// <summary>A caravan that is wholly under is no target for ambushes, demands or meetings, nor is one held at a port (Framework 0.974.0, <see cref="WaterCases"/>): the storyteller
/// picks targets by these tags. A postfix; it only ever takes tags away.</summary>
[HarmonyPatch(typeof(WorldObject), nameof(WorldObject.IncidentTargetTags))]
public static class SubmersibleCaravanNotATarget
{
    public static void Postfix(WorldObject __instance, ref IEnumerable<IncidentTargetTagDef> __result)
    {
        if (__instance is VehicleCaravan caravan && (Submersibles.CaravanHidden(caravan) || WaterCases.HeldUnder(caravan) != null)) __result = Enumerable.Empty<IncidentTargetTagDef>();
    }
}

/// <summary>
/// A caravan with a boat on the surface stops at the edge of sea ice thicker than the boat can break, and the player is told why (the owner's answer
/// to sub-surfaced-over-ice). Vehicle Framework plans a route by the Def, and a diving hull's Def lets it into the pack, dived or not; its pather has
/// no check of ours to add to. A postfix on its own start of a step, which way-finding already reads: one look at the next tile's biome for each step,
/// nothing per tick. It runs before way-finding's postfix, so a step refused here is not logged as taken.
/// </summary>
[HarmonyPatch(typeof(VehicleCaravan_PathFollower), "SetupMoveIntoNextTile")]
public static class SubmersibleStopsAtIce
{
    [HarmonyPriority(Priority.High)]
    public static void Postfix(VehicleCaravan_PathFollower __instance, VehicleCaravan ___caravan)
    {
        if (___caravan != null && __instance.Moving) Submersibles.StopAtIce(___caravan, __instance);
    }
}
