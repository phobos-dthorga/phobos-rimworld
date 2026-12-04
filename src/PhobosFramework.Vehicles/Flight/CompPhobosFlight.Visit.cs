using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Dispatches;
using Phobos.Framework.Rules;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>
/// An aircraft that brings somebody to work at a place (Framework 0.454.0; docs/development/faction-dispatches.md, FD10): a raiders' flight in all but its errand. It lands near, lets them out,
/// waits with its engines running and takes them home. Where it finds no ground it puts them down at the map's edge, and they walk.
/// </summary>
public partial class CompPhobosFlight
{
    /// <summary>How far from the work it lands, cells, as the helpers' shuttle does (authored).</summary>
    internal const float VisitReachCells = 20f;

    /// <summary>Just come in over the edge (FlightArrival.EnterAt), it makes for open ground near this cell.</summary>
    internal void BeginVisit(IntVec3 near)
    {
        raider = new RaiderPlan { visit = true, near = near, mode = RaidLanding.Closest, stage = RaiderStage.Inbound, exitX = x, exitZ = z };
        PlanVisitLanding();
    }

    /// <summary>The errand's own part of its thinking. False where it does as a raiders' aircraft does.</summary>
    bool VisitThink(RaiderPlan plan)
    {
        VehiclePawn v = Vehicle;
        switch (plan.stage)
        {
            case RaiderStage.Inbound when !Airborne:
                plan.stage = RaiderStage.Waiting;
                Seen.Note("aircraft.raider", v, variant: "visit-landed");
                DispatchVisit? visit = DispatchVisits.In(v);
                foreach (Pawn pawn in StillToLand(visit))
                {
                    v.DisembarkPawn(pawn);
                    visit!.Out();
                }
                return true;
            case RaiderStage.Inbound when state == FlightState.Hover && !HasTarget:
                if (++plan.tries > RaiderTries || !PlanVisitLanding()) Leave();
                return true;
            case RaiderStage.Waiting:
                // Nobody is out there any more.
                if (DispatchVisits.In(v) == null) EndVisit();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Whoever it brings who has not got out yet.</summary>
    List<Pawn> StillToLand(DispatchVisit? visit) =>
        visit is { stage: VisitStage.Coming, Visitor: { } visitor } && Vehicle.AllPawnsAboard.Contains(visitor) ? new List<Pawn> { visitor } : new List<Pawn>();

    /// <summary>The nearest spot its footprint takes, from which the work can be walked to.</summary>
    bool PlanVisitLanding()
    {
        VehiclePawn v = Vehicle;
        Map map = v.Map;
        IntVec3 near = raider!.near;
        Rot4 facing = FlightRules.Rot4For(heading);
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(near, VisitReachCells, useCenter: false))
        {
            if (!cell.InBounds(map) || FlightRules.SpotRefusal(v, cell, facing, forced: false, knowsGround: true) != null) continue;
            if (!map.reachability.CanReach(cell, near, PathEndMode.ClosestTouch, TraverseParms.For(TraverseMode.PassDoors))) continue;
            MakeFor(cell, facing);
            return true;
        }
        return false;
    }

    /// <summary>Off the ground and home, with whoever is aboard.</summary>
    internal void EndVisit()
    {
        if (raider is not { visit: true } plan || plan.stage == RaiderStage.Leaving) return;
        if (!Airborne) BeginTakeOff();
        Leave();
    }
}
