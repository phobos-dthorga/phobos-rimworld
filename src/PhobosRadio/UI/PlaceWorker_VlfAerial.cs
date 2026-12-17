using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Shows a VLF station's towers' ground while its hall is placed, and refuses a place where that ground would run off the map (fault-read 16 Dec 2026, F8).
/// For a hall whose towers are a building of their own (Radio 0.514.0), the towers are drawn there as a ghost, and placing the hall lays their blueprint
/// (<see cref="VlfTowers.LayFor"/>); where their ground is not free, a message says why. An old station's field built on later puts it off the air, with
/// the reason, rather than refusing the hut. Presentation and placing only.
/// </summary>
public class PlaceWorker_VlfAerial : PlaceWorker
{
    static CompProperties_VlfStation? Props(BuildableDef def) => (def as ThingDef)?.GetCompProperties<CompProperties_VlfStation>();

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        if (Props(def) is not { } props || thing != null) return;
        CellRect rect = props.TowersRect(GenAdj.OccupiedRect(center, rot, def.size));
        if (rect.Area == 0) return;
        Map map = Find.CurrentMap;
        GenDraw.DrawFieldEdges(props.AerialCells(GenAdj.OccupiedRect(center, rot, def.size)).FindAll(cell => cell.InBounds(map)), ghostCol);
        if (props.towers is { } towers)
            GhostDrawer.DrawGhostThing(VlfTowers.PlaceFor(rect), Rot4.North, towers, null, ghostCol, AltitudeLayer.Blueprint, drawPlaceWorkers: false);
    }

    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        if (Props(checkingDef) is not { } props || checkingDef is not ThingDef def) return true;
        foreach (IntVec3 cell in props.AerialCells(GenAdj.OccupiedRect(loc, rot, def.size)))
            if (!cell.InBounds(map)) return "PhobosVlf_AerialOffMap".Translate();
        return true;
    }

    public override void PostPlace(Map map, BuildableDef def, IntVec3 loc, Rot4 rot)
    {
        if (def is not ThingDef hall || Props(hall) is not { HasTowers: true }) return;
        AcceptanceReport laid = VlfTowers.LayFor(hall, loc, rot, map);
        if (!laid.Accepted) Messages.Message("PhobosVlf_TowersNotLaid".Translate(laid.Reason.Named("REASON")), MessageTypeDefOf.RejectInput, false);
    }
}
