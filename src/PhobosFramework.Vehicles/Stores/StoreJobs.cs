using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

[DefOf]
public static class StoresDefOf
{
    public static JobDef PhobosVehicleSystems_TakeOffStore = null!;
    public static JobDef PhobosVehicleSystems_FuzeBomb = null!;

    static StoresDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(StoresDefOf));
}

/// <summary>
/// Hauling work: takes off a parked aircraft what its plan no longer wants there (JW10 in docs/development/vehicle-f35b-stores.md). Several people
/// may be at one aircraft, each at a station of its own. Skipped at once on a map with nothing to take off.
/// </summary>
public class WorkGiver_PhobosTakeOffStores : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    static IEnumerable<VehiclePawn> Waiting(Pawn pawn)
    {
        List<Pawn> pawns = pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction);
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i] is VehiclePawn vehicle && vehicle.GetComp<CompPhobosStores>() is { } stores && stores.NextToTakeOff(pawn) >= 0) yield return vehicle;
        }
    }

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !Waiting(pawn).Any();

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => Waiting(pawn);

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false)
    {
        if (thing is not VehiclePawn vehicle || vehicle.GetComp<CompPhobosStores>() is not { } stores || stores.NextToTakeOff(pawn) is not (>= 0 and var station)) return null;
        if (vehicle.IsForbidden(pawn) || vehicle.IsBurning() || !pawn.CanReach(vehicle, PathEndMode.Touch, Danger.Deadly)) return null;
        Job job = JobMaker.MakeJob(StoresDefOf.PhobosVehicleSystems_TakeOffStore, vehicle);
        job.count = station;
        return job;
    }
}

/// <summary>
/// Crafting work: sets the fuze of a bomb that was filled aboard a parked aircraft (Framework 0.963.0; docs/development/ramp-bombs.md, RB26). One pair of
/// hands to a bomb, since a fuze well takes one; with two bombs aboard two people may work. What is done is kept in the bomb.
/// </summary>
public class WorkGiver_PhobosFuzeBomb : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    static IEnumerable<VehiclePawn> Waiting(Pawn pawn)
    {
        List<Pawn> pawns = pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction);
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i] is VehiclePawn vehicle && vehicle.GetComp<CompPhobosStores>() is { } stores && stores.NextToFuze(pawn) >= 0) yield return vehicle;
        }
    }

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !Waiting(pawn).Any();

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => Waiting(pawn);

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false)
    {
        if (thing is not VehiclePawn vehicle || vehicle.GetComp<CompPhobosStores>() is not { } stores || stores.NextToFuze(pawn) is not (>= 0 and var station)) return null;
        if (vehicle.IsForbidden(pawn) || vehicle.IsBurning() || !pawn.CanReach(vehicle, PathEndMode.Touch, Danger.Deadly)) return null;
        int asks = stores.Fuzing(station)?.Props.fuzeSkill ?? 0;
        if ((pawn.skills?.GetSkill(SkillDefOf.Crafting).Level ?? 0) < asks)
        {
            JobFailReason.Is("PhobosBomb_FuzeSkill".Translate(asks.Named("SKILL")).Resolve());
            return null;
        }
        Job job = JobMaker.MakeJob(StoresDefOf.PhobosVehicleSystems_FuzeBomb, vehicle);
        job.count = station;
        return job;
    }
}

/// <summary>Goes to the aircraft and works on the fuze of the bomb at one station until it is set.</summary>
public class JobDriver_PhobosFuzeBomb : JobDriver
{
    const TargetIndex Aircraft = TargetIndex.A;
    const float LearnPerTick = 0.07f;

    CompPhobosStores? Stores => (job.GetTarget(Aircraft).Thing as VehiclePawn)?.GetComp<CompPhobosStores>();

    // The aircraft is not held, so others load it meanwhile; each fuze is worked on by one (NextToFuze).
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(Aircraft);
        this.FailOnDespawnedOrNull(Aircraft);
        this.FailOnForbidden(Aircraft);
        this.FailOnBurningImmobile(Aircraft);
        yield return Toils_Goto.GotoThing(Aircraft, PathEndMode.Touch).FailOn(() => Stores?.Fuzing(job.count) == null);
        Toil work = ToilMaker.MakeToil("PhobosFuzeBomb");
        work.tickIntervalAction = delta =>
        {
            pawn.rotationTracker.FaceTarget(job.GetTarget(Aircraft));
            pawn.skills?.Learn(SkillDefOf.Crafting, LearnPerTick * delta);
            if (Stores?.WorkOnFuze(job.count, pawn, pawn.GetStatValue(StatDefOf.GeneralLaborSpeed) * delta) != false) ReadyForNextToil();
        };
        work.handlingFacing = true;
        work.defaultCompleteMode = ToilCompleteMode.Never;
        work.activeSkill = () => SkillDefOf.Crafting;
        work.FailOn(() => Stores is not { OnTheGround: true } || !pawn.CanReachImmediate(job.GetTarget(Aircraft), PathEndMode.Touch));
        work.WithProgressBar(Aircraft, () => Stores?.Fuzing(job.count)?.FuzeShare ?? 1f);
        yield return work;
    }
}

/// <summary>Goes to the aircraft, takes off what is in the way at one station, sets it down and carries it to store.</summary>
public class JobDriver_PhobosTakeOffStore : JobDriver
{
    const TargetIndex Aircraft = TargetIndex.A;

    int ticks;

    VehiclePawn? Vehicle => job.GetTarget(Aircraft).Thing as VehiclePawn;
    CompPhobosStores? Stores => Vehicle?.GetComp<CompPhobosStores>();

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref ticks, "PhobosTakeOffTicks", 0);
    }

    // The aircraft is not held, so others arm it and a crew may board; each station is worked by one (NextToTakeOff).
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(Aircraft);
        this.FailOnDespawnedOrNull(Aircraft);
        this.FailOnForbidden(Aircraft);
        this.FailOn(() => Stores?.TicksToTakeOff(job.count) is null or 0);
        yield return Toils_Goto.GotoThing(Aircraft, PathEndMode.Touch);
        Toil work = ToilMaker.MakeToil("PhobosTakeOffStore");
        work.initAction = () =>
        {
            ticks = Mathf.Max(1, Stores?.TicksToTakeOff(job.count) ?? 1);
            ticksLeftThisToil = ticks;
        };
        work.tickAction = () => pawn.rotationTracker.FaceTarget(job.GetTarget(Aircraft));
        work.handlingFacing = true;
        work.defaultCompleteMode = ToilCompleteMode.Delay;
        work.FailOn(() => Stores is not { OnTheGround: true } || !pawn.CanReachImmediate(job.GetTarget(Aircraft), PathEndMode.Touch));
        work.WithProgressBar(Aircraft, () => 1f - ticksLeftThisToil / (float)Mathf.Max(1, ticks));
        yield return work;
        Toil down = ToilMaker.MakeToil("PhobosSetStoreDown");
        down.initAction = () =>
        {
            if (Stores?.TakeOff(job.count, pawn) is { Spawned: true } thing && HaulAIUtility.HaulToStorageJob(pawn, thing, forced: false) is { } haul)
                pawn.jobs.jobQueue.EnqueueFirst(haul);
        };
        down.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return down;
    }
}
