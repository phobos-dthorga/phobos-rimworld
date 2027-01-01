using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// The rails of a gantry crane on a map (Framework 0.1054.0; docs/development/machines-and-chemistry/heavy-lifts.md, HM233): flat strips the player lays, which people and
/// vehicles cross freely. A cell of rail with a roof over it, or a building on it that nobody can stand in, is no rail to a crane, so its track ends there.
/// </summary>
public static class CraneRails
{
    public static bool Sound(Map map, ThingDef rail, int x, int z)
    {
        var cell = new IntVec3(x, 0, z);
        return cell.InBounds(map) && map.thingGrid.ThingAt(cell, rail) != null && !cell.Roofed(map) && cell.GetEdifice(map) is null or { def.passability: Traversability.Standable };
    }

    /// <summary>The pair of rails a control post stands at.</summary>
    public static CraneTrackFault Find(Thing post, ThingDef rail, out CraneTrack track)
    {
        Map map = post.Map;
        return CraneTrackRule.Find((x, z) => Sound(map, rail, x, z), GenAdj.CellsAdjacentCardinal(post).Select(static cell => (cell.x, cell.z)), out track);
    }

    public static bool IsPost(ThingDef def, out CompProperties_PhobosGantryCrane props) => (props = def.GetCompProperties<CompProperties_PhobosGantryCrane>()) != null;

    static readonly HashSet<(int x, int z)> laid = new();
    static readonly List<IntVec3> wanting = new(), lying = new();
    static int shownAt = -1;
    static Map? shownFor;

    /// <summary>Every piece of rail on the map, planned ones too, looked for again four times a second while somebody is placing something.</summary>
    static void LookAgain(Map map, ThingDef rail)
    {
        int now = Mathf.FloorToInt(Time.realtimeSinceStartup * 4f);
        if (now == shownAt && map == shownFor) return;
        shownAt = now;
        shownFor = map;
        laid.Clear();
        lying.Clear();
        wanting.Clear();
        void Lay(ThingDef? what)
        {
            if (what == null) return;
            foreach (Thing thing in map.listerThings.ThingsOfDef(what))
                if (laid.Add((thing.Position.x, thing.Position.z))) lying.Add(thing.Position);
        }
        Lay(rail);
        Lay(rail.blueprintDef);
        Lay(rail.frameDef);
        foreach ((int x, int z) in CraneTrackRule.Wanting(laid))
        {
            var cell = new IntVec3(x, 0, z);
            if (cell.InBounds(map)) wanting.Add(cell);
        }
    }

    /// <summary>Shows where the second rail belongs, for one that has none beside it, and for a control post the rails it may stand at.</summary>
    public static void Show(Map map, ThingDef rail, bool forPost)
    {
        LookAgain(map, rail);
        if (wanting.Count > 0) GenDraw.DrawFieldEdges(wanting, Color.yellow);
        if (forPost && lying.Count > 0) GenDraw.DrawFieldEdges(lying);
    }
}

/// <summary>Open sky only. While rails or a post are being placed, the cells where a second rail belongs are outlined.</summary>
public class PlaceWorker_PhobosCrane : PlaceWorker_NotUnderRoof
{
    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        Map map = thing?.MapHeld ?? Find.CurrentMap;
        if (CraneRails.IsPost(def, out CompProperties_PhobosGantryCrane props))
        {
            if (props.rail != null) CraneRails.Show(map, props.rail, forPost: true);
        }
        else CraneRails.Show(map, def, forPost: false);
    }
}

/// <summary>The hall a travelling hoist works in, on a map (Framework 0.1068.0, HM250).</summary>
public static class HoistHalls
{
    /// <summary>What a beam can rest on and cannot pass: a wall, a door or rock, which hold a roof up and fill their cell.</summary>
    static bool Wall(Map map, int x, int z)
    {
        var cell = new IntVec3(x, 0, z);
        return cell.InBounds(map) && cell.GetEdifice(map) is { def: { holdsRoof: true, Fillage: FillCategory.Full } };
    }

    static bool Clear(Map map, int x, int z)
    {
        var cell = new IntVec3(x, 0, z);
        return cell.InBounds(map) && cell.Roofed(map) && !Wall(map, x, z);
    }

    public static CraneTrackFault Find(Map map, IntVec3 post, out CraneTrack track) => HallTrackRule.Find((x, z) => Wall(map, x, z), (x, z) => Clear(map, x, z), post.x, post.z, out track);

    static IntVec3 shownAt = IntVec3.Invalid;
    static int shownTick = -1;
    static readonly List<IntVec3> shown = new();

    /// <summary>Outlines the hall a hoist would have from here, looked for again as the place changes and twice a second.</summary>
    public static void Show(Map map, IntVec3 post)
    {
        int now = Mathf.FloorToInt(Time.realtimeSinceStartup * 2f);
        if (post != shownAt || now != shownTick)
        {
            (shownAt, shownTick) = (post, now);
            shown.Clear();
            if (post.InBounds(map) && Find(map, post, out CraneTrack track) == CraneTrackFault.None)
                for (int i = 0; i < track.Length; i++)
                    for (int j = 1; j < track.Gauge; j++)
                    {
                        (int x, int z) = track.Cell(i, j);
                        shown.Add(new IntVec3(x, 0, z));
                    }
        }
        if (shown.Count > 0) GenDraw.DrawFieldEdges(shown);
    }
}

/// <summary>Outlines the hall before a hoist is placed. It may be placed before the walls stand: its own line says what is wanting.</summary>
public class PlaceWorker_PhobosHoist : PlaceWorker
{
    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null) => HoistHalls.Show(thing?.MapHeld ?? Find.CurrentMap, center);
}
