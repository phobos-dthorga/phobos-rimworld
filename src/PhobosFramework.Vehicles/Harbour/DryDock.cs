using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Buildings;
using Phobos.Framework.Environment;
using Phobos.Framework.Machines;
using Phobos.Framework.Sounds;
using Phobos.Framework.Upgrades;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

// The dry dock (Part L of the strategic submarine, YD1, YD2, YD4 and YD8; docs/development/strategic-submarine-yard.md; Framework 0.773.0,
// D'thorga Vehicles 0.164.0). Nothing here names a submarine: any boat may lie in a dock, and D'thorga Vehicles never needs D'thorga Submarines.
//
// How the basin becomes water and back (read in the game's 1.7 code and Vehicle Framework before building, as YD8 asked):
// - The game keeps a temporary terrain layer over the ground (TerrainGrid.SetTempTerrain and RemoveTempTerrain, as its own floods, lava and thin ice
//   use). Flooding lays the dock's water there, over the dock floor, which stays beneath; draining takes it off and the floor is there again. The
//   layer is saved with the map, so a flooded dock loads flooded.
// - Every terrain change ends in Pathing.RecalculatePerceivedPathCostAt, which Vehicle Framework patches to recalculate its own grids; its regions
//   and reachability listen for the walkability change, so a boat may sail in once a cell is water, with nothing of ours patched.
// - A boat sails any terrain tagged Water (Vehicle Framework's BaseSeaVehicle), and our land vehicles refuse it; a standable building that is no door
//   is passable to a boat, so the gate stands on the passage and lets her through once its cells are water.
// - The water never freezes (canFreeze false, as the game's deep water), and explosions, bridges and floor removal leave it alone (its tempTerrain
//   settings). A save that still holds it after the mod is removed would log an error and load soil lying over the dock floor in its place, so the removal sweep drains every dock.

/// <summary>
/// A dry dock's shape and pumps (YD33, the contract for other authors, promised only once the strategic submarine is public): on any gate's ThingDef.
/// The basin is the gate's width, and <see cref="basinLength"/> rows long from the gate's seaward edge, the gate's own rows included. Every figure
/// is authored [A]. What a dock's Def must also say is checked at start-up (<see cref="DockContract"/>); the guide is docs/modding/ships-in-a-dock.md.
/// </summary>
public class PhobosDryDockExtension : DefModExtension
{
    /// <summary>The basin's length in cells, from the gate's seaward edge to the head, the gate's rows included.</summary>
    public int basinLength = 49;
    /// <summary>The floor every basin cell must have before the dock may flood.</summary>
    public TerrainDef? floorTerrain;
    /// <summary>Other floors a basin cell may have in its place (Framework 0.1049.0, YD35): ours is set into ground that cannot be dug. One basin may mix them.</summary>
    public List<TerrainDef> otherFloors = new();
    /// <summary>The water laid over the floor while flooded: a temporary terrain tagged Water.</summary>
    public TerrainDef? waterTerrain;
    /// <summary>How fast the pumps flood and drain, in cells an hour, before any upgrade's figure of the same name.</summary>
    public float floodCellsPerHour = 180f, drainCellsPerHour = 45f;
    /// <summary>What the gate draws in watts while its pumps are still: its lights and controls.</summary>
    public float idlePower = 50f;
    /// <summary>The largest hull the dock takes: a larger one is not laid down in it, and the way out drawn from its gate is hers (WaterwayRule). 0, or
    /// left out: whatever its basin has room for (Framework 0.945.0; until then these were 45 and 9 when left out, and nothing held a hull to them).</summary>
    public int largestLength, largestBeam;
    /// <summary>Whether the gate comes with its pumps (Framework 0.945.0). Otherwise they are an upgrade that grants <see cref="CompPhobosDryDock.Pumps"/>.</summary>
    public bool pumpsBuiltIn;

    /// <summary>Whether this is a floor of the dock's: what a hull may lie on and the water may cover.</summary>
    public bool IsFloor(TerrainDef terrain) => terrain == floorTerrain || otherFloors.Contains(terrain);
    /// <summary>The dock's floors by name, for a refusal.</summary>
    public string FloorNames => (floorTerrain == null ? otherFloors : otherFloors.Prepend(floorTerrain)).Select(static floor => floor.label).ToCommaListOr();

    /// <summary>The longest hull a basin of this shape takes, and the broadest.</summary>
    public int LongestHull(in DockBasin basin) => DryDockRule.LargestHull(largestLength, basin.length - basin.GateDepth);
    public int BroadestHull(in DockBasin basin) => DryDockRule.LargestHull(largestBeam, basin.width);
}

/// <summary>The dry dock's gate: its comp, CompPhobosDryDock, floods and drains the basin behind it.</summary>
public class CompProperties_PhobosDryDock : CompProperties
{
    public CompProperties_PhobosDryDock() => compClass = typeof(CompPhobosDryDock);
}

/// <summary>Which way the pumps are working.</summary>
public enum DockPumping
{
    Still,
    Flooding,
    Draining,
}

