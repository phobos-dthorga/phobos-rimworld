using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Upgrades;

[DefOf]
public static class UpgradeJobDefOf
{
    public static JobDef PhobosFramework_DeliverUpgradeMaterials = null!;
    public static JobDef PhobosFramework_FitBuildingUpgrade = null!;

    static UpgradeJobDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(UpgradeJobDefOf));
}

/// <summary>
/// Construction work: brings the materials a building's work still lacks (an ordered upgrade, or a plant's part to mend: <see cref="IBuildingWork"/>), one stack at a
/// time, as the game's own builders bring materials to a frame. Skipped at once on a map with no such work.
/// </summary>
public class WorkGiver_PhobosDeliverUpgradeMaterials : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !Wanting(pawn).Any();

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => Wanting(pawn).Select(work => (Thing)work.Building);

    static IEnumerable<IBuildingWork> Wanting(Pawn pawn) => BuildingWorks.On(pawn.Map, pawn.Faction).Where(static work => work.WantsMaterials);

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false)
    {
        if (BuildingWorks.At(thing, ready: false) is not { } work || thing.IsForbidden(pawn) || !pawn.CanReach(thing, PathEndMode.Touch, Danger.Some)) return null;
        List<(ThingDef what, int count)> missing = work.Missing();
        bool coming = false;
        ThingDef? heavy = null;
        foreach ((ThingDef what, int count) in missing)
        {
            // Framework 0.958.3: less what others already carry here or have set out for. Before, three colonists each fetched the whole
            // amount, and two of them dropped theirs on the way. Several still bring a load too big for one.
            // A heavy part comes with a gang (Buildings/HeavyParts.cs), never in one builder's arms.
            if (Buildings.HeavyParts.IsHeavy(what))
            {
                heavy ??= what;
                continue;
            }
            int left = count - BuildingWorks.AlreadyComing(thing, pawn, what);
            if (left <= 0)
            {
                coming = true;
                continue;
            }
            Thing? found = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForDef(what), PathEndMode.ClosestTouch,
                TraverseParms.For(pawn), 9999f, x => !x.IsForbidden(pawn) && pawn.CanReserve(x));
            if (found == null) continue;
            Job job = JobMaker.MakeJob(UpgradeJobDefOf.PhobosFramework_DeliverUpgradeMaterials, found, thing);
            job.count = System.Math.Min(left, found.stackCount);
            return job;
        }
        // Everything still missing is on its way in other hands: nothing to say, and nothing to do.
        if (coming) return null;
        ThingDef lacks = missing.Find(line => line.what != heavy).what ?? heavy!;
        JobFailReason.Is(lacks == heavy ? "PhobosHeavy_ComesWithGang".Translate(lacks.label.Named("PART")) : "PhobosUpgrade_NoMaterial".Translate(lacks.label.Named("MATERIAL")));
        return null;
    }
}

/// <summary>Fetches one stack and puts it into the work at the building.</summary>
public class JobDriver_PhobosDeliverUpgradeMaterials : JobDriver
{
    const TargetIndex Material = TargetIndex.A;
    const TargetIndex Building = TargetIndex.B;

    /// <summary>It has been put in: what is missing now is no failure.</summary>
    bool delivered;

    /// <summary>How often it asks whether the work still wants anything, ticks: a walk of the map's works, so not every tick of every step
    /// (Framework 0.958.3; the delivery put down what is no longer wanted anyway).</summary>
    const int StillWantedTicks = 60;
    int askAgainAt;

    /// <summary>Whether the work has stopped wanting materials, as last asked.</summary>
    bool NoLongerWanted()
    {
        int now = Find.TickManager.TicksGame;
        if (now < askAgainAt) return false;
        askAgainAt = now + StillWantedTicks;
        return BuildingWorks.At(job.GetTarget(Building).Thing, ready: false) == null;
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.GetTarget(Material), job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(Building);
        this.FailOn(() => !delivered && NoLongerWanted());
        yield return Toils_Goto.GotoThing(Material, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(Material).FailOnSomeonePhysicallyInteracting(Material);
        yield return Toils_Haul.StartCarryThing(Material, putRemainderInQueue: false, subtractNumTakenFromJobCount: true);
        yield return Toils_Goto.GotoThing(Building, PathEndMode.Touch);
        Toil deliver = ToilMaker.MakeToil("PhobosUpgradeDeliver");
        deliver.initAction = () =>
        {
            delivered = true;
            BuildingWorks.Deliver(pawn, job.GetTarget(Building).Thing);
        };
        deliver.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return deliver;
    }
}

/// <summary>Construction work: fits an upgrade whose materials are all brought, takes one off, or mends a plant's part, at the building.</summary>
public class WorkGiver_PhobosFitBuildingUpgrade : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !Ready(pawn).Any();

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => Ready(pawn).Select(work => (Thing)work.Building);

