using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using Vehicles;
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
            if (pawn is VehiclePawn vehicle && Running(vehicle) && (vehicle.GetComp<CompRadio>() != null || VehicleHf.Carries(vehicle))) yield return vehicle;
        }
    }

    /// <summary>As the vehicle's own pulse judges it: the systems' engine state, or with none, whether it is drafted.</summary>
    static bool Running(VehiclePawn vehicle) => vehicle.GetComp<CompPhobosVehicleSystems>()?.EngineRunning ?? vehicle.ignition.Drafted;
}
