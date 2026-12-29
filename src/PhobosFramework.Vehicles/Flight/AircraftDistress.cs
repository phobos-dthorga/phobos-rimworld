using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What an aircraft with every engine out has to say: why, in words that finish "every engine has stopped:"; where it comes down; and whether it crashes there.</summary>
public readonly record struct MaydayNews(string Why, PlanetTile To, bool Crashes);

/// <summary>What an aircraft that lost some of its engines has to say: which stopped and why, a phrase each, and how many still run of how many.</summary>
public readonly record struct PanPanNews(IReadOnlyList<string> Stopped, int Working, int Engines);

/// <summary>Who takes an aircraft's calls for help; D'thorga Signals and Society's Vehicle Framework tie-in registers one.</summary>
public interface IAircraftDistressListener
{
    /// <summary>Every engine is out, and it has begun to glide. What came of the call, in whole sentences for the letter that tells of it, or null with nothing to say.</summary>
    string? Mayday(AerialVehicleInFlight flight, VehiclePawn vehicle, MaydayNews news);

    /// <summary>An engine runs again, and it flies on. What to add to the message that tells of it, or null.</summary>
    string? CalledOff(AerialVehicleInFlight flight, VehiclePawn vehicle);

    /// <summary>Some of its engines stopped, and it flies on with the rest. Once for each fewer engine in a flight.</summary>
    void PanPan(AerialVehicleInFlight flight, VehiclePawn vehicle, PanPanNews news);
}

/// <summary>
/// The seam for an aircraft's calls for help between places (Framework 0.982.0; AM3 in docs/development/airmanship.md). D'thorga Framework knows nothing of radio:
/// with no listener registered (the radio not installed), nobody is told of anything but the player.
/// <para>Cost: nothing while every engine runs but a count of them at each look, every 250 ticks a flight, and that only with a listener.</para>
/// </summary>
public static class AircraftDistress
{
    static IAircraftDistressListener? listener;

    /// <summary>Registers whoever takes the calls; called once, at start-up.</summary>
    public static void Register(IAircraftDistressListener takes) => listener = takes;

    internal static string? Mayday(AerialVehicleInFlight flight, VehiclePawn vehicle, MaydayNews news) => Asked(flight, vehicle, l => l.Mayday(flight, vehicle, news));

    internal static string? CalledOff(AerialVehicleInFlight flight, VehiclePawn vehicle) => Asked(flight, vehicle, l => l.CalledOff(flight, vehicle));

    /// <summary>A fault in a listener must never stop the glide it is told of.</summary>
    static string? Asked(AerialVehicleInFlight flight, VehiclePawn vehicle, Func<IAircraftDistressListener, string?> what)
    {
        if (listener is not { } takes) return null;
        try
        {
            return what(takes);
        }
        catch (Exception e)
        {
            VehicleSystemsMod.Logger.ErrorOnce(vehicle.LabelShort + ": its call for help failed: " + e);
            return null;
        }
    }

    /// <summary>
    /// The flight's look, every 250 ticks while it is not gliding: with fewer engines running than at any look before in this flight, it says so.
    /// <paramref name="fewest"/> is the fewest so far, below 0 before the first look; it is not saved, so a loaded game counts afresh and says nothing twice.
    /// </summary>
    internal static void Look(AerialVehicleInFlight flight, CompPhobosVehicleSystems comp, ref int fewest)
    {
        if (listener is not { } takes || comp.Powertrain is not { } train) return;
        int working = train.Engines().working;
        int before = fewest;
        fewest = before < 0 ? working : Math.Min(before, working);
        if (before < 0 || working >= before || working <= 0) return;
        takes.PanPan(flight, comp.Vehicle, new PanPanNews(EngineStops.Out(comp, train).Select(static one => one.Engine + " " + EngineStops.Word(one.Stop)).ToList(),
            working, train.EngineRoles.Count));
    }
}