/// <summary>
/// A dry dock's basin, read from its gate: the cells, their order, the walls and the mouth. Game-side and never saved: worked out from the gate's
/// place, facing and Def whenever it is asked.
/// </summary>
public readonly struct DockBasin
{
    public readonly CellRect gate, basin;
    public readonly Rot4 facing;
    public readonly int width, length;

    public DockBasin(CellRect gate, Rot4 facing, int length)
    {
        this.gate = gate;
        this.facing = facing;
        int depth = facing.IsHorizontal ? gate.Width : gate.Height;
        width = facing.IsHorizontal ? gate.Height : gate.Width;
        this.length = Mathf.Max(length, depth);
        IntVec3 shift = (IntVec3.Zero - facing.FacingCell) * (this.length - depth);
        basin = CellRect.FromLimits(Mathf.Min(gate.minX, gate.minX + shift.x), Mathf.Min(gate.minZ, gate.minZ + shift.z),
            Mathf.Max(gate.maxX, gate.maxX + shift.x), Mathf.Max(gate.maxZ, gate.maxZ + shift.z));
    }

    public static DockBasin Of(Thing gate, PhobosDryDockExtension shape) => new(gate.OccupiedRect(), gate.Rotation, shape.basinLength);

    /// <summary>How many rows a cell lies in from the gate's seaward edge: 0 there, length - 1 at the head, -1 for the water just beyond the gate.</summary>
    public int Row(IntVec3 c) => facing.AsInt switch
    {
        0 => basin.maxZ - c.z,
        1 => basin.maxX - c.x,
        2 => c.z - basin.minZ,
        _ => c.x - basin.minX,
    };

    int Column(IntVec3 c) => facing.IsHorizontal ? c.z - basin.minZ : c.x - basin.minX;

    /// <summary>The cell at a row and column of the basin.</summary>
    public IntVec3 At(int row, int column) => facing.AsInt switch
    {
        0 => new IntVec3(basin.minX + column, 0, basin.maxZ - row),
        1 => new IntVec3(basin.maxX - row, 0, basin.minZ + column),
        2 => new IntVec3(basin.minX + column, 0, basin.minZ + row),
        _ => new IntVec3(basin.minX + row, 0, basin.minZ + column),
    };

    public int Cells => width * length;

    /// <summary>How many of the basin's rows the gate stands on, from its seaward edge.</summary>
    public int GateDepth => facing.IsHorizontal ? gate.Width : gate.Height;

    /// <summary>
    /// Where a hull of <paramref name="beam"/> by <paramref name="hullLength"/> lies in the basin (YD3): right behind the gate, in the middle of its
    /// width, which leaves the rows at the head for staging [A: her 45 in a 49-row basin with a 2-row gate leaves 2]. Null when it does not fit.
    /// </summary>
    public CellRect? HullRect(int beam, int hullLength)
    {
        if (beam > width || hullLength > length - GateDepth) return null;
        int column = (width - beam) / 2;
        return CellRect.FromLimits(At(GateDepth, column), At(GateDepth + hullLength - 1, column + beam - 1));
    }

    /// <summary>The cells that must hold a wall: both sides and the head, one cell outside the basin. The mouth, beyond the gate, is the sea's.</summary>
    public IEnumerable<IntVec3> WallCells()
    {
        foreach (IntVec3 c in basin.ExpandedBy(1).EdgeCells)
            if (Row(c) >= 0) yield return c;
    }

    /// <summary>The cells just beyond the gate, where the sea comes in.</summary>
    public IEnumerable<IntVec3> Mouth()
    {
        for (int column = 0; column < width; column++) yield return At(0, column) + facing.FacingCell;
    }

    /// <summary>The water straight out from the gate, as far as a hull of this beam needs to be clear of it: where her way out to the open sea starts. The
    /// row against the gate alone never held a clear square for her, so every dock was told it had no way out (until Framework 0.1049.0).</summary>
    public CellRect Approach(int beam) =>
        CellRect.FromLimits(At(0, 0) + facing.FacingCell, At(0, width - 1) + facing.FacingCell * WaterwayRule.Needed(beam));
}

/// <summary>
/// The dry dock's gate and pumps (YD1, YD8). Opening the gate floods the basin with the pumps, from the gate inward; draining takes power and hours,
/// from the head toward the gate. Flooding is refused, with its reason, while someone or something that would sink is on the dock floor, while the
/// gate is broken, or while the basin is not finished; one that was under way holds, and goes on once the fault is gone. What is saved is only the
/// way the pumps are working and the part of a cell they have moved; which cells are water is the map's own terrain.
/// </summary>
public sealed class CompPhobosDryDock : ThingComp
{
    /// <summary>What the "pumps" stage grants (PhobosUpgrade_DockPumps): without it, or pumps built in, the dock cannot flood or drain.</summary>
    public const string Pumps = "PhobosDryDockPumps";
    public const string FloodFigure = "floodCellsPerHour", DrainFigure = "drainCellsPerHour";

    /// <summary>How long a look at the basin is kept, in ticks [A]: the inspect pane and gizmos ask each frame, the pumps each rare tick.</summary>
    const int LookTicks = 60;

    DockPumping pumping;
    float carry;
    DockRefusal held;

    // Not saved: the comps are found again after a load, and the look is a cache worked out again from the map.
    CompPhobosBuildingUpgrades? upgrades; // not saved: found again
    CompPowerTrader? power; // not saved: found again
    CompPhobosMachine? machine; // not saved: found again; the gate's shared hydraulics (Framework 0.784.0)
    int lookedAt = -1; // not saved: a cache
    DockFacts facts; // not saved: a cache
    Thing? blocker; // not saved: a cache
    VehiclePawn? unbuilt; // not saved: a cache; the hull whose build is not finished
    VehiclePawn? unlaunched; // not saved: a cache; a hull built here that has never floated
    readonly SustainedSound flow = new(); // not saved: begun again at the first look after a load
    float hornUntil = -1f; // not saved: in real seconds, as a sound is heard
    DockWaterLook? water; // not saved: looks only (Framework 0.1051.0); a floor that was wet as the game was saved is dry after a load

    public PhobosDryDockExtension Shape => parent.def.GetModExtension<PhobosDryDockExtension>() ?? Fallback;
    static readonly PhobosDryDockExtension Fallback = new();

    public static IReadOnlyList<CompPhobosDryDock> On(Map map) => MapRegistry<CompPhobosDryDock>.On(map);

    /// <summary>The dock whose basin a vehicle lies in, flooded or drained, or null (Framework 0.935.0).</summary>
    public static CompPhobosDryDock? Holding(VehiclePawn vehicle)
    {
        if (!vehicle.Spawned) return null;
        foreach (CompPhobosDryDock dock in On(vehicle.Map))
        {
            if (dock.parent.def.GetModExtension<PhobosDryDockExtension>() is not { } shape) continue;
            DockBasin basin = DockBasin.Of(dock.parent, shape);
            if (CellRect.FromLimits(basin.At(0, 0), basin.At(basin.length - 1, basin.width - 1)).Contains(vehicle.Position)) return dock;
        }
        return null;
    }

    public DockBasin Basin => DockBasin.Of(parent, Shape);
    public DockPumping Pumping => pumping;
    public bool PumpsFitted => Shape.pumpsBuiltIn || upgrades?.Grants(Pumps) == true;
    public float FloodRate => upgrades?.Figure(FloodFigure, Shape.floodCellsPerHour) ?? Shape.floodCellsPerHour;
    /// <summary>Below this power to work the gate's hydraulics hold the pumps: the vehicles' floor, one figure for every hydraulic machine.</summary>
    static float HydraulicWorkFloor => PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().hydraulicWorkFloor;

