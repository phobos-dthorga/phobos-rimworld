using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using SmashTools;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A land vehicle of the player's with no brakes, rolling on past where it meant to stop (Framework 0.188.0;
/// docs/development/vehicle-emergent-play.md, EM29(b); the owner's choice of 20 Nov 2026: "it overruns and hits things"). Begun when
/// Vehicle Framework says the vehicle has arrived; it then moves on a cell at a time, straight ahead as it was travelling, for as many
/// cells as its speed and weight carry it (OverrunRule). People in its way are struck and it goes on; a wall, a solid piece of cover or
/// another vehicle stops it, with damage to both. The map's edge and ground it cannot stand on stop it quietly. Derived, never saved: a
/// game loaded while one rolls finds it stopped where it was. Other factions' vehicles never overrun: they run no stages.
/// </summary>
public sealed class BrakeOverrun
{
    /// <summary>Cover this solid or more stops a rolling vehicle; lower things are driven over. Authored.</summary>
    const float StoppingFill = 0.4f;

    readonly CompPhobosVehicleSystems comp;
    readonly IntVec3 step;
    readonly double cellsPerSecond, kilograms;
    int left, wait;
    bool struck;

    BrakeOverrun(CompPhobosVehicleSystems comp, IntVec3 step, double cellsPerSecond, double kilograms, int cells)
    {
        this.comp = comp;
        this.step = step;
        this.cellsPerSecond = cellsPerSecond;
        this.kilograms = kilograms;
        left = cells;
        wait = OverrunRule.TicksPerCell(cellsPerSecond);
    }

    /// <summary>Vehicle Framework says this vehicle has arrived, facing as it travelled: with no brakes, it starts to roll on.</summary>
    public static void OnArrived(VehiclePawn vehicle, Rot4 travelling)
    {
        if (!vehicle.Spawned || vehicle.Faction != Faction.OfPlayer || vehicle.VehicleDef.type != VehicleType.Land || OnMapFlight.Airborne(vehicle)) return;
        if (CompPhobosVehicleSystems.Of(vehicle) is not { Usable: true } comp || comp.Overrun != null || !comp.NoBrakes()) return;
        double speed = vehicle.GetStatValue(VehicleStatDefOf.MoveSpeed) * comp.SpeedCap;
        double kilograms = CompPhobosSling.LoadKilograms(vehicle);
        int cells = OverrunRule.Cells(speed, kilograms);
        if (cells <= 0) return;
        comp.Overrun = new BrakeOverrun(comp, travelling.FacingCell, speed, kilograms, cells);
        Messages.Message("PhobosVehicleSystems_OverrunStart".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), vehicle, MessageTypeDefOf.ThreatSmall, historical: false);
    }

    /// <summary>Each tick while it rolls: every so often it moves on one cell, or stops against what is in the way.</summary>
    public void Tick()
    {
        VehiclePawn vehicle = comp.Vehicle;
        // An order to move again, or leaving the map, ends it: the driver has it going somewhere.
        if (!vehicle.Spawned || vehicle.Destroyed || vehicle.vehiclePather is { Moving: true })
        {
            comp.Overrun = null;
            return;
        }
        if (--wait > 0) return;
        wait = OverrunRule.TicksPerCell(cellsPerSecond);
        Map map = vehicle.Map;
        IntVec3 cell = vehicle.Position + step;
        CellRect next = vehicle.VehicleRect(cell, vehicle.Rotation);
        if (!next.InBounds(map))
        {
            End();
            return;
        }
        if (Blocker(vehicle, next, map) is { } blocker)
        {
            Strike(vehicle, blocker);
            End();
            return;
        }
        foreach (IntVec3 c in next)
        {
            if (c.Walkable(map)) continue;
            End();
            return;
        }
        foreach (Pawn pawn in InTheWay(next, map)) Strike(vehicle, pawn);
        if (vehicle.Destroyed || !vehicle.Spawned)
        {
            comp.Overrun = null;
            return;
        }
        VehicleShift.MoveOneCell(vehicle, cell);
        if (--left <= 0) End();
    }

    /// <summary>What stops it dead in these cells: another vehicle, or a wall or solid piece of cover. The vehicles that move with it, if any, never do. A
    /// slide across a ship's deck asks this too (<see cref="DeckSlides"/>).</summary>
    internal static Thing? Blocker(VehiclePawn vehicle, CellRect cells, Map map, ICollection<VehiclePawn>? movingToo = null)
    {
        foreach (IntVec3 c in cells)
        {
            List<Thing> things = c.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is VehiclePawn other && other != vehicle && movingToo?.Contains(other) != true) return other;
            }
            if (c.GetEdifice(map) is { } edifice && (edifice.def.passability == Traversability.Impassable || edifice.def.fillPercent >= StoppingFill)) return edifice;
        }
        return null;
    }

    /// <summary>People and animals standing in these cells, not aboard anything.</summary>
    internal static List<Pawn> InTheWay(CellRect cells, Map map)
    {
        var found = new List<Pawn>();
        foreach (IntVec3 c in cells)
        {
            List<Thing> things = c.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Pawn pawn && pawn is not VehiclePawn && !pawn.Dead && !found.Contains(pawn)) found.Add(pawn);
            }
        }
        return found;
    }

    void Strike(VehiclePawn vehicle, Thing hit)
    {
        struck = true;
        float damage = (float)OverrunRule.ImpactDamage(cellsPerSecond, kilograms);
        string name = hit.LabelShort;
        if (!hit.Destroyed) hit.TakeDamage(new DamageInfo(DamageDefOf.Blunt, damage, instigator: vehicle));
        HurtFront(vehicle, step, damage);
        Messages.Message("PhobosVehicleSystems_OverrunStruck".Translate(vehicle.LabelShort.Named("VEHICLE"), name.Named("THING")).Resolve(),
            new LookTargets(vehicle), MessageTypeDefOf.NegativeEvent);
        VehicleStory.Log(comp, VehicleStoryDefOf.PhobosLog_Struck, subject: name);
        if (Seen.Wants("vehicles.brake-overrun", vehicle, "struck")) Seen.Note("vehicles.brake-overrun", vehicle, name, "struck");
    }

    /// <summary>The vehicle takes half the blow itself, on the end that struck: the cell of its body furthest ahead.</summary>
    internal static void HurtFront(VehiclePawn vehicle, IntVec3 step, float damage)
    {
        if (vehicle.Destroyed) return;
        CellRect body = vehicle.OccupiedRect();
        var front = new IntVec2(step.x * (body.Width - 1) / 2, step.z * (body.Height - 1) / 2);
        vehicle.TakeDamage(new DamageInfo(DamageDefOf.Blunt, damage * 0.5f), front);
    }

    void End()
    {
        comp.Overrun = null;
        if (struck) return;
        VehicleStory.Log(comp, VehicleStoryDefOf.PhobosLog_RanOn);
        Seen.Note("vehicles.brake-overrun", comp.Vehicle, variant: "rolled");
    }
}

