using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// Lays an ore of ours on a new map where the world's seed says its metal lies (Framework 0.1053.0; docs/development/machines-and-chemistry/blast-furnace.md, HM193; the
/// owner, by card: "By the world's seed"), in lumps in the rock as the game lays its own, by the game's own step. The world part's ground sheets say how much; without
/// that part, a little lies on hilly and mountainous land. Maps made before it have none.
/// </summary>
public class GenStep_PhobosSeedOre : GenStep_ScatterLumpsMineable
{
    public override int SeedPart => 713205641;

    protected override int CalculateFinalCount(Map map)
    {
        if (forcedDefToScatter?.building?.mineableThing?.GetModExtension<PhobosOreOf>()?.metal is not { } metal) return 0;
        double lumps = Lumps(map, metal, out bool known);
        int count = Mathf.RoundToInt(CountFromPer10kCells((float)lumps, map));
        if (Seen.Wants("chemistry.seed-ore", null, known ? "seed" : "hills"))
            Seen.Note("chemistry.seed-ore", null, map.Tile + ": " + count + " lumps", known ? "seed" : "hills", new[] { new KeyValuePair<string, double>("lumps", lumps) });
        return count;
    }

    static double Lumps(Map map, ThingDef metal, out bool known)
    {
        known = false;
        if (FrameworkMod.World?.OreAt(map.Tile, metal.defName) is { } at)
        {
            known = true;
            return SeedOreRule.Lumps(at.lumps, at.share);
        }
        return map.Tile.Valid ? SeedOreRule.LumpsByHills(GenStep_RocksFromGrid.GetResourceBlotchesPer10KCellsForMap(map)) : 0;
    }
}
