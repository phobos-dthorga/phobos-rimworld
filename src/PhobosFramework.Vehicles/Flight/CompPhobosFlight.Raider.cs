using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Dispatches;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A raiders' aircraft (D'thorga Framework 0.157.0; docs/development/vehicle-flight-over-the-map.md, slice 6's raider half; the owner's answers
/// of 19 Nov 2026). It flies in, puts its raiders down by its plan's way, and leaves the way it came. Its orders are given here, inside the
/// flight, not through the player's buttons, so the player's refusals (fog, roofs it cannot see) are not its own. Shot down, what becomes of it
/// is decided by how it came down and who of its people can still act (Framework 0.947.0, AR47: <see cref="RaiderDownRule"/>); with its crew lost
/// on the ground its raiders wreck it.
/// </summary>
public partial class CompPhobosFlight
{
    const int RaiderThinkTicks = 30;
    /// <summary>Tries at a landing spot before it puts its people down the ropes where it is (authored).</summary>
    const int RaiderTries = 3;

    RaiderPlan? raider;

    /// <summary>Whether this is a raiders' aircraft on a raid: not to be claimed while it is.</summary>
    public bool IsRaider => raider != null;

    /// <summary>The spot a raiders' aircraft is making for, or stands on (Framework 0.174.0): where it lands, the point it hovers over for its
    /// ropes, or, on the ground, where it stands. Invalid for any other aircraft, or one with no spot yet.</summary>
    public IntVec3 RaidSpot
    {
        get
        {
            if (raider == null || !Vehicle.Spawned) return IntVec3.Invalid;
            if (!Airborne) return Vehicle.Position;
            if (landCell.IsValid) return landCell;
            return HasTarget ? new IntVec3(Mathf.FloorToInt(targetX), 0, Mathf.FloorToInt(targetZ)) : IntVec3.Invalid;
        }
    }

    void ExposeRaider() => Scribe_Deep.Look(ref raider, "PhobosFlight_Raider");

    /// <summary>Starts a raid: just come in over the edge (FlightArrival.EnterAt), it keeps that point to leave by and goes for its spot.</summary>
    /// <param name="home">The town that keeps it (FA46), or null.</param>
    public void BeginRaid(RaidLanding mode, Settlement? home = null)
    {
        raider = new RaiderPlan { mode = mode, stage = RaiderStage.Inbound, exitX = x, exitZ = z, home = home?.ID ?? -1 };
        Seen.Note("aircraft.raider", Vehicle, variant: "arrived");
        PlanApproach();
    }

    /// <summary>Sends it to its spot: to land there, or to hover over it for the ropes. Where none is found, the boldest way; then the ropes
    /// where it is.</summary>
    void PlanApproach()
    {
        VehiclePawn v = Vehicle;
        // Framework 0.174.0 (the audit of 19 Nov 2026, finding 6): the spots the raid's other aircraft already hold are left to them.
        List<IntVec3> taken = RaiderFlight.SpotsTaken(v);
        if (!RaiderFlight.FindZone(v, raider!.mode, out IntVec3 cell, out Rot4 rot, taken)
            && !RaiderFlight.FindZone(v, raider.mode = RaidLanding.Closest, out cell, out rot, taken)
            && !RaiderFlight.FindZone(v, raider.mode = RaidLanding.RopeClose, out cell, out rot, taken))
        {
            raider.tries = RaiderTries;
            return;
        }
        if (taken.Count > 0 && Seen.On) Seen.Note("aircraft.raid-spot-apart", v, taken.Count + " taken");
        // Framework 0.288.0: by parachute, a drop pass upwind of open ground beyond the turrets; it flies on out of the far edge.
        if (raider.mode == RaidLanding.Parachute)
        {
            BeginArrivalPass(cell, null, null, raid: true);
            Seen.Note("aircraft.raider", v, variant: "parachute");
            return;
        }
        if (raider.mode != RaidLanding.RopeClose) MakeFor(cell, rot);
        else
        {
            orbitX = orbitZ = float.NaN;
            NoLanding();
            Vector3 over = cell.ToVector3Shifted();
            (targetX, targetZ) = Clamped(over.x, over.z);
        }
        if (state is FlightState.Hover or FlightState.Orbit) state = FlightState.Moving;
    }

    /// <summary>On its way to land on this spot, facing this way.</summary>
    void MakeFor(IntVec3 cell, Rot4 rot)
    {
        orbitX = orbitZ = float.NaN;
        NoLanding();
        landCell = cell;
        landRot = rot;
        Vector3 c = Ext_Vehicles.TrueCenter(cell, new Rot8(rot), Vehicle.VehicleDef.Size, 0f);
        (targetX, targetZ) = (c.x, c.z);
        if (state is FlightState.Hover or FlightState.Orbit) state = FlightState.Moving;
    }

