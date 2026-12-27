using System;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A flight not yet begun (Framework 0.929.0; docs/development/vehicle-f35b-stores.md, "The load screen"): what this aircraft would do with other stores and
/// another tank of fuel than it has now, by the sums the flight itself goes by (<see cref="StoresFlightRule"/>). Reads only.
/// </summary>
public partial class CompPhobosFlight
{
    /// <summary>What somebody of its crew not yet aboard is taken to weigh with what they wear, kilograms [authored].</summary>
    const float CrewKilograms = 75f;

    /// <summary>What a unit of its fuel weighs: by its engine model, or for one without, what the fuel weighs as a thing.</summary>
    public double FuelUnitKilograms => Train is { FuelKgPerUnit: > 0 } train ? train.FuelKgPerUnit : Math.Max(0.01, Vehicle.CompFueledTravel?.Props.fuelType?.BaseMass ?? 0.05f);

    /// <summary>Its people still to come aboard: seats that must be filled before it flies.</summary>
    int CrewStillToCome()
    {
        int missing = 0;
        foreach (VehicleRoleHandler handler in Vehicle.handlers)
        {
            if (handler.role is { } role && (role.HandlingTypes & HandlingType.Movement) != 0) missing += Math.Max(0, role.SlotsToOperate - handler.thingOwner.Count);
        }
        return missing;
    }

    /// <summary>What it would weigh now with nothing in the tank and nothing on its stations, its missing crew aboard.</summary>
    double DryKilograms() => Math.Max(1, MassKgNow() - (Vehicle.CompFueledTravel?.Fuel ?? 0) * FuelUnitKilograms - (Stores?.Kilograms ?? 0) + CrewStillToCome() * CrewKilograms);

    /// <summary>The flight with so much fuel, to a place so far, with <paramref name="full"/> hanging on it as it leaves and <paramref name="after"/> once
    /// all that is meant to leave it has. It leaves and lands in the open air of the place it stands on now.</summary>
    public StoresAnswer FlightWith(double fuel, double kilometres, StoresSum full, StoresSum after)
    {
        VehiclePawn v = Vehicle;
        double perUnit = FuelUnitKilograms, perTile = v.CompVehicleLauncher is { } launcher ? launcher.FuelNeededToLaunchAtDist(1f) : 0;
        PlanetTile home = v.Tile;
        bool liftOut = LiftSystemOut(Train);
        double Margin(double kilograms) => liftOut ? 0 : LandingCheck.MarginFor(v, home, kilograms);
        var craft = new StoresCraft(DryKilograms(), WorldRange.Constant(v), perTile * perUnit / WorldScaleRule.KilometresPerTile, ReturnFlight.FuelMargin,
            (v.CompFueledTravel?.FuelCapacity ?? 0) * perUnit, CraftFor(Train), Props.prefersRoll, CanRoll, CanDumpFuel, FuelToLandWith * perUnit);
        // One whose hover nobody judges leaves by its first way: a margin that is not a number says so to the rule.
        var air = new StoresAir(Margin, Margin, FlightRules.EnginesOut(v), liftOut, PastLimitAllowed, !afterburnerNever);
        return StoresFlightRule.Of(craft, air, fuel * perUnit, kilometres, full, after);
    }

    /// <summary>The hours it flies for so many tiles, at its speed between places now.</summary>
    public double HoursFor(double tiles)
    {
        double speed = (Vehicle.CompVehicleLauncher?.FlightSpeed ?? 0f) * DashSpeedOf(Vehicle);
        return speed <= 0 ? 0 : tiles / (WorldFlightSpeedRule.TilesPerTickPerSpeed * speed) / GenDate.TicksPerHour;
    }
}
