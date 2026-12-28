using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Gases;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// What a plant's store lets out into the air that poisons whoever breathes it (Framework 0.859.0; the owner's card ch-ammonia-leak of 22 Dec 2026, "Yes,
/// always"): ammonia. It is the game's own tox gas where Biotech is there, which spreads, fades, stops at walls and shut doors and is kept out by masks, and which
/// D'thorga Medical makes burn eyes, lungs and skin. Without Biotech there is no such gas, so those near and in sight of it are poisoned as the game poisons.
/// </summary>
public static class ToxicRelease
{
    /// <summary>
    /// Without Biotech, how much of the game's own toxic dose one release gives: the gas doses every 50 ticks, so a look of 250 is 5 of them, and a store let go
    /// all at once is 20, as if stood in for 1,000 ticks. Authored.
    /// </summary>
    const float DosesALook = 5f, DosesAtOnce = 20f;

    /// <summary>The cells of poisonous gas this many kilograms of what a store holds would make, a like share of all of it. Ask before it is drained.</summary>
    public static double CellsOf(PlantRun plant, int vessel, double kilograms)
    {
        double held = plant.Held(vessel);
        if (held <= 0 || kilograms <= 0) return 0;
        ProcessVessel store = plant.Plant.Vessels[vessel];
        double cells = 0;
        for (int i = 0; i < store.Moles.Length; i++)
        {
            if (store.Moles[i] <= 0 || DefDatabase<PhobosSubstanceDef>.GetNamedSilentFail(plant.Spec.substances[i]) is not { toxicKilogramsPerCell: > 0 } def) continue;
            cells += ToxicReleaseRule.Cells(store.Substances[i].Kilograms(store.Moles[i]) / held * kilograms, def.toxicKilogramsPerCell);
        }
        return cells;
    }

    /// <summary>Lets that many cells of gas out beside a building, at once or as one look's leak.</summary>
    public static void Let(Thing from, Map map, double cells, bool atOnce)
    {
        if (cells <= 0 || map == null) return;
        // A different side each look, so a long leak lies all round it. A side walled in takes none.
        List<IntVec3> sides = GenAdj.CellsAdjacent8Way(from).Where(map.gasGrid.GasCanMoveTo).ToList();
        if (sides.Count == 0) return;
        IntVec3 at = sides[Find.TickManager.TicksGame / 250 % sides.Count];
        if (PhobosGases.ExistingPresent(GasKind.Toxic)) PhobosGases.AddCells(at, map, GasKind.Toxic, (float)cells);
        else Poison(at, map, ToxicReleaseRule.Radius(cells), atOnce ? DosesAtOnce : DosesALook);
        string how = atOnce ? "at once" : "leak";
        // Seen in play (row 2984): ammonia let out as poisonous gas, with how many cells of it.
        if (Seen.Wants("framework.toxic-release", from, how))
            Seen.Note("framework.toxic-release", from, from.def.defName, how, new[] { new KeyValuePair<string, double>("cells", cells) });
    }

    static void Poison(IntVec3 at, Map map, double radius, float doses)
    {
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
        {
            if (!BadAir.HasLungs(pawn) || pawn.Position.DistanceToSquared(at) > radius * radius || !GenSight.LineOfSight(at, pawn.Position, map)) continue;
            ToxicUtility.DoPawnToxicDamage(pawn, doses);
        }
    }
}
