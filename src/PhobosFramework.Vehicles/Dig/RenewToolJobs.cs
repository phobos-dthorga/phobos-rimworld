using System.Collections.Generic;
using RimWorld;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

[DefOf]
public static class ToolArmJobDefOf
{
    public static JobDef PhobosVehicleSystems_RenewTool = null!;

    static ToolArmJobDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ToolArmJobDefOf));
}

/// <summary>
/// Renews the tool on a machine's arm the player asked for (Framework 0.787.0; docs/development/vehicle-excavator.md, "Its tools": new teeth, steel,
/// minutes). Construction work: a builder brings the tool's steel to the machine and works at its arm. One builder at a time, because it is one
/// tool in one place at the arm's end (the many-hands rule's exception); the work done is kept on the arm if the job is broken off.
/// </summary>
public class WorkGiver_PhobosRenewTool : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        foreach (VehiclePawn vehicle in MapVehicles.Of(pawn.Map, pawn.Faction))
        {
            if (vehicle.GetComp<CompPhobosToolArm>() is { RenewWanted: true }) yield return vehicle;
        }
    }

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !PotentialWorkThingsGlobal(pawn).GetEnumerator().MoveNext();

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not VehiclePawn vehicle || vehicle.Faction != pawn.Faction || !ServiceTargets.Workable(pawn, vehicle, forced)) return null;
        if (vehicle.GetComp<CompPhobosToolArm>() is not { RenewWanted: true, ToolFigures: { renewStuff: { } stuff } figures }) return null;
        foreach (Pawn other in vehicle.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction))
        {
            if (other != pawn && other.CurJobDef == ToolArmJobDefOf.PhobosVehicleSystems_RenewTool && other.CurJob.targetA.Thing == vehicle) return null;
        }
        // The nearest stack that holds the whole count (Framework 0.802.1). Before, the nearest stack of any size was taken and a short one
        // only set the refusal's words: the job was made anyway, and the tool was renewed for whatever the stack held, three steel for ten.
        int needed = figures.renewCount;
        Thing? supply = Phobos.Framework.Items.ItemFinder.FindNearest(pawn, stuff, validator: thing => thing.stackCount >= needed);
        if (supply == null)
        {
            JobFailReason.Is("PhobosVehicleSystems_NoSupply".Translate(stuff.label.Named("SUPPLY")));
            return null;
        }
        Job job = JobMaker.MakeJob(ToolArmJobDefOf.PhobosVehicleSystems_RenewTool, vehicle, supply);
        job.count = needed;
        return job;
    }
}

/// <summary>Fetches the tool's steel, carries it to the machine, works at its arm and spends the steel once the tool is whole.</summary>
public class JobDriver_PhobosRenewTool : JobDriver
{
    const TargetIndex VehicleIndex = TargetIndex.A;
    const TargetIndex SupplyIndex = TargetIndex.B;

    VehiclePawn Vehicle => (VehiclePawn)job.GetTarget(VehicleIndex).Thing;

    CompPhobosToolArm? Arm => Vehicle.GetComp<CompPhobosToolArm>();

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        pawn.Reserve(job.GetTarget(SupplyIndex), job, 1, job.count, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(VehicleIndex);
        this.FailOn(() => Vehicle.Drafted || Arm is not { RenewWanted: true });
        yield return Toils_Goto.GotoThing(SupplyIndex, PathEndMode.ClosestTouch).FailOnSomeonePhysicallyInteracting(SupplyIndex);
        yield return Toils_Haul.StartCarryThing(SupplyIndex, putRemainderInQueue: false, subtractNumTakenFromJobCount: false);
        yield return Toils_Goto.GotoThing(VehicleIndex, PathEndMode.Touch);
        var work = new Toil
        {
            tickIntervalAction = delta =>
            {
                CompPhobosToolArm? arm = Arm;
                if (arm == null) return;
                pawn.skills?.Learn(SkillDefOf.Construction, 0.25f * delta);
                float amount = pawn.GetStatValue(StatDefOf.ConstructionSpeed) * (float)Phobos.Framework.Rules.DigRule.BuilderWorkPerTick * delta;
                if (!arm.AddRenewWork(amount)) return;
                // The tool is whole: its steel is spent.
                pawn.carryTracker.CarriedThing?.Destroy();
                ReadyForNextToil();
            },
            defaultCompleteMode = ToilCompleteMode.Never,
        };
        work.WithProgressBar(VehicleIndex, () => Arm?.RenewProgress ?? 0f);
        work.WithEffect(EffecterDefOf.ConstructMetal, VehicleIndex);
        work.FailOnCannotTouch(VehicleIndex, PathEndMode.Touch);
        work.activeSkill = () => SkillDefOf.Construction;
        yield return work;
    }
}
