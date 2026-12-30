using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Runs;

/// <summary>
/// A thing the screens run puts down for its picture alone (Framework 0.938.0; the strategic submarine's yard, YD31a,
/// <c>docs/development/strategic-submarine-yard.md</c>): a hull on the blocks as each of its stages leaves it, which no save would hold at
/// every stage. It stands on the first clear ground of the map in view, is looked at from above with nothing else on screen, and is taken away
/// again. The run works on a copy of a save and never saves it, so nothing of the player's is touched.
/// </summary>
/// <remarks>The ground is looked for in the same order each time, so two runs of one save show the same ground behind the thing. The margins and the
/// zoom are authored [A].</remarks>
static class RunPutDown
{
    /// <summary>The clear cells kept around the thing, the cells shown around it, the cells kept from the map's edge, and how far apart places are tried.</summary>
    const int Clear = 2, Shown = 1, FromEdge = 12, Step = 6;

    /// <summary>How much more than the thing's longest side the view takes in, so it stays clear of the screen's own bars.</summary>
    const float View = 1.5f;

    static Thing? standing;

    /// <summary>Puts the screen's thing down at its stage and looks at it; how to find it on the screen, or null with the reason.</summary>
    public static Func<Rect?>? Put(string defName, int? stage, out string? why)
    {
        ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        if (def != null) return Put(def, stage, out why);
        why = "nothing is named " + defName + " with these mods";
        return null;
    }

    /// <summary>The same for a Def the run holds itself, in no list of the game's (the pictures run's test building).</summary>
    public static Func<Rect?>? Put(ThingDef def, int? stage, out string? why)
    {
        why = null;
        Map map = Find.CurrentMap;
        IntVec3? found = Ground(def, map);
        if (found is not { } at)
        {
            why = "the map has no clear ground of " + def.size.x + " by " + def.size.z + " for " + def.defName;
            return null;
        }
        Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
        if (stage is { } stands)
        {
            if (thing is not Building_PhobosStagedBuild frame || stands < 0 || stands > frame.StageCount)
            {
                why = def.defName + " has no picture with " + stands + " stages standing";
                return null;
            }
            frame.StandAt(stands);
        }
        if (def.CanHaveFaction) thing.SetFactionDirect(Faction.OfPlayer);
        standing = GenSpawn.Spawn(thing, at, map, Rot4.North);
        CellRect rect = standing.OccupiedRect().ExpandedBy(Shown);
        Find.CameraDriver.SetRootPosAndSize(rect.CenterVector3, Mathf.Max(rect.Width, rect.Height) * View / 2f);
        return () => standing is { Spawned: true } ? OnScreen(rect) : null;
    }

    /// <summary>Takes away what the last picture put down.</summary>
    public static void TakeAway()
    {
        if (standing is { Destroyed: false }) standing.Destroy();
        standing = null;
    }

    /// <summary>The first place, from the map's south-west corner on, whose ground is dry, seen and free of buildings, rock and people.</summary>
    static IntVec3? Ground(ThingDef def, Map map)
    {
        for (int z = FromEdge + def.size.z / 2; z < map.Size.z - FromEdge - def.size.z / 2; z += Step)
            for (int x = FromEdge + def.size.x / 2; x < map.Size.x - FromEdge - def.size.x / 2; x += Step)
            {
                var at = new IntVec3(x, 0, z);
                if (GenAdj.OccupiedRect(at, Rot4.North, def.size).ExpandedBy(Clear).All(c => Free(c, map))) return at;
            }
        return null;
    }

    static bool Free(IntVec3 c, Map map) =>
        c.InBounds(map) && !c.Fogged(map) && !c.Roofed(map) && !c.GetTerrain(map).IsWater && c.GetEdifice(map) == null
        && !map.thingGrid.ThingsListAtFast(c).Any(static thing => thing is Pawn || thing.def.category == ThingCategory.Item);

    static Rect OnScreen(CellRect rect)
    {
        Vector2 low = new Vector3(rect.minX, 0f, rect.minZ).MapToUIPosition();
        Vector2 high = new Vector3(rect.maxX + 1, 0f, rect.maxZ + 1).MapToUIPosition();
        return Rect.MinMaxRect(low.x, high.y, high.x, low.y);
    }
}