    static IEnumerable<IBuildingWork> Ready(Pawn pawn) => BuildingWorks.On(pawn.Map, pawn.Faction).Where(work => work.ReadyForWork);

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false)
    {
        if (BuildingWorks.At(thing, ready: true) is not { } work || thing.IsForbidden(pawn)) return null;
        int needed = work.SkillNeeded;
        if (needed > 0 && (pawn.skills?.GetSkill(SkillDefOf.Construction).Level ?? 0) < needed)
        {
            JobFailReason.Is("PhobosUpgrade_SkillTooLow".Translate(needed.Named("LEVEL")));
            return null;
        }
        if (!pawn.CanReserve(thing, JobDriver_PhobosFitBuildingUpgrade.Workers(thing), 0, null, forced) || !pawn.CanReach(thing, PathEndMode.Touch, Danger.Some)) return null;
        return JobMaker.MakeJob(UpgradeJobDefOf.PhobosFramework_FitBuildingUpgrade, thing);
    }
}

/// <summary>Does the work at the building, at the colonist's construction speed, as the game's builders finish a frame.</summary>
public class JobDriver_PhobosFitBuildingUpgrade : JobDriver
{
    /// <summary>The game's own multiplier from construction speed to frame work each tick (JobDriver_ConstructFinishFrame).</summary>
    const float WorkPerSpeed = 1.7f;
    /// <summary>Construction experience a tick of this work gives, as the game's frame work does.</summary>
    const float LearnPerTick = 0.25f;

    /// <summary>The work that is ready here, looked for once a tick: the fail test, the work step and the progress bar all ask (Framework 0.958.3).</summary>
    IBuildingWork? Order
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now == orderAt) return order;
            orderAt = now;
            return order = BuildingWorks.At(TargetA.Thing, ready: true);
        }
    }

    IBuildingWork? order;
    int orderAt = -1;

    /// <summary>The work finished this job: the order is gone then, and that is no failure.</summary>
    bool finished;

    /// <summary>
    /// How many builders may work on one building's upgrade at once, by its size (many hands, the owner's rule of 7 Dec 2026;
    /// docs/development/many-hands.md). The work left is the order's own, so each builder adds to the same figure. Reserved with a stack
    /// count of nothing: the game logs an error for more than one claimant reserving a whole thing. Since Framework 0.778.0 a work may say its
    /// own number (<see cref="IBuildingWorkHands"/>: a staged hull's twelve).
    /// </summary>
    public static int Workers(Thing building) => BuildingWorks.HandsAt(building);

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(TargetA, job, Workers(TargetA.Thing), 0, null, errorOnFailed);

    /// <summary>Whether another pawn is at this same upgrade now.</summary>
    bool AnotherAtIt()
    {
        foreach (Pawn other in pawn.Map.mapPawns.AllPawnsSpawned)
        {
            if (other != pawn && other.CurJobDef == job.def && other.CurJob.targetA.Thing == TargetA.Thing) return true;
        }
        return false;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        // Another builder finished it: the order is gone, and that is no failure of this one's either.
        this.FailOn(() => !finished && Order == null);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil work = ToilMaker.MakeToil("PhobosUpgradeWork");
        work.tickIntervalAction = delta =>
        {
            if (Order is not { } order) return;
            float amount = work.actor.GetStatValue(StatDefOf.ConstructionSpeed) * WorkPerSpeed * delta;
            work.actor.skills?.Learn(SkillDefOf.Construction, LearnPerTick * delta);
            if (!order.Work(work.actor, amount)) return;
            orderAt = -1;
            finished = true;
            ReadyForNextToil();
        };
        // Seen in play (many hands, slice 2): a builder joined an upgrade another was already working on.
        work.initAction = () =>
        {
            if (Seen.Wants("framework.many-hands-building", TargetA.Thing) && AnotherAtIt())
                Seen.Note("framework.many-hands-building", TargetA.Thing, pawn.LabelShort + " joined");
        };
        work.defaultCompleteMode = ToilCompleteMode.Never;
        work.WithEffect(EffecterDefOf.ConstructMetal, TargetIndex.A);
        work.WithProgressBar(TargetIndex.A, () => Order?.Progress ?? 1f);
        work.activeSkill = () => SkillDefOf.Construction;
        yield return work;
    }
}
