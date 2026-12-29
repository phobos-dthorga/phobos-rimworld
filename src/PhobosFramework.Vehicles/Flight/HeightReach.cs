using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>
/// Height is armour (Framework 0.998.0; GP3 to GP5 of docs/development/aircraft-protection.md). With Combat Extended, a weapon reaches an aircraft on our
/// flight, or anything below one, only if its range covers the straight line between them (<see cref="HeightReachRule"/>). Whoever's aircraft it is, and
/// both ways alike: a rifle on the ground loses reach up to it, and its own guns lose the same reach down.
/// <para>Only aircraft on our flight: they are the ones whose height is known in metres. Another author's aircraft in the air is shot at as before.</para>
/// <para>Every patch below asks <see cref="On"/> first, which is one empty check while no aircraft of ours is in the air.</para>
/// </summary>
public static class HeightReach
{
    /// <summary>Whether the rule holds now: an aircraft of ours in the air, Combat Extended, and the player's setting.</summary>
    public static bool On => FlightRegistry.Any && Holds;

    /// <summary>Whether it holds in this game at all, an aircraft in the air or not: for what is said before one is.</summary>
    public static bool Holds => OptionalMods.IsActive(OptionalMods.CombatExtended) && VehicleSystemsMod.Settings.heightIsArmour && !VehicleSystemsMod.Settings.showOnly;

    /// <summary>How high it is now, cells: 0 on the ground.</summary>
    static float Up(CompPhobosFlight flight) => flight.HeightMetresNow / FlightRules.MetresPerCell;

    /// <summary>
    /// The height between a shooter and what it shoots at, cells. 0 where neither is an aircraft of ours in the air, and where the other is another
    /// author's aircraft in the air, whose height is not known: that shot keeps the reach it had.
    /// </summary>
    public static float Between(Thing? shooter, Thing? target)
    {
        CompPhobosFlight? from = FlightRegistry.Get(shooter as VehiclePawn), to = FlightRegistry.Get(target as VehiclePawn);
        if (from == null && to == null) return 0f;
        if (from == null && OthersAloft(shooter) || to == null && OthersAloft(target)) return 0f;
        return Mathf.Abs((from == null ? 0f : Up(from)) - (to == null ? 0f : Up(to)));
    }

    static bool OthersAloft(Thing? thing) => thing is VehiclePawn vehicle && OnMapFlight.Airborne(vehicle);

    /// <summary>Whether a weapon carried by someone on the ground could reach this from anywhere; one that could not does not go after it.</summary>
    public static bool CouldEverReach(Verb? verb, Thing target)
    {
        if (FlightRegistry.Get(target as VehiclePawn) is not { } flight) return true;
        return verb is { IsMeleeAttack: false } && HeightReachRule.EverReaches(verb.EffectiveRange, Up(flight));
    }

    /// <summary>Whether it reaches it from where the shooter stands now.</summary>
    public static bool ReachesFrom(Verb verb, IntVec3 root, Thing target) =>
        FlightRegistry.Get(target as VehiclePawn) is not { } flight
        || HeightReachRule.Reaches(verb.EffectiveRange, Mathf.Sqrt(target.OccupiedRect().ClosestDistSquaredTo(root)), Up(flight));

    /// <summary>The farthest any gun on this vehicle reaches; without end where one has no range of its own.</summary>
    public static float LongestGun(VehiclePawn vehicle) =>
        vehicle.CompVehicleTurrets?.Turrets is { Count: > 0 } turrets ? turrets.Max(turret => turret.MaxRange) : 0f;

    /// <summary>
    /// Why a shot is refused, in the player's words, or null where height is not the reason: within its range along the ground, and beyond it by the
    /// straight line.
    /// </summary>
    public static string? WhyNot(float range, float ground, Thing? shooter, LocalTargetInfo target)
    {
        float height = Between(shooter, target.Thing);
        if (height <= 0f || ground > range || HeightReachRule.Reaches(range, ground, height)) return null;
        bool down = FlightRegistry.InAir(shooter as VehiclePawn);
        return (down ? "PhobosFlight_TooFarBelow" : "PhobosFlight_TooHigh").Translate(
            (target.Thing is { } thing ? thing.LabelShort : "").Named("VEHICLE"),
            Mathf.CeilToInt((float)HeightReachRule.Slant(ground, height)).Named("SLANT"),
            Mathf.FloorToInt(range).Named("RANGE")).Resolve();
    }

