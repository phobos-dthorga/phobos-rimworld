using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Factory;

[DefOf]
public static class HandLoadDefOf
{
    public static JobDef PhobosFactory_HandLoad = null!;

    static HandLoadDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(HandLoadDefOf));
}

/// <summary>
/// Hauling work (0.21.0): brings factory machines whose "Bring missing materials" switch is on what their hoppers lack
/// (<see cref="HandLoading"/>). Skipped at once on a map with no machine switched on, so a colony that never uses it pays one list
/// read per look for work.
/// </summary>
public class WorkGiver_PhobosHandLoad : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => HandLoading.MachinesOn(pawn.Map).Count == 0;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => HandLoading.MachinesOn(pawn.Map);

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false) => HandLoading.JobFor(pawn, thing, forced);
}

/// <summary>
/// Fetches one load of an ingredient, from as many stacks as it was given, and puts it into a factory machine (0.21.0). The machine is
/// not held, so several colonists can carry to it at once (the many-hands rule); each counts what the others are carrying before it
/// sets out. Waits at the machine as long as Pipe System's own loading does (its <c>ticksToFill</c>). Whatever is left in the
/// colonist's hands when the job ends, finished or not, is set down.
/// </summary>
public class JobDriver_PhobosHandLoad : JobDriver
{
    const TargetIndex Material = TargetIndex.A;
    const TargetIndex Machine = TargetIndex.B;

    /// <summary>How many stacks this load was gathered from, for the seen-in-play note only.</summary>
    int stacks;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref stacks, "PhobosStacks", 0);
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        if (!pawn.Reserve(job.GetTarget(Material), job, 1, -1, null, errorOnFailed)) return false;
        pawn.ReserveAsManyAsPossible(job.GetTargetQueue(Material), job);
        return true;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(Machine);
        this.FailOnDespawnedOrNull(Machine);
        this.FailOnForbidden(Machine);
        this.FailOnBurningImmobile(Machine);
        AddFinishAction(condition =>
        {
            if (pawn.carryTracker?.CarriedThing != null) pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
        });
        Toil fetch = Toils_Goto.GotoThing(Material, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(Material).FailOnSomeonePhysicallyInteracting(Material);
        yield return fetch;
        yield return Toils_Haul.StartCarryThing(Material, putRemainderInQueue: false, subtractNumTakenFromJobCount: true);
        Toil counted = ToilMaker.MakeToil("PhobosHandLoadCountStack");
        counted.initAction = () => stacks++;
        counted.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return counted;
        yield return Toils_Haul.JumpIfAlsoCollectingNextTargetInQueue(fetch, Material);
        yield return Toils_Goto.GotoThing(Machine, PathEndMode.Touch);
        int ticksToFill = job.GetTarget(Machine).Thing?.TryGetComp<PipeSystem.CompAdvancedResourceProcessor>()?.Props.ticksToFill ?? 200;
        yield return Toils_General.Wait(ticksToFill).FailOnCannotTouch(Machine, PathEndMode.Touch).WithProgressBarToilDelay(Machine);
        Toil deliver = ToilMaker.MakeToil("PhobosHandLoadDeliver");
        deliver.initAction = () => HandLoading.Deliver(pawn, job.GetTarget(Machine).Thing, stacks);
        deliver.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return deliver;
    }
}