    /// <summary>Its raid, every half second: crew, then the stage it is at.</summary>
    void RaiderThink()
    {
        VehiclePawn v = Vehicle;
        RaiderPlan plan = raider!;
        if (plan.order > 0 && DeliveryThink(plan)) return;
        if (!v.HasEnoughOperators)
        {
            // Its crew cannot fly it: in the air it comes down (and is wrecked); on the ground its raiders wreck it.
            if (!Airborne) Scuttle();
            else if (state != FlightState.ComingDown) BeginFall("PhobosFlight_WhyCrewLost".Translate().Resolve());
            return;
        }
        if (plan.visit && VisitThink(plan)) return;
        switch (plan.stage)
        {
            case RaiderStage.Inbound when !Airborne:
                plan.stage = RaiderStage.Unloading;
                Seen.Note("aircraft.raider", v, variant: "landed");
                break;
            case RaiderStage.Inbound when state == FlightState.Hover && !HasTarget:
                if (!Riders().Any())
                {
                    Leave();
                }
                else if (plan.mode == RaidLanding.Parachute && Dropping)
                {
                    // Still letting its raiders go.
                }
                else if (plan.mode == RaidLanding.RopeClose || plan.mode == RaidLanding.Parachute || plan.tries >= RaiderTries)
                {
                    if (LandingCell().IsValid)
                    {
                        BeginLines(LineJob.RopeDown, null);
                        Seen.Note("aircraft.raider", v, variant: "roping");
                    }
                    else if (++plan.tries > RaiderTries + 2) Leave();
                    else PlanApproach();
                }
                else
                {
                    // Its landing spot was taken from under it: another.
                    plan.tries++;
                    PlanApproach();
                }
                break;
            case RaiderStage.Inbound when state == FlightState.Orbit && !landWaits:
                // Fault-read R1 (Framework 0.163.0): it cannot hover to put them down here; it goes back to the edge and they walk in from there.
                // (One circling until its turn on a strip still means to land.)
                Leave();
                break;
            case RaiderStage.Unloading:
                Unload();
                break;
            case RaiderStage.Leaving when state is FlightState.Hover or FlightState.Orbit:
                if (Mathf.Abs(x - plan.exitX) + Mathf.Abs(z - plan.exitZ) < 3f) Vanish();
                else
                {
                    (targetX, targetZ) = Clamped(plan.exitX, plan.exitZ);
                    state = FlightState.Moving;
                }
                break;
        }
    }

    /// <summary>On the ground: its raiders step out, two each half second; then it lifts off and leaves.</summary>
    void Unload()
    {
        VehiclePawn v = Vehicle;
        int out_ = 0;
        foreach (Pawn pawn in Riders().ToList())
        {
            v.DisembarkPawn(pawn);
            if (++out_ >= 2) return;
        }
        if (out_ > 0) return;
        BeginTakeOff();
        Leave();
    }

    /// <summary>Back to the edge it came over.</summary>
    void Leave()
    {
        RaiderPlan plan = raider!;
        plan.stage = RaiderStage.Leaving;
        NoLanding();
        (targetX, targetZ) = Clamped(plan.exitX, plan.exitZ);
        if (state is FlightState.Hover or FlightState.Orbit) state = FlightState.Moving;
    }

