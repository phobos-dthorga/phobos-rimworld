using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A dodge of our own for an aircraft whose own mod gives it none (Framework 0.203.0; owner, 21 Nov 2026, for Close Air Support's A-10 and
/// Su-25: "build a dodge"; docs/development/close-air-support-jets.md). Its loadout's avionics name the chance a shot misses while it is in the
/// air on a map (<see cref="AvionicsFit.mapEvasion"/>); <see cref="AirCombat.Evasion"/> scales that by its flight controls and warning receiver
/// and adds a salvo's bonus, exactly as for the Harrier's own figure. An aircraft whose own mod has a dodge (the Harrier, the Hind, the
/// Mongoose) carries no mapEvasion, so no shot is dodged twice. Shots fired over the top (mortars) are left alone, as are its own.
/// Works for any faction's aircraft with a loadout that sets the figure: raiders' jets dodge the player's shots the same way.
/// </summary>
public static class AirborneEvasion
{
    /// <summary>The cells a missed shot is sent to lie this far beyond the aircraft's footprint.</summary>
    const int MissRing = 2;

    /// <summary>The chance this shot at the vehicle misses because it dodged: 0 on the ground, for its own shots, or without the figure.</summary>
    public static float ChanceFor(VehiclePawn vehicle, Thing? launcher)
    {
        if (launcher == vehicle || !vehicle.Spawned || vehicle.Destroyed) return 0f;
        AvionicsFit? fit = AirCombat.Systems(vehicle)?.Props.loadout?.avionics;
        bool dodges = fit is { mapEvasion: > 0f };
        // On the ground nothing is dodged: asked first, so the pod's note is never written for a parked aircraft (fault-read 25 Nov 2026, D9).
        if (!OnMapFlight.Airborne(vehicle)) return 0f;
        // A self-protection jamming pod (Framework 0.226.0) fools an automated turret's aim, on any aircraft, its own dodge or not.
        float pod = EcmPod.ChanceAgainst(vehicle, launcher);
        if (!dodges && pod <= 0f) return 0f;
        float dodge = dodges ? AirCombat.Evasion(vehicle, Mathf.Clamp01(fit!.mapEvasion), launcher) : 0f;
        return 1f - (1f - dodge) * (1f - pod);
    }

    /// <summary>A cell just beyond the footprint for a dodged shot to fly at, on the far side from where it came where one is on the map, so
    /// it passes the aircraft by (it may still hit whatever stands there, as any miss may).</summary>
    public static bool TryMissCell(VehiclePawn vehicle, Vector3 origin, out IntVec3 cell)
    {
        Map map = vehicle.Map;
        float centre = (vehicle.Position.ToVector3Shifted() - origin).MagnitudeHorizontalSquared();
        var beyond = new List<IntVec3>();
        var near = new List<IntVec3>();
        foreach (IntVec3 edge in vehicle.OccupiedRect().ExpandedBy(MissRing).EdgeCells)
        {
            if (!edge.InBounds(map)) continue;
            ((edge.ToVector3Shifted() - origin).MagnitudeHorizontalSquared() >= centre ? beyond : near).Add(edge);
        }
        return (beyond.Count > 0 ? beyond : near).TryRandomElement(out cell);
    }

    /// <summary>How far from the aircraft a lured shot looks for the flare or chaff it goes for, in cells (authored): a salvo's spread.</summary>
    const float LureRadius = 14f;

    /// <summary>
    /// The cell a lured shot flies at (Framework 0.502.0; ACM11 in docs/development/aircraft-countermeasures.md): where the nearest flare (a heat
    /// seeker, a rocket) or chaff bundle (a radar-guided missile) of the salvo will be when the shot gets there, so it is seen going for it; a
    /// cell beyond the aircraft where none is out yet, as before.
    /// </summary>
    public static bool TryLureCell(VehiclePawn vehicle, ThingDef shot, string kind, Vector3 origin, out IntVec3 cell)
    {
        bool flare = kind != nameof(Phobos.Framework.Rules.SeekerKind.Radar);
        Vector3 here = vehicle.DrawPos;
        float speed = shot.projectile?.SpeedTilesPerTick ?? 0f;
        int ticks = speed > 0f ? Mathf.RoundToInt(Mathf.Sqrt((here - origin).MagnitudeHorizontalSquared()) / speed) : 0;
        if (Phobos.Framework.Effects.MapComponent_PhobosFlares.For(vehicle.Map)?.TryLurePoint(here, flare, LureRadius, ticks, out Vector3 at) == true)
        {
            cell = at.ToIntVec3();
            if (Seen.Wants("aircraft.lured-chase", vehicle, flare ? "Flare" : "Chaff"))
                Seen.Note("aircraft.lured-chase", vehicle, kind + " after a " + (flare ? "flare" : "chaff bundle") + ", " + ticks + " ticks out", flare ? "Flare" : "Chaff");
            return true;
        }
        return TryMissCell(vehicle, origin, out cell);
    }

    /// <summary>Notes a dodge for the test list.</summary>
    public static void Noted(VehiclePawn vehicle) => Seen.Note("aircraft.own-evasion", vehicle);

    /// <summary>
    /// The chance this shot at an aircraft in the air goes for its flares or chaff instead (Framework 0.482.0; slice 12 of the 6 Dec 2026
    /// round, ACM9 to ACM12). The shot first starts a salvo where the aircraft dispenses by itself (<see cref="AirCombat.AutoSalvo"/>). While a
    /// salvo is in the air, a guided shot has its roll by its seeker (<see cref="Seekers"/>, <c>LureRule</c>) and a rocket may go for a flare;
    /// a bullet is never lured, though the salvo's dodge bonus still helps an aircraft that dodges. Any faction's aircraft alike.
    /// </summary>
    public static float LureFor(VehiclePawn vehicle, Thing? launcher, ThingDef? shot, out string kind)
    {
        kind = "";
        if (shot == null || launcher == vehicle || !vehicle.Spawned || vehicle.Destroyed || !OnMapFlight.Airborne(vehicle)) return 0f;
        AirCombat.AutoSalvo(vehicle);
        if (!AirCombat.SalvoActive(vehicle)) return 0f;
        Phobos.Framework.Rules.SeekerKind seeker = Seekers.Of(shot);
        if (seeker != Phobos.Framework.Rules.SeekerKind.None)
        {
            kind = seeker.ToString();
            return (float)AirCombat.LureChance(vehicle, seeker, int.MaxValue);
        }
        if (!Seekers.IsRocket(shot)) return 0f;
        kind = "Rocket";
        return (float)AirCombat.RocketLureChance(vehicle, int.MaxValue);
    }

    /// <summary>Notes a shot lured, by what it homed on, for the test list.</summary>
    public static void NotedLure(VehiclePawn vehicle, string kind)
    {
        if (Seen.Wants("aircraft.lured", vehicle, kind)) Seen.Note("aircraft.lured", vehicle, kind, kind);
    }
}

/// <summary>
/// The dodge for the game's own shots: a shot launched as a hit on an aircraft with our dodge is, by its chance, aimed instead at a cell just
/// beyond it. A prefix that changes only where the shot is aimed and never skips the launch; at low priority, after the aircraft mods' own
/// stray-hit patches (Close Air Support's turns a miss into the airframe into a hit), so those hits can be dodged too.
/// </summary>
[HarmonyPatch(typeof(Projectile), nameof(Projectile.Launch),
    new[] { typeof(Thing), typeof(Vector3), typeof(LocalTargetInfo), typeof(LocalTargetInfo), typeof(ProjectileHitFlags), typeof(bool), typeof(Thing), typeof(ThingDef) })]
[HarmonyPriority(Priority.Low)]
public static class AirborneEvasionLaunchPatch
{
    public static void Prefix(Projectile __instance, Thing launcher, Vector3 origin, ref LocalTargetInfo usedTarget)
    {
        if (usedTarget.Thing is not VehiclePawn vehicle || __instance.def?.projectile is not { flyOverhead: false }) return;
        // Framework 0.502.0 (ACM7): a guided shot at the player's aircraft is heard as its warning receiver's tone.
        if (vehicle.Faction is { IsPlayer: true } && Seekers.Of(__instance.def) != Phobos.Framework.Rules.SeekerKind.None) LaunchWarning.OnMap(vehicle, launcher);
        // Framework 0.482.0 (ACM9 to ACM12): lured to the flares or chaff behind it first, then dodged.
        float lure = AirborneEvasion.LureFor(vehicle, launcher, __instance.def, out string kind);
        if (lure > 0f && Rand.Chance(lure) && AirborneEvasion.TryLureCell(vehicle, __instance.def!, kind, origin, out IntVec3 lured))
        {
            usedTarget = lured;
            AirborneEvasion.NotedLure(vehicle, kind);
            return;
        }
        float chance = AirborneEvasion.ChanceFor(vehicle, launcher);
        if (chance <= 0f || !Rand.Chance(chance) || !AirborneEvasion.TryMissCell(vehicle, origin, out IntVec3 cell)) return;
        usedTarget = cell;
        AirborneEvasion.Noted(vehicle);
    }
}

/// <summary>
/// The dodge under Combat Extended, whose shots are its own projectiles and find what they hit by testing each thing on their path: by its
/// chance, rolled once for each shot and aircraft so the answer holds along the whole path, the shot passes through. A postfix that only ever
/// turns a hit into a pass. Reached by name, as no core assembly references Combat Extended; read from its source at
/// ProjectileCE.cs:1302 (CanCollideWith(Thing thing, out float dist), and its public launcher field at :149).
/// </summary>
[HarmonyPatch]
public static class AirborneEvasionCombatExtendedPatch
{
    static FieldInfo? launcherField, targetField, weaponField, originField;

    static bool Prepare() => TargetMethod() != null && launcherField != null;

    static MethodBase? TargetMethod()
    {
        MethodInfo? method = AccessTools.Method("CombatExtended.ProjectileCE:CanCollideWith", new[] { typeof(Thing), typeof(float).MakeByRefType() });
        if (method != null)
        {
            launcherField ??= AccessTools.Field("CombatExtended.ProjectileCE:launcher");
            targetField ??= AccessTools.Field("CombatExtended.ProjectileCE:intendedTarget");
            weaponField ??= AccessTools.Field("CombatExtended.ProjectileCE:equipmentDef");
            originField ??= AccessTools.Field("CombatExtended.ProjectileCE:origin");
        }
        return method;
    }

    /// <summary>
    /// Whether it stays beneath an aircraft in the air. A lobbed shell meant for something else does. So does a fragment of a burst on the ground, which Combat
    /// Extended launches as its own weapon (CompFragments.FragRoutine). Any other shot does where its weapon cannot reach so high.
    /// </summary>
    static bool Beneath(VehiclePawn aircraft, Thing shot, Thing? launcher, bool lobbed, bool meantForIt, Vector2 origin)
    {
        if (lobbed) return launcher != aircraft && !meantForIt && HeightReach.Aloft(aircraft) > 0f;
        var weapon = weaponField?.GetValue(shot) as ThingDef;
        // A fragment names whoever fired what burst: those of its own rocket stay beneath it as any other's do (Framework 0.1007.1).
        if (weapon != null && weapon == shot.def) return HeightBursts.StaysBeneath(aircraft, new IntVec3(Mathf.FloorToInt(origin.x), 0, Mathf.FloorToInt(origin.y)));
        return launcher != aircraft && HeightReach.PassesBeneath(aircraft, launcher, weapon, meantForIt, origin);
    }

    public static void Postfix(object __instance, Thing thing, ref bool __result)
    {
        if (!__result || thing is not VehiclePawn vehicle || __instance is not Thing { def.projectile: { } projectile } shot) return;
        Thing? launcher = launcherField?.GetValue(shot) as Thing;
        // Framework 0.998.0 (GP3): one whose weapon cannot reach so high goes by beneath her, before anything is lured, dodged or spent on it.
        if (HeightReach.On && originField?.GetValue(shot) is Vector2 origin && targetField?.GetValue(shot) is LocalTargetInfo meant
            && Beneath(vehicle, shot, launcher, projectile.flyOverhead, meant.Thing == vehicle, origin))
        {
            __result = false;
            return;
        }
        if (projectile.flyOverhead) return;
        // Framework 0.482.0 (ACM9 to ACM12): lured first, rolled once for each shot and aircraft. Under Combat Extended the shot is first
        // seen here, as it reaches the aircraft, so an automatic salvo goes then [A].
        float lure = AirborneEvasion.LureFor(vehicle, launcher, shot.def, out string kind);
        if (lure > 0f && Rand.ChanceSeeded(lure, Gen.HashCombineInt(shot.thingIDNumber, vehicle.thingIDNumber + 1)))
        {
            __result = false;
            AirborneEvasion.NotedLure(vehicle, kind);
            return;
        }
        float chance = AirborneEvasion.ChanceFor(vehicle, launcher);
        if (chance <= 0f || !Rand.ChanceSeeded(chance, Gen.HashCombineInt(shot.thingIDNumber, vehicle.thingIDNumber))) return;
        __result = false;
        AirborneEvasion.Noted(vehicle);
    }
}
