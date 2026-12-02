using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Framework.Gases;

/// <summary>
/// Sends whoever is caught in bad air to the nearest place fit to breathe (Framework 0.403.0, <see cref="BadAir"/>): a fire can start, or smoke
/// spread, where people already work. Inserted by XML into the game's constant think trees for people and animals, beside its own "find oxygen"
/// for vacuum, whose shape it follows. The game's gate already leaves out the drafted, downed, burning, sleeping and broken. The empty case is
/// one comparison.
/// </summary>
public class JobGiver_PhobosLeaveBadAir : ThinkNode_JobGiver
{
    /// <summary>The most regions looked through for a way out; a region is at most 12 by 12 cells (agent choice).</summary>
    const int MostRegions = 200;

    protected override Job? TryGiveJob(Pawn pawn)
    {
        if (!BadAir.Any || !BadAir.ShouldLeave(pawn) || Stays(pawn) || !BadAir.MayLookForAWayOut(pawn)) return null;
        IntVec3 cell = WayOut(pawn);
        if (!cell.IsValid) return null;
        Job job = JobMaker.MakeJob(FrameworkGasDefOf.PhobosFramework_LeaveBadAir, cell);
        job.locomotionUrgency = LocomotionUrgency.Sprint;
        if (pawn.IsColonist) Seen.Note("framework.bad-air-left", pawn);
        return job;
    }

    /// <summary>Whoever has a reason to be there: an order, a fire to beat, someone to help, a raid to follow; or is already on the way out.</summary>
    static bool Stays(Pawn pawn)
    {
        if (PawnUtility.PlayerForcedJobNowOrSoon(pawn)) return true;
        if (pawn.Faction != Faction.OfPlayer && pawn.GetLord() != null) return true;
        Job? job = pawn.CurJob;
        if (job == null) return false;
        if (job.def == FrameworkGasDefOf.PhobosFramework_LeaveBadAir || job.def == JobDefOf.BeatFire || job.def == JobDefOf.ExtinguishSelf) return true;
        if (BadAir.WorthTheRisk(job.workGiverDef) || pawn.carryTracker?.CarriedThing is Pawn || job.targetA.Thing is Pawn { Downed: true }) return true;
        return pawn.pather is { Moving: true } pather && pather.Destination.Cell.IsValid && !BadAir.KeepsOut(pawn, pather.Destination.Cell.GetRegion(pawn.Map));
    }

    static IntVec3 WayOut(Pawn pawn)
    {
        Region? start = pawn.GetRegion();
        IntVec3 best = IntVec3.Invalid;
        if (start == null) return best;
        TraverseParms how = TraverseParms.For(pawn);
        RegionTraverser.BreadthFirstTraverse(start, (_, to) => to.Allows(how, isDestination: false), region =>
        {
            if (region.IsDoorway || BadAir.KeepsOut(pawn, region)) return false;
            best = NearestCell(region, pawn);
            return best.IsValid;
        }, MostRegions);
        return best;
    }

    static IntVec3 NearestCell(Region region, Pawn pawn)
    {
        IntVec3 best = IntVec3.Invalid;
        int bestDistance = int.MaxValue;
        foreach (IntVec3 cell in region.Cells)
        {
            int distance = cell.DistanceToSquared(pawn.Position);
            if (distance >= bestDistance || !cell.Standable(pawn.Map) || cell.ContainsStaticFire(pawn.Map) || !cell.InAllowedArea(pawn)) continue;
            best = cell;
            bestDistance = distance;
        }
        return best;
    }
}

[DefOf]
public static class FrameworkGasDefOf
{
    public static JobDef PhobosFramework_LeaveBadAir = null!;

    static FrameworkGasDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(FrameworkGasDefOf));
}