    public float DrainRate => upgrades?.Figure(DrainFigure, Shape.drainCellsPerHour) ?? Shape.drainCellsPerHour;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        upgrades = parent.GetComp<CompPhobosBuildingUpgrades>();
        power = parent.GetComp<CompPowerTrader>();
        machine = parent.GetComp<CompPhobosMachine>();
        MapRegistry<CompPhobosDryDock>.Add(parent.Map, this);
        SetDraw();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        // With no gate to hold it the dock cannot stay full: its water is taken off at once [A, a simplification: the sea is not modelled running
        // out], and the player is told, so a stranded boat is never a silent surprise.
        int drained = DrainAtOnce(map);
        flow.End();
        water?.Gone(map);
        water = null;
        if (drained > 0)
            Messages.Message("PhobosDryDock_GateLost".Translate(parent.LabelShort.Named("DOCK")), new TargetInfo(parent.Position, map), MessageTypeDefOf.NegativeEvent);
        MapRegistry<CompPhobosDryDock>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref pumping, "phobosDockPumping", DockPumping.Still);
        Scribe_Values.Look(ref carry, "phobosDockCarry", 0f);
        Scribe_Values.Look(ref held, "phobosDockHeld", DockRefusal.None);
    }

    /// <summary>The basin as it is now, kept for <see cref="LookTicks"/>; the first thing that would sink or the first person below in <see cref="blocker"/>.</summary>
    public DockFacts Look()
    {
        int now = Find.TickManager.TicksGame;
        if (lookedAt >= 0 && now - lookedAt < LookTicks) return facts;
        lookedAt = now;
        facts = Read(out blocker, out unbuilt, out unlaunched);
        return facts;
    }

    /// <summary>The hull built in this dock that has never floated and lies in it now, or null (DL23).</summary>
    public VehiclePawn? Unlaunched
    {
        get
        {
            Look();
            return unlaunched is { Spawned: true } ? unlaunched : null;
        }
    }

    void Forget() => lookedAt = -1;

    DockFacts Read(out Thing? first, out VehiclePawn? building, out VehiclePawn? launch)
    {
        first = null;
        building = launch = null;
        VehiclePawn? asked = null;
        Map map = parent.Map;
        PhobosDryDockExtension shape = Shape;
        DockBasin basin = Basin;
        int floorMissing = 0, flooded = 0, gaps = 0;
        bool person = false, sinks = false;
        Thing? firstPerson = null, firstSink = null;
        for (int row = 0; row < basin.length; row++)
        {
            for (int column = 0; column < basin.width; column++)
            {
                IntVec3 c = basin.At(row, column);
                if (!c.InBounds(map))
                {
                    floorMissing++;
                    continue;
                }
                TerrainDef terrain = map.terrainGrid.TerrainAt(c);
                if (terrain == shape.waterTerrain)
                {
                    flooded++;
                    continue;
                }
                if (!shape.IsFloor(terrain)) floorMissing++;
                List<Thing> things = map.thingGrid.ThingsListAtFast(c);
                for (int i = 0; i < things.Count; i++)
                {
                    // A hull covers many cells: she is asked once.
                    if (things[i] is VehiclePawn hull && hull != asked)
                    {
                        asked = hull;
                        if (HullYards.Standing(hull) is HullStanding.Building or HullStanding.Overhaul) building ??= hull;
                        if (HullYards.Of(hull) is { HasFloated: false }) launch ??= hull;
                    }
                    switch (Below(things[i]))
                    {
                        case Kind.Person:
                            person = true;
                            firstPerson ??= things[i];
                            break;
                        case Kind.Sinks:
                            sinks = true;
                            firstSink ??= things[i];
                            break;
                    }
                }
            }
        }
        foreach (IntVec3 c in basin.WallCells())
            if (!HoldsWater(c, map)) gaps++;
        bool sea = true;
        foreach (IntVec3 c in basin.Mouth())
            if (!c.InBounds(map) || !map.terrainGrid.TerrainAt(c).IsWater) sea = false;
        first = firstPerson ?? firstSink;
        return new DockFacts(parent.HitPoints, parent.MaxHitPoints, PumpsFitted, power == null || power.PowerOn, floorMissing, gaps, sea, person, sinks,
            flooded, basin.Cells, building != null);
    }

    enum Kind { Nothing, Person, Sinks }

    /// <summary>
    /// What a thing on the dock floor means for flooding. A boat floats; anyone else alive is a person; an item, or a building that stands on the
    /// floor, would sink. Pipes and cables laid in the floor (no edifice) stay under the water, and filth, plants and plans are left to the game,
    /// as its own floods leave them [A].
    /// </summary>
    Kind Below(Thing thing)
    {
        if (thing == parent) return Kind.Nothing;
        if (thing is VehiclePawn vehicle) return Moorings.IsBoat(vehicle) ? Kind.Nothing : Kind.Sinks;
        if (thing is Pawn) return Kind.Person;
        if (thing.def.category == ThingCategory.Item) return Kind.Sinks;
        if (thing.def.category == ThingCategory.Building) return thing.def.building is { isEdifice: false } ? Kind.Nothing : Kind.Sinks;
        return Kind.Nothing;
    }

    /// <summary>Whether a wall cell holds the water in: a wall, rock or anything else built solid there. A door counts as watertight [A].</summary>
    public static bool HoldsWater(IntVec3 c, Map map) => c.InBounds(map) && c.GetEdifice(map) is { } edifice && edifice.def.Fillage == FillCategory.Full;

    /// <summary>Why the player may not order a flood now; <see cref="DockRefusal.None"/> when the gate may open. The gate's own lights must have
    /// power, so it is joined to a grid; a grid that holds them may yet fail the pumps once they run, and then the flood holds and says so.</summary>
    public DockRefusal CanFlood() => DryDockRule.Flood(Look());

    public DockRefusal CanDrain() => DryDockRule.Drain(Look());

    /// <summary>The player's order: open the gate and flood, close it and drain, or stop the pumps. Refused orders change nothing.</summary>
    public void Order(DockPumping now)
    {
        DockRefusal refusal = now switch
        {
            DockPumping.Flooding => CanFlood(),
            DockPumping.Draining => CanDrain(),
            _ => DockRefusal.None,
        };
        if (refusal != DockRefusal.None)
        {
            Messages.Message(Reason(refusal), parent, MessageTypeDefOf.RejectInput, historical: false);
            NoteRefused(refusal);
            return;
        }
        pumping = now;
        held = DockRefusal.None;
        rested = false;
        carry = 0f;
        Forget();
        SetDraw();
        if (now != DockPumping.Still) SoundHorn();
        VehicleSystemsMod.Logger.Debug($"{parent.LabelShort}: pumps now {now}.");
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!parent.Spawned) return;
        // It is told below of what the pumps move; until then it holds them for still, and its floor dries whatever they do.
        water?.Rest();
        water?.Look();
        if (pumping == DockPumping.Still)
        {
            if (hornUntil >= 0f) Beacons();
            return;
        }
        Beacons();
        if (!Pump()) flow.End();
    }

    /// <summary>A rare tick of the pumps' work; false where they stand still or are held.</summary>
    bool Pump()
    {
        Forget();
        DockFacts f = Look();
        DockRefusal refusal = pumping == DockPumping.Flooding ? DryDockRule.Flood(f) : DryDockRule.Drain(f);
        if (refusal == DockRefusal.AlreadyDone)
        {
            Finish();
            return false;
        }
        if (refusal != DockRefusal.None)
        {
            if (held != refusal)
            {
                held = refusal;
                Messages.Message("PhobosDryDock_Held".Translate(parent.LabelShort.Named("DOCK"), Reason(refusal).Named("REASON")), parent,
                    MessageTypeDefOf.CautionInput);
                NoteRefused(refusal);
            }
            return false;
        }
        // Framework 0.784.0: the gate's sluices and rams run on the shared hydraulics, so the pumps work at the gate's power to work (its fluid, its
        // oil's heat, its filter), and hold, saying why, while it cannot work at all. The gate's work heats the oil, dirties it and ages its hoses.
        float powerToWork = MachineWorkPower.Of(machine);
        if (powerToWork < HydraulicWorkFloor)
        {
            rested = true;
            if (held != DockRefusal.HydraulicsResting)
            {
                held = DockRefusal.HydraulicsResting;
                Messages.Message("PhobosDryDock_Held".Translate(parent.LabelShort.Named("DOCK"), Reason(DockRefusal.HydraulicsResting).Named("REASON")), parent,
                    MessageTypeDefOf.CautionInput);
                NoteRefused(DockRefusal.HydraulicsResting);
            }
            return false;
        }
        machine?.Worked(GenTicks.TickRareInterval);
        held = DockRefusal.None;
        bool flooding = pumping == DockPumping.Flooding;
        // Framework 0.785.0 (card wm-flow-sharing): the pace is what one job gets of the pump's flow; the gate runs one job, so it is the whole.
        float cellsPerHour = (flooding ? FloodRate : DrainRate) * MachineWorkPower.Each(machine);
        int cells = DryDockRule.Step(cellsPerHour, GenTicks.TickRareInterval, ref carry);
        Flow(flooding, cellsPerHour);
        if (cells <= 0) return true;
        int moved = Move(cells, flooding);
        Forget();
        DockFacts after = Look();
        // While filling, the front runs on to where the next look's cells will be; the part of a cell carried over says how many those are.
        float next = carry;
        (water ??= new DockWaterLook(this)).Moved(flooding, after.FloodedCells,
            flooding ? DryDockRule.Step(cellsPerHour, GenTicks.TickRareInterval, ref next) : moved, cellsPerHour, flooding ? Shape.floodCellsPerHour : Shape.drainCellsPerHour);
        if (rested) NoteCarriedOn(System.Math.Abs(after.FloodedCells - f.FloodedCells), flooding, powerToWork);
        int last = PhobosDockFxRulesDef.Rules.gurgleRows * Basin.width;
        if (!flooding && f.FloodedCells > last && after.FloodedCells <= last && PhobosDockFxRulesDef.Rules.gurgleSound is { } gurgle) Play(gurgle, "gurgle");
        if (flooding ? after.FloodedCells < after.BasinCells : after.FloodedCells > 0) return true;
        Finish();
        return false;
    }

    // ---- What is heard (Framework 0.1052.0; slice dl-s3, DL18 to DL20 of docs/development/boats-and-submarines/dock-looks.md) ----

    /// <summary>The sea rushing in or the pumps drawing it out, as loud as their pace; one loop at a time.</summary>
    void Flow(bool flooding, float cellsPerHour)
    {
        PhobosDockFxRulesDef r = PhobosDockFxRulesDef.Rules;
        flow.Set(flooding ? r.rushSound : r.pumpSound, true, parent);
        flow.SetParam(PhobosDockFxRulesDef.FlowParam, (float)DockWaterRule.Strength(cellsPerHour, flooding ? Shape.floodCellsPerHour : Shape.drainCellsPerHour));
        if (flow.Playing) NoteHeard(flooding ? "rush" : "pumps");
    }

    /// <summary>The dock's horn, and its two beacons flashing together for as long as it sounds.</summary>
    internal void SoundHorn()
    {
        PhobosDockFxRulesDef r = PhobosDockFxRulesDef.Rules;
        if (r.hornSound is { } horn) Play(horn, "horn");
        hornUntil = Time.realtimeSinceStartup + r.hornSeconds;
        Beacons();
    }

    void Play(SoundDef sound, string variant)
    {
        if (!parent.Spawned) return;
        sound.PlayOneShot(new TargetInfo(parent.Position, parent.Map));
        NoteHeard(variant);
    }

    void NoteHeard(string variant)
    {
        if (parent.Map == Find.CurrentMap && Seen.Wants("vehicles.dry-dock.heard", parent, variant)) Seen.Note("vehicles.dry-dock.heard", parent, null, variant);
    }

    bool rested; // not saved: the pumps were held for the hydraulics since they last moved water, for the note below

    /// <summary>Test row 2737: the pumps at work again after a hold for the gate's hydraulics, by the cells that changed in the basin.</summary>
    void NoteCarriedOn(int cells, bool flooding, float powerToWork)
    {
        if (cells <= 0) return;
        rested = false;
        string variant = flooding ? "flooding" : "draining";
        if (!Seen.Wants("vehicles.dry-dock.carried-on", parent, variant)) return;
        float oil = 0f;
        bool read = machine?.TryGetQuantity("hydraulicOilTemperature", out oil) == true;
        Seen.Note("vehicles.dry-dock.carried-on", parent, read ? "oil read" : "no oil reading", variant, new[]
        {
            new KeyValuePair<string, double>("cells", cells), new KeyValuePair<string, double>("oil", oil),
            new KeyValuePair<string, double>("power", powerToWork),
        });
    }

    /// <summary>Dev mode only (YD30d, Framework 0.938.0): the whole basin at once, by the player's own order, so what refuses a player refuses this too.</summary>
    void MoveAll(DockPumping way)
    {
        Order(way);
        if (pumping != way) return;
        Move(Basin.width * Basin.length, way == DockPumping.Flooding);
        Finish(noted: false);
    }

    /// <summary>Floods or drains up to this many cells, in the rule's order; how many changed.</summary>
    int Move(int cells, bool flooding)
    {
        Map map = parent.Map;
        PhobosDryDockExtension shape = Shape;
        if (shape.waterTerrain == null) return 0;
        DockBasin basin = Basin;
        int changed = 0;
        foreach ((int row, int column) in flooding ? DryDockRule.FloodOrder(basin.width, basin.length) : DryDockRule.DrainOrder(basin.width, basin.length))
        {
            if (changed >= cells) break;
            IntVec3 c = basin.At(row, column);
            if (!c.InBounds(map)) continue;
            bool under = map.terrainGrid.TerrainAt(c) == shape.waterTerrain;
            if (flooding && !under)
            {
                map.terrainGrid.SetTempTerrain(c, shape.waterTerrain);
                water?.Covered(row, column);
                changed++;
            }
            else if (!flooding && under)
            {
                map.terrainGrid.RemoveTempTerrain(c);
                (water ??= new DockWaterLook(this)).Bared(row, column);
                changed++;
            }
        }
        return changed;
    }

    /// <param name="noted">Whether the seen-in-play notes are written: a basin filled at once by a dev button proves nothing of the pumps.</param>
    void Finish(bool noted = true)
    {
        bool flooding = pumping == DockPumping.Flooding;
        pumping = DockPumping.Still;
        held = DockRefusal.None;
        carry = 0f;
        Forget();
        SetDraw();
        DockFacts f = Look();
        water?.Settled(f.FloodedCells);
        if (flooding)
        {
            Messages.Message("PhobosDryDock_Flooded".Translate(parent.LabelShort.Named("DOCK")), parent, MessageTypeDefOf.PositiveEvent);
            LaunchDay.Full(this);
            if (noted && Seen.Wants("vehicles.dry-dock.flooded", parent))
                Seen.Note("vehicles.dry-dock.flooded", parent, f.FloodedCells + " cells",
                    values: new[] { new KeyValuePair<string, double>("cells", f.FloodedCells), new KeyValuePair<string, double>("basin", f.BasinCells) });
        }
        else
        {
            Messages.Message("PhobosDryDock_Drained".Translate(parent.LabelShort.Named("DOCK")), parent, MessageTypeDefOf.PositiveEvent);
            if (noted && Seen.Wants("vehicles.dry-dock.drained", parent))
                Seen.Note("vehicles.dry-dock.drained", parent, f.BasinCells + " cells",
                    values: new[] { new KeyValuePair<string, double>("flooded", f.FloodedCells), new KeyValuePair<string, double>("basin", f.BasinCells) });
        }
        if (noted) NoteSetIn(f, flooding);
        VehicleSystemsMod.Logger.Debug($"{parent.LabelShort}: {(flooding ? "flooded" : "drained")}, {f.FloodedCells} of {f.BasinCells} cells water.");
    }

    /// <summary>Test row 4091: a dock filled or emptied whose floor is, in part or whole, one set into ground that cannot be dug, and how much of it stands on a bridge
    /// or another foundation. The floor is read from under the water.</summary>
    void NoteSetIn(DockFacts f, bool flooding)
    {
        string variant = flooding ? "flooded" : "drained";
        if (Shape.otherFloors.Count == 0 || !Seen.Wants("vehicles.dry-dock.set-in", parent, variant)) return;
        Map map = parent.Map;
        int setIn = 0, onFoundation = 0, sunk = 0;
        foreach (IntVec3 c in Basin.basin)
        {
            if (!c.InBounds(map) || !Shape.otherFloors.Contains(map.terrainGrid.TerrainAtIgnoreTemp(map.cellIndices.CellToIndex(c)))) continue;
            setIn++;
            if (MapComponent_PhobosSunkFloors.IsSunk(map.terrainGrid.TerrainAtIgnoreTemp(map.cellIndices.CellToIndex(c)))) sunk++;
            if (map.terrainGrid.FoundationAt(c) != null) onFoundation++;
        }
        if (setIn == 0) return;
        Seen.Note("vehicles.dry-dock.set-in", parent, "a set-in floor", variant, new[]
        {
            new KeyValuePair<string, double>("setIn", setIn), new KeyValuePair<string, double>("onFoundation", onFoundation), new KeyValuePair<string, double>("sunk", sunk),
            new KeyValuePair<string, double>("water", f.FloodedCells), new KeyValuePair<string, double>("basin", f.BasinCells),
        });
    }

    void NoteRefused(DockRefusal refusal)
    {
        if (Seen.Wants("vehicles.dry-dock.refused", parent, refusal.ToString()))
            Seen.Note("vehicles.dry-dock.refused", parent, Reason(refusal), refusal.ToString());
    }

    /// <summary>The pumps draw their full power while they work, and the gate only its lights while they are still.</summary>
    void SetDraw()
    {
        Beacons();
        if (power == null) return;
        power.PowerOutput = pumping == DockPumping.Still ? -Shape.idlePower : -power.Props.PowerConsumption;
    }

    /// <summary>
    /// FX14 (Framework 0.811.0, slice fx-s2 of docs/development/more-effects.md): amber beacons turn at the gate while the pumps flood or drain,
    /// held from each rare tick and put out the moment they stop.
    /// </summary>
    void Beacons()
    {
        if (!parent.Spawned) return;
        if (hornUntil >= 0f)
        {
            float left = hornUntil - Time.realtimeSinceStartup;
            if (left > 0f)
            {
                // Held in the game's ticks for what the horn has left in real seconds, at the speed it is played at now.
                Phobos.Framework.Effects.BuildingFx.HornBeacons(parent, BeaconKeys, Mathf.CeilToInt(left * GenTicks.TicksPerRealSecond * Mathf.Max(1f, Find.TickManager.TickRateMultiplier)));
                return;
            }
            hornUntil = -1f;
        }
        if (pumping == DockPumping.Still)
        {
            Phobos.Framework.Effects.BuildingFx.DropBeacons(parent, BeaconKeys);
            return;
        }
        Phobos.Framework.Effects.BuildingFx.Beacons(parent, BeaconKeys);
        if (Seen.Wants("vehicles.dry-dock.beacons", parent)) Seen.Note("vehicles.dry-dock.beacons", parent, null, pumping.ToString());
    }

    static readonly object[] BeaconKeys = Phobos.Framework.Effects.BuildingFx.BeaconKeys();

    /// <summary>Takes the dock's water off every cell at once: when its gate is gone, and in the removal sweep. How many cells were water.</summary>
    public int DrainAtOnce(Map map)
    {
        PhobosDryDockExtension shape = Shape;
        if (shape.waterTerrain == null) return 0;
        int drained = 0;
        foreach (IntVec3 c in Basin.basin)
        {
            if (!c.InBounds(map) || map.terrainGrid.TerrainAt(c) != shape.waterTerrain) continue;
            map.terrainGrid.RemoveTempTerrain(c);
            drained++;
        }
        pumping = DockPumping.Still;
        Forget();
        return drained;
    }

    /// <summary>The words for a refusal, naming the person or thing below where it is one. Presentation only.</summary>
    public string Reason(DockRefusal refusal)
    {
        DockFacts f = Look();
        return refusal switch
        {
            DockRefusal.GateBroken => "PhobosDryDock_Broken".Translate().Resolve(),
            DockRefusal.NoPumps => "PhobosDryDock_NoPumps".Translate().Resolve(),
            DockRefusal.NoPower => "PhobosDryDock_NoPower".Translate().Resolve(),
            DockRefusal.FloorMissing => "PhobosDryDock_FloorMissing".Translate(f.FloorMissing.Named("COUNT")).Resolve(),
            DockRefusal.WallGaps => "PhobosDryDock_WallGaps".Translate(f.WallGaps.Named("COUNT")).Resolve(),
            DockRefusal.NoSea => "PhobosDryDock_NoSea".Translate().Resolve(),
            DockRefusal.PersonBelow => "PhobosDryDock_PersonBelow".Translate((blocker?.LabelShort ?? "?").Named("NAME")).Resolve(),
            DockRefusal.SinkingThing => "PhobosDryDock_Sinks".Translate((blocker?.LabelShort ?? "?").Named("THING")).Resolve(),
            // Flooding is done only when every cell is water, draining only when none is: so any water left means "already flooded".
            DockRefusal.HullUnbuilt => "PhobosDryDock_HullUnbuilt".Translate((unbuilt?.LabelShort ?? "?").Named("VEHICLE")).Resolve(),
            DockRefusal.HydraulicsResting => "PhobosDryDock_HydraulicsResting".Translate().Resolve(),
            DockRefusal.AlreadyDone => f.FloodedCells > 0 ? "PhobosDryDock_AlreadyFlooded".Translate().Resolve() : "PhobosDryDock_AlreadyDry".Translate().Resolve(),
            _ => "",
        };
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || !parent.Spawned) yield break;
        var flood = new Command_Action
        {
            defaultLabel = "PhobosDryDock_FloodGizmo".Translate(),
            defaultDesc = "PhobosDryDock_FloodGizmoDesc".Translate(FloodRate.ToString("0").Named("RATE")),
            icon = DockIcons.Flood,
            action = () => Order(DockPumping.Flooding),
        };
        DockRefusal canFlood = pumping == DockPumping.Flooding ? DockRefusal.None : CanFlood();
        if (pumping == DockPumping.Flooding) flood.Disable("PhobosDryDock_AlreadyFlooding".Translate());
        else if (canFlood != DockRefusal.None) flood.Disable(Reason(canFlood));
        yield return flood;
        if (LaunchDay.Button(this) is { } launch) yield return launch;
        string watts = (power?.Props.PowerConsumption ?? 0f).ToString("0");
        var drain = new Command_Action
        {
            defaultLabel = "PhobosDryDock_DrainGizmo".Translate(),
            defaultDesc = "PhobosDryDock_DrainGizmoDesc".Translate(DrainRate.ToString("0").Named("RATE"), watts.Named("WATTS")),
            icon = DockIcons.Drain,
            action = () => Order(DockPumping.Draining),
        };
        DockRefusal canDrain = pumping == DockPumping.Draining ? DockRefusal.None : CanDrain();
        if (pumping == DockPumping.Draining) drain.Disable("PhobosDryDock_AlreadyDraining".Translate());
        else if (canDrain != DockRefusal.None) drain.Disable(Reason(canDrain));
        yield return drain;
        // One button for each ship a dock can build (YD14, YD34); dev mode adds one that asks for no research.
        foreach (DockShip ship in DockContract.Ships)
        {
            yield return DryDocks.LayDownGizmo(this, ship);
            if (!DebugSettings.ShowDevGizmos || ship.Frame.IsResearchFinished) continue;
            DockShip laid = ship;
            yield return new Command_Action
            {
                defaultLabel = "DEV: Lay down " + laid.Frame.label,
                icon = DryDocks.IconOf(laid),
                action = () => DryDocks.LayDown(this, laid),
            };
        }
        // Stop shows only while the pumps run, where open or drain shows otherwise (the strong reasons for hiding, designs.md: a state the thing is
        // not in, where its partner shows).
        if (pumping != DockPumping.Still)
            yield return new Command_Action
            {
                defaultLabel = "PhobosDryDock_StopGizmo".Translate(),
                defaultDesc = "PhobosDryDock_StopGizmoDesc".Translate(),
                icon = DockIcons.Stop,
                action = () => Order(DockPumping.Still),
            };
        if (!DebugSettings.ShowDevGizmos) yield break;
        yield return new Command_Action { defaultLabel = "DEV: Flood now", icon = DockIcons.Flood, action = () => MoveAll(DockPumping.Flooding) };
        yield return new Command_Action { defaultLabel = "DEV: Drain now", icon = DockIcons.Drain, action = () => MoveAll(DockPumping.Draining) };
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return "";
        DockFacts f = Look();
        var text = new StringBuilder();
        int left = pumping == DockPumping.Draining ? f.FloodedCells : f.BasinCells - f.FloodedCells;
        float hours = DryDockRule.HoursLeft(left, pumping == DockPumping.Draining ? DrainRate : FloodRate);
        if (pumping == DockPumping.Flooding)
            text.Append("PhobosDryDock_StateFlooding".Translate(f.FloodedCells.Named("DONE"), f.BasinCells.Named("ALL"), hours.ToString("0.#").Named("HOURS")).Resolve());
        else if (pumping == DockPumping.Draining)
            text.Append("PhobosDryDock_StateDraining".Translate(f.FloodedCells.Named("DONE"), f.BasinCells.Named("ALL"), hours.ToString("0.#").Named("HOURS")).Resolve());
        else if (f.FloodedCells >= f.BasinCells) text.Append("PhobosDryDock_StateFlooded".Translate().Resolve());
        else if (f.FloodedCells > 0) text.Append("PhobosDryDock_StatePartly".Translate(f.FloodedCells.Named("DONE"), f.BasinCells.Named("ALL")).Resolve());
        else text.Append("PhobosDryDock_StateDry".Translate().Resolve());
        // The one thing it waits for: why it holds while pumping, else what stops the next flood of a dry dock.
        if (pumping != DockPumping.Still && held != DockRefusal.None)
            text.Append('\n').Append("PhobosDryDock_HeldLine".Translate(Reason(held).Named("REASON")).Resolve());
        else if (pumping == DockPumping.Still && f.FloodedCells < f.BasinCells && CanFlood() is var waits && waits != DockRefusal.None)
            text.Append('\n').Append("PhobosDryDock_WaitsLine".Translate(Reason(waits).Named("REASON")).Resolve());
        // WB16's way out, for the largest hull the dock takes: only while selected, so the water is read only when someone looks.
        if (Find.Selector.IsSelected(parent))
        {
            PhobosDryDockExtension shape = Shape;
            DockBasin basin = Basin;
            int longest = shape.LongestHull(basin), broadest = shape.BroadestHull(basin);
            (bool turns, bool getsOut) = Waterways.LookFrom(basin.Approach(broadest), longest, broadest, parent.Map);
            if (!turns) text.Append('\n').Append("PhobosHarbour_NoBasin".Translate(longest.Named("CELLS")).Resolve());
            if (!getsOut) text.Append('\n').Append("PhobosHarbour_NoWayOut".Translate(broadest.Named("BEAM")).Resolve());
        }
        return text.ToString();
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        PhobosDryDockExtension shape = Shape;
        DryDocks.Draw(Basin, shape, parent.Map);
    }
}

