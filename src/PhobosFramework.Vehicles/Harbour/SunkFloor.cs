using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using RimWorld;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// On a floor that is a box standing on the ground or the sea bed (Framework 0.1052.0; slice sub-yd-s11, YD36 of docs/development/archive/strategic-submarine-yard.md): it needs
/// nothing under it, so a bridge too weak for heavy buildings that it is laid on is taken up as it is finished, and its goods given back. A bridge that bears them stays.
/// </summary>
public class PhobosSunkFloorExtension : DefModExtension
{
}

/// <summary>
/// Takes up the weak bridge under a sunk floor (<see cref="PhobosSunkFloorExtension"/>). It has to go: on a bridge the game asks the bridge alone what a cell can carry, so no wall and no
/// gate could be set on the floor laid there, and a wooden bridge that burned would take the dock with it.
/// Cost: one look in a small set each time any cell's floor changes, and nothing in a game with no such floor. Nothing is saved.
/// </summary>
public sealed class MapComponent_PhobosSunkFloors : MapComponent
{
    static HashSet<TerrainDef>? floors;
    static HashSet<TerrainDef> Floors => floors ??= DefDatabase<TerrainDef>.AllDefsListForReading.Where(static floor => floor.HasModExtension<PhobosSunkFloorExtension>()).ToHashSet();

    public MapComponent_PhobosSunkFloors(Map map) : base(map)
    {
    }

    /// <summary>Whether a floor stands on the ground by itself.</summary>
    public static bool IsSunk(TerrainDef? floor) => floor != null && Floors.Contains(floor);

    public override void FinalizeInit()
    {
        base.FinalizeInit();
        if (Floors.Count == 0) return;
        map.events.TerrainChanged -= Changed;
        map.events.TerrainChanged += Changed;
    }

    public override void MapRemoved()
    {
        map.events.TerrainChanged -= Changed;
        base.MapRemoved();
    }

    void Changed(IntVec3 c)
    {
        if (!Floors.Contains(map.terrainGrid.TerrainAt(c)) || map.terrainGrid.FoundationAt(c) is not { } bridge || bridge.affordances.Contains(TerrainAffordanceDefOf.Heavy)) return;
        // Taking it up asks this again for the cell, and finds no bridge there.
        map.terrainGrid.RemoveFoundation(c);
        if (Seen.Wants("vehicles.sunk-floor.bridge-up", null, bridge.defName)) Seen.Note("vehicles.sunk-floor.bridge-up", null, bridge.label, bridge.defName);
    }
}
