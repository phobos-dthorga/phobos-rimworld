using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;

namespace Phobos.Framework.Environment;

/// <summary>
/// The ground near a fire: where nothing should be left standing by itself (Framework 0.403.0; the owner's report of 2 Dec 2026 of vehicles driven
/// to a fire and parked in it). Marked from the map's fires when someone asks, at most once a second, and a map with no fire answers at once.
/// </summary>
public static class FireGround
{
    /// <summary>How far from a fire counts as near: room for it to spread while the work goes on (authored).</summary>
    const float NearCells = 10f;
    const int KeepTicks = 60;

    sealed class Marks
    {
        public int at = int.MinValue / 2;
        public BoolGrid? near;
    }

    static readonly ConditionalWeakTable<Map, Marks> marks = new();

    /// <summary>Whether a fire burns within <see cref="NearCells"/> of this cell.</summary>
    public static bool Near(IntVec3 cell, Map map)
    {
        List<Thing> fires = map.listerThings.ThingsOfDef(ThingDefOf.Fire);
        if (fires.Count == 0 || !cell.InBounds(map)) return false;
        Marks here = marks.GetOrCreateValue(map);
        int now = Find.TickManager.TicksGame;
        if (here.near == null || now < here.at || now - here.at >= KeepTicks)
        {
            here.at = now;
            if (here.near == null) here.near = new BoolGrid(map);
            else here.near.Clear();
            int cells = GenRadial.NumCellsInRadius(NearCells);
            for (int f = 0; f < fires.Count; f++)
            {
                for (int i = 0; i < cells; i++)
                {
                    IntVec3 beside = fires[f].Position + GenRadial.RadialPattern[i];
                    if (beside.InBounds(map)) here.near[beside] = true;
                }
            }
        }
        return here.near[cell];
    }
}
