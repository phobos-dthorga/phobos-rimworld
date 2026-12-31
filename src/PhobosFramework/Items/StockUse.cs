using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Items;

/// <summary>
/// Goods used up a little at a time by work done nearby, out of what is stored, with nobody sent to fetch them (Framework 0.1055.0; docs/development/machines-and-chemistry/cell-hall.md, the three
/// uses): a cleaner's bleach, a smith's pickling acid, a water tower's chlorine. One helper, so all take from the same places in the same way.
/// </summary>
public static class StockUse
{
    /// <summary>The first stored stack of a thing nobody has forbidden or reserved, or null.</summary>
    public static Thing? Stored(Map map, ThingDef? def)
    {
        if (def == null) return null;
        List<Thing> all = map.listerThings.ThingsOfDef(def);
        for (int i = 0; i < all.Count; i++)
        {
            Thing thing = all[i];
            if (thing.Spawned && !thing.IsForbidden(Faction.OfPlayer) && thing.IsInAnyStorage() && !map.reservationManager.IsReservedByAnyoneOf(thing, Faction.OfPlayer)) return thing;
        }
        return null;
    }

    /// <summary>Uses so many of a thing, from as many stacks as it takes. Returns how many were used.</summary>
    public static int Use(Map map, ThingDef? def, int count)
    {
        int used = 0;
        while (used < count && Stored(map, def) is { } stack) used += Stacks.Spend(new[] { stack }, count - used);
        return used;
    }
}
