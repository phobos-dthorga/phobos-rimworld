using System.Collections.Generic;
using Phobos.Factory.Rules;
using RimWorld;
using Verse;

namespace Phobos.Factory;

/// <summary>
/// How many storage buildings this mod's belt rules could touch, counted as they spawn, despawn and switch (0.17.1, the owner's
/// recording of 6 Dec 2026: the pull's prefix took 0.2 ms a tick, nearly all of it finding that the building beside a belt was
/// another belt or a hopper left on). While no hopper is switched off and none obeys its filter, the pull's prefix has nothing to do
/// anywhere and returns at once; while no ordinary storage is switched on, neither does its postfix, nor a machine's input cell.
/// <para>Since 0.19.1 (the owner's recording of 10 Dec 2026: the prefix still took 0.23 ms a tick once one hopper anywhere was switched
/// off) the cells such storage stands on are kept too, so a pull beside any other building asks one set and returns.</para>
/// <para>Counted per game: the first count in a new game starts from nothing, and a count from an earlier game reads as none.</para>
/// <para>Cost: two static reads and a compare per pull while nothing is counted, one set lookup while something is; a few comp reads
/// per building as it spawns or switches.</para>
/// </summary>
public static class BeltGate
{
    private static Game? countedFor;
    private static int prefixActs;
    private static int switchedOn;

    /// <summary>The cells of spawned storage the pull's prefix acts on, by map and cell (<see cref="Key"/>).</summary>
    private static readonly HashSet<long> prefixCells = new();

    /// <summary>Whether any hopper is switched off or obeys its filter (<see cref="BeltRule.PrefixActs"/>).</summary>
    public static bool PrefixMatters => prefixActs > 0 && countedFor == Current.Game;

    /// <summary>Whether any ordinary storage is switched on (<see cref="BeltRule.IsSwitchedOn"/>).</summary>
    public static bool PullMatters => switchedOn > 0 && countedFor == Current.Game;

    /// <summary>Whether storage the pull's prefix acts on stands on this cell. Read only while <see cref="PrefixMatters"/>.</summary>
    public static bool PrefixActsAt(Map map, IntVec3 cell) => cell.InBounds(map) && prefixCells.Contains(Key(map, cell));

    private static long Key(Map map, IntVec3 cell) => ((long)map.uniqueID << 32) | (uint)map.cellIndices.CellToIndex(cell);

    /// <summary>Counts a spawned building's switch in (<paramref name="sign"/> 1) or out (−1), on the map it stands or stood on.</summary>
    internal static void Count(CompBeltAccess access, int sign, Map map)
    {
        if (access.parent is not Building_Storage storage) return;
        if (countedFor != Current.Game)
        {
            countedFor = Current.Game;
            prefixActs = switchedOn = 0;
            prefixCells.Clear();
        }
        bool mayTake = access.BeltsMayTake, startsOn = access.Props.startsOn;
        if (BeltRule.PrefixActs(mayTake, startsOn, BeltAccess.ObeysFilter(storage)))
        {
            prefixActs = System.Math.Max(0, prefixActs + sign);
            foreach (IntVec3 cell in storage.OccupiedRect())
            {
                if (!cell.InBounds(map)) continue;
                if (sign > 0) prefixCells.Add(Key(map, cell));
                else prefixCells.Remove(Key(map, cell));
            }
        }
        if (BeltRule.IsSwitchedOn(mayTake, startsOn)) switchedOn = System.Math.Max(0, switchedOn + sign);
    }
}