    /// <summary>The same for a hand weapon or a building's gun, from where it is.</summary>
    public static string? WhyNot(Verb verb, LocalTargetInfo target) =>
        verb.IsMeleeAttack || verb.caster is not { Spawned: true } caster || !target.HasThing ? null
            : WhyNot(verb.EffectiveRange, Mathf.Sqrt(target.Thing.OccupiedRect().ClosestDistSquaredTo(caster.Position)), caster, target);

    /// <summary>The same for a vehicle's gun.</summary>
    public static string? WhyNot(VehicleTurret turret, LocalTargetInfo target) =>
        turret.MaxRange >= VehicleTurret.DefaultMaxRange || FallsFromAbove(turret) ? null
            : WhyNot(turret.MaxRange, (target.Cell.ToVector3Shifted() - turret.TurretLocation).MagnitudeHorizontal(), turret.vehicle, target);

    /// <summary>What drops or lobs from an aircraft has no line to cover: it falls.</summary>
    public static bool FallsFromAbove(VehicleTurret turret) =>
        turret.ProjectileDef?.projectile is { flyOverhead: true } && FlightRegistry.InAir(turret.vehicle);

    /// <summary>Notes a shot refused for height, with its figures, for the test list.</summary>
    public static void NotedRefusal(Thing? on, string weapon, double range, double ground, double height)
    {
        if (!Seen.Wants("aircraft.height-refused", on, weapon)) return;
        Seen.Note("aircraft.height-refused", on, variant: weapon, values: new List<KeyValuePair<string, double>>
        {
            new("range", range), new("ground", ground), new("height", height), new("slant", HeightReachRule.Slant(ground, height)),
        });
    }

    /// <summary>
    /// Whether a shot meant for something else goes by beneath her: one whose weapon does not cover the straight line from where it was fired. A weapon we
    /// cannot tell (a fragment's, a trap's) is left as it was. A shot meant for her was already asked as it was fired.
    /// </summary>
    /// <param name="origin">Where it was fired from, on the ground.</param>
    public static bool PassesBeneath(VehiclePawn aircraft, Thing? launcher, ThingDef? weapon, bool meantForHer, Vector2 origin)
    {
        if (!On || !FlightRegistry.InAir(aircraft)) return false;
        float height = Between(launcher, aircraft);
        if (height <= 0f) return false;
        float range = launcher is VehiclePawn vehicle ? LongestGun(vehicle) : weapon?.Verbs is { Count: > 0 } verbs ? verbs.Max(verb => verb.range) : 0f;
        if (range <= 0f) return false;
        IntVec3 from = new(Mathf.FloorToInt(origin.x), 0, Mathf.FloorToInt(origin.y));
        float ground = Mathf.Sqrt(aircraft.OccupiedRect().ClosestDistSquaredTo(from));
        if (meantForHer)
        {
            // Asked as it was fired; here only the proof, with the second of flight she had to move on in.
            float moved = FlightRegistry.Get(aircraft)!.Speed + 2f;
            bool held = HeightReachRule.Reaches(range, Mathf.Max(0f, ground - moved), height);
            if (Seen.WantsResult("aircraft.height-hit", held, aircraft))
            {
                Seen.Result("aircraft.height-hit", held, aircraft, (weapon ?? launcher?.def)?.defName + ": range " + range.ToString("0") + ", "
                    + HeightReachRule.Slant(ground, height).ToString("0") + " cells by the straight line");
            }
            return false;
        }
        if (HeightReachRule.Reaches(range, ground, height)) return false;
        if (Seen.Wants("aircraft.height-stray", aircraft))
        {
            Seen.Note("aircraft.height-stray", aircraft, (weapon ?? launcher?.def)?.defName, values: new List<KeyValuePair<string, double>>
            {
                new("range", range), new("slant", HeightReachRule.Slant(ground, height)),
            });
        }
        return true;
    }
}