/// <summary>The dry docks on every map, for the removal sweep, and the basin drawn while a gate is placed or selected.</summary>
public static class DryDocks
{
    static readonly List<IntVec3> basinCells = new(), walls = new(), gaps = new();
    static readonly Color BasinColour = new(0.35f, 0.8f, 1f);

    /// <summary>Before the mod is removed: every dock's water taken off at once, so no save holds a terrain that will be gone. How many docks held water.</summary>
    public static int DrainAll()
    {
        int docks = 0;
        LaunchDay.EndAll();
        foreach (Map map in Find.Maps)
        {
            foreach (CompPhobosDryDock dock in new List<CompPhobosDryDock>(CompPhobosDryDock.On(map)))
                if (dock.DrainAtOnce(map) > 0) docks++;
        }
        return docks;
    }

    /// <summary>Whose picture is a ship's button's: her frame's where its Def gives an icon of its own, else hers, since a frame's own picture is a bare square.</summary>
    public static Texture2D IconOf(DockShip ship) => ship.Frame.uiIconPath.NullOrEmpty() ? ship.Ship.uiIcon : ship.Frame.uiIcon;

    /// <summary>
    /// The button that lays a ship down (Framework 0.934.0, YD14): in view with its reason while it cannot be used, and its tooltip lists every stage's goods
    /// and work, so a season's plan can be made before it is pressed. Drawn only for a selected gate.
    /// </summary>
    public static Gizmo LayDownGizmo(CompPhobosDryDock dock, DockShip ship)
    {
        string hull = ship.Ship.label;
        var plan = new StringBuilder("PhobosDryDock_LayDownGizmoDesc".Translate(hull.Named("HULL")).Resolve());
        float pace = ship.Frame.GetModExtension<PhobosStagedBuildExtension>()?.workScale ?? 1f;
        int number = 0;
        foreach (PhobosMapStage stage in StageLists.OfWhole(ship.Frame))
        {
            number++;
            plan.Append('\n').Append("PhobosDryDock_LayDownStage".Translate(number.Named("NUMBER"), stage.label.CapitalizeFirst().Named("STAGE"), stage.CostText.Named("GOODS"),
                (stage.personDays * pace).ToString("0.#").Named("DAYS")).Resolve());
        }
        var lay = new Command_Action
        {
            defaultLabel = "PhobosDryDock_LayDownGizmo".Translate(hull.Named("HULL")),
            defaultDesc = plan.ToString(),
            icon = IconOf(ship),
            action = () => LayDown(dock, ship),
        };
        if (WhyNotLaid(dock, ship) is { } reason) lay.Disable(reason);
        return lay;
    }

