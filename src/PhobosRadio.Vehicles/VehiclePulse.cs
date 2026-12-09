using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// A running vehicle's radio takes a nuclear burst's pulse (Radio 0.300.0; docs/development/nuclear-pulse-and-radio.md, PU5): the colony's
/// vehicles on the map whose engine runs and which carry a radio, its local set or its HF set. A parked vehicle is spared, as the vehicle
/// itself is in D'thorga Framework's pulse (NK4): the real tests' result, engines off and nothing happens. The vehicle is tripped as one: its
/// local set is off (<see cref="CarriedRadios.UseOf"/>), and its HF set (<see cref="VehicleHf.SetOf"/>), until a colonist resets it or a day
/// passes.
/// <para>Cost: once per burst, one pass over the colony's pawns on that map.</para>
/// </summary>
public sealed class VehiclePulseTaker : IRadioPulseTaker
{
    public IEnumerable<Thing> Exposed(Map map)
    {
        foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).ToList())
        {
            if (pawn is VehiclePawn vehicle && Running(vehicle) && Carries(vehicle)) yield return vehicle;
        }
    }

    /// <summary>Any radio fitting, working or not: its local set, the dual-band, the aviation, marine or HF set (UA33: the dual-band counts now).</summary>
    public bool Carries(Thing thing) => thing is VehiclePawn vehicle && (vehicle.GetComp<CompRadio>() != null || VehicleRadios.CarriesAny(vehicle));

    /// <summary>
    /// The colony's aircraft flying within <paramref name="tiles"/> of a burst, by the tile under them or the one they hold station over (UA33).
    /// Aloft, every one is running. Crewed when someone aboard could work the radio, as an HF set asks.
    /// <para>Cost: once per burst, one pass over the world's objects.</para>
    /// </summary>
    public IEnumerable<(Thing Thing, double Tiles, bool Crewed)> Aloft(PlanetTile tile, double tiles)
    {
        foreach (WorldObject each in Find.WorldObjects.AllWorldObjects)
        {
            if (each is not AerialVehicleInFlight { Flying: true, Vehicle: { } vehicle } flight || vehicle.Faction != Faction.OfPlayer || !Carries(vehicle)) continue;
            PlanetTile under = FlightRadio.PlaceOf(flight, vehicle).Tile;
            if (!under.Valid) continue;
            double apart = WorldPlaces.TilesApart(tile, under);
            if (apart <= tiles) yield return (vehicle, apart, vehicle.AllPawnsAboard.Any(VehicleHf.Able));
        }
    }

    /// <summary>A tripped aircraft's way home is worked out again at once, so its lost-link procedure starts at its next look.</summary>
    public void Tripped(Thing thing)
    {
        if (thing is VehiclePawn vehicle) FlightRadio.Forget(vehicle);
    }

    /// <summary>As the vehicle's own pulse judges it: the systems' engine state, or with none, whether it is drafted.</summary>
    static bool Running(VehiclePawn vehicle) => vehicle.GetComp<CompPhobosVehicleSystems>()?.EngineRunning ?? vehicle.ignition.Drafted;
}

/// <summary>
/// The line a vehicle in flight shows while a pulse has its radios and avionics off the air (UA33, Radio 0.366.0): nobody can reach the set to
/// reset it aloft, so it says only when it is back; a crew aboard switches it on again within the hour.
/// </summary>
public static class VehiclePulseLines
{
    public static string? Of(VehiclePawn vehicle) => RadioPulse.BackAt(vehicle) is { } until
        ? "PhobosRadioPulse_FlightTripped".Translate(System.Math.Max(0, until - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME")).Resolve()
        : null;
}