/// <summary>
/// Every hand weapon and every building's gun asks here whether a target is in range, from where it stands and from each cell it thinks of moving to:
/// the game's own shots and Combat Extended's alike. A postfix that only ever turns "in range" into "out of range". Not virtual, and with no extension
/// point: a target's own height is not something the game knows.
/// </summary>
[HarmonyPatch(typeof(Verb), nameof(Verb.OutOfRange))]
static class HeightReach_Verb
{
    public static void Postfix(Verb __instance, IntVec3 root, LocalTargetInfo targ, CellRect occupiedRect, ref bool __result)
    {
        if (__result || !HeightReach.On || targ.Thing is not VehiclePawn) return;
        float height = HeightReach.Between(__instance.caster, targ.Thing);
        if (height <= 0f) return;
        float ground = Mathf.Sqrt(occupiedRect.ClosestDistSquaredTo(root)), range = __instance.EffectiveRange;
        if (HeightReachRule.Reaches(range, ground, height)) return;
        __result = true;
        HeightReach.NotedRefusal(targ.Thing, "Hand", range, ground, height);
    }
}

/// <summary>The same for a vehicle's gun, up to an aircraft or down from one: Vehicle Framework's one question of range.</summary>
[HarmonyPatch(typeof(VehicleTurret), nameof(VehicleTurret.InRange))]
static class HeightReach_Turret
{
    public static void Postfix(VehicleTurret __instance, LocalTargetInfo target, ref bool __result)
    {
        if (!__result || !HeightReach.On || __instance.MaxRange >= VehicleTurret.DefaultMaxRange) return;
        float height = HeightReach.Between(__instance.vehicle, target.Thing);
        if (height <= 0f || HeightReach.FallsFromAbove(__instance)) return;
        float ground = (target.Cell.ToVector3Shifted() - __instance.TurretLocation).MagnitudeHorizontal();
        if (HeightReachRule.Reaches(__instance.MaxRange, ground, height)) return;
        __result = false;
        HeightReach.NotedRefusal(__instance.vehicle, FlightRegistry.InAir(__instance.vehicle) ? "Down" : "Vehicle", __instance.MaxRange, ground, height);
    }
}

/// <summary>
/// Nobody goes after an aircraft their weapon could never reach, and a gun that cannot move does not pick one it cannot reach from where it stands. The
/// search's own validator is added to, so every other rule of it holds; nothing is built while no aircraft is over the searcher's map.
/// </summary>
[HarmonyPatch(typeof(AttackTargetFinder), nameof(AttackTargetFinder.BestAttackTarget))]
static class HeightReach_Search
{
    public static void Prefix(IAttackTargetSearcher searcher, ref Predicate<Thing>? validator)
    {
        if (!HeightReach.On || searcher?.Thing is not { Spawned: true } from || from is VehiclePawn || !FlightRegistry.AnyOver(from.Map)) return;
        if (searcher.CurrentEffectiveVerb is not { } verb) return;
        Predicate<Thing>? asked = validator;
        bool stays = from is Building;
        validator = thing => (stays ? HeightReach.ReachesFrom(verb, from.Position, thing) : HeightReach.CouldEverReach(verb, thing)) && (asked == null || asked(thing));
    }
}

/// <summary>The same for raiders' vehicles, by the longest gun aboard.</summary>
[HarmonyPatch(typeof(CombatTargetFinder), nameof(CombatTargetFinder.FindAttackTarget))]
static class HeightReach_VehicleSearch
{
    public static void Prefix(VehiclePawn vehicle, ref Func<Thing, bool>? validator)
    {
        if (!HeightReach.On || vehicle is not { Spawned: true } || !FlightRegistry.AnyOver(vehicle.Map)) return;
        Func<Thing, bool>? asked = validator;
        float longest = HeightReach.LongestGun(vehicle);
        validator = thing => (HeightReach.Between(vehicle, thing) is var height && (height <= 0f || HeightReachRule.EverReaches(longest, height)))
            && (asked == null || asked(thing));
    }
}

/// <summary>
/// Raiders with nothing in reach walk to the nearest enemy, by a list of their own that never asks the search above. While one of them chooses, an aircraft
/// their weapon could never reach is not on the list, so they walk to the next nearest rather than beneath her.
/// </summary>
[HarmonyPatch(typeof(JobGiver_AIGotoNearestHostile), "TryGiveJob")]
static class HeightReach_WalkTo
{
    /// <summary>Who is choosing now; null at every other time.</summary>
    public static Pawn? Choosing;

