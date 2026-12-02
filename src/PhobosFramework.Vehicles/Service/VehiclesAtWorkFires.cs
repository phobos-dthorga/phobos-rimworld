using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Phobos.Framework.Environment;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Vehicles at Work never asks about fire when it picks where to stop, so a colonist off to beat out a fire parked in it (Framework 0.403.0;
/// docs/development/vehicles-at-work-tie-ins.md, VW9; the owner's report of 2 Dec 2026). No place within ten cells of a fire will do for its
/// parking, and a trip whose place has caught fire on the way stops somewhere else. With nowhere else to stop it has the colonist walk, as it
/// does for any place without room. The way there may still pass a fire: Vehicle Framework's pathfinder does not know of fires.
/// </summary>
static class VehiclesAtWorkFires
{
    /// <summary>How long a trip with nowhere better to stop waits before it looks again.</summary>
    const int LookAgainTicks = 300;

    sealed class Look { public int again; }

    static readonly ConditionalWeakTable<object, Look> looks = new();
    static bool looked;
    static FieldInfo? stageField, kindField, vehicleField, pawnField, destField, backField;
    static MethodInfo? near, drive, arrive;

    static bool Found()
    {
        if (looked) return arrive != null;
        looked = true;
        Type? trip = AccessTools.TypeByName("WOR.Trip");
        if (trip == null) return false;
        stageField = AccessTools.Field(trip, "stage");
        kindField = AccessTools.Field(trip, "kind");
        vehicleField = AccessTools.Field(trip, "vehicle");
        pawnField = AccessTools.Field(trip, "pawn");
        destField = AccessTools.Field(trip, "dest");
        backField = AccessTools.Field(trip, "back");
        near = AccessTools.Method("WOR.Lots:Near");
        drive = AccessTools.Method("WOR.VF:Drive");
        if (stageField == null || kindField == null || vehicleField == null || pawnField == null || destField == null || backField == null
            || near?.GetParameters().Length != 5 || drive?.GetParameters().Length != 2) return false;
        arrive = AccessTools.Method("WOR.Wheels:Arrive");
        return arrive != null;
    }

    /// <summary>A trip on the road to a place that has caught fire goes to another; a commute with no other stops where it is, if that is clear.</summary>
    public static void Redirect(object wheels, object trip)
    {
        if (!Found() || vehicleField!.GetValue(trip) is not Pawn { Spawned: true } vehicle) return;
        string stage = stageField!.GetValue(trip)?.ToString() ?? "";
        if (stage != "Driving" && stage != "DrivingBack") return;
        FieldInfo place = stage == "Driving" ? destField! : backField!;
        if (place.GetValue(trip) is not IntVec3 { IsValid: true } target || !FireGround.Near(target, vehicle.Map)) return;
        Look look = looks.GetOrCreateValue(trip);
        int now = Find.TickManager.TicksGame;
        if (now < look.again) return;
        look.again = now + LookAgainTicks;
        if (near!.Invoke(null, new object?[] { wheels, vehicle, target, pawnField!.GetValue(trip), default(IntVec3) }) is IntVec3 { IsValid: true } other
            && !FireGround.Near(other, vehicle.Map))
        {
            place.SetValue(trip, other);
            drive!.Invoke(null, new object[] { vehicle, other });
            Seen.Note("vehicles.vaw-fire-redirected", vehicle);
            return;
        }
        if (kindField!.GetValue(trip)?.ToString() == "Commute" && !FireGround.Near(vehicle.Position, vehicle.Map)) arrive!.Invoke(wheels, new[] { trip });
    }
}

/// <summary>Every place it would park a vehicle goes through this one test: near a fire will not do.</summary>
[HarmonyPatch]
public static class VehiclesAtWorkFireParkingPatch
{
    static bool Prepare() => TargetMethod() != null;

    static MethodBase? TargetMethod() => VehiclesAtWork.Active ? AccessTools.Method("WOR.Lots:Clear") : null;

    public static void Postfix(Pawn v, IntVec3 c, ref bool __result)
    {
        if (!__result || !v.Spawned || !FireGround.Near(c, v.Map)) return;
        __result = false;
        Seen.Note("vehicles.vaw-fire-parking", v);
    }
}

/// <summary>Its look at each trip, every 30 ticks: one on the road to a place that has since caught fire is sent elsewhere.</summary>
[HarmonyPatch]
public static class VehiclesAtWorkFireTripPatch
{
    static bool Prepare() => TargetMethod() != null;

    static MethodBase? TargetMethod() => VehiclesAtWork.Active ? AccessTools.Method("WOR.Wheels:Step") : null;

    public static void Postfix(object __instance, object[] __args)
    {
        if (__args.Length > 0 && __args[0] != null) VehiclesAtWorkFires.Redirect(__instance, __args[0]);
    }
}
