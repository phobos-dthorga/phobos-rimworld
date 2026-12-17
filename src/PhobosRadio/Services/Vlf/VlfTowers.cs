using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A VLF station's towers as a building of their own, north of its hall (Radio 0.514.0; the owner's card vlf-tower-passing, 17 Dec 2026: "Split the hall
/// from the towers"): the hall stays solid, the towers' ground is crossed slowly between them. The towers stand only where a hall of theirs (built, or a
/// blueprint or frame) says they go; placing a hall lays its towers' blueprint too, so the player places one thing. The place workers ask here and show the
/// answer; nothing here draws.
/// <para>Cost: each call looks at the things in one or two cells, and at most the towers' cells for a roof (72 for the great station's, 6 by 12).</para>
/// </summary>
public static class VlfTowers
{
    /// <summary>The station Def a thing is or will be: a hall itself, or the hall a blueprint or frame builds.</summary>
    static CompProperties_VlfStation? HallProps(Thing thing) =>
        (thing.def.entityDefToBuild as ThingDef ?? thing.def).GetCompProperties<CompProperties_VlfStation>();

    /// <summary>The towers standing on a hall's towers' ground, of the Def it names and on that ground exactly; null when none are.</summary>
    public static Thing? StandingFor(Thing hall, CompProperties_VlfStation props)
    {
        if (props.towers is not { } towersDef || hall.Map is not { } map) return null;
        CellRect rect = props.TowersRect(hall.OccupiedRect());
        if (!rect.CenterCell.InBounds(map)) return null;
        foreach (Thing thing in rect.CenterCell.GetThingList(map))
            if (thing.def == towersDef && thing.OccupiedRect() == rect) return thing;
        return null;
    }

    /// <summary>Whether towers of this Def may stand on this ground: a hall of theirs (built, or to be) just south of it, laid for them, and open sky.</summary>
    public static AcceptanceReport MayStand(ThingDef towersDef, CellRect rect, Map map)
    {
        IntVec3 south = new(rect.minX + (rect.Width - 1) / 2, 0, rect.minZ - 1);
        bool hall = false;
        if (south.InBounds(map))
            foreach (Thing thing in south.GetThingList(map))
                if (HallProps(thing) is { } props && props.towers == towersDef && props.TowersRect(thing.OccupiedRect()) == rect)
                {
                    hall = true;
                    break;
                }
        if (!hall) return "PhobosVlf_TowersNeedHall".Translate(towersDef.label.Named("TOWERS"));
        foreach (IntVec3 cell in rect)
            if (cell.InBounds(map) && cell.Roofed(map)) return "PhobosVlf_TowersUnderRoof".Translate();
        return true;
    }

    /// <summary>The cell the towers are placed at for their ground, as the game places a building north-facing (the inverse of GenAdj.OccupiedRect).</summary>
    public static IntVec3 PlaceFor(CellRect rect) => new(rect.minX + (rect.Width - 1) / 2, 0, rect.minZ + (rect.Height - 1) / 2);

    /// <summary>
    /// Lays a just-placed hall's towers behind it: their blueprint, or in god mode the towers themselves, as the game does for the hall. Not where towers
    /// of theirs already stand or wait to be built. Refused, with the game's reason, where their ground is not free: the player builds them from the
    /// Architect menu once it is.
    /// </summary>
    public static AcceptanceReport LayFor(ThingDef hallDef, IntVec3 loc, Rot4 rot, Map map)
    {
        if (hallDef.GetCompProperties<CompProperties_VlfStation>() is not { towers: { } towersDef } props) return true;
        CellRect rect = props.TowersRect(GenAdj.OccupiedRect(loc, rot, hallDef.size));
        IntVec3 at = PlaceFor(rect);
        if (at.InBounds(map))
            foreach (Thing thing in at.GetThingList(map))
                if ((thing.def == towersDef || thing.def.entityDefToBuild == towersDef) && thing.OccupiedRect() == rect) return true;
        AcceptanceReport may = GenConstruct.CanPlaceBlueprintAt(towersDef, at, Rot4.North, map, DebugSettings.godMode);
        if (!may.Accepted) return may;
        if (DebugSettings.godMode)
        {
            Thing towers = ThingMaker.MakeThing(towersDef);
            towers.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(towers, at, map, Rot4.North);
        }
        else
        {
            GenConstruct.PlaceBlueprintForBuild(towersDef, at, map, Rot4.North, Faction.OfPlayer, null);
        }
        if (Seen.Wants("radio.vlf-towers-laid", null, towersDef.defName))
            Seen.Note("radio.vlf-towers-laid", null, DebugSettings.godMode ? "built" : "blueprint", towersDef.defName);
        return true;
    }
}