    public static void Prefix(Pawn pawn) => Choosing = HeightReach.On && pawn.Spawned && FlightRegistry.AnyOver(pawn.Map) ? pawn : null;

    public static void Finalizer() => Choosing = null;
}

/// <summary>The one question that list asks of each enemy that can be answered from outside. A postfix, and nothing at all while nobody is choosing.</summary>
[HarmonyPatch(typeof(AttackTargetFinder), nameof(AttackTargetFinder.IsAutoTargetable))]
static class HeightReach_WalkToList
{
    public static void Postfix(IAttackTarget target, ref bool __result)
    {
        if (__result && HeightReach_WalkTo.Choosing is { } pawn && target.Thing is VehiclePawn && !HeightReach.CouldEverReach(pawn.CurrentEffectiveVerb, target.Thing))
            __result = false;
    }
}

/// <summary>The order to fire at one too high, greyed: the game says only that it cannot hit it.</summary>
[HarmonyPatch(typeof(FloatMenuUtility), nameof(FloatMenuUtility.GetRangedAttackAction))]
static class HeightReach_OrderReason
{
    public static void Postfix(Pawn pawn, LocalTargetInfo target, ref string failStr, Action? __result)
    {
        if (__result != null || !HeightReach.On || target.Thing is not VehiclePawn || pawn.equipment?.PrimaryEq?.PrimaryVerb is not { } verb) return;
        if (failStr != "CannotHitTarget".Translate().Resolve().CapitalizeFirst()) return;
        if (HeightReach.WhyNot(verb, target) is { } why) failStr = why;
    }
}

/// <summary>The same beside the mouse while a hand weapon or a building's gun is being aimed.</summary>
[HarmonyPatch(typeof(Verb), nameof(Verb.OnGUI))]
static class HeightReach_AimReason
{
    public static void Postfix(Verb __instance, LocalTargetInfo target)
    {
        if (!HeightReach.On || target.Thing is not VehiclePawn) return;
        if (HeightReach.WhyNot(__instance, target) is { } why) Widgets.MouseAttachedLabel(why);
    }
}

/// <summary>And while a vehicle's gun is.</summary>
[HarmonyPatch(typeof(TurretTargeter), nameof(TurretTargeter.TargeterOnGUI))]
static class HeightReach_TurretAimReason
{
    static readonly Func<TurretTargeter, LocalTargetInfo>? UnderMouse =
        AccessTools.Method(typeof(TurretTargeter), "CurrentTargetUnderMouse") is { } method ? AccessTools.MethodDelegate<Func<TurretTargeter, LocalTargetInfo>>(method) : null;

    public static void Postfix(TurretTargeter __instance)
    {
        if (!HeightReach.On || UnderMouse == null || !__instance.IsTargeting || TurretTargeter.Turret is not { } turret) return;
        LocalTargetInfo target = UnderMouse(__instance);
        if (target.IsValid && HeightReach.WhyNot(turret, target) is { } why) Widgets.MouseAttachedLabel(why);
    }
}

/// <summary>
/// The ring round a gun on an aircraft in the air shows how far it reaches along the ground from up there. The ring is drawn from the gun's Def, so the Def's
/// figure is changed while it is drawn and put back in the finalizer, as <see cref="FlightShotHeight"/> does.
/// </summary>
[HarmonyPatch(typeof(VehicleTurret), "DrawTargeter")]
static class HeightReach_Ring
{
    public static void Prefix(VehicleTurret __instance, out float __state)
    {
        __state = float.NaN;
        if (!HeightReach.On || __instance.def.maxRange <= 0f || __instance.def.maxRange >= VehicleTurret.DefaultMaxRange || !FlightRegistry.InAir(__instance.vehicle)
            || HeightReach.FallsFromAbove(__instance)) return;
        __state = __instance.def.maxRange;
        // Never nought: Vehicle Framework reads that as no end to its range.
        __instance.def.maxRange = Mathf.Max(0.5f, (float)HeightReachRule.GroundReach(__state, HeightReach.Between(__instance.vehicle, null)));
    }

    public static void Finalizer(VehicleTurret __instance, float __state)
    {
        if (!float.IsNaN(__state)) __instance.def.maxRange = __state;
    }
}
