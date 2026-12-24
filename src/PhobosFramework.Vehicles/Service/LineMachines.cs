using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What a convoy's vehicles do along a line across the world map (Framework 0.849.0; docs/development/world-lines.md, WL5 to WL8): one that drives carries, a drill rig or a digging arm digs, and an
/// aircraft that can hover carries and raises. Boats and submersibles are for lines at sea. Another author's vehicle counts for what it is, whatever it is called. Each needs its crew and some
/// fuel to spare; the figures are <see cref="PhobosWorldLineRulesDef"/>'s.
/// </summary>
[StaticConstructorOnStartup]
public static class LineMachines
{
    static LineMachines()
    {
        CaravanMachines.Register(Of);
        CaravanMachines.Crosses = Crosses;
        CaravanMachines.AnyBoats = DefDatabase<VehicleDef>.AllDefsListForReading.Exists(static def => def.type is VehicleType.Sea or VehicleType.Universal);
    }

    /// <summary>A convoy goes where its every vehicle can: one boat keeps it to the water and the shore.</summary>
    static (bool Sea, bool Land) Crosses(Caravan caravan)
    {
        if (caravan is not VehicleCaravan { VehiclesListForReading: { Count: > 0 } vehicles }) return (false, true);
        return (vehicles.TrueForAll(static vehicle => vehicle.VehicleDef.type is VehicleType.Sea or VehicleType.Universal),
            vehicles.TrueForAll(static vehicle => vehicle.VehicleDef.type != VehicleType.Sea));
    }

    static IEnumerable<LineMachine> Of(Caravan caravan, bool atSea)
    {
        if (caravan is not VehicleCaravan convoy) yield break;
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
            if (Machine(vehicle, atSea) is { } machine) yield return machine;
    }

    static LineMachine? Machine(VehiclePawn vehicle, bool atSea)
    {
        var rules = PhobosWorldLineRulesDef.Current;
        VehicleType type = vehicle.VehicleDef.type;
        bool hovers = type == VehicleType.Air && Hovers(vehicle);
        if (!hovers && atSea != (type == VehicleType.Sea) && type != VehicleType.Universal) return null;
        var machine = new LineMachine(vehicle.LabelShortCap);
        if (hovers) (machine.Carry, machine.Raise) = (rules.mostCarry, rules.hoveringRaises);
        else machine.Carry = (float)LineCrewRule.Carries(vehicle.GetStatValue(VehicleStatDefOf.MoveSpeed) * vehicle.WorldSpeedMultiplier, rules.walkingSpeed, rules.mostCarry);
        if (vehicle.GetStatValue(VehicleStatDefOf.CargoCapacity) < rules.leastCargoKilograms) machine.Carry = 1f;
        if (!atSea) machine.Dig = Digs(vehicle, rules);
        else if (!hovers)
        {
            machine.Raise = rules.boatRaises;
            if (vehicle.GetComp<CompPhobosSubmersible>() != null) machine.Dig = rules.submersibleDigs;
        }
        machine.Idle = Idle(vehicle, rules, hovers);
        machine.Use = hours => Burn(vehicle, hours, flying: hovers);
        return machine;
    }

    /// <summary>An aircraft that rises straight up: ours by its flight, any with a sling, and another author's by how it takes off.</summary>
    static bool Hovers(VehiclePawn vehicle) => !FlightRules.NeverHovers(vehicle)
        && (vehicle.GetComp<CompPhobosFlight>() != null || vehicle.GetComp<CompPhobosSling>() != null || vehicle.CompVehicleLauncher?.launchProtocol is VTOLTakeoff);

    // ---- By air (Framework 0.896.0, WL19) ----

    /// <summary>
    /// An aircraft that can go from tile to tile with a crew and come down anywhere. It is asked how it flies: one that hovers, or one held up by rotors by its own figures, though it has no hook to raise
    /// anything with.
    /// </summary>
    static bool GoesTileToTile(VehiclePawn vehicle) => vehicle.VehicleDef.type == VehicleType.Air && vehicle.CompVehicleLauncher is { FlightSpeed: > 0f }
        && (Hovers(vehicle) || !FlightRules.NeverHovers(vehicle) && vehicle.GetComp<CompPhobosVehicleSystems>()?.Props.loadout?.Cruise is { lift: CruiseLift.Rotor });

    /// <summary>Whether everybody in a convoy is aboard an aircraft.</summary>
    public static bool AllAircraft(VehicleCaravan convoy) => convoy.VehiclesListForReading.Count > 0 && convoy.DismountedPawnsListForReading.Count == 0
        && convoy.VehiclesListForReading.TrueForAll(static vehicle => vehicle.VehicleDef.type == VehicleType.Air);

    public static bool Flies(VehicleCaravan convoy) => AllAircraft(convoy) && convoy.VehiclesListForReading.TrueForAll(GoesTileToTile);

    /// <summary>Why a crew of aircraft does not fly on, or null: the first that cannot, by name.</summary>
    public static string? WhyGrounded(VehicleCaravan convoy)
    {
        var rules = PhobosWorldLineRulesDef.Current;
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
            if ((KeepsTheRest(vehicle, rules) ? "PhobosLineMachine_KeptForHome".Translate().Resolve() : Idle(vehicle, rules, Hovers(vehicle))) is { } why) return "PhobosLineMachine_Holds".Translate(vehicle.LabelShortCap.Named("VEHICLE"), why.Named("REASON")).Resolve();
        return null;
    }