    /// <summary>Why this ship cannot be laid down here now, in the player's words, or null. What never changes at this dock comes first.</summary>
    public static string? WhyNotLaid(CompPhobosDryDock dock, DockShip ship)
    {
        if (WhyNever(dock, ship) is { } never) return never;
        if (!ship.Frame.IsResearchFinished)
            return "PhobosDryDock_LayNeedsResearch".Translate(ship.Frame.researchPrerequisites.Where(static one => !one.IsFinished).Select(static one => one.label).ToCommaList(useAnd: true).Named("RESEARCH")).Resolve();
        return WhyNoRoom(dock, ship, out _);
    }

    /// <summary>Why no ship of this kind is ever laid down at this dock (YD33, YD34), or null: her Def names other docks, or she is larger than this one takes.</summary>
    static string? WhyNever(CompPhobosDryDock dock, DockShip ship)
    {
        if (!ship.BuiltAt(dock.parent.def))
            return "PhobosDryDock_LayOtherDock".Translate(ship.Ship.label.Named("HULL"), ship.Docks.Select(static gate => gate.label).ToCommaList(useAnd: false).Named("DOCKS")).Resolve();
        DockBasin basin = dock.Basin;
        int longest = dock.Shape.LongestHull(basin), broadest = dock.Shape.BroadestHull(basin);
        return DryDockRule.Takes(ship.Beam, ship.Length, broadest, longest) ? null
            : "PhobosDryDock_LayTooBig".Translate(ship.Ship.label.Named("HULL"), broadest.Named("BEAM"), longest.Named("LENGTH")).Resolve();
    }

