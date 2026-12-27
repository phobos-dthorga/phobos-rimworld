using System;
using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// How far an aircraft reaches between tiles, from what it weighs (Framework 0.928.0, slice f35-s3.1; docs/development/vehicle-f35b-stores.md): the
/// core's <see cref="WorldRangeRule"/> for an aircraft whose cruising figures give a range constant (<see cref="CruiseSpec.rangeConstantKm"/>).
/// Vehicle Framework burns one fixed amount a tile; for these its world-flight figure is scaled to the weight of the moment, so the flight itself
/// burns by the same sum every figure shows. Any other aircraft is left exactly as its author made it. Nothing is saved or ticks here.
/// </summary>
public static class WorldRange
{
    /// <summary>The aircraft's cruising figures and engine model where the range sum governs it, or null: it gives a constant, and the player's
    /// systems act rather than only show.</summary>
    static CruiseSpec? Spec(VehiclePawn? vehicle, out Powertrain? train)
    {
        train = null;
        if (vehicle == null || VehicleSystemsMod.Settings.showOnly) return null;
        if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { Usable: true } comp || comp.Props.loadout?.Cruise is not { rangeConstantKm: > 0f } spec) return null;
        train = comp.Powertrain;
        return train == null || train.FuelKgPerUnit <= 0 ? null : spec;
    }

    /// <summary>Whether what it weighs decides how far it reaches.</summary>
    public static bool Governs(VehiclePawn? vehicle) => Spec(vehicle, out _) != null;

    /// <summary>Its range constant, kilometres; 0 for an aircraft the sum does not govern.</summary>
    public static double Constant(VehiclePawn vehicle) => Spec(vehicle, out _)?.rangeConstantKm ?? 0;

    /// <summary>What hangs outside costs this share more fuel a kilometre.</summary>
    public static double Loss(VehiclePawn vehicle) => vehicle.GetComp<CompPhobosStores>()?.Sum.OutsideLoss ?? 0;

    /// <summary>The fuel units a tile burns as the Def is written: rate and speed together, so real cruise speeds on or off give the same.</summary>
    static double UnitsPerTile(VehiclePawn vehicle)
    {
        VehicleDef def = vehicle.VehicleDef;
        float speed = def.vehicleStats?.Find(s => s.statDef == VehicleStatDefOf.FlightSpeed)?.value ?? 0f;
        if (speed <= 0 || vehicle.CompFueledTravel is not { } fuel || vehicle.CompVehicleLauncher is not { } launcher) return 0;
        return fuel.Props.fuelConsumptionRate / GenDate.TicksPerDay * launcher.Props.fuelConsumptionWorldMultiplier / (WorldFlightSpeedRule.TilesPerTickPerSpeed * speed);
    }

    /// <summary>What its burn between tiles is multiplied by at its weight now; 1 for an aircraft the sum does not govern.</summary>
    public static float FuelFactor(VehiclePawn? vehicle) => Spec(vehicle, out Powertrain? train) is not { } spec || train == null ? 1f
        : (float)WorldRangeRule.FuelFactor(train.MassKg(), Loss(vehicle!), spec.rangeConstantKm, train.FuelKgPerUnit, UnitsPerTile(vehicle!));

    /// <summary>
    /// The fuel a journey takes, given Vehicle Framework's answer from the burn of this moment: a little less, as the tank empties on the way.
    /// </summary>
    public static float Needed(VehiclePawn? vehicle, float straightLine)
    {
        if (straightLine <= 0 || Spec(vehicle, out Powertrain? train) == null || train == null) return straightLine;
        double per = train.FuelKgPerUnit;
        return (float)(WorldRangeRule.Falling(train.MassKg(), straightLine * per) / per);
    }

    /// <summary>What a later leg of a journey costs of what it would now, the legs before it having burnt so many units: in proportion to the
    /// weight it begins at.</summary>
    public static float LaterLeg(VehiclePawn? vehicle, double burnedBefore) => burnedBefore <= 0 || Spec(vehicle, out Powertrain? train) == null || train == null
        ? 1f : (float)Math.Max(0, 1 - burnedBefore * train.FuelKgPerUnit / Math.Max(1, train.MassKg()));

    /// <summary>The tiles so much fuel flies, given the answer from the burn of this moment.</summary>
    public static double Tiles(VehiclePawn? vehicle, double straightLine, double fuel) => Spec(vehicle, out Powertrain? train) == null || train == null
        ? straightLine : straightLine * WorldRangeRule.Further(train.MassKg(), fuel * train.FuelKgPerUnit);

    /// <summary>A leg has begun: what it weighed and what that did to its burn, for the test list.</summary>
    public static void LegBegun(VehiclePawn vehicle, AerialVehicleInFlight flight)
    {
        if (Spec(vehicle, out Powertrain? train) == null || train == null || !Seen.Wants("aircraft.range-by-weight", vehicle)) return;
        Seen.Note("aircraft.range-by-weight", vehicle, flight.Tile + " to " + flight.flightPath.First.Tile, null, new List<KeyValuePair<string, double>>
        {
            new("kilograms", train.MassKg()), new("burn", FuelFactor(vehicle)), new("outside", Loss(vehicle)), new("fuel", vehicle.CompFueledTravel?.Fuel ?? 0),
        });
    }
}

/// <summary>
/// Vehicle Framework's fuel for a distance (CompVehicleLauncher.FuelNeededToLaunchAtDist) takes the burn of this moment for the whole way
/// (Framework 0.928.0). Postfix; for an aircraft that reaches by its weight it takes the tank's emptying into account, for any other it is as it was.
/// </summary>
[HarmonyPatch(typeof(CompVehicleLauncher), nameof(CompVehicleLauncher.FuelNeededToLaunchAtDist), new[] { typeof(float) })]
public static class Patch_FuelNeeded_WorldRange
{
    public static void Postfix(CompVehicleLauncher __instance, ref float __result)
    {
        try
        {
            __result = WorldRange.Needed(__instance.Vehicle, __result);
        }
        catch (Exception e)
        {
            VehicleSystemsMod.Logger.ErrorOnce("The fuel for a distance by weight failed; the figure is Vehicle Framework's own: " + e);
        }
    }
}
