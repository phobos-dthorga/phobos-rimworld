using System.Collections.Generic;
using RimWorld;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

[DefOf]
public static class ToolSwapJobDefOf
{
    public static JobDef PhobosVehicleSystems_BringTool = null!;
    public static JobDef PhobosVehicleSystems_SwapTool = null!;

    static ToolSwapJobDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ToolSwapJobDefOf));
}

/// <summary>
/// Brings the tool the player asked to be fitted to the machine's side (Framework 0.796.0; docs/development/vehicle-excavator.md, "Its tools":
/// without a quick coupler, a swap is work at the machine; with one, only a tool out of the arm's reach is brought, Framework 0.813.0). Hauling: one
/// hauler, as one tool is one load.
/// </summary>
public class WorkGiver_PhobosBringTool : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        foreach (VehiclePawn vehicle in MapVehicles.Of(pawn.Map, pawn.Faction))
        {
            if (vehicle.GetComp<CompPhobosToolArm>() is { BringWanted: true }) yield return vehicle;
        }
    }

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !PotentialWorkThingsGlobal(pawn).GetEnumerator().MoveNext();

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not VehiclePawn vehicle || vehicle.Faction != pawn.Faction || !ServiceTargets.Workable(pawn, vehicle, forced)) return null;
        if (vehicle.GetComp<CompPhobosToolArm>() is not { BringWanted: true, WantedTool: { } want }) return null;
        if (want.IsForbidden(pawn) || !pawn.CanReserveAndReach(want, PathEndMode.ClosestTouch, Danger.Deadly, 1, -1, null, forced)) return null;
        Job job = JobMaker.MakeJob(ToolSwapJobDefOf.PhobosVehicleSystems_BringTool, vehicle, want);
        job.count = 1;
        return job;
    }
}

/// <summary>Carries the tool to the machine and sets it down beside it.</summary>
public class JobDriver_PhobosBringTool : JobDriver
{
    const TargetIndex VehicleIndex = TargetIndex.A;
    const TargetIndex ToolIndex = TargetIndex.B;

    VehiclePawn Vehicle => (VehiclePawn)job.GetTarget(VehicleIndex).Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.GetTarget(ToolIndex), job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(VehicleIndex);
        this.FailOn(() => Vehicle.GetComp<CompPhobosToolArm>()?.WantedTool != job.GetTarget(ToolIndex).Thing);
        yield return Toils_Goto.GotoThing(ToolIndex, PathEndMode.ClosestTouch).FailOnSomeonePhysicallyInteracting(ToolIndex);
        yield return Toils_Haul.StartCarryThing(ToolIndex, putRemainderInQueue: false, subtractNumTakenFromJobCount: false);
        yield return Toils_Goto.GotoThing(VehicleIndex, PathEndMode.Touch);
        Toil drop = ToilMaker.MakeToil("PhobosBringToolDrop");
        drop.initAction = () => pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
        drop.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return drop;
    }
}

/// <summary>
/// Works the swap at the machine once the tool lies beside it (Framework 0.796.0): pins out, hoses off, the new tool on. Construction, as renewing
/// a tool is. Several builders may share it (the many-hands rule): the work is held on the arm, and nothing is reserved.
/// </summary>
public class WorkGiver_PhobosSwapTool : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        foreach (VehiclePawn vehicle in MapVehicles.Of(pawn.Map, pawn.Faction))
        {
            if (vehicle.GetComp<CompPhobosToolArm>() is { HandSwapWanted: true }) yield return vehicle;
        }
    }

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !PotentialWorkThingsGlobal(pawn).GetEnumerator().MoveNext();

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not VehiclePawn vehicle || vehicle.Faction != pawn.Faction || !ServiceTargets.Workable(pawn, vehicle, forced)) return null;
        if (vehicle.GetComp<CompPhobosToolArm>() is not { HandSwapWanted: true }) return null;
        return JobMaker.MakeJob(ToolSwapJobDefOf.PhobosVehicleSystems_SwapTool, vehicle);
    }
}

/// <summary>Works at the machine until the swap is done, sharing the arm's work with anyone else on it.</summary>
public class JobDriver_PhobosSwapTool : JobDriver
{
    const TargetIndex VehicleIndex = TargetIndex.A;

    VehiclePawn Vehicle => (VehiclePawn)job.GetTarget(VehicleIndex).Thing;

    CompPhobosToolArm? Arm => Vehicle.GetComp<CompPhobosToolArm>();

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(VehicleIndex);
        this.FailOn(() => Vehicle.Drafted || Arm is not { HandSwapWanted: true });
        yield return Toils_Goto.GotoThing(VehicleIndex, PathEndMode.Touch);
        var work = new Toil
        {
            tickIntervalAction = delta =>
            {
                CompPhobosToolArm? arm = Arm;
                if (arm == null) return;
                pawn.skills?.Learn(SkillDefOf.Construction, 0.25f * delta);
                float amount = pawn.GetStatValue(StatDefOf.ConstructionSpeed) * (float)Phobos.Framework.Rules.DigRule.BuilderWorkPerTick * delta;
                if (arm.AddSwapWork(amount)) ReadyForNextToil();
            },
            defaultCompleteMode = ToilCompleteMode.Never,
        };
        work.WithProgressBar(VehicleIndex, () => Arm?.SwapProgress ?? 0f);
        work.WithEffect(EffecterDefOf.ConstructMetal, VehicleIndex);
        work.FailOnCannotTouch(VehicleIndex, PathEndMode.Touch);
        work.activeSkill = () => SkillDefOf.Construction;
        yield return work;
    }
}
