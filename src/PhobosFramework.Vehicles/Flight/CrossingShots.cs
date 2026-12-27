using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A shot at an aircraft over a map is less likely to hit the faster it crosses the shooter's view (Framework 0.923.0; AR35 of
/// docs/development/aircraft-attack-runs.md; the owner's card ar-speed-miss: "A share that follows her speed"). Whoever's the aircraft is, and never
/// a flat share: nothing for one hovering or flying straight at the gun. The game's and Vehicle Framework's own shot reports, so the figure shows in
/// the game's own tip. Under Combat Extended nothing is added: its own sums already lead a moving target.
/// </summary>
static class CrossingShots
{
    public static float ShareFor(Vector3 from, Thing? target)
    {
        if (!FlightRegistry.Any || target is not VehiclePawn aircraft || FlightRegistry.Get(aircraft) is not { } flight || flight.Climb <= 0f
            || OptionalMods.IsActive(OptionalMods.CombatExtended)) return 1f;
        Vector3 at = flight.TrueCenter;
        double across = HurtFlightRule.Across(flight.Speed, flight.Heading, at.x - from.x, at.z - from.z);
        double share = HurtFlightRule.HitShare(across);
        if (share < 0.999 && Seen.Wants("aircraft.crossing-shot", aircraft))
            Seen.Note("aircraft.crossing-shot", aircraft, values: new List<KeyValuePair<string, double>> { new("across", across), new("speed", flight.Speed), new("share", share) });
        return (float)share;
    }
}

/// <summary>The game's shot report: the weapon's part of the chance to hit is lessened. A postfix.</summary>
[HarmonyPatch(typeof(ShotReport), nameof(ShotReport.HitReportFor), new[] { typeof(Thing), typeof(Verb), typeof(LocalTargetInfo) })]
static class Patch_ShotReport_HitReportFor_Crossing
{
    static readonly AccessTools.StructFieldRef<ShotReport, float> FactorFromEquipment =
        AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromEquipment");

    public static void Postfix(Thing caster, LocalTargetInfo target, ref ShotReport __result)
    {
        if (!FlightRegistry.Any || caster == null) return;
        float share = CrossingShots.ShareFor(caster.TrueCenter(), target.Thing);
        if (share < 1f) FactorFromEquipment(ref __result) *= share;
    }
}

/// <summary>The same for a vehicle's gun, by Vehicle Framework's report. A postfix.</summary>
[HarmonyPatch(typeof(TurretShotReport), nameof(TurretShotReport.HitReportFor))]
static class Patch_TurretShotReport_HitReportFor_Crossing
{
    static readonly AccessTools.StructFieldRef<TurretShotReport, float> FactorFromTurret =
        AccessTools.StructFieldRefAccess<TurretShotReport, float>("factorFromTurret");

    public static void Postfix(VehiclePawn vehicle, LocalTargetInfo target, ref TurretShotReport __result)
    {
        if (!FlightRegistry.Any || vehicle == null) return;
        float share = CrossingShots.ShareFor(vehicle.TrueCenter(), target.Thing);
        if (share < 1f) FactorFromTurret(ref __result) *= share;
    }
}
