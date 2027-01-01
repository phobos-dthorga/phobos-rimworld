using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Medical.BroughtBack;

/// <summary>Where a promised body keeps (SV170): a free place in the player's own storage that takes it and is cold enough now. Never a place of our own choosing.</summary>
public static class ColdPlaces
{
    /// <summary>Whether there is one for this body at all.</summary>
    public static bool Any(Map map, Thing body) => Find(map, body, null, nearest: false).IsValid;

    /// <summary>The nearest one this person could carry it to, or none.</summary>
    public static IntVec3 For(Pawn carrier, Thing body) => Find(carrier.Map, body, carrier, nearest: true);

    static IntVec3 Find(Map map, Thing body, Pawn? carrier, bool nearest)
    {
        IntVec3 best = IntVec3.Invalid;
        int near = int.MaxValue;
        List<SlotGroup> stores = map.haulDestinationManager.AllGroupsListInPriorityOrder;
        for (int i = 0; i < stores.Count; i++)
        {
            if (!stores[i].parent.Accepts(body)) continue;
            List<IntVec3> cells = stores[i].CellsList;
            for (int c = 0; c < cells.Count; c++)
            {
                int far = cells[c].DistanceToSquared(body.Position);
                // The cheap questions first: how far, then how cold, and only then whether it is free.
                if (far >= near || !GameComponent_PhobosReturns.IsCold(cells[c], map) || !StoreUtility.IsGoodStoreCell(cells[c], map, body, carrier, Faction.OfPlayer)) continue;
                if (carrier != null && !carrier.CanReach(cells[c], Verse.AI.PathEndMode.ClosestTouch, carrier.NormalMaxDanger())) continue;
                if (!nearest) return cells[c];
                (best, near) = (cells[c], far);
            }
        }
        return best;
    }
}
