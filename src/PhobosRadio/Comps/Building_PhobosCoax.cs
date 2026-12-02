using System.Collections.Generic;
using Phobos.Framework;
using PipeSystem;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// One cell of coax (Radio 0.157.0). The game lets one grade be ordered over another, by the replaceTag they share, but only clears away an
/// old power conduit or a building that fills its cell, so a new cable takes the old one out itself. It does so before it joins the net:
/// the pipe library then rebuilds the net without the old cell and adds this one, and the routes kept for it are worked out again.
/// Coax laid before this version stays the library's own class, and is replaced the same way.
/// </summary>
public class Building_PhobosCoax : Building_Pipe
{
    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        if (!respawningAfterLoad) TakeOutOld(map);
        base.SpawnSetup(map, respawningAfterLoad);
    }

    private void TakeOutOld(Map map)
    {
        List<Thing> here = map.thingGrid.ThingsListAt(Position);
        for (int i = here.Count - 1; i >= 0; i--)
        {
            Thing old = here[i];
            if (old == this || old is not Building_Pipe || !GenConstruct.HasMatchingReplacementTag(def, old.def)) continue;
            string was = old.def.label;
            GenSpawn.Refund(old, map, CellRect.Empty);
            if (Seen.Wants("radio.coax-replaced", this, def.defName)) Seen.Note("radio.coax-replaced", this, def.label + " over " + was, def.defName);
            return;
        }
    }
}
