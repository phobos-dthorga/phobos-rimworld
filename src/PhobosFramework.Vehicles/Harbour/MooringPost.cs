using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>The mooring post's berth (working boats, WB16 and WB46; every figure authored [A]): the hull it holds as built. An upgrade's "berthCells" and
/// "berthBeam" figures hold a longer one.</summary>
public class CompProperties_PhobosMooringPost : CompProperties
{
    /// <summary>The longest hull, in cells, and her widest beam: as built, the Trawler (2 by 5) and the Dinghy (2 by 4).</summary>
    public int berthCells = 5;
    public int berthBeam = 2;

    public CompProperties_PhobosMooringPost() => compClass = typeof(CompPhobosMooringPost);
}

/// <summary>
/// A mooring post (D'thorga Vehicles 0.152.0, Framework 0.580.0; docs/development/working-boats.md, WB16 and WB46). This first step draws the berth it holds, on the water
/// side it faces, and says which of its cells are not open water; mooring a boat to it comes in the next step. Its upgrades hold a longer hull. Saves nothing.
/// </summary>
public sealed class CompPhobosMooringPost : ThingComp
{
    public const string LengthFigure = "berthCells", BeamFigure = "berthBeam";

    CompPhobosBuildingUpgrades? upgrades;

    public CompProperties_PhobosMooringPost Props => (CompProperties_PhobosMooringPost)props;

    public int BerthCells => (int)(upgrades?.Figure(LengthFigure, Props.berthCells) ?? Props.berthCells);
    public int BerthBeam => (int)(upgrades?.Figure(BeamFigure, Props.berthBeam) ?? Props.berthBeam);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        upgrades = parent.GetComp<CompPhobosBuildingUpgrades>();
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        MooringBerths.Draw(parent.Position, parent.Rotation, BerthCells, BerthBeam, parent.Map);
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return "";
        int blocked = MooringBerths.Blocked(parent.Position, parent.Rotation, BerthCells, BerthBeam, parent.Map);
        if (Seen.Wants("vehicles.mooring-post.berth", parent, BerthCells.ToString()))
            Seen.Note("vehicles.mooring-post.berth", parent, BerthCells + " by " + BerthBeam, BerthCells.ToString(),
                values: new[] { new KeyValuePair<string, double>("cells", BerthCells), new KeyValuePair<string, double>("beam", BerthBeam), new KeyValuePair<string, double>("blocked", blocked) });
        string berth = "PhobosHarbour_Berth".Translate(BerthCells.Named("CELLS"), BerthBeam.Named("BEAM")).Resolve();
        return blocked == 0 ? berth : berth + "\n" + "PhobosHarbour_BerthBlocked".Translate(blocked.Named("COUNT")).Resolve();
    }
}

/// <summary>
/// The berth beside a mooring post: a strip of water its hull's length along the shore and her beam out from it, on the side the post faces, centred on the post. Drawn
/// green where it is open water and red where it is not (land, a bridge, or something built). Game-side; worked out when drawn or read, never saved.
/// </summary>
public static class MooringBerths
{
    static readonly List<IntVec3> open = new(), closed = new();

    /// <summary>The berth's cells, beyond the post on the side it faces.</summary>
    public static IEnumerable<IntVec3> Cells(IntVec3 post, Rot4 facing, int length, int beam)
    {
        IntVec3 outward = facing.FacingCell;
        IntVec3 along = facing.Rotated(RotationDirection.Clockwise).FacingCell;
        int first = -(length - 1) / 2;
        for (int out_ = 1; out_ <= beam; out_++)
        {
            for (int i = 0; i < length; i++) yield return post + outward * out_ + along * (first + i);
        }
    }

    /// <summary>Whether a boat could lie on this cell now: water with nothing built on it, and no bridge over it.</summary>
    public static bool Open(IntVec3 cell, Map map)
    {
        if (!cell.InBounds(map)) return false;
        TerrainDef? terrain = cell.GetTerrain(map);
        if (terrain == null || !terrain.IsWater || terrain.bridge) return false;
        if (map.terrainGrid.FoundationAt(cell) != null) return false;
        return cell.GetEdifice(map) == null;
    }

    public static int Blocked(IntVec3 post, Rot4 facing, int length, int beam, Map map)
    {
        int count = 0;
        foreach (IntVec3 cell in Cells(post, facing, length, beam))
            if (!Open(cell, map)) count++;
        return count;
    }

    public static void Draw(IntVec3 post, Rot4 facing, int length, int beam, Map map)
    {
        open.Clear();
        closed.Clear();
        foreach (IntVec3 cell in Cells(post, facing, length, beam))
        {
            if (!cell.InBounds(map)) continue;
            (Open(cell, map) ? open : closed).Add(cell);
        }
        if (open.Count > 0) GenDraw.DrawFieldEdges(open, Color.green);
        if (closed.Count > 0) GenDraw.DrawFieldEdges(closed, Color.red);
    }
}

/// <summary>Draws the berth while a mooring post is placed, so the player sees the water it needs before building it.</summary>
public class PlaceWorker_PhobosBerth : PlaceWorker
{
    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        Map map = Find.CurrentMap;
        if (map == null || def.GetCompProperties<CompProperties_PhobosMooringPost>() is not { } props) return;
        CompPhobosMooringPost? built = (thing as ThingWithComps)?.GetComp<CompPhobosMooringPost>();
        MooringBerths.Draw(center, rot, built?.BerthCells ?? props.berthCells, built?.BerthBeam ?? props.berthBeam, map);
    }
}
