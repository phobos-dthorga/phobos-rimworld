using System.Collections.Generic;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using DigLists = Phobos.Framework.Machines.Digging;

namespace Phobos.VehicleSystems;

/// <summary>
/// What a dig run may work, and the work of job 3 (Framework 0.813.0, slice F3; docs/development/vehicle-excavator.md, "3. Demolish and clear"):
/// buildings marked to deconstruct come down as the game's own deconstruction makes them (its work, its refunds, its records); floors marked for
/// removal come up as the game's own removal does; loose rock lying in reach is lifted into a truck beside it (the owner's card fossor-loose-rock);
/// and, with a quick coupler and a tool rack, the run changes to the racked tool an order wants.
/// </summary>
public partial class CompPhobosDigRun
{
    // ---- What it may dig ----

    /// <summary>Whether this is a dug order it may work now: the player's frame or blueprint of a dug thing, with nothing left to bring.</summary>
    static bool DugOrder(Thing thing)
    {
        if (thing.Destroyed || !thing.Spawned || thing.Faction != Faction.OfPlayer || thing.IsForbidden(Faction.OfPlayer)) return false;
        if (thing is Frame frame) return DigLists.IsDug(frame.def.entityDefToBuild) && frame.IsCompleted();
        if (thing is Blueprint_Build blueprint) return DigLists.IsDug(blueprint.def.entityDefToBuild) && blueprint.TotalMaterialCost().Count == 0;
        return false;
    }

    /// <summary>Whether a rock is marked with the game's Mine or Mine Vein order.</summary>
    static bool Marked(Mineable rock)
    {
        if (rock.Destroyed || !rock.Spawned) return false;
        DesignationManager marks = rock.Map.designationManager;
        return marks.DesignationAt(rock.Position, DesignationDefOf.Mine) != null || marks.DesignationAt(rock.Position, DesignationDefOf.MineVein) != null;
    }

    /// <summary>Whether a building is marked to deconstruct and the player may take it down, as the game's own job asks (JobDriver_Deconstruct):
    /// not forbidden, ours or nobody's, and no fuse burning. A vehicle is a pawn, never one of these.</summary>
    bool Demolishable(Thing thing)
    {
        if (thing is not Building building || building.Destroyed || !building.Spawned) return false;
        if (building.Map.designationManager.DesignationOn(building, DesignationDefOf.Deconstruct) == null) return false;
        if (building.IsForbidden(Faction.OfPlayer) || !building.DeconstructibleBy(Faction.OfPlayer)) return false;
        return !(building.TryGetComp<CompExplosive>(out CompExplosive fuse) && fuse.wickStarted);
    }

    /// <summary>Whether a floor cell is still marked for removal and has a floor to take up.</summary>
    static bool FloorMarked(Map map, IntVec3 cell) =>
        cell.InBounds(map) && map.designationManager.DesignationAt(cell, DesignationDefOf.RemoveFloor) != null && map.terrainGrid.CanRemoveTopLayerAt(cell);

    /// <summary>Whether a loose thing may be lifted into a truck now: its tool gathers it, it lies outside storage, not forbidden, and nobody
    /// is on their way to haul it.</summary>
    bool Loose(Thing thing, PhobosToolExtension figures)
    {
        if (thing.Destroyed || !thing.Spawned || thing.def.category != ThingCategory.Item || !thing.def.EverHaulable) return false;
        if (!figures.Gathers(thing.def) || thing.IsForbidden(Faction.OfPlayer) || thing.IsInValidStorage()) return false;
        return !thing.Map.reservationManager.IsReservedByAnyoneOf(thing, Faction.OfPlayer);
    }

