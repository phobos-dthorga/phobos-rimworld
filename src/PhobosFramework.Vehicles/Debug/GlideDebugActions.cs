using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Dev actions for an aircraft between places with no engine (Framework 0.979.0; AM1 in docs/development/airmanship.md): stop every engine or one, mend them, run
/// the tank down to its last drops, or chill or freeze its fuel. For the aircraft selected on the world map. English only, as dev actions are.
/// </summary>
public static class GlideDebugActions
{
    [DebugAction(DebugCategory.Name, "Aircraft in flight: stop every engine", allowedGameStates = AllowedGameStates.PlayingOnWorld)]
    static void StopEngines() => Do("every engine stopped", (comp, train) =>
    {
        foreach (string role in train.EngineRoles) foreach (VehicleComponent part in comp.PartsOf(role).ToList()) comp.BreakPart(part);
    });

    [DebugAction(DebugCategory.Name, "Aircraft in flight: stop one engine", allowedGameStates = AllowedGameStates.PlayingOnWorld)]
    static void StopOne() => Do("one engine stopped", (comp, train) =>
    {
        // The first that still turns, so pressing it again takes the next.
        for (int i = 0; i < train.EngineRoles.Count; i++)
        {
            if (EngineStops.Why(comp, train, i) != EngineStop.None) continue;
            foreach (VehicleComponent part in comp.PartsOf(train.EngineRoles[i]).ToList()) comp.BreakPart(part);
            return;
        }
    });

    [DebugAction(DebugCategory.Name, "Aircraft in flight: mend every engine", allowedGameStates = AllowedGameStates.PlayingOnWorld)]
    static void MendEngines() => Do("every engine mended", (comp, train) =>
    {
        foreach (string role in train.EngineRoles) foreach (VehicleComponent part in comp.PartsOf(role).ToList()) comp.RestorePart(part, 1f);
    });

    [DebugAction(DebugCategory.Name, "Aircraft in flight: run the tank dry", allowedGameStates = AllowedGameStates.PlayingOnWorld)]
    static void RunDry() => Do("the tank run down to its last drops", (comp, _) =>
    {
        if (comp.Vehicle.CompFueledTravel is { } fuel) fuel.ConsumeFuel(Math.Max(0f, fuel.Fuel - (float)GlideRule.UnusableFuel));
    });

    [DebugAction(DebugCategory.Name, "Aircraft in flight: chill the fuel", allowedGameStates = AllowedGameStates.PlayingOnWorld)]
    static void ChillFuel() => Do("the fuel is near freezing", (comp, _) => comp.SetQuantity(EngineFeeds.FuelTemperature, (float)ColdFuelRule.NearFreezingCelsius - 1f));

    [DebugAction(DebugCategory.Name, "Aircraft in flight: freeze the fuel", allowedGameStates = AllowedGameStates.PlayingOnWorld)]
    static void FreezeFuel() => Do("the fuel is frozen", (comp, _) => comp.SetQuantity(EngineFeeds.FuelTemperature, (float)ColdFuelRule.StopsCelsius - 1f));

    static void Do(string done, Action<CompPhobosVehicleSystems, Powertrain> what)
    {
        List<AerialVehicleInFlight> flights = Find.WorldSelector.SelectedObjects.OfType<AerialVehicleInFlight>().Where(f => f.Vehicle?.Faction == Faction.OfPlayer).ToList();
        int count = 0;
        foreach (AerialVehicleInFlight flight in flights)
        {
            if (AirCombat.Systems(flight.Vehicle) is not { Usable: true, Powertrain: { } train } comp) continue;
            what(comp, train);
            count++;
        }
        Messages.Message(count == 0 ? "Select an aircraft of yours in flight on the world map first." : "Aircraft in flight: " + done + " (" + count + ").",
            count == 0 ? MessageTypeDefOf.RejectInput : MessageTypeDefOf.NeutralEvent, historical: false);
    }
}
