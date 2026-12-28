using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Upgrades;
using Phobos.Framework.Vehicles.Rules;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// "Built in a dock, by this staged build" (YD34 of docs/development/strategic-submarine-yard.md, Framework 0.945.0): on a ship's VehicleDef. A dock's
/// gate then offers to lay her down, and her frame gives way to her once its stages stand. A vehicle without it is built as Vehicle Framework builds
/// any, from its blueprint. The guide is docs/modding/ships-in-a-dock.md.
/// </summary>
public class PhobosDockBuiltExtension : DefModExtension
{
    /// <summary>The frame she is built as, stage by stage: a ThingDef with <see cref="PhobosStagedBuildExtension"/>, of her own size. A frame builds one ship.</summary>
    public ThingDef? frame;
    /// <summary>The dock gates she may be laid down at; none for any dock that takes a hull of her size.</summary>
    public List<ThingDef> docks = new();
}

/// <summary>A ship a dock can build, as her Defs say.</summary>
public sealed record DockShip(VehicleDef Ship, ThingDef Frame, IReadOnlyList<ThingDef> Docks)
{
    public int Beam => Ship.size.x;
    public int Length => Ship.size.z;
    /// <summary>Whether her Def lets her be laid down at this gate.</summary>
    public bool BuiltAt(ThingDef gate) => Docks.Count == 0 || Docks.Contains(gate);
}