    /// <summary>What it burns in a tick between places, as Vehicle Framework counts it.</summary>
    static float FlightBurn(VehiclePawn vehicle) => vehicle.CompFueledTravel is { } fuel ? fuel.ConsumptionRatePerTick * (vehicle.CompVehicleLauncher?.FuelConsumptionWorldMultiplier ?? 1f) : 0f;

    public static bool HasFuelFor(VehiclePawn vehicle, int tiles, float ticksPerTile) => vehicle.CompFueledTravel is not { } fuel
        || AirHopRule.Reaches(fuel.Fuel, fuel.FuelCapacity * PhobosWorldLineRulesDef.Current.fuelKept, FlightBurn(vehicle), ticksPerTile, tiles);

    public static void BurnInFlight(VehiclePawn vehicle, int ticks)
    {
        if (vehicle.CompFueledTravel is { } fuel) VehicleFuel.Burn(vehicle, Mathf.Min(fuel.Fuel, FlightBurn(vehicle) * ticks), FuelUse.Flight);
    }

    /// <summary>Whether it digs or raises too, so that it is missed when it is away.</summary>
    public static bool OfUseBesidesCarrying(VehiclePawn vehicle) => Machine(vehicle, atSea: false) is { } machine && (machine.Dig > 1f || machine.Raise > 1f);

    static float Digs(VehiclePawn vehicle, PhobosWorldLineRulesDef rules)
    {
        float best = 1f;
        if (vehicle.GetComp<CompPhobosDrillRig>() != null && !RoadWork.BitWrecked(vehicle)) best = rules.drillRigDigs;
        // A blunt tool digs slower, and a worn-out one not at all.
        if (vehicle.GetComp<CompPhobosToolArm>() is { ToolFigures.WorksAnything: true } arm) best = Mathf.Max(best, 1f + (rules.toolArmDigs - 1f) * arm.Sharpness);
        return best;
    }

    /// <summary>Its tank is down to what is kept to travel on.</summary>
    static bool KeepsTheRest(VehiclePawn vehicle, PhobosWorldLineRulesDef rules) => vehicle.CompFueledTravel is { } fuel && fuel.Fuel <= fuel.FuelCapacity * rules.fuelKept;

    static string? Idle(VehiclePawn vehicle, PhobosWorldLineRulesDef rules, bool hovers)
    {
        if (!vehicle.HasEnoughOperators) return "PhobosLineMachine_NoCrew".Translate().Resolve();
        if (MoveRefusals.For(vehicle) is { } refusal) return refusal;
        if (KeepsTheRest(vehicle, rules))
            return (vehicle.CompFueledTravel.Props.electricPowered ? "PhobosLineMachine_LowCharge" : "PhobosLineMachine_LowFuel").Translate().Resolve();
        if (!vehicle.CanMoveFinal) return "PhobosLineMachine_Broken".Translate().Resolve();
        if (hovers && !FlightRules.WouldHoverWith(vehicle, 0)) return "PhobosLineMachine_TooHeavy".Translate().Resolve();
        return null;
    }

    /// <summary>What it burns for so many hours of work: an aircraft what it burns in flight, any other what it burns on the road. Never below what is kept to travel on.</summary>
    static void Burn(VehiclePawn vehicle, float hours, bool flying)
    {
        if (vehicle.CompFueledTravel is not { } fuel) return;
        float perTick = flying ? fuel.ConsumptionRatePerTick : fuel.ConsumptionRateWorldPerTick * (float)VehicleFuel.WorldMoveFactor(vehicle.GetComp<CompPhobosVehicleSystems>());
        float spare = fuel.Fuel - fuel.FuelCapacity * PhobosWorldLineRulesDef.Current.fuelKept;
        VehicleFuel.Burn(vehicle, Mathf.Min(spare, perTick * hours * GenDate.TicksPerHour), flying ? FuelUse.Flight : FuelUse.Work);
    }

    /// <summary>Why a convoy on its way stands still, or null: the first vehicle that holds it up, by name.</summary>
    public static string? WhyStill(VehicleCaravan convoy)
    {
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
        {
            string? why = !vehicle.HasEnoughOperators ? "PhobosLineMachine_NoCrew".Translate().Resolve()
                : vehicle.CompFueledTravel is { EmptyTank: true } fuel ? (fuel.Props.electricPowered ? "PhobosLineMachine_NoCharge" : "PhobosLineMachine_NoFuel").Translate().Resolve()
                : MoveRefusals.For(vehicle) ?? (vehicle.CanMoveFinal ? null
                    : VehicleStoppage.Of(vehicle) is { Causes.Count: > 0 } stoppage ? stoppage.Causes[0] : "PhobosLineMachine_Broken".Translate().Resolve());
            if (why != null) return "PhobosLineMachine_Holds".Translate(vehicle.LabelShortCap.Named("VEHICLE"), why.Named("REASON")).Resolve();
        }
        return null;
    }
}
