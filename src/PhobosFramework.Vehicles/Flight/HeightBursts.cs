using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What bursts on the ground does not reach an aircraft in the air (Framework 0.1006.0; docs/development/aircraft-protection.md, GP3; the owner's card gp-height-bursts: "No, with
/// Combat Extended"). It goes by the same setting as the guns. A burst still reaches it when it went off at the aircraft itself: a shot that struck it, one meant for it that burst
/// in the air beside it, or its own fuel and stores. So does a burst so large that it covers the height. The game keeps no height with a burst, so the shots that go off at an
/// aircraft are noted here as they do. A handful at most, forgotten after two seconds and never saved.
/// </summary>
public static class HeightBursts
{
    /// <summary>How long a burst's blast and fragments may still come from it, ticks.</summary>
    const int KeepTicks = 120;

    /// <summary>A burst stands this near the point where its shot went off, cells: a shot on the edge of a cell bursts in the next.</summary>
    const float SamePlace = 1.5f;

    static readonly List<(VehiclePawn aircraft, IntVec3 cell, float height, int tick)> atAircraft = new();

    /// <summary>A shot goes off at this aircraft, up where it is.</summary>
    internal static void WentOffAt(VehiclePawn aircraft, IntVec3 cell)
    {
        int now = Find.TickManager.TicksGame;
        atAircraft.RemoveAll(burst => now > burst.tick + KeepTicks || now < burst.tick);
        atAircraft.Add((aircraft, cell, HeightReach.Aloft(aircraft), now));
    }

    /// <summary>
    /// How far beneath or above the aircraft what comes from this cell went off, cells: its own height, unless a shot has just gone off there at an aircraft. Then it is
    /// none for that one, and the height between the two for another beside it (Framework 0.1007.1), so two flying together share a burst.
    /// </summary>
    static float Between(VehiclePawn aircraft, IntVec3 cell)
    {
        float up = HeightReach.Aloft(aircraft);
        if (up <= 0f) return 0f;
        float nearest = up;
        int now = Find.TickManager.TicksGame;
        for (int i = 0; i < atAircraft.Count; i++)
        {
            (VehiclePawn at, IntVec3 place, float height, int tick) = atAircraft[i];
            if (now < tick || now > tick + KeepTicks || !place.InHorDistOf(cell, SamePlace)) continue;
            if (at == aircraft) return 0f;
            nearest = Mathf.Min(nearest, Mathf.Abs(up - height));
        }
        return nearest;
    }

    /// <summary>Whether this burst goes off too far beneath the aircraft to touch it.</summary>
    public static bool TooFarBeneath(Explosion burst, VehiclePawn aircraft)
    {
        if (!HeightReach.On) return false;
        float height = Between(aircraft, burst.Position);
        if (height <= 0f) return false;
        float ground = Mathf.Sqrt(aircraft.OccupiedRect().ClosestDistSquaredTo(burst.Position));
        // Its own fuel or stores going off aboard: neither a shot nor a weapon made it. A bomb it let go is named as the weapon (StoresInAir.Burst), and lies
        // right beneath it as it flies on.
        if (burst.instigator == aircraft && burst.projectile == null && burst.weapon == null && ground <= 0f) return false;
        // A missile that is not one of Combat Extended's shots, meant for the aircraft and gone off at it.
        if (burst.intendedTarget == aircraft && ground <= SamePlace) return false;
        if (HeightReachRule.Reaches(burst.radius, ground, height)) return false;
        Noted(aircraft, "Blast", burst.radius, ground, height);
        return true;
    }

    /// <summary>Whether this fragment, thrown from this cell, stays beneath the aircraft.</summary>
    internal static bool StaysBeneath(VehiclePawn aircraft, IntVec3 from)
    {
        float height = Between(aircraft, from);
        if (height <= SamePlace) return false;
        Noted(aircraft, "Fragment", 0, Mathf.Sqrt(aircraft.OccupiedRect().ClosestDistSquaredTo(from)), height);
        return true;
    }

    static void Noted(VehiclePawn aircraft, string what, double radius, double ground, double height)
    {
        if (!Seen.Wants("aircraft.height-burst", aircraft, what)) return;
        Seen.Note("aircraft.height-burst", aircraft, variant: what, values: new List<KeyValuePair<string, double>>
        {
            new("radius", radius), new("slant", HeightReachRule.Slant(ground, height)),
        });
    }
}

/// <summary>
/// Every blast harms each thing in its reach through this one method of the game's, Combat Extended's blasts and most mods' damage kinds too. A prefix that leaves out only an
/// aircraft the burst does not reach, before anything else is asked about it; every other thing is harmed as before.
/// </summary>
[HarmonyPatch(typeof(DamageWorker), "ExplosionDamageThing")]
[HarmonyPriority(Priority.First)]
static class HeightBursts_Blast
{
    public static bool Prefix(Explosion explosion, Thing t) => t is not VehiclePawn vehicle || !HeightBursts.TooFarBeneath(explosion, vehicle);
}

/// <summary>
/// A shot of Combat Extended's goes off: noted where that is at an aircraft in the air, before its blast and its fragments start. Either it struck the aircraft, or it was meant for
/// it and its fuze set it off in the air. One that fell short and went off on the ground has no height left. A prefix that changes nothing. Reached by name, as no core assembly
/// references Combat Extended: ProjectileCE.Impact(Thing hitThing), its ExactPosition and its intendedTarget, read from its source.
/// </summary>
[HarmonyPatch]
static class HeightBursts_CombatExtendedImpact
{
    static FieldInfo? target;
    static MethodInfo? place;

    static bool Prepare() => TargetMethod() != null && target != null && place != null;

    static MethodBase? TargetMethod()
    {
        target ??= AccessTools.Field("CombatExtended.ProjectileCE:intendedTarget");
        place ??= AccessTools.PropertyGetter("CombatExtended.ProjectileCE:ExactPosition");
        return AccessTools.Method("CombatExtended.ProjectileCE:Impact", new[] { typeof(Thing) });
    }

    public static void Prefix(object __instance, Thing? hitThing)
    {
        if (!HeightReach.On || __instance is not Thing { Spawned: true } shot) return;
        VehiclePawn? aircraft = hitThing as VehiclePawn ?? (hitThing == null && target!.GetValue(shot) is LocalTargetInfo meant ? meant.Thing as VehiclePawn : null);
        if (aircraft == null || HeightReach.Aloft(aircraft) <= 0f || place!.Invoke(shot, null) is not Vector3 at) return;
        IntVec3 cell = at.ToIntVec3();
        if (hitThing == null && (at.y <= 0.01f || !cell.InBounds(shot.Map) || cell.Roofed(shot.Map))) return;
        HeightBursts.WentOffAt(aircraft, cell);
    }
}