    /// <summary>Why the dock has no room for this ship now, or null and the cells she would lie on.</summary>
    static string? WhyNoRoom(CompPhobosDryDock dock, DockShip ship, out CellRect rect)
    {
        Map map = dock.parent.Map;
        rect = default;
        if (WhyNever(dock, ship) is { } never) return never;
        if (dock.Look().FloodedCells > 0) return "PhobosDryDock_LayWater".Translate().Resolve();
        // It fits: what a dock takes is never more than its basin has room for.
        rect = dock.Basin.HullRect(ship.Beam, ship.Length)!.Value;
        foreach (IntVec3 c in rect)
        {
            if (!c.InBounds(map) || !dock.Shape.IsFloor(map.terrainGrid.TerrainAt(c))) return "PhobosDryDock_LayFloor".Translate().Resolve();
            if (((Thing?)c.GetEdifice(map) ?? c.GetFirstPawn(map)) is { } there) return "PhobosDryDock_LayBlocked".Translate(there.LabelShort.Named("THING")).Resolve();
        }
        return null;
    }

    /// <summary>
    /// Lays a ship's frame down in a drained dock, right behind its gate and facing as the dock faces (YD3, YD14), and says so, or why it would not.
    /// Nothing is paid here: her first stage's goods are brought to her frame.
    /// </summary>
    public static bool LayDown(CompPhobosDryDock dock, DockShip ship)
    {
        ThingWithComps gate = dock.parent;
        ThingDef hull = ship.Frame;
        if (WhyNoRoom(dock, ship, out CellRect rect) is { } reason)
        {
            Messages.Message(reason, gate, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        Thing laid = ThingMaker.MakeThing(hull);
        laid.SetFaction(gate.Faction);
        // Goods lying where she will lie are moved aside, as the game does for a thing that lands (Framework 0.945.1): spawned plainly, she destroyed them.
        Dictionary<ThingDef, int>? lying = Lying(rect, gate.Map);
        GenSpawn.Spawn(laid, Footprints.CellCovering(laid, rect, rect.CenterCell, gate.Rotation), gate.Map, gate.Rotation, WipeMode.VanishOrMoveAside);
        if (lying != null)
        {
            bool kept = lying.All(before => CountOf(before.Key, gate.Map) == before.Value);
            if (Seen.WantsResult("vehicles.dry-dock.goods-kept", kept, gate))
                Seen.Result("vehicles.dry-dock.goods-kept", kept, gate, lying.Keys.Select(static def => def.label).ToCommaList());
        }
        if (!laid.OccupiedRect().Equals(rect))
        {
            // Never expected: her size is checked at start-up, and an even one is set where it lies square (Framework 0.945.0).
            VehicleSystemsMod.Logger.Error($"{hull.defName} lay on {laid.OccupiedRect()}, not on the {rect} it was to be laid on, so it was taken up again.");
            laid.Destroy();
            return false;
        }
        string first = StageLists.Of(hull) is { Count: > 0 } stages ? stages[0].CostText : "";
        Messages.Message("PhobosDryDock_LaidDown".Translate(ship.Ship.label.Named("HULL"), first.Named("GOODS")).CapitalizeFirst(), laid, MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.Wants("vehicles.dry-dock.laid-down", gate)) Seen.Note("vehicles.dry-dock.laid-down", gate, hull.defName);
        return true;
    }

    /// <summary>Each kind of goods lying on these cells and how many of it are on the whole map, to be counted again; null for none.</summary>
    static Dictionary<ThingDef, int>? Lying(CellRect rect, Map map)
    {
        Dictionary<ThingDef, int>? lying = null;
        foreach (IntVec3 c in rect)
            foreach (Thing thing in map.thingGrid.ThingsListAtFast(c))
                if (thing.def.category == ThingCategory.Item && lying?.ContainsKey(thing.def) != true) (lying ??= new())[thing.def] = CountOf(thing.def, map);
        return lying;
    }

    static int CountOf(ThingDef def, Map map) => map.listerThings.ThingsOfDef(def).Sum(static thing => thing.stackCount);

    /// <summary>The basin in blue, its walls green where they hold and red where a wall is wanting, and the way out for its largest hull.</summary>
    public static void Draw(DockBasin basin, PhobosDryDockExtension shape, Map map)
    {
        basinCells.Clear();
        walls.Clear();
        gaps.Clear();
        foreach (IntVec3 c in basin.basin)
            if (c.InBounds(map)) basinCells.Add(c);
        foreach (IntVec3 c in basin.WallCells())
        {
            if (!c.InBounds(map)) continue;
            (CompPhobosDryDock.HoldsWater(c, map) ? walls : gaps).Add(c);
        }
        if (basinCells.Count > 0) GenDraw.DrawFieldEdges(basinCells, BasinColour);
        if (walls.Count > 0) GenDraw.DrawFieldEdges(walls, Color.green);
        if (gaps.Count > 0) GenDraw.DrawFieldEdges(gaps, Color.red);
        int broadest = shape.BroadestHull(basin);
        Waterways.DrawFrom(basin.Approach(broadest), shape.LongestHull(basin), broadest, map);
    }
}

/// <summary>The gate's buttons: the game's own icons, each confirmed to be one the game itself loads.</summary>
[StaticConstructorOnStartup]
public static class DockIcons
{
    public static readonly Texture2D Flood = ContentFinder<Texture2D>.Get("UI/Commands/HoldOpen");
    public static readonly Texture2D Drain = ContentFinder<Texture2D>.Get("UI/Commands/Vent");
    /// <summary>The game's own marker for a party.</summary>
    public static readonly Texture2D Launch = ContentFinder<Texture2D>.Get("Things/Building/Misc/PartySpot");
    public static readonly Texture2D Stop = ContentFinder<Texture2D>.Get("UI/Commands/Halt");
}

/// <summary>
/// Draws the basin while a gate is placed, and refuses a gate that opens onto no water or stands off the dock's floor. The floor is asked for here, not by
/// the gate's terrainAffordanceNeeded (Framework 0.1049.0, YD35): on a bridge or any other foundation the game reads what the foundation can carry and never
/// the floor laid on it (GridsUtility.GetAffordances), so a gate asking for a dock floor could stand on none that lay on a bridge.
/// </summary>
public class PlaceWorker_PhobosDryDock : PlaceWorker
{
    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        if (checkingDef is not ThingDef def || def.GetModExtension<PhobosDryDockExtension>() is not { } shape) return true;
        var basin = new DockBasin(GenAdj.OccupiedRect(loc, rot, def.size), rot, shape.basinLength);
        foreach (IntVec3 c in basin.gate)
            if (!c.InBounds(map) || !shape.IsFloor(map.terrainGrid.TerrainAt(c))) return "PhobosDryDock_PlaceNoFloor".Translate(shape.FloorNames.Named("FLOORS"));
        foreach (IntVec3 c in basin.Mouth())
            if (!c.InBounds(map) || !map.terrainGrid.TerrainAt(c).IsWater) return "PhobosDryDock_PlaceNoSea".Translate();
        return true;
    }

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        Map map = Find.CurrentMap;
        if (map == null || def.GetModExtension<PhobosDryDockExtension>() is not { } shape) return;
        DryDocks.Draw(new DockBasin(GenAdj.OccupiedRect(center, rot, def.size), rot, shape.basinLength), shape, map);
    }
}
