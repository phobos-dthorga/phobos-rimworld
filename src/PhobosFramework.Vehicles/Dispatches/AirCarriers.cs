using Phobos.Framework.Dispatches;
using RimWorld;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;
using Verse.AI.Group;

namespace Phobos.VehicleSystems;

/// <summary>
/// Somebody who comes in their faction's own helicopter (a carrier of Framework 0.454.0's dispatches; docs/development/faction-dispatches.md, FD10): it lands near the work, waits with its engines
/// running, and takes them home. One of ours that can set down on a spot, crewed by the faction's people.
/// </summary>
public sealed class DispatchCarrier_Aircraft : DispatchCarrier
{
    static IntVec2 Footprint(VehicleDef def)
    {
        int side = Mathf.Max(def.Size.x, def.Size.z);
        return new IntVec2(side, side);
    }

    // Empty: the next way is tried, and the player need not hear that a faction keeps no such aircraft, or that it is bigger than a shuttle.
    public override string? Refusal(Faction sender, DispatchPlace place) =>
        RaiderFlight.AircraftFor(sender, landing: true) is { } def && DispatchCarriers.LandingSpot(place, Footprint(def), CompPhobosFlight.VisitReachCells).IsValid ? null : "";

    public override bool Arrive(DispatchVisit visit, DispatchPlace place)
    {
        Faction sender = visit.Order.sender;
        if (RaiderFlight.AircraftFor(sender, landing: true) is not { } def || VehicleSpawner.GenerateVehicle(def, sender) is not { } vehicle) return false;
        if (vehicle.GetComp<CompPhobosFlight>() is { } flight)
        {
            RaiderFlight.FuelAndCrew(vehicle, sender, place.Map);
            Pawn visitor = visit.MakeVisitor(place.Map);
            if (vehicle.HasEnoughOperators && vehicle.TryAddPawn(visitor))
            {
                visit.ComesIn(vehicle, visitor);
                if (FlightArrival.EnterAt(vehicle, place.Map, Rand.Range(0f, 360f)))
                {
                    flight.BeginVisit(place.Near);
                    return true;
                }
                vehicle.RemovePawn(visitor);
            }
        }
        if (!vehicle.Destroyed) vehicle.Destroy();
        return false;
    }

    public override bool Board(DispatchVisit visit)
    {
        if (visit.Ride is not VehiclePawn { Spawned: true } vehicle || visit.Visitor is not { } visitor) return false;
        visitor.GetLord()?.Notify_PawnLost(visitor, PawnLostCondition.ExitedMap);
        // No seat left for them: they go as a shuttle's passenger does.
        if (!vehicle.TryAddPawn(visitor) && visitor.Spawned) visitor.ExitMap(allowedToJoinOrCreateCaravan: false, Rot4.Invalid);
        Leave(visit);
        return true;
    }

    public override void Leave(DispatchVisit visit) => (visit.Ride as VehiclePawn)?.GetComp<CompPhobosFlight>()?.EndVisit();
}

/// <summary>
/// People who meet a convoy on the road and work on it there (Framework 0.456.0; docs/development/faction-dispatches.md, FD12). There is no map, so nobody is seen: the convoy stands, its line
/// says what they do, and one task is done after another. Driving on ends it, with what is done left done.
/// </summary>
public sealed class DispatchCarrier_Road : DispatchCarrier
{
    public override bool Arrive(DispatchVisit visit, DispatchPlace place)
    {
        if (place.Road is not { } convoy) return false;
        if (convoy is VehicleCaravan { vehiclePather: { Moving: true } pather }) pather.StopDead();
        visit.OutOnRoad(convoy);
        return true;
    }

    public override bool Stands(DispatchVisit visit) => visit.Road is { } convoy && !VehicleMotion.Moving(convoy);

    public override void Worked(DispatchVisit visit) => (visit.Road as VehicleCaravan)?.RecacheVehicles();
}