    /// <summary>Whether an order is still there to work.</summary>
    bool StillWanted(DigOrder order, PhobosToolExtension? figures) => order.Work switch
    {
        ToolWork.Dug => order.Thing != null && DugOrder(order.Thing),
        ToolWork.Rock => order.Thing is Mineable rock && Marked(rock),
        ToolWork.Demolish => order.Thing != null && Demolishable(order.Thing),
        ToolWork.Floor => FloorMarked(Vehicle.Map, order.Cell),
        ToolWork.Gather => order.Thing != null && figures != null && Loose(order.Thing, figures),
        _ => false,
    };

    /// <summary>Every marked order on the map it may work, from the game's own lists of frames, blueprints and marks.</summary>
    IEnumerable<DigOrder> Orders(Map map)
    {
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame))
        {
            if (DugOrder(thing)) yield return DigOrder.Of(thing, ToolWork.Dug);
        }
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint))
        {
            if (DugOrder(thing)) yield return DigOrder.Of(thing, ToolWork.Dug);
        }
        foreach (Thing rock in MarkedRock(map, DesignationDefOf.Mine)) yield return DigOrder.Of(rock, ToolWork.Rock);
        foreach (Thing rock in MarkedRock(map, DesignationDefOf.MineVein)) yield return DigOrder.Of(rock, ToolWork.Rock);
        foreach (Designation mark in map.designationManager.SpawnedDesignationsOfDef(DesignationDefOf.Deconstruct))
        {
            if (mark.target.Thing is { } thing && Demolishable(thing)) yield return DigOrder.Of(thing, ToolWork.Demolish);
        }
        foreach (Designation mark in map.designationManager.SpawnedDesignationsOfDef(DesignationDefOf.RemoveFloor))
        {
            if (FloorMarked(map, mark.target.Cell)) yield return DigOrder.FloorAt(mark.target.Cell);
        }
    }

    static IEnumerable<Thing> MarkedRock(Map map, DesignationDef mark)
    {
        foreach (Designation designation in map.designationManager.SpawnedDesignationsOfDef(mark))
        {
            if (designation.target.Cell.GetFirstMineable(map) is { Spawned: true } rock) yield return rock;
        }
    }

    /// <summary>The kind of ground an order is: a rock face by its rock, a building as built walls, a floor by its own terrain, a dug order or a
    /// loose thing by the terrain under it.</summary>
    PhobosGroundKindDef? GroundOf(DigOrder order) => order.Work switch
    {
        ToolWork.Rock => DigLists.KindOfMineable(order.Thing?.def),
        ToolWork.Demolish => DigLists.KindOfBuilding(order.Thing?.def),
        ToolWork.Floor => DigLists.KindOfFloor(Vehicle.Map.terrainGrid.TerrainAt(order.Cell)),
        _ => DigLists.KindAt(order.Position, Vehicle.Map),
    };

    /// <summary>Whether a tool works this order at all: the kind of order is one it works, and it has a rate on its ground (or, to gather, it
    /// lifts that kind of thing).</summary>
    bool ToolWorks(PhobosToolExtension figures, DigOrder order)
    {
        if (!figures.Works(order.Work)) return false;
        if (order.Work == ToolWork.Gather) return order.Thing != null && figures.Gathers(order.Thing.def);
        return figures.RateOn(GroundOf(order)) > 0f;
    }

    /// <summary>How fast a tool works an order, to choose between tools: its rate on the ground, or for gathering how many grabs it makes a
    /// bucket's time.</summary>
    float RateFor(PhobosToolExtension figures, DigOrder order)
    {
        if (!ToolWorks(figures, order)) return 0f;
        return order.Work == ToolWork.Gather ? 120f / Mathf.Max(1, figures.gatherTicks) : figures.RateOn(GroundOf(order));
    }

    /// <summary>The cell of a thing nearest a point: where the bucket goes in.</summary>
    static IntVec3 NearestCell(Thing thing, Vector3 from) => Nearest(thing.OccupiedRect(), thing.Position, from);

    static IntVec3 NearestCell(DigOrder order, Vector3 from) => order.Thing != null ? NearestCell(order.Thing, from) : order.Cell;

    static IntVec3 Nearest(CellRect rect, IntVec3 fallback, Vector3 from)
    {
        IntVec3 best = fallback;
        float bestDistance = float.MaxValue;
        foreach (IntVec3 cell in rect)
        {
            float dx = cell.x + 0.5f - from.x, dz = cell.z + 0.5f - from.z;
            float d = dx * dx + dz * dz;
            if (d < bestDistance)
            {
                bestDistance = d;
                best = cell;
            }
        }
        return best;
    }

    // ---- Loose rock in reach (the owner's card fossor-loose-rock) ----

    /// <summary>The loose thing in reach its tool gathers, nearest the way the house points, while a truck in reach has room for it; none
    /// otherwise. A look round the arm's reach only, never the whole map.</summary>
    DigOrder GatherInReach(CompPhobosToolArm arm, PhobosToolExtension figures)
    {
        if (!Vehicle.Spawned || !figures.Works(ToolWork.Gather) || TruckInReach(arm, out _) == null) return DigOrder.None;
        Vector3 pivot = arm.Pivot;
        Thing? best = null;
        double bestTurn = double.MaxValue;
        foreach (Thing thing in GenRadial.RadialDistinctThingsAround(pivot.ToIntVec3(), Vehicle.Map, arm.Reach + 1f, useCenter: true))
        {
            if (outOfReach.Contains(thing.thingIDNumber) || !arm.Reaches(thing.Position, pivot) || !Loose(thing, figures)) continue;
            double turn = System.Math.Abs(DigRule.Difference(arm.Heading, DigRule.Heading(thing.Position.x + 0.5f - pivot.x, thing.Position.z + 0.5f - pivot.z)));
            if (turn < bestTurn)
            {
                bestTurn = turn;
                best = thing;
            }
        }
        return best != null ? DigOrder.Of(best, ToolWork.Gather) : DigOrder.None;
    }

    /// <summary>One look at a loose thing in the grab: once the tool has held it its grab time (a bucket's scoop, a grapple's jaws), it is
    /// lifted for the truck in reach, as a bucketful from a face is.</summary>
    void Grab(Pawn driver, Thing loose, CompPhobosToolArm arm, PhobosToolExtension figures, double power)
    {
        if (power <= 0) return;
        lastDugTick = Find.TickManager.TicksGame;
        orderWorkDone += (float)(Props.digTicks * System.Math.Min(1, power));
        VehicleWorkSounds.Loop(Vehicle, "Dig", true);
        if (orderWorkDone < figures.gatherTicks) return;
        arm.Wear(figures.gatherTicks / (double)GenDate.TicksPerHour, 1, groundNow);
        bucket.Add((loose, loose.stackCount));
        Current = DigOrder.None;
        AimAtTruck();
        if (!bucketCell.IsValid) outOfReach.Add(loose.thingIDNumber);
        if (Seen.Wants("vehicles.loose-gathered", Vehicle, loose.def.defName))
        {
            Seen.Note("vehicles.loose-gathered", Vehicle, loose.def.defName, variant: figures.purpose.ToString(),
                values: new List<KeyValuePair<string, double>> { new("kg", loose.stackCount * loose.GetStatValue(StatDefOf.Mass)), new("grabTicks", figures.gatherTicks) });
        }
    }

    /// <summary>What a bucketful could not lift (too far out to the truck): passed over this run, so the house does not swing back for it.</summary>
    void PassBucket()
    {
        foreach ((Thing thing, int _) in bucket) outOfReach.Add(thing.thingIDNumber);
    }

    // ---- Demolishing (job 3) ----

    /// <summary>The work a building takes to come down: the game's own figure for deconstructing it.</summary>
    static double DemolishWork(Building building) => DigRule.DeconstructWork(building.GetStatValue(StatDefOf.WorkToBuild));

    /// <summary>
    /// One look at a building marked to deconstruct: a builder's work a tick at the tool's rate on built walls, the driver's construction pace, its
    /// power and sharpness. Once the game's own work is done it comes down as the game's deconstruction does: the owner told, destroyed for its
    /// refunds, counted to the driver, its marks taken off; then what fell is lifted for the truck in reach, if the tool keeps what it digs.
    /// </summary>
    void Demolish(Pawn driver, Building building, CompPhobosToolArm arm, PhobosToolExtension figures, float rate, bool grade, double power)
    {
        double pace = DigRule.DriverPace(driver.GetStatValue(StatDefOf.ConstructionSpeed), grade);
        double work = DigRule.Work(Props.digTicks, rate, pace, power, arm.Sharpness);
        if (work <= 0) return;
        lastDugTick = Find.TickManager.TicksGame;
        arm.Wear(Props.digTicks / (double)GenDate.TicksPerHour, pace * power, groundNow);
        // The game's own: a builder learns construction taking down what had a cost.
        if (building.def.CostListAdjusted(building.Stuff).Count > 0) driver.skills?.Learn(SkillDefOf.Construction, 0.25f * Props.digTicks);
        VehicleWorkSounds.Loop(Vehicle, "Dig", true);
        orderWorkDone += (float)work;
        workDone += (float)work;
        if (orderWorkDone < DemolishWork(building)) return;
        Map map = building.Map;
        CellRect cells = building.OccupiedRect();
        ThingDef def = building.def;
        Dictionary<Thing, int>? before = figures.loadsWhatItDigs ? StacksNear(map, cells) : null;
        building.Faction?.Notify_BuildingRemoved(building, driver);
        building.Destroy(DestroyMode.Deconstruct);
        driver.records.Increment(RecordDefOf.ThingsDeconstructed);
        map.designationManager.RemoveAllDesignationsOn(building);
        finished++;
        Current = DigOrder.None;
        int fell = before != null ? LiftWhatFell(map, cells, before) : 0;
        if (Seen.Wants("vehicles.demolished", Vehicle, def.defName))
        {
            Seen.Note("vehicles.demolished", Vehicle, def.defName, variant: figures.purpose.ToString(),
                values: new List<KeyValuePair<string, double>> { new("refunds", fell), new("rate", rate) });
        }
    }

    /// <summary>
    /// One look at a floor marked for removal: the game's 200 work, at the tool's rate on the floor's ground. Once done it comes up as the game's
    /// own removal does (JobDriver_RemoveFloor): a temporary floor taken off, or the top layer with its leavings, the filth, snow and sand cleared
    /// and the mark taken off; then what it left is lifted for the truck in reach, if the tool keeps what it digs.
    /// </summary>
    void TearUpFloor(Pawn driver, IntVec3 cell, CompPhobosToolArm arm, PhobosToolExtension figures, float rate, bool grade, double power)
    {
        double pace = DigRule.DriverPace(driver.GetStatValue(StatDefOf.ConstructionSpeed), grade);
        double work = DigRule.Work(Props.digTicks, rate, pace, power, arm.Sharpness);
        if (work <= 0) return;
        lastDugTick = Find.TickManager.TicksGame;
        arm.Wear(Props.digTicks / (double)GenDate.TicksPerHour, pace * power, groundNow);
        driver.skills?.Learn(SkillDefOf.Construction, 0.1f * Props.digTicks);
        VehicleWorkSounds.Loop(Vehicle, "Dig", true);
        orderWorkDone += (float)work;
        workDone += (float)work;
        if (orderWorkDone < DigRule.FloorRemovalWork) return;
        Map map = Vehicle.Map;
        TerrainDef? floor = map.terrainGrid.TerrainAt(cell);
        Dictionary<Thing, int>? before = figures.loadsWhatItDigs ? StacksNear(map, CellRect.SingleCell(cell)) : null;
        map.snowGrid.SetDepth(cell, 0f);
        map.sandGrid?.SetDepth(cell, 0f);
        if (map.terrainGrid.CanRemoveTopLayerAt(cell))
        {
            TerrainDef temporary = map.terrainGrid.TempTerrainAt(cell);
            if (temporary != null && temporary.Removable) map.terrainGrid.RemoveTempTerrain(cell);
            else map.terrainGrid.RemoveTopLayer(cell);
            FilthMaker.RemoveAllFilth(cell, map);
        }
        map.designationManager.DesignationAt(cell, DesignationDefOf.RemoveFloor)?.Delete();
        finished++;
        Current = DigOrder.None;
        int fell = before != null ? LiftWhatFell(map, CellRect.SingleCell(cell), before) : 0;
        if (Seen.Wants("vehicles.floor-removed", Vehicle, floor?.defName ?? ""))
        {
            Seen.Note("vehicles.floor-removed", Vehicle, floor?.defName ?? "", variant: figures.purpose.ToString(),
                values: new List<KeyValuePair<string, double>> { new("leavings", fell), new("rate", rate) });
        }
    }

    // ---- Choosing a racked tool (the quick coupler and the tool rack) ----

    /// <summary>With the tool on the arm finding nothing to do, changes to a racked tool that has: in reach of where it stands, or anywhere
    /// marked. True while a change is under way.</summary>
    bool ChangeToRackedToolFor(CompPhobosToolArm arm, bool inReachOnly)
    {
        if (!arm.HasQuickCoupler || arm.RackTools.Count == 0) return false;
        foreach (Thing racked in arm.RackTools)
        {
            if (racked.def.GetModExtension<PhobosToolExtension>() is not { } figures || racked.HitPoints <= 0 || !figures.WorksAnything) continue;
            if (figures.powered && !arm.HasAuxiliary) continue;
            bool has = inReachOnly
                ? NextInReach(arm, figures).IsValid
                : GatherInReach(arm, figures).IsValid || HasOrderFor(figures);
            if (!has) continue;
            return OrderChange(arm, racked, inReachOnly ? "in-reach" : "anywhere");
        }
        return false;
    }

    bool HasOrderFor(PhobosToolExtension figures)
    {
        foreach (DigOrder order in Orders(Vehicle.Map))
        {
            if (!Passed(order) && ToolWorks(figures, order)) return true;
        }
        return false;
    }

    /// <summary>Changes to a racked tool that works the order in hand and the arm's cannot, or at least twice as fast (DigRule.BetterTool). True
    /// while a change is under way.</summary>
    bool ChangeToBetterTool(CompPhobosToolArm arm, PhobosToolExtension figures, DigOrder order)
    {
        if (!arm.HasQuickCoupler || arm.RackTools.Count == 0) return false;
        float now = RateFor(figures, order);
        Thing? best = null;
        float bestRate = now;
        foreach (Thing racked in arm.RackTools)
        {
            if (racked.def.GetModExtension<PhobosToolExtension>() is not { } other || racked.HitPoints <= 0) continue;
            if (other.powered && !arm.HasAuxiliary) continue;
            float rate = RateFor(other, order);
            if (rate > bestRate && DigRule.BetterTool(now, rate))
            {
                best = racked;
                bestRate = rate;
            }
        }
        return best != null && OrderChange(arm, best, order.Work.ToString());
    }

    bool OrderChange(CompPhobosToolArm arm, Thing racked, string why)
    {
        arm.OrderSwap(racked);
        if (!arm.QuickSwapPossible)
        {
            arm.OrderSwap(null);
            return false;
        }
        phase = DigPhase.Digging;
        if (Seen.Wants("vehicles.dig-tool-chosen", Vehicle, racked.def.defName))
            Seen.Note("vehicles.dig-tool-chosen", Vehicle, racked.def.defName, variant: why);
        return true;
    }
}
