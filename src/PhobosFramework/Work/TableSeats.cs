using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Work;

/// <summary>
/// A chair beside a table, found as the game finds one for a meal (Framework 0.500.0, first for letters written by hand; the game's
/// <c>Toils_Ingest.TryFindChairOrSpot</c>, read from the 1.7 assembly on 6 Dec 2026): something to sit on, of the colonist's own, free,
/// not forbidden, safe and proper for them, with a table (an eating surface) on one of its four sides.
/// <para>Cost: one search of the buildings near the colonist, as for a meal; asked only by a job looking for somewhere to sit.</para>
/// </summary>
public static class TableSeats
{
    /// <summary>How far a colonist looks for a chair at a table, in cells: the game's own for a meal (<c>IngestibleProperties.chairSearchRadius</c>'s default).</summary>
    public const float SearchCells = 32f;

    /// <summary>The nearest chair at a table this colonist can take now: where they sit, and the table they face. False with none.</summary>
    public static bool TryFindNear(Pawn pawn, out IntVec3 seat, out Building? table, float radius = SearchCells)
    {
        (seat, table) = (IntVec3.Invalid, null);
        if (!pawn.Spawned) return false;
        Thing? chair = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial), PathEndMode.OnCell,
            TraverseParms.For(pawn), radius, t => Fits(pawn, t));
        if (chair == null || !Toils_Ingest.TryFindFreeSittingSpotOnThing(chair, pawn, out seat) || TableBeside(seat, pawn.Map) is not { } found) return false;
        table = found;
        return true;
    }

    /// <summary>A table on one of a cell's four sides, or null.</summary>
    public static Building? TableBeside(IntVec3 cell, Map map)
    {
        for (int i = 0; i < 4; i++)
            if ((cell + GenAdj.CardinalDirections[i]).GetEdifice(map) is { def.surfaceType: SurfaceType.Eat } table) return table;
        return null;
    }

    static bool Fits(Pawn pawn, Thing chair)
    {
        if (chair.def.building is not { isSittable: true } || chair.Faction != pawn.Faction || chair.IsForbidden(pawn) || chair.IsBurning() || chair.Position.Fogged(chair.Map)) return false;
        if (!pawn.CanReserve(chair) || !chair.IsSociallyProper(pawn) || chair.Position.GetDangerFor(pawn, chair.Map) != Danger.None) return false;
        return Toils_Ingest.TryFindFreeSittingSpotOnThing(chair, pawn, out IntVec3 seat) && TableBeside(seat, chair.Map) != null;
    }
}
