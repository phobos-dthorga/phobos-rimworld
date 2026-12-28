using Verse;

namespace Phobos.Framework.Buildings;

/// <summary>
/// Where a thing must be set to cover given cells (Framework 0.945.0). A thing an odd number of cells wide and long lies about its own cell; an even one
/// lies half a cell to one side, and to which side goes by its facing. A vehicle's side is not a building's (Vehicle Framework turns west to east and
/// south to north before it works out a vehicle's cells, and patches the game's own answer for one), so the thing itself is asked, never a sum of ours.
/// </summary>
public static class Footprints
{
    /// <summary>
    /// The cell to spawn a thing at, turned as given, so that it covers exactly these cells: <paramref name="near"/> where it does so already, else the
    /// cell beside it that does, else <paramref name="near"/> again (no cell can: the thing is another size). The thing must not be on a map yet; its
    /// place and facing are left as the answer has them, and spawning sets both anyway.
    /// </summary>
    public static IntVec3 CellCovering(Thing thing, CellRect cells, IntVec3 near, Rot4 facing)
    {
        thing.Rotation = facing;
        if (Covers(thing, cells, near)) return near;
        foreach (IntVec3 step in GenAdj.AdjacentCells)
            if (Covers(thing, cells, near + step)) return near + step;
        thing.Position = near;
        return near;
    }

    static bool Covers(Thing thing, CellRect cells, IntVec3 at)
    {
        thing.Position = at;
        return thing.OccupiedRect().Equals(cells);
    }
}
