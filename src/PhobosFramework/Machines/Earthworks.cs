using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;
using Verse.AI;

// Framework 0.848.0 (docs/development/vehicle-excavator.md, "4. Earthworks for defence", slice fossor-s4): ditches, earth banks, firing positions and
// bunds. Each is the game's own build order on ground that can be dug, listed in the digging list, so people dig them by hand at the ordinary rate and
// a digging machine works the same order faster (the design's "the machine is faster, never the only way"). What they do is data on their Defs: how
// a wheeled and a tracked vehicle cross them, whether they give the soil a bank is thrown up from, and whether they hold a spill.
namespace Phobos.Framework.Machines;

/// <summary>
/// What an earthwork is (Framework 0.848.0), on its TerrainDef or ThingDef. People cross it at its own path cost, as any terrain or building; vehicles
/// cross it at these costs instead, worked out at start-up for every vehicle design of any mod by whether it runs on tracks or on wheels
/// (D'thorga Framework's Vehicle Framework part). A cost of <see cref="Impassable"/> or more is no way through.
/// </summary>
public class PhobosEarthworkExtension : DefModExtension
{
    /// <summary>Vehicle Framework's own cost for a cell no vehicle may enter.</summary>
    public const int Impassable = 10000;

    /// <summary>A wheeled vehicle's path cost over it; <see cref="Impassable"/> to send it round. Below 0: left to the vehicle's own Def.</summary>
    public int wheeledCost = -1;
    /// <summary>A tracked vehicle's path cost over it, which crosses slowly what a wheel cannot. Below 0: left to the vehicle's own Def.</summary>
    public int trackedCost = -1;
    /// <summary>Whether digging it throws up the soil an earth bank beside it is built from (a ditch, a firing position's pit).</summary>
    public bool givesSpoil;
    /// <summary>Whether it is built from the soil of a ditch or a pit beside it, so it may only be laid out beside one (an earth bank).</summary>
    public bool needsSpoil;
    /// <summary>Whether a spill cannot run through it (a bund, a bank): what leaks or burns on one side stays there.</summary>
    public bool holdsSpill;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (givesSpoil && needsSpoil) yield return "an earthwork cannot both give the spoil and need it";
    }
}

/// <summary>
/// An earth bank is thrown up from the soil dug out beside it (Framework 0.848.0; the design: "needs the soil from a ditch or a pit beside it"): it may
/// be laid out only on a cell touching, side or corner, a ditch or a firing position's pit, dug or still to be dug. A cell is soil on the move, never
/// carried across the map, so the bank stands where the spade throws it [A].
/// </summary>
public class PlaceWorker_PhobosSpoilBeside : PlaceWorker
{
    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        foreach (IntVec3 cell in GenAdj.CellsAdjacent8Way(new TargetInfo(loc, map)))
        {
            if (cell.InBounds(map) && Earthworks.GivesSpoilAt(cell, map)) return true;
        }
        return "PhobosEarthwork_NeedsSpoil".Translate();
    }
}

/// <summary>What the earthworks do on a map (Framework 0.848.0): where spoil lies, and whether a bund holds a building's spill.</summary>
public static class Earthworks
{
    /// <summary>The earthwork figures of a terrain or a building, if it is one.</summary>
    public static PhobosEarthworkExtension? Of(BuildableDef? def) => def?.GetModExtension<PhobosEarthworkExtension>();

    /// <summary>Whether a ditch or a pit is here, or ordered here: its terrain, or a blueprint or frame of one.</summary>
    public static bool GivesSpoilAt(IntVec3 cell, Map map)
    {
        if (Of(map.terrainGrid.TopTerrainAt(cell))?.givesSpoil == true) return true;
        List<Thing> things = map.thingGrid.ThingsListAtFast(cell);
        for (int i = 0; i < things.Count; i++)
        {
            BuildableDef? building = things[i] switch
            {
                Blueprint_Build blueprint => blueprint.def.entityDefToBuild,
                Frame frame => frame.def.entityDefToBuild,
                _ => null,
            };
            if (Of(building)?.givesSpoil == true) return true;
        }
        return false;
    }

    /// <summary>Whether a cell stops a spill: a bund or a bank, or anything filling it whole (a wall, rock, another tank).</summary>
    static bool HoldsSpillAt(IntVec3 cell, Map map)
    {
        if (map.edificeGrid[cell] is not { } edifice) return false;
        return Of(edifice.def)?.holdsSpill == true || edifice.def.Fillage == FillCategory.Full;
    }

    /// <summary>
    /// Whether a bund closes round this ground (a tank's footprint), so that what spills from it, or burns, stays inside: <paramref name="inside"/> is
    /// every cell held, the footprint included, or empty when nothing holds it. The footprint itself is ground, whatever stands on it. A look
    /// reaches at most <see cref="EarthworkRule.MostCellsHeld"/> cells, so it never searches the map.
    /// </summary>
    public static bool Held(CellRect footprint, Map map, out List<IntVec3> inside)
    {
        inside = new List<IntVec3>();
        var start = new List<GridCell>();
        foreach (IntVec3 cell in footprint.ExpandedBy(1).Cells) start.Add(new GridCell(cell.x, cell.z));
        bool held = EarthworkRule.Held(map.Size.x, map.Size.z, start, c =>
        {
            var cell = new IntVec3(c.X, 0, c.Z);
            return !footprint.Contains(cell) && cell.InBounds(map) && HoldsSpillAt(cell, map);
        }, EarthworkRule.MostCellsHeld, out List<GridCell> cells);
        if (!held) return false;
        foreach (GridCell c in cells) inside.Add(new IntVec3(c.X, 0, c.Z));
        return true;
    }
}

/// <summary>
/// Notes a raid meeting a ditch (Framework 0.848.0, slice fossor-s4's "done when"), for the seen-in-play notes only: with them off it costs one look at a
/// setting a tick. With them on, every 250 ticks it looks at the colony's enemies on the map and notes the first standing in a ditch.
/// </summary>
public class MapComponent_PhobosEarthworks : MapComponent
{
    const int LookEvery = 250;

    public MapComponent_PhobosEarthworks(Map map) : base(map) { }

    public override void MapComponentTick()
    {
        if (!Seen.On || Find.TickManager.TicksGame % LookEvery != 0) return;
        foreach (IAttackTarget target in map.attackTargetsCache.TargetsHostileToColony)
        {
            if (target.Thing is not Pawn pawn || !pawn.Spawned || Of(map.terrainGrid.TopTerrainAt(pawn.Position)) is not { wheeledCost: >= 0 } ditch) continue;
            TerrainDef terrain = map.terrainGrid.TopTerrainAt(pawn.Position);
            if (!Seen.Wants("framework.ditch-met", pawn, terrain.defName)) continue;
            Seen.Note("framework.ditch-met", pawn, terrain.defName, terrain.defName,
                new[] { new KeyValuePair<string, double>("pathCost", terrain.pathCost), new KeyValuePair<string, double>("wheeled", ditch.wheeledCost) });
            return;
        }
    }

    static PhobosEarthworkExtension? Of(TerrainDef terrain) => Earthworks.Of(terrain) is { givesSpoil: true } work ? work : null;
}
