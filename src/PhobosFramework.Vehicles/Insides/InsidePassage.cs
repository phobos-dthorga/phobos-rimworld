using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Framework.Insides;

/// <summary>
/// Going through the way into or out of a walk-in inside, and closing an inside's map (Framework 0.723.0; docs/development/walk-in-machines.md,
/// WR1). Moved from the vehicle cabins (<c>VehicleCabins.Move</c> and <c>CloseMap</c>, Framework 0.211.1 and the fault-read of 25 Nov 2026,
/// C8) into the core, so a walk-in machine goes in and out the same way; the cabins call these. The vehicle part's again since Framework
/// 0.954.0 (slice fh-s2.2), with the walk-in machines.
/// </summary>
public static class InsidePassage
{
    /// <summary>
    /// Puts a person through the door, as the game's own portals do: drafted stays drafted, ordered work is cleared, a lord is told they
    /// left. Whatever they carry comes with them. False, with a message, where there is nowhere to stand.
    /// </summary>
    public static bool Move(Pawn pawn, Map to, IntVec3 cell, Thing near)
    {
        if (!cell.IsValid || !cell.InBounds(to) || !cell.Standable(to)) cell = CellFinder.StandableCellNear(cell.IsValid ? cell : to.Center, to, 6f);
        if (!cell.IsValid)
        {
            Messages.Message("PhobosInside_NoRoom".Translate(pawn.LabelShort.Named("PAWN")), near, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        bool drafted = pawn.IsPlayerControlled && pawn.Drafted;
        bool fireAtWill = pawn.drafter?.FireAtWill ?? true;
        pawn.DeSpawnOrDeselect();
        GenSpawn.Spawn(pawn, cell, to, Rot4.Random);
        if (drafted && pawn.drafter != null)
        {
            pawn.drafter.Drafted = true;
            pawn.drafter.FireAtWill = fireAtWill;
        }
        pawn.mindState.priorityWork.ClearPrioritizedWorkAndJobQueue();
        pawn.GetLord()?.Notify_PawnLost(pawn, PawnLostCondition.ExitedMap);
        return true;
    }

    /// <summary>Where someone coming out of a building or vehicle stands: a free cell beside it, else the nearest one.</summary>
    public static IntVec3 Beside(Thing thing)
    {
        Map map = thing.Map;
        foreach (IntVec3 cell in thing.OccupiedRect().ExpandedBy(1).EdgeCells)
        {
            if (cell.InBounds(map) && cell.Standable(map)) return cell;
        }
        return CellFinder.StandableCellNear(thing.Position, map, 8f);
    }

    /// <summary>
    /// Everything movable left on an inside's map is set down near a cell on another map. Since the fault-read of 16 Dec 2026 (A12) that
    /// includes what the player built in there (a shelf, a lamp), packed as the game packs a building to move it; the inside's own fixtures
    /// are none of the player's to build and stay. A thing with nowhere free near the cell is tried near the map's middle, then handed to
    /// <paramref name="keep"/> where the caller has somewhere to hold it (a machine's stores, a vehicle's cargo); only what none of those
    /// takes is lost, and named to the player.
    /// </summary>
    public static void SetDownLeftovers(Map inside, Map to, IntVec3 near, System.Func<Thing, bool>? keep = null)
    {
        List<string>? lost = null;
        foreach (Thing thing in inside.listerThings.AllThings.Where(static t => t.def.category == ThingCategory.Item || PlayersBuilding(t)).ToList())
        {
            Thing moving = thing.def.category == ThingCategory.Item ? thing : thing.MakeMinified();
            if (moving == null) continue;
            if (moving.Spawned) moving.DeSpawn();
            if (GenPlace.TryPlaceThing(moving, near, to, ThingPlaceMode.Near)) continue;
            if (GenPlace.TryPlaceThing(moving, to.Center, to, ThingPlaceMode.Near)) continue;
            if (keep != null && keep(moving)) continue;
            (lost ??= new List<string>()).Add(moving.LabelShort);
            moving.Destroy(DestroyMode.Vanish);
        }
        if (lost != null)
            Messages.Message("PhobosInside_LeftoversLost".Translate(string.Join(", ", lost).Named("THINGS")), new TargetInfo(near, to), MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>A building the player put up inside (it could be built and packed), as against the inside's own fixtures, which can be neither.</summary>
    static bool PlayersBuilding(Thing thing) =>
        thing.def.category == ThingCategory.Building && thing.def.Minifiable && thing.def.BuildableByPlayer && !thing.Destroyed;

    /// <summary>
    /// Closes an inside's map (the game's own way), keeping the view the player had (fault-read 25 Nov 2026, C8): the game's call sets the
    /// world view off, which pulled the player off the world map whenever a caravan's cabin closed.
    /// </summary>
    public static void CloseMap(Map inside)
    {
        WorldRenderMode wanted = Find.World.renderer.wantedMode;
        PocketMapUtility.DestroyPocketMap(inside);
        Find.World.renderer.wantedMode = wanted;
    }
}