/// <summary>
/// The one place that moves a standing vehicle to other cells without its own driving: a towed one, one the winch drags, one that rolls on
/// without brakes, one pushed into a bay (Framework 0.188.0; every such move since 0.904.0, docs/development/vehicle-low-loader.md, LL19).
/// Each move gives Vehicle Framework's own "this vehicle was moved" notice, so other mods that follow a vehicle hear of it (the owner's
/// answer of 18 Dec 2026). A code guard refuses a vehicle moved by hand elsewhere.
/// </summary>
public static class VehicleShift
{
    /// <summary>Moves a parked vehicle a cell, taking up the pipes it laid where it stood. With <paramref name="glide"/> its picture slides
    /// to the new cell; without, it is there at once.</summary>
    public static void MoveOneCell(VehiclePawn vehicle, IntVec3 cell, bool glide = true)
    {
        Hitches.TakeUpPipes(vehicle);
        Place(vehicle, cell, vehicle.Rotation, turnFirst: false, glide);
    }

    /// <summary>
    /// Stands a vehicle on these cells, facing this way, and tells Vehicle Framework and the map. The caller has found the cells clear.
    /// <paramref name="turnFirst"/> says which of the turn and the move comes first: the game moves the footprint at each, and the step
    /// between must stand on the map too.
    /// </summary>
    public static void Place(VehiclePawn vehicle, IntVec3 cell, Rot4 rotation, bool turnFirst, bool glide)
    {
        Map map = vehicle.Map;
        CellRect before = vehicle.OccupiedRect();
        // Vehicle Framework's own patches on Position and Rotation reclaim the cells and its regions.
        if (turnFirst) Turn(vehicle, rotation);
        vehicle.Position = cell;
        if (!turnFirst) Turn(vehicle, rotation);
        Tell(vehicle, glide);
        foreach (IntVec3 c in before.Cells.Concat(vehicle.VehicleRect(cell, rotation).Cells).Distinct())
        {
            if (c.InBounds(map)) map.pathing.RecalculatePerceivedPathCostAt(c);
        }
    }

    static void Turn(VehiclePawn vehicle, Rot4 rotation)
    {
        if (vehicle.Rotation != rotation) vehicle.Rotation = rotation;
    }

    /// <summary>
    /// Vehicle Framework's notice that a vehicle was moved. It stops the vehicle's own driving and forgets the cell it was heading for, or
    /// it would turn back to face that cell at the next load. Its job goes on: whoever moves it knows what it is doing. With
    /// <paramref name="glide"/> the picture keeps sliding from where it was drawn; without, it is drawn on its new cells at once.
    /// </summary>
    static void Tell(VehiclePawn vehicle, bool glide)
    {
        vehicle.Notify_Teleported(endCurrentJob: false, resetTweenedPos: !glide);
        string how = glide ? "glide" : "jump";
        if (Seen.Wants("vehicles.moved-notice", vehicle, how)) Seen.Note("vehicles.moved-notice", vehicle, vehicle.def.defName, how);
    }
}

/// <summary>Vehicle Framework's arrival starts a brakeless vehicle rolling on (Framework 0.188.0, EM29(b)). The prefix only notes which
/// way it was travelling, before the arrival turns it to face as ordered; neither skips nor changes the arrival.</summary>
[HarmonyPatch(typeof(VehiclePathFollower), "PatherArrived")]
public static class BrakeOverrunOnArrival
{
    public static void Prefix(VehiclePawn ___vehicle, out Rot4 __state) => __state = ___vehicle != null ? ___vehicle.Rotation : Rot4.North;

    public static void Postfix(VehiclePawn ___vehicle, Rot4 __state)
    {
        if (___vehicle != null) BrakeOverrun.OnArrived(___vehicle, __state);
    }
}