/// <summary>
/// The ships a dock can build, read once at start-up from the Defs of every mod, and what is wrong with those Defs (Framework 0.945.0). A dock, a frame
/// and a ship each name the others, so none of them can check the whole by itself; <see cref="DockContractRule"/> says what is wrong, and it is logged here
/// as the game logs a config error, but always, not only with dev mode on: a ship no dock offers has no other way to say why.
/// <para>What a Def may leave out is filled in: what its frame becomes, and how many stages come before and after.</para>
/// <para>Cost: once at start-up; a look over every ThingDef.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class DockContract
{
    static readonly List<DockShip> ships = new();

    /// <summary>Every ship a dock can build, in the order their mods load. One whose Defs would go wrong is left out, with the reason in the log.</summary>
    public static IReadOnlyList<DockShip> Ships => ships;

    static DockContract()
    {
        try { Read(); }
        catch (Exception error) { VehicleSystemsMod.Logger.Error("The ships built in docks could not be read", error); }
    }

    static void Read()
    {
        List<ThingDef> things = DefDatabase<ThingDef>.AllDefsListForReading;
        var docks = new Dictionary<ThingDef, DockDef>();
        foreach (ThingDef gate in things)
        {
            if (gate.GetModExtension<PhobosDryDockExtension>() is not { } shape) continue;
            docks[gate] = Read(gate, shape);
            foreach (DockFault fault in DockContractRule.Of(docks[gate])) Say(gate, fault);
        }
        var named = new HashSet<ThingDef>();
        foreach (VehicleDef ship in DefDatabase<VehicleDef>.AllDefsListForReading)
        {
            if (ship.GetModExtension<PhobosDockBuiltExtension>() is not { } built) continue;
            if (built.frame != null) named.Add(built.frame);
            List<DockDef> takes = (built.docks.Count == 0 ? docks.Keys : built.docks.Where(docks.ContainsKey)).Select(gate => docks[gate]).ToList();
            List<DockFault> faults = DockContractRule.Of(Read(ship, built, docks), takes);
            foreach (DockFault fault in faults) Say(ship, fault);
            if (ship.GetCompProperties<CompProperties_PhobosHullYard>() is { } yard) SayAlways(ship, yard.ConfigErrors(ship));
            if (built.frame == null || faults.Exists(static fault => fault.Stops)) continue;
            FillIn(ship, built.frame);
            ships.Add(new DockShip(ship, built.frame, built.docks));
        }
        foreach (ThingDef frame in things)
        {
            if (frame.GetModExtension<PhobosStagedBuildExtension>() is not { } stages) continue;
            if (Count<PhobosStagedBuildExtension>(frame) > 1) Say(frame, DockContractRule.Twice(nameof(PhobosStagedBuildExtension)));
            SayAlways(frame, stages.ConfigErrors());
            if (!named.Contains(frame) && !frame.BuildableByPlayer && PhobosStagedBuildExtension.IsFrame(frame)
                && stages.becomes is VehicleDef becomes)
                Say(frame, DockContractRule.Unclaimed(becomes.defName));
        }
        VehicleSystemsMod.Logger.Debug($"Ships built in docks: {ships.Count}, at {docks.Count} kinds of dock.");
    }

    static void Say(Def def, DockFault fault)
    {
        if (!def.ignoreConfigErrors) Log.Error("Config error in " + def.defName + ": " + fault.Text);
    }

    /// <summary>A Def's own checks, which the game makes only with dev mode on: said here with it off, so that a stage with no goods is never silent.</summary>
    static void SayAlways(Def def, IEnumerable<string> errors)
    {
        if (Prefs.DevMode) return;
        foreach (string error in errors) Say(def, new DockFault(error));
    }

    /// <summary>How many extensions of one kind a Def has: its parent's comes first, and only the first is read.</summary>
    static int Count<T>(Def def) where T : DefModExtension => def.modExtensions?.Count(static one => one is T) ?? 0;

    /// <summary>What the Defs left out: her frame becomes her, and the player's count of stages runs through both.</summary>
    static void FillIn(VehicleDef ship, ThingDef frame)
    {
        PhobosStagedBuildExtension stages = frame.GetModExtension<PhobosStagedBuildExtension>();
        stages.becomes ??= ship;
        if (ship.GetCompProperties<CompProperties_PhobosHullYard>() is not { } yard) return;
        if (stages.stagesAfter == 0) stages.stagesAfter = yard.stages.Count;
        if (yard.stagesBefore == 0) yard.stagesBefore = stages.stages.Count;
    }

    static DockDef Read(ThingDef gate, PhobosDryDockExtension shape) => new(
        gate.defName,
        HasComp: gate.GetCompProperties<CompProperties_PhobosDryDock>() != null,
        TicksRarely: gate.tickerType == TickerType.Rare,
        HasFloor: shape.floorTerrain != null,
        Water: shape.waterTerrain?.defName,
        WaterTemporary: shape.waterTerrain?.temporary == true,
        WaterSailed: shape.waterTerrain?.IsWater == true,
        WaterTakesFloor: shape.waterTerrain?.tempTerrain?.destroysFloors == true,
        GetsPumps: shape.pumpsBuiltIn || (gate.GetCompProperties<CompProperties_PhobosBuildingUpgrades>() != null
            && DefDatabase<PhobosBuildingUpgradeDef>.AllDefsListForReading.Exists(upgrade => upgrade.buildings.Contains(gate) && upgrade.grants.Contains(CompPhobosDryDock.Pumps))),
        FloodRate: shape.floodCellsPerHour,
        DrainRate: shape.drainCellsPerHour,
        HasPlaceWorker: gate.placeWorkers?.Exists(static worker => typeof(PlaceWorker_PhobosDryDock).IsAssignableFrom(worker)) == true,
        BasinWidth: gate.size.x,
        BasinLength: shape.basinLength,
        GateDepth: gate.size.z,
        SaidLength: shape.largestLength,
        SaidBeam: shape.largestBeam,
        Extensions: Count<PhobosDryDockExtension>(gate));

    static DockShipDef Read(VehicleDef ship, PhobosDockBuiltExtension built, Dictionary<ThingDef, DockDef> docks)
    {
        ThingDef? frame = built.frame;
        PhobosStagedBuildExtension? stages = frame?.GetModExtension<PhobosStagedBuildExtension>();
        CompProperties_PhobosHullYard? yard = ship.GetCompProperties<CompProperties_PhobosHullYard>();
        return new DockShipDef(
            ship.defName,
            Boat: ship.type == VehicleType.Sea,
            Wide: ship.size.x,
            Long: ship.size.z,
            OnMenu: ship.buildDef?.BuildableByPlayer == true,
            Frame: frame?.defName,
            FrameStages: frame != null && PhobosStagedBuildExtension.IsFrame(frame) ? stages!.stages.Count : -1,
            FrameWide: frame?.size.x ?? 0,
            FrameLong: frame?.size.z ?? 0,
            FrameBecomes: stages?.becomes?.defName,
            FrameOnMenu: frame?.BuildableByPlayer == true,
            SaidAfter: stages?.stagesAfter ?? 0,
            SaidBefore: yard?.stagesBefore ?? 0,
            YardStages: yard?.stages.Count ?? 0,
            NoDocks: built.docks.Where(gate => !docks.ContainsKey(gate)).Select(static gate => gate.defName).ToList(),
            Extensions: Count<PhobosDockBuiltExtension>(ship));
    }
}