    /// <summary>Off the map at the edge: its crew, and anyone still aboard, go home with it.</summary>
    void Vanish()
    {
        VehiclePawn v = Vehicle;
        Map map = v.Map;
        Seen.Note("aircraft.raider", v, variant: "left");
        // Fault-read R2 (Framework 0.163.0): raiders still aboard (it gave up) are put down at the edge and stay in their raid, walking in as
        // the game's own walk-in does; only its crew goes home with it.
        IntVec3 edge = new Vector3(raider!.exitX, 0f, raider.exitZ).ToIntVec3().ClampInsideMap(map);
        DispatchVisit? visit = raider.visit ? DispatchVisits.In(v) : null;
        foreach (Pawn pawn in raider.visit ? StillToLand(visit) : Riders().ToList())
        {
            v.RemovePawn(pawn);
            GenSpawn.Spawn(pawn, CellFinder.RandomClosewalkCellNear(edge, map, 8), map);
            visit?.OutOnFoot();
        }
        foreach (Pawn pawn in v.AllPawnsAboard.ToList())
        {
            v.RemovePawn(pawn);
            if (!pawn.Dead && !pawn.Destroyed) Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Decide);
        }
        if (raider.order > 0) AircraftSales.WentBack(raider.order);
        raider = null;
        ResetToGround();
        StopTicking();
        v.Destroy(DestroyMode.Vanish);
    }

    /// <summary>
    /// It is lost to the town that keeps it (Framework 0.801.0; FA46): shot down, scuttled or destroyed, never when it goes home over the edge. Once:
    /// its home is forgotten after.
    /// </summary>
    void LostToHome()
    {
        if (raider is not { home: >= 0 } plan) return;
        int id = plan.home;
        plan.home = -1;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.ID != id) continue;
            MotorPools.Lost(town, Vehicle.def, "aircraft");
            return;
        }
    }

    /// <summary>
    /// It came to rest after an emergency, its parts already hurt (AR47; owner, 28 Dec 2026, by card): burnt out, broken, given up by friends or wrecked
    /// by those of its people still fit to, it is a hull; stopped whole with nobody fit to wreck it, it stands there for whoever claims it, its people
    /// laid on the ground beside it and its cargo aboard.
    /// </summary>
    void RaiderRests(IntVec3 cell, Rot4 rot, double share)
    {
        VehiclePawn v = Vehicle;
        PutDown(cell, rot);
        CrushPlants(v);
        LandingSurface.OnTouchDown(v, rolling: false);
        bool burning = Spill(v, share) > 0 || Phobos.Framework.Environment.AttachedFires.OnFire(v);
        bool holds = new FlightFitness(v).HoldsTogether;
        int fit = FitToWreckIt(v);
        (RaiderDown fate, RaiderDownWhy why) = RaiderDownRule.For(rests: true, burning, holds, v.Faction != null && v.Faction.HostileTo(Faction.OfPlayer), fit);
        if (Seen.Wants("aircraft.raider-down", v, fate + "-" + why))
        {
            Seen.Note("aircraft.raider-down", v, variant: fate + "-" + why, values: new List<KeyValuePair<string, double>>
            {
                new("burning", burning ? 1 : 0), new("holds", holds ? 1 : 0), new("fit", fit), new("airframe", v.GetStatValue(VehicleStatDefOf.BodyIntegrity)), new("parts", share),
            });
        }
        if (fate != RaiderDown.Prize)
        {
            Wreck(cell, null, why);
            return;
        }
        LostToHome();
        raider = null;
        downed = true;
        foreach (Pawn pawn in v.AllPawnsAboard.ToList()) v.DisembarkPawn(pawn);
        if (!WantsTicks) StopTicking();
        Messages.Message("PhobosFlight_MsgRaiderDownNobody".Translate(v.LabelShort.Named("VEHICLE"), (v.Faction?.Name ?? "").Named("FACTION")).Resolve(), v, MessageTypeDefOf.PositiveEvent);
    }

    /// <summary>How many of its own people, aboard or as near as would guard it from being claimed, are awake and can use their hands.</summary>
    static int FitToWreckIt(VehiclePawn v)
    {
        if (v.Faction is not { } theirs) return 0;
        bool Fit(Pawn pawn) => pawn is { Dead: false, Downed: false } && pawn is not VehiclePawn && pawn.Faction == theirs && pawn.RaceProps.ToolUser && pawn.Awake()
            && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);
        int fit = v.AllPawnsAboard.Count(Fit);
        float reach = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().claimGuardCells;
        foreach (Pawn pawn in v.Map.mapPawns.SpawnedPawnsInFaction(theirs))
        {
            if (pawn.Position.InHorDistOf(v.Position, reach) && Fit(pawn)) fit++;
        }
        return fit;
    }

    /// <summary>Its crew lost on the ground: its raiders wreck it rather than leave it to be taken. It leaves a hull, where hulls stay (AR47).</summary>
    void Scuttle()
    {
        VehiclePawn v = Vehicle;
        LostToHome();
        raider = null;
        Seen.Note("aircraft.raider", v, variant: "scuttled");
        bool hostile = v.Faction != null && v.Faction.HostileTo(Faction.OfPlayer);
        Messages.Message((hostile ? "PhobosFlight_MsgRaiderScuttled" : "PhobosFlight_MsgAllyAircraftWrecked").Translate(v.LabelShort.Named("VEHICLE"),
            (v.Faction?.Name ?? "").Named("FACTION")).Resolve(), new TargetInfo(v.Position, v.Map), hostile ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NegativeEvent);
        StopTicking();
        v.Destroy(DestroyMode.KillFinalize);
    }
}
