using System;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Insides;

// Framework 0.721.0 (docs/development/walk-in-machines.md, step 1, WR2): the layout of a walk-in inside, moved from the Vehicle Framework
// tie-in's cabin (GenStep_PhobosVehicleCabin) into the core, so a building without Vehicle Framework can have an inside. The map and biome
// Defs came with it (Defs/Phobos/Framework/Insides.xml), their names kept. Since Framework 0.954.0 (slice fh-s2.2) code and Defs are the
// vehicle part's again, with every walk-in machine: the owner's card fh-core-buildings, each building follows its code. What stands on each kind of cell is the owner's: a vehicle's
// cabin says it for its seats, litters, beds, tanks and way out; a walk-in machine will say it for its own.

/// <summary>
/// Which inside is being made, for its generation step: set around the game's pocket map generation, as the game's own portal does, and
/// cleared after. With no <see cref="Fittings"/> the step lays nothing.
/// </summary>
public static class InsideGeneration
{
    /// <summary>The plan being laid out.</summary>
    public static CabinPlan? Plan;

    /// <summary>
    /// An inside opening from a ledger under the plan it closed under (rooms that close, Framework 0.713.0): the map is left bare, and
    /// everything, its floor, wall and fittings among it, is set down from the ledger.
    /// </summary>
    public static bool Bare;

    /// <summary>The Def set down on a kind of cell, or null for none. Floor and the wall are the layout's own.</summary>
    public static Func<CabinCell, ThingDef?>? Fittings;

    /// <summary>Told of each fitting once it stands (a way out learns where it leads), or null.</summary>
    public static Action<Thing, CabinCell>? Fitted;
}

/// <summary>
/// Lays out a walk-in inside from its plan: a metal floor under a roof over every cell, the inside's own wall round the plan
/// (<see cref="CabinLayoutRule.MapSide"/>), and the fittings where the plan puts them. Seats face the aisle; litters and beds lie along it.
/// The wall makes the inside a closed room of its own, as the game needs for a prison cell, and keeps a narrow plan wide enough for the
/// camera (Framework 0.573.1).
/// </summary>
public class GenStep_PhobosInsideLayout : GenStep
{
    // The cabin's seed since it was made (Framework, vehicle cabins), kept so a cabin is laid out exactly as before.
    public override int SeedPart => 482_270_311;

    public override void Generate(Map map, GenStepParams parms)
    {
        CabinPlan? plan = InsideGeneration.Plan;
        Func<CabinCell, ThingDef?>? fittings = InsideGeneration.Fittings;
        if (plan == null || fittings == null || InsideGeneration.Bare) return;
        InsideLayout.Lay(map, plan, fittings, InsideGeneration.Fitted);
    }
}

/// <summary>The layout itself, for the generation step and for anything that lays an inside on a map it already has.</summary>
public static class InsideLayout
{
    /// <summary>Lays <paramref name="plan"/> on <paramref name="map"/>, which is <see cref="CabinLayoutRule.MapSide"/> cells along each side.</summary>
    public static void Lay(Map map, CabinPlan plan, Func<CabinCell, ThingDef?> fittings, Action<Thing, CabinCell>? fitted)
    {
        TerrainDef floor = DefDatabase<TerrainDef>.GetNamedSilentFail("MetalTile") ?? TerrainDefOf.Concrete;
        foreach (IntVec3 cell in map.AllCells)
        {
            map.terrainGrid.SetTerrain(cell, floor);
            map.roofGrid.SetRoof(cell, RoofDefOf.RoofConstructed);
        }
        int marginX = CabinLayoutRule.Margin(plan.Width), marginZ = CabinLayoutRule.Margin(plan.Length);
        var inside = new CellRect(marginX, marginZ, plan.Width, plan.Length);
        foreach (IntVec3 cell in map.AllCells)
        {
            if (!inside.Contains(cell)) Place(InsideDefOf.PhobosCabinWall, cell, map, Rot4.North);
        }
        for (int x = 0; x < plan.Width; x++)
        {
            for (int z = 0; z < plan.Length; z++)
            {
                CabinCell kind = plan.Cells[x, z];
                // Floor and the heads of litters and beds hold nothing of their own: a litter or bed stands on its foot.
                if (kind is CabinCell.Floor or CabinCell.LitterHead or CabinCell.BedHead) continue;
                if (fittings(kind) is not { } def) continue;
                // A seat on the left half faces right, across the aisle, and the other way on the right half.
                Rot4 rot = kind == CabinCell.Seat ? (x < plan.Width / 2f - 0.5f ? Rot4.East : Rot4.West) : Rot4.North;
                Thing thing = Place(def, new IntVec3(x + marginX, 0, z + marginZ), map, rot);
                fitted?.Invoke(thing, kind);
            }
        }
    }

    static Thing Place(ThingDef def, IntVec3 cell, Map map, Rot4 rot)
    {
        Thing thing = ThingMaker.MakeThing(def);
        thing.SetFaction(Faction.OfPlayer);
        return GenSpawn.Spawn(thing, cell, map, rot);
    }
}

[DefOf]
public static class InsideDefOf
{
    public static ThingDef PhobosCabinWall = null!;

    static InsideDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(InsideDefOf));
}
