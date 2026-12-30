using System;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Vehicles.Rules;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

// What a gun on an aircraft of ours in the air sees and how high it shoots from (Framework 0.966.0; FlightSightRule says why). Any faction's
// aircraft on our flight. Each patch asks FlightRegistry first, one empty check while none flies.

/// <summary>
/// The game's own "can this see that", asked by Vehicle Framework for a turret's target from the cell beneath the vehicle. A postfix that only
/// ever turns "no" into "yes", for an aircraft of ours in the air and a target with no roof over it. Vehicle Framework asks it in two places
/// (its search and its check of the target it holds), and neither has an extension point.
/// </summary>
[HarmonyPatch(typeof(AttackTargetFinder), nameof(AttackTargetFinder.CanSee))]
public static class FlightSeesOverWalls
{
    public static void Postfix(Thing seer, Thing target, Func<IntVec3, bool> validator, ref bool __result)
    {
        if (__result || !FlightRegistry.Any || seer is not VehiclePawn vehicle || !FlightRegistry.InAir(vehicle) || target is not { Spawned: true }) return;
        __result = FlightSightRule.Sees(false, true, target.Position.Roofed(target.Map), validator != null && !validator(target.Position));
    }
}

/// <summary>
/// The same for a spot on the ground picked by the player: Vehicle Framework's check of a turret's target draws a line along the ground for
/// one, with nothing to ask for a thing. Range and arc are asked again, since its "no" does not say which of the three it was. A gun that lobs its
/// shell is refused while a roof covers the cell beneath the vehicle, which from the air covers nothing (Framework 0.1008.0).
/// </summary>
[HarmonyPatch(typeof(TargetingHelper), nameof(TargetingHelper.TargetMeetsRequirements), new[] { typeof(VehicleTurret), typeof(IntVec3), typeof(LocalTargetInfo), typeof(IntVec3) },
    new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out })]
public static class FlightHitsGroundOverWalls
{
    public static void Postfix(VehicleTurret turret, LocalTargetInfo target, ref bool __result)
    {
        if (__result || !FlightRegistry.Any || !target.IsValid || !FlightRegistry.InAir(turret.vehicle)) return;
        bool lobs = turret.ProjectileDef?.projectile is { flyOverhead: true };
        if (target.HasThing && !lobs) return;
        Map map = turret.vehicle.Map;
        if (target == turret.vehicle || !target.Cell.InBounds(map) || !turret.InRange(target) || !turret.AngleBetween(target.CenterVector3)) return;
        __result = lobs || FlightSightRule.Sees(false, true, target.Cell.Roofed(map), false);
    }
}

/// <summary>
/// With Combat Extended a shell flies its real path from the height its gun's Def gives, chest height for a turret on a truck. While an
/// aircraft of ours fires, that height is one that clears a wall close to the target (FlightSightRule), so the shell comes down over it. The
/// Def's figure is put back in the finalizer, which runs even when the shot throws; the whole of it happens inside one call. A gun whose Def
/// carries no figure keeps Vehicle Framework's default.
/// </summary>
[HarmonyPatch(typeof(VehicleTurret), "FireTurretCE")]
public static class FlightShotHeight
{
    public static void Prefix(VehicleTurret __instance, out float __state)
    {
        __state = float.NaN;
        if (FlightRegistry.Get(__instance.vehicle) is not { } flight || __instance.def.GetModExtension<CETurretDataDefModExtension>() is not { } data) return;
        LocalTargetInfo target = __instance.targetInfo;
        bool roofed = target.Cell.InBounds(flight.Vehicle.Map) && target.Cell.Roofed(flight.Vehicle.Map);
        __state = data.shotHeight;
        Vector3 toTarget = target.CenterVector3 - __instance.TurretLocation;
        data.shotHeight = FlightSightRule.ShotHeight(data.shotHeight, flight.HeightMetresNow / FlightRules.MetresPerCell, toTarget.MagnitudeHorizontal(), roofed);
        // The side gun's own promise, checked at each shot (row 617): out of its own side, never the other.
        double off = FlightSightRule.OffNose(flight.Heading, toTarget.x, toTarget.z);
        bool held = __instance.def.GetModExtension<PhobosSideGunExtension>() is not { } side || (side.left ? off < 0 : off > 0);
        if (Seen.WantsResult("aircraft.gun-fired-in-air", held, flight.Vehicle, __instance.key))
        {
            Seen.Result("aircraft.gun-fired-in-air", held, flight.Vehicle, off.ToString("0") + " degrees off the nose, from " + data.shotHeight.ToString("0.0") + " cells up", __instance.key);
        }
    }

    public static void Finalizer(VehicleTurret __instance, float __state)
    {
        if (!float.IsNaN(__state) && __instance.def.GetModExtension<CETurretDataDefModExtension>() is { } data) data.shotHeight = __state;
    }
}
