using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Shows a VLF station's aerial field while it is placed, and refuses a place where the field would run off the map (fault-read 16 Dec 2026, F8).
/// A field built on later puts the station off the air, with the reason, rather than refusing the hut. A station whose towers stand on its own
/// footprint (Radio 0.512.0) is refused where a roof already covers its towers' ground; the game itself keeps it on the map and off other buildings.
/// Presentation and placing only.
/// </summary>
public class PlaceWorker_VlfAerial : PlaceWorker
{
    static Phobos.Radio.CompProperties_VlfStation? Props(BuildableDef def) => (def as ThingDef)?.GetCompProperties<Phobos.Radio.CompProperties_VlfStation>();

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        if (Props(def) is not { } props || props.TowersOnFootprint || props.aerialField.x * props.aerialField.z == 0) return;
        Map map = Find.CurrentMap;
        GenDraw.DrawFieldEdges(props.AerialCells(GenAdj.OccupiedRect(center, rot, def.size)).FindAll(cell => cell.InBounds(map)), ghostCol);
    }

    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        if (Props(checkingDef) is not { } props || checkingDef is not ThingDef def) return true;
        foreach (IntVec3 cell in props.AerialCells(GenAdj.OccupiedRect(loc, rot, def.size)))
        {
            if (!cell.InBounds(map))
            {
                // The game refuses a footprint off the map by itself.
                if (props.TowersOnFootprint) continue;
                return "PhobosVlf_AerialOffMap".Translate();
            }
            if (props.TowersOnFootprint && cell.Roofed(map)) return "PhobosVlf_TowersUnderRoof".Translate();
        }
        return true;
    }
}
